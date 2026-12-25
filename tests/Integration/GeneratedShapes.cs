using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Integration.Tests;

internal static partial class GeneratedShapes
{
    private const int ContentAndPosition = 20;

    public static string[] Locations(IEnumerable<string> sources) =>
        [.. sources.SelectMany(source => DataPattern().Matches(source)).Select(match => match.Groups[1].Value)
            .Order(StringComparer.Ordinal)];

    public static string WithoutFileNames(string source) =>
        DataPattern().Replace(source, match => match.Value.Replace(
            match.Groups[1].Value,
            Convert.ToBase64String(Convert.FromBase64String(match.Groups[1].Value)[..ContentAndPosition]),
            StringComparison.Ordinal));

    public static bool KeepsItsSlotInTheType(string source) => KeepsItsSlotInTheType(Root(source));

    public static string SharedPart(string source) => SharedPart(Root(source));

    // The shared part of every document that shares one, each document parsed once.
    public static IEnumerable<string> SharedParts(IEnumerable<string> sources) =>
        sources.Select(Root).Where(root => !KeepsItsSlotInTheType(root)).Select(SharedPart);

    public static string[] ThinMethods(string source) =>
        [.. Root(source).DescendantNodes().OfType<MethodDeclarationSyntax>().Where(IsIntercepting)
            .Select(method => method.Identifier.Text)];

    public static int Slots(string source) =>
        Root(source).DescendantNodes().OfType<FieldDeclarationSyntax>().Count(IsSlot);

    public static string[] ReportedLocations(string source, ReportRun run)
    {
        var tree = Harness.Parse(source);
        var sites = Harness.CallSites(tree).ToDictionary(site => site.Span, site => site.Data);
        var calls = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .ToDictionary(call => call.Span);
        var intercepted = run.Report.Where(entry => entry.Id == Generator.ReportDescriptors.InterceptedId);
        return
        [
            .. intercepted
                .SelectMany(entry => Links(
                    calls[entry.Location.SourceSpan],
                    entry.Properties[Generator.ReportDescriptors.ChainProperty]!.Split('.').Length))
                .SelectMany(Intercepted)
                .Select(call => sites[call.Span])
                .Order(StringComparer.Ordinal),
        ];
    }

    // The chains the report calls intercepted against the calls the generated code intercepts: what one side names
    // and the other does not. A chain is its last call and the calls it is made on.
    public static string[] Disagreements(string source, IEnumerable<Diagnostic> report, IEnumerable<string> generated)
    {
        var tree = Harness.Parse(source);
        var sites = Harness.CallSites(tree).ToDictionary(site => site.Span, site => site.Data);
        var calls = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .ToDictionary(call => call.Span);
        var chains = report.Where(entry => entry.Id == Generator.ReportDescriptors.InterceptedId)
            .Select(entry => calls[entry.Location.SourceSpan])
            .ToList();
        var emitted = Locations(generated).ToHashSet(StringComparer.Ordinal);
        var expected = chains.SelectMany(Receivers).Select(call => sites.GetValueOrDefault(call.Span))
            .ToHashSet(StringComparer.Ordinal);
        var named = sites.ToDictionary(site => site.Value, site => calls[site.Key], StringComparer.Ordinal);
        return
        [
            .. chains.Where(call => !emitted.Contains(sites[call.Span]))
                .Select(call => "reported, not generated: " + Placed(call)),
            .. emitted.Where(data => !expected.Contains(data))
                .Select(data => "generated, not reported: " + Placed(named[data])),
        ];
    }

    private static string Placed(SyntaxNode call) =>
        "line " + (call.GetLocation().GetLineSpan().StartLinePosition.Line + 1) + " " + call;

    private static IEnumerable<InvocationExpressionSyntax> Receivers(InvocationExpressionSyntax terminal)
    {
        for (ExpressionSyntax? one = terminal; one is InvocationExpressionSyntax call;)
        {
            yield return call;
            one = (call.Expression as MemberAccessExpressionSyntax)?.Expression;
            while (one is ParenthesizedExpressionSyntax wrapped)
            {
                one = wrapped.Expression;
            }
        }
    }

