using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InterceptionScopeTests
{
    private const string Usage = "[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]";

    private static readonly Dictionary<string, string> Forms = new()
    {
        ["non-file with the constructor of the compiler"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " public sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
        ["non-file with the old three-argument constructor"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " public sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(string filePath, int line, int character) { } } }",
        ["file-local as another generator would write it"] =
            "using System;\nnamespace System.Runtime.CompilerServices { " + Usage
            + " file sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
        ["types of that name in the global and in the generated namespace"] =
            "using System;\n" + Usage + "\ninternal sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } }\n"
            + "namespace " + Emitter.GeneratedNamespace + " { " + Usage
            + " internal sealed class InterceptsLocationAttribute : Attribute"
            + " { public InterceptsLocationAttribute(int version, string data) { } } }",
    };

    public static TheoryData<string> Declarations => [.. Forms.Keys];

    [Fact]
    public void EveryLocationTheGeneratorEmittedIsInterceptedByAMethodOfAChildNamespace()
    {
        var run = Harness.Generate([DocumentCorpus.Source]);

        var methods = Intercepting(run);

        Assert.Empty(Errors(run));
        Assert.NotEmpty(methods);
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, methods.Count);
        Assert.All(methods, method => Assert.StartsWith(
            Emitter.GeneratedNamespace + ".S",
            method.ContainingNamespace.ToDisplayString(),
            StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Declarations))]
    public void AConsumerThatDeclaresTheAttributeItselfBuildsCleanlyAndEverySiteIsStillIntercepted(string form)
    {
        var run = Harness.Generate([DocumentCorpus.Source, Forms[form]]);

        var methods = Intercepting(run);

        Assert.Empty(Errors(run));
        Assert.NotEmpty(methods);
        Assert.Equal(GeneratedShapes.Locations(run.Sources).Length, methods.Count);
    }

    [Fact]
    public void EveryDocumentImportsTheFourNamespacesAndThenTheAttributeUnderItsOwnNameInsideItsNamespace()
    {
        var run = Harness.Generate([DocumentCorpus.Source]);

        Assert.NotEmpty(run.Sources);
        foreach (var source in run.Sources)
        {
            var usings = GeneratedDocuments.Generated(source).Usings;

            Assert.Equal(
                [
                    "global::System",
                    "global::System.Collections",
                    "global::System.Collections.Generic",
                    "global::System.Runtime.CompilerServices",
                    "global::System.Runtime.CompilerServices.InterceptsLocationAttribute",
                ],
                usings.Select(one => one.Name!.ToString()));
            Assert.Single(usings, one => one.Alias is not null);
            Assert.Equal(LocationAttribute.Name, usings[^1].Alias!.Name.ToString());
            Assert.Contains("[InterceptsLocation(", source, StringComparison.Ordinal);
        }
    }

    private static List<IMethodSymbol> Intercepting(GeneratedRun run) =>
    [
        .. run.Output.SyntaxTrees.SelectMany(tree =>
        {
            var model = run.Output.GetSemanticModel(tree);
            return tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Select(call => model.GetInterceptorMethod(call)).OfType<IMethodSymbol>();
        }),
    ];

    private static List<Diagnostic> Errors(GeneratedRun run) =>
    [
        .. run.DriverDiagnostics.Concat(run.Output.GetDiagnostics())
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning),
    ];
}
