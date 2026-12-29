using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// Every body of a mapped window that sizes its result fills it by the carrier's member, not by a loop of its own.
public sealed class MappedWindowFillTests
{
    [Theory]
    [InlineData("T[]", ".Select(selector).Skip(skip).Take(take)", "ToArray", 2)]
    [InlineData("T[]", ".Select(selector).Skip(skip).Take(take)", "ToList", 1)]
    [InlineData("List<T>", ".Select(selector).Skip(1).Take(3)", "ToArray", 1)]
    [InlineData("List<T>", ".Select(selector).Skip(1).Take(3)", "ToList", 1)]
    [InlineData("List<T>", ".Select(selector).Skip(skip).Take(take)", "ToArray", 1)]
    [InlineData("List<T>", ".Select(selector).Skip(skip).Take(take)", "ToList", 1)]
    public void EachSizedResultOfAMappedWindowIsFilledByACallOfTheMember(
        string source,
        string links,
        string terminal,
        int bodies)
    {
        var made = source.StartsWith("T[", StringComparison.Ordinal) ? "data" : "new List<int>(data)";
        var program = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var data = new[] { 1, 2, 3, 4, 5 };
            Console.WriteLine(string.Join(",", G.Head({{made}}, x => x + 1, 1, 3)));

            static class G
            {
                public static IEnumerable<T> Head<T>({{source}} source, Func<T, T> selector, int skip, int take) =>
                    source{{links}}.{{terminal}}();
            }
            """;
        var generated = Harness.Run(program, OptimizationLevel.Release);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        var sized = generated.GeneratedSources
            .SelectMany(text => CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes())
            .OfType<ExpressionSyntax>().Where(Sized).ToList();
        Assert.InRange(
            sized.Select(node => node.FirstAncestorOrSelf<MethodDeclarationSyntax>()).Distinct().Count(),
            bodies,
            int.MaxValue);
        Assert.All(sized, node => Assert.Contains(
            node.FirstAncestorOrSelf<BlockSyntax>()!.DescendantNodes().OfType<InvocationExpressionSyntax>(),
            call => call.Expression.ToString() is "Fill" or "FillList"));
    }

    // An array or a list made with the count of the window: what a body of a sized result is known by.
    private static bool Sized(ExpressionSyntax node) => node switch
    {
        ArrayCreationExpressionSyntax array => array.Type.RankSpecifiers[0].Sizes[0].ToString() == "count",
        ObjectCreationExpressionSyntax { ArgumentList.Arguments: [var only] } => only.ToString() == "count",
        _ => false,
    };
}
