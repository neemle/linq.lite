using System.Text.RegularExpressions;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class SlotStripeEmissionTests
{
    public static TheoryData<RootKind, bool> Variants()
    {
        var data = new TheoryData<RootKind, bool>();
        foreach (var root in new[] { RootKind.Array, RootKind.List })
        {
            data.Add(root, false);
            data.Add(root, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void NoSlotIsThreadStaticAndEverySlotIsTakenByAnExchange(RootKind root, bool generic)
    {
        var audited = 0;
        foreach (var plan in Plans(root, generic))
        {
            var text = Emitter.Emit(plan).Render();

            Assert.DoesNotContain("ThreadStatic", text, StringComparison.Ordinal);
            Assert.DoesNotMatch(SlotAssignment(), text);
            Assert.Equal(Count(text, "Interlocked.Exchange("), Count(text, "?? new "));
            audited++;
        }

        Assert.True(audited > 0);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void NothingReadsAnObjectOfTheCarrierTreeAfterThePutIntoTheSlot(RootKind root, bool generic)
    {
        var audited = 0;
        foreach (var plan in Plans(root, generic))
        {
            foreach (var method in Parse(Emitter.Emit(plan).Render()).DescendantNodes()
                .OfType<BaseMethodDeclarationSyntax>())
            {
                foreach (var put in Puts(method))
                {
                    Assert.DoesNotMatch(TreeAccess(), string.Concat(Reached(put)));
                    audited++;
                }
            }
        }

        Assert.True(audited > 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(20)]
    public void EveryClosedSiteHoldsOneReferenceStaticAndItsStripesLieBehindANotInlinedMethod(int sites)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        var text = Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render();

        var holder = Parse(text).DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(one => one.Identifier.Text == "Interceptors");
        for (var site = 0; site < sites; site++)
        {
            AssertSlotClass(holder, "" + site);
        }

        Assert.Equal(sites, holder.Members.OfType<ClassDeclarationSyntax>().Count());
    }

    [Theory]
    [InlineData("S")]
    [InlineData("WS")]
    [InlineData("SW")]
    [InlineData("WW")]
    public void EveryGenericSlotClassHoldsOneReferenceStaticAndItsStripesLieBehindANotInlinedMethod(string chain)
    {
        var text = Emitter.Emit(EmitterPlans.Generic(chain, TerminalKind.ToArray)).Render();

        var holders = Parse(text).DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(one => one.Members.OfType<ClassDeclarationSyntax>()
                .Any(nested => nested.Identifier.Text == SlotStripes.Wide))
            .ToList();
        Assert.NotEmpty(holders);
        Assert.All(holders, holder => AssertSlotClass(holder, string.Empty));
    }

    private static void AssertSlotClass(ClassDeclarationSyntax holder, string suffix)
    {
        var statics = Statics(holder);
        var free = Assert.Single(statics, field => field.Name == SlotStripes.Free + suffix);
        Assert.EndsWith("?", free.Type);
        Assert.Equal("bool", Assert.Single(statics, field => field.Name == SlotStripes.Flag + suffix).Type);
        Assert.Equal("int", Assert.Single(statics, field => field.Name == SlotStripes.Owner + suffix).Type);
        Assert.DoesNotContain(holder.Members, member => member is ConstructorDeclarationSyntax);
        var wide = Assert.Single(
            holder.Members.OfType<ClassDeclarationSyntax>(),
            one => one.Identifier.Text == SlotStripes.Wide + suffix);
        Assert.DoesNotContain(wide.Members, member => member is ConstructorDeclarationSyntax);
        var names = Statics(wide).Select(field => field.Name).ToList();
        var stripes = names.Where(name => name.StartsWith(SlotStripes.Free, StringComparison.Ordinal)).ToList();
        Assert.Equal(SlotStripes.Count, stripes.Count);
        for (var stripe = 1; stripe < stripes.Count; stripe++)
        {
            Assert.True(names.IndexOf(stripes[stripe]) - names.IndexOf(stripes[stripe - 1]) >= SlotStripes.Apart);
        }

        Assert.All(Statics(wide), field => Assert.False(field.Initialized, field.Name));
        var accessor = Assert.Single(wide.Members.OfType<MethodDeclarationSyntax>());
        Assert.Contains("NoInlining", accessor.AttributeLists.ToString());
    }

    private static List<(string Name, string Type, bool Initialized)> Statics(ClassDeclarationSyntax type) =>
    [
        .. type.Members.OfType<FieldDeclarationSyntax>()
            .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)))
            .SelectMany(field => field.Declaration.Variables.Select(variable => (
                Name: variable.Identifier.Text,
                Type: field.Declaration.Type.ToString(),
                Initialized: variable.Initializer is not null))),
    ];

    private static IEnumerable<ChainPlan> Plans(RootKind root, bool generic)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            foreach (var chain in EmitterPlans.Chains)
            {
                var plan = generic ? EmitterPlans.Generic(chain, terminal) : EmitterPlans.Build(chain, terminal);
                plan = new ChainPlan(root, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);
                if (Emitter.Check(plan).Accepted)
                {
                    yield return plan;
                }
            }
        }
    }

    // The statements that run after a statement of a block: the ones that follow it in its block and, when the block
    // does not end in a throw or a return, the ones that follow the statement that holds the block.
    private static IEnumerable<string> Reached(StatementSyntax statement)
    {
        for (SyntaxNode? node = statement; node?.Parent is { } parent; node = parent)
        {
            if (parent is not BlockSyntax block)
            {
                continue;
            }

            var following = block.Statements.SkipWhile(one => one != node).Skip(1).ToList();
            foreach (var one in following)
            {
                yield return one.ToString();
            }

            if (block.Statements.Last() is ThrowStatementSyntax or ReturnStatementSyntax)
            {
                yield break;
            }
        }
    }

    private static IEnumerable<StatementSyntax> Puts(BaseMethodDeclarationSyntax method) =>
        method.DescendantNodes().OfType<ExpressionStatementSyntax>()
            .Where(statement => statement.Expression.ToString().StartsWith(
                "global::System.Threading.Volatile.Write(",
                StringComparison.Ordinal));

    private static List<string> Fields(string text, string type) =>
    [
        .. Parse(text).DescendantNodes().OfType<ClassDeclarationSyntax>().Single(one => one.Identifier.Text == type)
            .Members.OfType<FieldDeclarationSyntax>()
            .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.Text)),
    ];

    private static SyntaxNode Parse(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    [GeneratedRegex(@"\bslot\s*=[^=]|\.Slot\d*\(\)\s*=[^=]")]
    private static partial Regex SlotAssignment();

    [GeneratedRegex(@"\b(chain|link|up|prefix|next|previous|held\d*|this)\s*\.|\b_prev\b|\b_spare\b|\bSibling\b")]
    private static partial Regex TreeAccess();
}
