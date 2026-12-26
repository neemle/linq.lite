using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The consumer of the compiled differential: each site as a user writes it, every value it uses taken from outside.
internal static class PlanQuery
{
    private const string Head = """
        #nullable disable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class PlanProgram
        {
            public static void Main()
            {
            }

        """;

    public static string Program(IReadOnlyList<PlanSite> sites) =>
        Head + string.Join("\n", sites.Select(Method)) + "\n}\n";

    private static string Method(PlanSite site, int at)
    {
        var links = string.Empty;
        var element = typeof(int);
        for (var link = 0; link < site.Links.Length; link++)
        {
            if (site.Links[link] is 'K' or 'T')
            {
                links += (site.Links[link] == 'K' ? ".Skip" : ".Take") + "((int)argument(" + link + "))";
                continue;
            }

            var filters = site.Links[link] == 'W';
            var result = filters ? element : PlanWorld.Mapped(site.Sink, element);
            var taken = "Func<" + Name(element) + ", " + (filters ? "bool" : Name(result)) + ">";
            links += (filters ? ".Where((" : ".Select((") + taken + ")argument(" + link + "))";
            element = result;
        }

        return "public static object Q" + at + "(Func<object> source, Func<int, object> argument, "
            + "Func<int, string, object> given, int size) =>\n    " + Root(site.Source) + links
            + End(site.Sink, Name(element)) + ";";
    }

    private static string Root(SourceKind source) => source switch
    {
        SourceKind.Array => "((int[])source())",
        SourceKind.List => "((List<int>)source())",
        SourceKind.Range => "Enumerable.Range((int)source(), size)",
        _ => "Enumerable.Repeat((int)source(), size)",
    };

    // An Order form over int would bind to the number overload unless the element type is written.
    private static string End(TerminalKind sink, string element)
    {
        var written = sink switch
        {
            TerminalKind.MinElement or TerminalKind.MaxElement or TerminalKind.MinComparer
                or TerminalKind.MaxComparer => "<" + element + ">",
            TerminalKind.MinProjected or TerminalKind.MaxProjected => "<" + element + ", string>",
            _ => string.Empty,
        };
        var arguments = EmitterPlans.Arguments(sink, element, "long", "string")
            .Select((argument, at) =>
                "(" + Type(sink, argument.Name, element) + ")given(" + at + ", \"" + argument.Name + "\")");
        return "." + TerminalForms.Method(sink) + written + "(" + string.Join(", ", arguments) + ")";
    }

    private static string Type(TerminalKind sink, string name, string element)
    {
        var form = TerminalForms.Argument(sink);
        var text = "Func<" + element + ", string>";
        var named = new Dictionary<string, string>
        {
            ["predicate"] = "Func<" + element + ", bool>",
            ["selector"] = form == TerminalArgumentForm.Projection ? text : "Func<" + element + ", long?>",
            ["func"] = form == TerminalArgumentForm.Fold
                ? "Func<" + element + ", " + element + ", " + element + ">"
                : "Func<string, " + element + ", string>",
            ["comparer"] = Comparer(form, element),
            ["keySelector"] = TerminalForms.Keys(sink) ? "Func<" + element + ", int>" : text,
            ["elementSelector"] = text,
            ["resultSelector"] = "Func<string, int>",
            ["second"] = "IEnumerable<" + element + ">",
            ["seed"] = "string",
            ["index"] = "int",
            ["value"] = element,
        };
        return named[name];
    }

    private static string Comparer(TerminalArgumentForm form, string element) => form switch
    {
        TerminalArgumentForm.KeyOrdered => "IComparer<string>",
        TerminalArgumentForm.Comparer => "IComparer<" + element + ">",
        _ => "IEqualityComparer<" + element + ">",
    };

    private static string Name(Type element) =>
        element == typeof(string) ? "string" : element == typeof(int) ? "int" : "long?";
}
