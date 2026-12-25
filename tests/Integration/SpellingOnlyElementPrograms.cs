namespace LinqLite.Integration.Tests;

internal static class SpellingOnlyElementPrograms
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Show = """


        static class Show
        {
            public static void Line(object? value) => Console.WriteLine(Text(value));

            public static void Try(Func<object?> call)
            {
                try { Line(call()); }
                catch (InvalidOperationException x) { Console.WriteLine(x.GetType().Name); }
                catch (ArgumentOutOfRangeException x) { Console.WriteLine(x.GetType().Name + " " + x.ParamName); }
            }

            private static string Text(object? value)
            {
                if (value is not System.Collections.IEnumerable items || value is string)
                {
                    return value?.ToString() ?? "null";
                }

                var text = "[";
                foreach (var item in items)
                {
                    text += Text(item) + ";";
                }

                return text + "]";
            }
        }
        """;

    public static readonly string SitesThatDifferOnlyInSpelling = Usings
        + """
        string[] plain = { "x", "yy" };
        string?[] maybe = { null, "x" };
        int[] numbers = { 1, 2 };
        Show.Line(plain.Where(s => s != "x").Count().ToString());
        Show.Line(maybe.Where(s => s != "x").Count().ToString());
        Show.Line(plain.Select(s => s).ToList().Count);
        Show.Line(maybe.Select(s => s).ToList().Count);
        Show.Line(plain.Select(s => (string?)s).ToList().Count);
        Show.Line(maybe.Select(s => s ?? "d").ToList().Count);
        Show.Line(numbers.Select(x => (a: x, b: x + 1)).First().b);
        Show.Line(numbers.Select(x => (c: x, d: x + 1)).First().d);
        Show.Line(numbers.Select(x => (x, x + 1)).First().Item2);
        """ + Show;

    public static string Closed(string element, string values, string stages, string member) => Usings
        + element + "[] a = { " + values + " };\n"
        + "List<" + element + "> b = new(a);\n"
        + Terminals("a", stages, member)
        + Terminals("b", stages, member)
        + Show;

    public static string Generic(string element, string values, string method, string stages, string member) => Usings
        + element + "[] source = { " + values + " };\n"
        + "Run.Chains(source, new List<" + element + ">(source), " + method.Split('|')[0] + ");\n\n"
        + "static class Run\n{\npublic static void Chains" + method.Split('|')[1] + "\n{\n"
        + Terminals("a", stages, member)
        + Terminals("b", stages, member)
        + "}\n}"
        + Show;

    public static string Statement(string statement) => Usings
        + "string?[] maybe = { null, \"x\" };\n"
        + "int[] numbers = { 1, 2 };\n"
        + statement
        + Show;

    private static string Terminals(string root, string stages, string member)
    {
        var chain = root + "." + stages;
        return "{\n"
            + "Show.Line(" + chain + ".ToList().Count);\n"
            + "var kept = " + chain + ".ToList();\n"
            + "Show.Line(kept);\n"
            + "Show.Line(" + chain + ".Count());\n"
            + "var first = " + chain + ".First();\n"
            + "Show.Line(first);\n"
            + "Show.Line(" + chain + ".First()" + member + ");\n"
            + "}\n";
    }
}
