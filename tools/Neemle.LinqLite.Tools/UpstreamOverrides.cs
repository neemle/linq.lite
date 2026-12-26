using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

// Each class's override methods, partial parts joined, with their branches; Clone, MoveNext and Dispose left out.
internal static class UpstreamOverrides
{
    private static readonly string[] Plumbing = ["Clone", "MoveNext", "Dispose"];

    public static ILookup<(string Class, string Name), string> Read(
        IReadOnlyList<(string Branch, string Path, string Text)> sources)
    {
        var found = sources.SelectMany(Declared).Distinct().ToList();
        var bare = sources.Select(source => source.Branch).Except(found.Select(entry => entry.Branch)).FirstOrDefault();
        if (bare is not null)
        {
            throw new ToolFailure($"no override method found in the files of {bare}");
        }

        return found.ToLookup(entry => (entry.Class, entry.Name), entry => entry.Branch);
    }

    private static IEnumerable<(string Class, string Name, string Branch)> Declared(
        (string Branch, string Path, string Text) source)
    {
        return SyntaxSources.Parse(source.Text, source.Path)
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .SelectMany(type => type.Members
                .OfType<MethodDeclarationSyntax>()
                .Where(method => method.Modifiers.Any(SyntaxKind.OverrideKeyword))
                .Select(method => (Class: type.Identifier.ValueText, Name: method.Identifier.ValueText)))
            .Where(method => !Plumbing.Contains(method.Name))
            .Select(method => (method.Class, method.Name, source.Branch));
    }
}
