using System.Text.RegularExpressions;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class SlotStripeEmissionTests
{
    private const string DynamicCode = "global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported";

    private static readonly string[] Accessors =
        [SlotStripes.Take, SlotStripes.Put, SlotStripes.Later, SlotStripes.Miss, SlotStripes.Return];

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
        foreach (var text in Plans(root, generic).Select(plan => Emitter.Emit(plan).Render()))
        {
            Assert.DoesNotContain("ThreadStatic", text, StringComparison.Ordinal);
            Assert.DoesNotMatch(SlotAssignment(), text);
            Assert.Equal(Count(text, "Interlocked.Exchange("), Count(text, "?? new "));
            audited++;
        }

        Assert.True(audited > 0);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void EveryReachIntoTheWideStaticsStandsBehindTheDynamicCodeTest(RootKind root, bool generic)
    {
        var audited = 0;
        foreach (var plan in Plans(root, generic))
        {
            var reaches = Parse(Emitter.Emit(plan).Render()).DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(call => call.Expression.ToString().Contains(SlotStripes.Wide, StringComparison.Ordinal));
            foreach (var reach in reaches)
            {
                var test = reach.Ancestors().OfType<IfStatementSyntax>().First();
                Assert.Equal(DynamicCode, test.Condition.ToString());
                audited++;
            }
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
    public void EveryClosedSiteHoldsOneReferenceStaticAndTheDocumentHoldsOneWideClassBehindANotInlinedMethod(int sites)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        var text = Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render();

        var root = Parse(text);
        var holder = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(one => one.Identifier.Text == "Interceptors");
        for (var site = 0; site < sites; site++)
        {
            AssertSlotStatics(holder, "" + site);
            AssertAccessorsReach(holder, site, "<Tag" + site + ">");
        }

        var (wide, far) = Nested(holder);
        Assert.Single(wide.TypeParameterList!.Parameters);
        Assert.Single(far.TypeParameterList!.Parameters);
        AssertStripes(wide);
        AssertHandles(far);
        Assert.Single(
            root.DescendantNodes().OfType<ClassDeclarationSyntax>(),
            one => one.Identifier.Text == SlotStripes.Wide);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(20)]
    public void EveryGenericSharedSiteReachesTheOneWideClassOfItsDocumentThroughItsOwnTag(int sites)
    {
        var plan = EmitterPlans.Generic("WW", TerminalKind.ToArray);

        var root = Parse(Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render());

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>().ToList();
        var holders = classes.Where(one => one.Identifier.Text.StartsWith("Site", StringComparison.Ordinal)).ToList();
        Assert.Equal(sites, holders.Count);
        for (var site = 0; site < sites; site++)
        {
            var holder = Assert.Single(holders, one => one.Identifier.Text == "Site" + site);
            AssertSlotStatics(holder, string.Empty);
            Assert.Empty(holder.Members.OfType<ClassDeclarationSyntax>());
            AssertAccessorsReach(holder, site, "<T0, Tag" + site + ">");
        }

        var wide = Assert.Single(classes, one => one.Identifier.Text == SlotStripes.Wide);
        Assert.Equal(2, wide.TypeParameterList!.Parameters.Count);
        Assert.Equal("T0", wide.TypeParameterList.Parameters[0].Identifier.Text);
        AssertStripes(wide);
        var far = Assert.Single(classes, one => one.Identifier.Text == SlotStripes.Far);
        Assert.Equal(2, far.TypeParameterList!.Parameters.Count);
        AssertHandles(far);
    }

    [Theory]
    [InlineData("S")]
    [InlineData("WS")]
    [InlineData("SW")]
    public void EveryLayeredGenericSlotClassHoldsOneReferenceStaticAndItsStripesLieBehindANotInlinedMethod(string chain)
    {
        var text = Emitter.Emit(EmitterPlans.Generic(chain, TerminalKind.ToArray)).Render();

        var holders = Parse(text).DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(one => one.Members.OfType<ClassDeclarationSyntax>()
                .Any(nested => nested.Identifier.Text == SlotStripes.Wide))
            .ToList();
        Assert.NotEmpty(holders);
        foreach (var holder in holders)
        {
            AssertSlotStatics(holder, string.Empty);
            var (wide, far) = Nested(holder);
            Assert.Null(wide.TypeParameterList);
            Assert.Null(far.TypeParameterList);
            AssertStripes(wide);
            AssertHandles(far);
        }
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(15, false)]
    [InlineData(16, false)]
    [InlineData(20, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(15, true)]
    [InlineData(16, true)]
    [InlineData(20, true)]
    public void OneMoreSiteAddsTheSameTextWhateverTheNumberOfSitesAndNoStripeOrPad(int sites, bool generic)
    {
        var plan = generic
            ? EmitterPlans.Generic("WW", TerminalKind.ToArray)
            : EmitterPlans.Build("WS", TerminalKind.Count);

        var added = Normalized(Added(plan, sites));

        // The text of a third or a fourth site: never the row's own, which would compare a value with itself.
        Assert.Equal(Normalized(Added(plan, sites == 2 ? 3 : 2)), added);
        Assert.DoesNotContain(added, member => member.Contains(SlotStripes.Pad, StringComparison.Ordinal));
        Assert.DoesNotContain(added, member => member.Contains("StructLayout", StringComparison.Ordinal));
        var suffix = generic ? string.Empty : "#";
        foreach (var name in new[] { SlotStripes.Free, SlotStripes.Mark })
        {
            Assert.Single(added, member => member.StartsWith("internal static ", StringComparison.Ordinal)
                && member.EndsWith(" " + name + suffix + ";", StringComparison.Ordinal));
        }
    }

    // One site has its walk written in place and two share it, so the second site adds that walk and, beside it, all
    // that any later site adds.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSecondSiteAddsWhatEveryLaterSiteAddsAndNoStripeOrPadBesideTheSharedWalk(bool generic)
    {
        var plan = generic
            ? EmitterPlans.Generic("WW", TerminalKind.ToArray)
            : EmitterPlans.Build("WS", TerminalKind.Count);

        var left = Normalized(Added(plan, 1));

        Assert.All(Normalized(Added(plan, 2)), member => Assert.True(left.Remove(member), member));
        Assert.DoesNotContain(left, member => member.StartsWith("internal static ", StringComparison.Ordinal)
            && member.EndsWith(';'));
        Assert.DoesNotContain(left, member => member.Contains(SlotStripes.Pad, StringComparison.Ordinal));
        Assert.DoesNotContain(left, member => member.Contains("StructLayout", StringComparison.Ordinal));
        Assert.All(Accessors, name => Assert.DoesNotContain(left, member =>
            Regex.IsMatch(member, @"internal static ref \S+ " + name + @"#?\(")));
    }

    private static void AssertSlotStatics(ClassDeclarationSyntax holder, string suffix)
    {
        var statics = Statics(holder);
        var free = Assert.Single(statics, field => field.Name == SlotStripes.Free + suffix);
        Assert.EndsWith("?", free.Type);
        Assert.Equal("int", Assert.Single(statics, field => field.Name == SlotStripes.Mark + suffix).Type);
        Assert.DoesNotContain(holder.Members, member => member is ConstructorDeclarationSyntax);
    }

    private static (ClassDeclarationSyntax Wide, ClassDeclarationSyntax Far) Nested(ClassDeclarationSyntax holder)
    {
        var nested = holder.Members.OfType<ClassDeclarationSyntax>().ToList();
        Assert.Equal(2, nested.Count);
        return (
            Assert.Single(nested, one => one.Identifier.Text == SlotStripes.Wide),
            Assert.Single(nested, one => one.Identifier.Text == SlotStripes.Far));
    }

    // No reference static and no initializer: NativeAOT allocates a block at start-up for any reference static.
    private static void AssertHandles(ClassDeclarationSyntax far)
    {
        Assert.DoesNotContain(far.Members, member => member is ConstructorDeclarationSyntax);
        var statics = Statics(far);
        Assert.Equal(SlotStripes.Count, statics.Count);
        Assert.All(statics, field => Assert.StartsWith(SlotStripes.Handle, field.Name, StringComparison.Ordinal));
        Assert.All(statics, field => Assert.Equal(FrameworkNames.NativeInteger, field.Type));
        Assert.All(statics, field => Assert.False(field.Initialized, field.Name));
        var accessor = Assert.Single(far.Members.OfType<MethodDeclarationSyntax>());
        Assert.Contains("NoInlining", accessor.AttributeLists.ToString());
    }

    private static void AssertStripes(ClassDeclarationSyntax wide)
    {
        Assert.DoesNotContain(wide.Members, member => member is ConstructorDeclarationSyntax);
        var names = Statics(wide).Select(field => field.Name).ToList();
        var stripes = names.Where(name => name.StartsWith(SlotStripes.Free, StringComparison.Ordinal)).ToList();
        Assert.Equal(SlotStripes.Count, stripes.Count);
        for (var stripe = 1; stripe < stripes.Count; stripe++)
        {
            Assert.True(names.IndexOf(stripes[stripe]) - names.IndexOf(stripes[stripe - 1]) >= SlotStripes.Apart);
        }

        Assert.All(Statics(wide), field => Assert.False(field.Initialized, field.Name));
        var pads = wide.Members.OfType<FieldDeclarationSyntax>().Where(field => field.Declaration.Variables
            .Any(variable => variable.Identifier.Text.StartsWith(SlotStripes.Pad, StringComparison.Ordinal))).ToList();
        Assert.Equal(SlotStripes.Count, pads.Count);
        Assert.All(pads, pad => Assert.Equal(SlotStripes.Apart - 1, pad.Declaration.Variables.Count));
        var accessor = Assert.Single(wide.Members.OfType<MethodDeclarationSyntax>());
        Assert.Contains("NoInlining", accessor.AttributeLists.ToString());
    }

    private static void AssertAccessorsReach(ClassDeclarationSyntax holder, int site, string arguments)
    {
        foreach (var name in new[] { SlotStripes.Later, SlotStripes.Miss, SlotStripes.Return })
        {
            var suffix = holder.Identifier.Text == "Interceptors" ? "" + site : string.Empty;
            var accessor = Assert.Single(
                holder.Members.OfType<MethodDeclarationSyntax>(),
                one => one.Identifier.Text == name + suffix);
            foreach (var stripes in new[] { SlotStripes.Wide, SlotStripes.Far })
            {
                var reached = accessor.DescendantNodes().OfType<GenericNameSyntax>()
                    .Where(one => one.Identifier.Text == stripes).ToList();
                Assert.NotEmpty(reached);
                Assert.All(reached, one => Assert.Equal(arguments, one.TypeArgumentList.ToString()));
            }
        }
    }

    private static List<string> Added(ChainPlan plan, int sites)
    {
        var added = Members(Emitter.Emit([.. Enumerable.Repeat(plan, sites + 1)]).Render());
        foreach (var member in Members(Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render()))
        {
            added.Remove(member);
        }

        return added;
    }

    private static List<string> Members(string text) =>
    [
        .. Parse(text).DescendantNodes().OfType<MemberDeclarationSyntax>()
            .Where(member => member is BaseFieldDeclarationSyntax or BaseMethodDeclarationSyntax
                or TypeDeclarationSyntax { Members.Count: 0 })
            .Select(member => member.NormalizeWhitespace().ToFullString()),
    ];

    private static List<string> Normalized(List<string> members)
    {
        var names = string.Join('|', ["Tag", "Site", "_", .. Accessors, SlotStripes.Free, SlotStripes.Mark]);
        var site = new Regex("(?<=" + names + @")\d+");
        return [.. members.Select(member => site.Replace(member, "#")).Order(StringComparer.Ordinal)];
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
        foreach (var terminal in TerminalForms.Tabled)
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

    private static SyntaxNode Parse(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    [GeneratedRegex(@"\bslot\s*=[^=]|\.Slot\d*\(\)\s*=[^=]")]
    private static partial Regex SlotAssignment();

    [GeneratedRegex(@"\b(chain|link|up|prefix|next|previous|held\d*|this)\s*\.|\b_prev\b|\b_spare\b|\bSibling\b")]
    private static partial Regex TreeAccess();
}
