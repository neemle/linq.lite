using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SlotStripeReachTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheThreadIdsReachEveryStripeOfEveryEmittedWideClass(bool generic)
    {
        var plan = generic
            ? EmitterPlans.Generic("WW", TerminalKind.ToArray)
            : EmitterPlans.Build("WS", TerminalKind.Count);

        var token = TestContext.Current.CancellationToken;
        var root = CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render(), cancellationToken: token).GetRoot(token);

        var kinds = new[] { (SlotStripes.Wide, SlotStripes.Free), (SlotStripes.Far, SlotStripes.Handle) };
        foreach (var (name, field) in kinds)
        {
            var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
                .Where(one => one.Identifier.Text == name).ToList();
            Assert.NotEmpty(classes);
            foreach (var one in classes)
            {
                var stripes = Stripes(one, field);
                Assert.True(stripes.Count > 1, "a class with fewer than two stripes spreads nothing");
                Assert.Equal(stripes, Reached(one, 2 * stripes.Count));
            }
        }
    }

    private static List<string> Stripes(ClassDeclarationSyntax wide, string prefix) =>
    [
        .. wide.Members.OfType<FieldDeclarationSyntax>()
            .SelectMany(field => field.Declaration.Variables)
            .Select(variable => variable.Identifier.Text)
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal),
    ];

    private static List<string> Reached(ClassDeclarationSyntax wide, int ids)
    {
        var choice = Assert.Single(wide.DescendantNodes().OfType<SwitchStatementSyntax>());
        var masked = Assert.IsType<BinaryExpressionSyntax>(choice.Expression);
        Assert.Equal(SyntaxKind.BitwiseAndExpression, masked.Kind());
        Assert.EndsWith("Environment.CurrentManagedThreadId", masked.Left.ToString(), StringComparison.Ordinal);
        var mask = Number(masked.Right);
        var reached = Enumerable.Range(0, ids).Select(id => Returned(Section(choice, id & mask)));
        return [.. reached.Distinct().Order(StringComparer.Ordinal)];
    }

    private static SwitchSectionSyntax Section(SwitchStatementSyntax choice, int value) =>
        choice.Sections.FirstOrDefault(section => section.Labels.OfType<CaseSwitchLabelSyntax>()
            .Any(label => Number(label.Value) == value))
        ?? choice.Sections.Single(section => section.Labels.Any(label => label is DefaultSwitchLabelSyntax));

    private static string Returned(SwitchSectionSyntax section)
    {
        var returned = Assert.Single(section.Statements.OfType<ReturnStatementSyntax>()).Expression;
        var value = Assert.IsType<RefExpressionSyntax>(returned).Expression;
        return value is InvocationExpressionSyntax call
            ? call.ArgumentList.Arguments[0].Expression.ToString()
            : value.ToString();
    }

    private static int Number(ExpressionSyntax expression) =>
        Assert.IsType<int>(Assert.IsType<LiteralExpressionSyntax>(expression).Token.Value);
}