    // A link of a reported chain, with the Range or Repeat call it concatenates, which the report counts as its part.
    private static IEnumerable<InvocationExpressionSyntax> Intercepted(InvocationExpressionSyntax link)
    {
        yield return link;
        if (link.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Concat" }
            && link.ArgumentList.Arguments[^1].Expression is InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax
                {
                    Expression: IdentifierNameSyntax { Identifier.ValueText: "Enumerable" },
                    Name.Identifier.ValueText: "Range" or "Repeat",
                },
            } operand)
        {
            yield return operand;
        }
    }

    private static IEnumerable<InvocationExpressionSyntax> Links(InvocationExpressionSyntax terminal, int count)
    {
        var call = terminal;
        yield return call;
        for (var link = 1; link < count; link++)
        {
            var receiver = ((MemberAccessExpressionSyntax)call.Expression).Expression;
            while (receiver is ParenthesizedExpressionSyntax wrapped)
            {
                receiver = wrapped.Expression;
            }

            call = (InvocationExpressionSyntax)receiver;
            yield return call;
        }
    }

    private static SyntaxNode Root(string source) =>
        CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static bool KeepsItsSlotInTheType(SyntaxNode root) =>
        root.DescendantNodes().OfType<InterfaceDeclarationSyntax>()
            .Any(type => type.Identifier.Text.StartsWith("IFused", StringComparison.Ordinal)
                || type.Identifier.Text.StartsWith("IStepped", StringComparison.Ordinal));

    private static string SharedPart(SyntaxNode root)
    {
        var sites = root.DescendantNodes().Where(IsOfOneSite).ToList();
        return root.RemoveNodes(sites, SyntaxRemoveOptions.KeepNoTrivia)!.NormalizeWhitespace().ToFullString();
    }

    private static bool IsOfOneSite(SyntaxNode node) => node switch
    {
        ClassDeclarationSyntax type => HolderName().IsMatch(type.Identifier.Text)
            || WideName().IsMatch(type.Identifier.Text),
        StructDeclarationSyntax type => TagName().IsMatch(type.Identifier.Text),
        FieldDeclarationSyntax field => IsStripe(field) && ((ClassDeclarationSyntax)field.Parent!).Identifier.Text
            == "Interceptors",
        MethodDeclarationSyntax method => IsIntercepting(method) || AccessorName().IsMatch(method.Identifier.Text),
        _ => false,
    };

    private static bool IsSlot(FieldDeclarationSyntax field) =>
        !WideName().IsMatch(((ClassDeclarationSyntax)field.Parent!).Identifier.Text)
        && field.Declaration.Variables.Any(
            variable => variable.Identifier.Text.StartsWith("s_free", StringComparison.Ordinal));

    private static bool IsStripe(FieldDeclarationSyntax field) => field.Declaration.Variables.Any(variable =>
        variable.Identifier.Text.StartsWith("s_", StringComparison.Ordinal));

    private static bool IsIntercepting(MethodDeclarationSyntax method) =>
        method.AttributeLists.Any(list => list.Attributes.Any(one => one.Name.ToString() == "InterceptsLocation"));

    [GeneratedRegex("InterceptsLocation\\(\\d+, \"([^\"]+)\"\\)")]
    private static partial Regex DataPattern();

    [GeneratedRegex("^Site\\d+$")]
    private static partial Regex HolderName();

    [GeneratedRegex("^Tag\\d+$")]
    private static partial Regex TagName();

    [GeneratedRegex("^(Slot|Home|Pass|Missed|Returned)\\d+$")]
    private static partial Regex AccessorName();

    [GeneratedRegex("^(Wide|Far)\\d*$")]
    private static partial Regex WideName();
}
