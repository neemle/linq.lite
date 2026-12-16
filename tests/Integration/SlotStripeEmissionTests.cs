using System.Text.RegularExpressions;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class SlotStripeEmissionTests
{
    private const string Stripes = "s_free";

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
    public void TheEightStripesOfAClosedSlotAreAtLeastOneHundredAndTwentyEightBytesApart(int sites)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        var text = Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render();

        var fields = Fields(text, "Interceptors");
        for (var site = 0; site < sites; site++)
        {
            var positions = Enumerable.Range(0, 8)
                .Select(stripe => fields.IndexOf(Stripes + site + "_" + stripe))
                .ToArray();
            Assert.DoesNotContain(-1, positions);
            Assert.Equal(positions.Order().ToArray(), positions);
            for (var stripe = 1; stripe < positions.Length; stripe++)
            {
                Assert.True(positions[stripe] - positions[stripe - 1] >= 16, "site " + site + " stripe " + stripe);
            }
        }
    }

    [Theory]
    [InlineData("S")]
    [InlineData("WS")]
    [InlineData("SW")]
    public void TheEightStripesOfAGenericSlotClassAreAtLeastOneHundredAndTwentyEightBytesApart(string chain)
    {
        var text = Emitter.Emit(EmitterPlans.Generic(chain, TerminalKind.ToArray)).Render();

        var checkedClasses = 0;
        foreach (var type in Parse(text).DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            var names = type.Members.OfType<FieldDeclarationSyntax>()
                .Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)))
                .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.Text))
                .ToList();
            var stripes = names.Where(name => name.StartsWith(Stripes, StringComparison.Ordinal)).ToList();
            if (stripes.Count == 0)
            {
                continue;
            }

            Assert.Equal(8, stripes.Count);
            for (var stripe = 1; stripe < stripes.Count; stripe++)
            {
                Assert.True(names.IndexOf(stripes[stripe]) - names.IndexOf(stripes[stripe - 1]) >= 16);
            }

            checkedClasses++;
        }

        Assert.True(checkedClasses > 0);
    }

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
