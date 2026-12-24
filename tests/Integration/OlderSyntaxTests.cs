using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
    public void ALocalFunctionOfAGenericMethodBecomesAMethodWithItsTypeParameters()
    {
        // A Select behind a Skip fills its result in a local function; a sized select alone has a method of its own.
        var plan = EmitterPlans.Build("SK", TerminalKind.ToArray) with { Language = LanguageForm.Older };

        var nodes = Parsed(Emitter.Emit([plan, plan]).Render()).Nodes.ToList();

        var fill = Assert.Single(
            nodes.OfType<MethodDeclarationSyntax>(), method => method.Identifier.Text == "Fill");
        var caller = Assert.Single(nodes.OfType<InvocationExpressionSyntax>(), call =>
            call.Expression is GenericNameSyntax { Identifier.Text: "Fill" });
        Assert.Equal(
            fill.TypeParameterList!.Parameters.Select(parameter => parameter.Identifier.Text),
            ((GenericNameSyntax)caller.Expression).TypeArgumentList.Arguments.Select(argument => argument.ToString()));
    }
}
