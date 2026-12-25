using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

// The override methods each class declares, the parts of a partial class joined by name, with the branches that
// have each one. Clone, MoveNext and Dispose answer no operator or terminal and are left out.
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
