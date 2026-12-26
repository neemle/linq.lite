using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OlderSyntaxTests
{
    private static readonly CSharpParseOptions Oldest = new(LanguageVersion.CSharp7_3);

    [Fact]
    public void EveryDocumentIsWrittenInTheSyntaxOfTheOldestVersion()
    {
        var documents = FrameworkNameTests.Documents(LanguageForm.Older).Append(Emitter.SharedAttribute().Render());

        Assert.All(documents, document =>
        {
            var (nodes, errors) = Parsed(document);
            Assert.True(errors.Length == 0, errors + "\n" + document);
            Assert.DoesNotContain(nodes, node => node is LocalFunctionStatementSyntax);
        });
    }

    private static (IEnumerable<SyntaxNode> Nodes, string Errors) Parsed(string document)
    {
        var tree = CSharpSyntaxTree.ParseText(document, Oldest);
        return (tree.GetRoot().DescendantNodes(), string.Join("\n", tree.GetDiagnostics()));
    }

    [Theory]
    [InlineData(LanguageForm.Current, 1)]
    [InlineData(LanguageForm.Older, 0)]
    public void OnlyADocumentOfTheCurrentSyntaxDeclaresItsOwnAttribute(LanguageForm language, int declarations)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.ToArray) with { Language = language };

        var nodes = Parsed(Emitter.Emit(plan).Render()).Nodes;

        Assert.Equal(declarations, nodes.OfType<ClassDeclarationSyntax>()
            .Count(type => type.Identifier.Text == LocationAttribute.Name));
    }

    [Fact]
    public void TheFillOfAClosedWindowBecomesAMethodOfEachSite()
    {
        // A Select behind a Skip fills its result in a local function; a sized select alone has a method of its own.
        var plan = EmitterPlans.Build("SK", TerminalKind.ToArray) with { Language = LanguageForm.Older };

        var nodes = Parsed(Emitter.Emit([plan, plan]).Render()).Nodes.ToList();

        var fills = nodes.OfType<MethodDeclarationSyntax>()
            .Where(method => method.Identifier.Text.StartsWith("Fill", StringComparison.Ordinal)).ToList();
        var calls = nodes.OfType<InvocationExpressionSyntax>().Where(call =>
            call.Expression is SimpleNameSyntax name
            && name.Identifier.Text.StartsWith("Fill", StringComparison.Ordinal)).ToList();
        Assert.All(fills, fill => Assert.Null(fill.TypeParameterList));
        Assert.All(calls, call => Assert.IsType<IdentifierNameSyntax>(call.Expression));
        Assert.Equal(
            fills.Select(fill => fill.Identifier.Text).Order(StringComparer.Ordinal),
            calls.Select(call => call.Expression.ToString()).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["ToArray2_0", "ToArray2_1"],
            calls.Select(call => call.Ancestors().OfType<MethodDeclarationSyntax>().First().Identifier.Text)
                .Distinct().Order(StringComparer.Ordinal));
    }

    // No plan writes a local function in a generic method, so the pass is given such a method itself.
    [Fact]
    public void ALocalFunctionOfAGenericMethodBecomesAMethodWithItsTypeParameters()
    {
        var local = new CsStatement(StatementKind.LocalFunction, null!, string.Empty)
        {
            Function = new CsMethod(Cs.Type("void"), "Fill")
            {
                Modifiers = new Values<string>(["static"]),
                Body = Cs.Body([]),
            },
        };
        var written = Cs.Document(Emitter.Version).Class("Host").Modifier("file").Static()
            .Method(Cs.Type("void"), "Outer").Private().Static().Generic("T")
            .Body([Cs.Statement(Cs.Id("Fill").Call()), local]).End()
            .End().Build();

        var nodes = Parsed(OlderSyntax.Of(written, CsLanguageVersion.CSharp7_3).Render()).Nodes.ToList();

        Assert.DoesNotContain(nodes, node => node is LocalFunctionStatementSyntax);
        var fill = Assert.Single(
            nodes.OfType<MethodDeclarationSyntax>(), method => method.Identifier.Text == "Fill");
        var caller = Assert.Single(nodes.OfType<InvocationExpressionSyntax>(), call =>
            call.Expression is GenericNameSyntax { Identifier.Text: "Fill" });
        Assert.Equal(["T"], fill.TypeParameterList!.Parameters.Select(parameter => parameter.Identifier.Text));
        Assert.Equal(
            ["T"],
            ((GenericNameSyntax)caller.Expression).TypeArgumentList.Arguments.Select(argument => argument.ToString()));
    }
}
