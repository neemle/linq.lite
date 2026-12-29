using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

// Step one of LINQ-521: a method that is never called makes the compiler write the rows of constructed methods.
public sealed class QueryGenericRowTests
{
    private const string Source = """
        using System;

        public static class Link
        {
            public static int Method<T>(T[] source) => source.Length;

            public static int Contained<T, TResult>(T[] source, TResult[] results) => source.Length + results.Length;
        }

        public static class Box<TOuter>
        {
            private static void Rows<TInner>()
            {
                Func<TOuter[], int> first = Link.Method<TOuter>;
                Func<TOuter[], TInner[], int> second = Link.Contained<TOuter, TInner>;
                Func<TInner[], int> third = Link.Method<TInner>;
            }
        }
        """;

    [Theory]
    [InlineData(OptimizationLevel.Debug)]
    [InlineData(OptimizationLevel.Release)]
    public void AMethodThatIsNeverCalledGivesARowForEveryInstantiationItNames(OptimizationLevel level)
    {
        var like = (CSharpCompilation)Harness.Compiled([Source]).Output;
        var compilation = QuerySites.Encoded(like).WithOptions(
            like.Options.WithOutputKind(OutputKind.DynamicallyLinkedLibrary).WithOptimizationLevel(level)
                .WithGeneralDiagnosticOption(ReportDiagnostic.Default));
        var (image, _) = QuerySites.Emitted(compilation);
        using var file = new PEReader(new MemoryStream(image));
        var reader = file.GetMetadataReader();

        var named = Enumerable.Range(1, reader.GetTableRowCount(TableIndex.MethodSpec))
            .Select(row => reader.GetMethodSpecification(MetadataTokens.MethodSpecificationHandle(row)).Method)
            .Where(method => method.Kind == HandleKind.MethodDefinition)
            .Select(method => reader.GetString(reader.GetMethodDefinition((MethodDefinitionHandle)method).Name))
            .Order()
            .ToList();

        Assert.Equal(["Contained", "Method", "Method"], named);
    }
}
