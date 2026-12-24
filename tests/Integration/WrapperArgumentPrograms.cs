using System.Text;

namespace LinqLite.Integration.Tests;

internal static class WrapperArgumentPrograms
{
    private const string Literal = "null!";

    private static readonly string[] Items = ["9", "value", "T.Item(\"@\")", "null"];

    private static readonly string[] Operands =
    [
        "new int?[] { 7, null }", "new List<int?> { 7, null }", "T.Made(\"@\")", "more", "moreList", "noArray",
        "noList", Literal,
    ];

    private static readonly string[] Delegates = ["lambda", "null"];

    private const string Trace = """
        static class T
        {
            public static TValue Arg<TValue>(string name, TValue value)
            {
                Console.WriteLine("arg " + name);
                return value;
            }

            public static int? Item(string name) => Arg<int?>(name, 8);
            public static int?[] Made(string name) => Arg(name, new int?[] { 5 });
        }
        """;

    public static IReadOnlyList<WrapperArgumentBlock> Blocks(string operators)
    {
        IEnumerable<IReadOnlyList<string>> forms = [[]];
        foreach (var letter in operators)
        {
            forms = forms
                .SelectMany(chosen => FormsOf(letter).Select<string, IReadOnlyList<string>>(form => [.. chosen, form]))
                .ToList();
        }

        return
        [
            .. from nullRoot in new[] { false, true }
               from chosen in forms
               select Block(operators, nullRoot, chosen),
        ];
    }

    public static string Source(IReadOnlyList<WrapperArgumentBlock> blocks, bool overList)
    {
        var type = overList ? "List<int?>" : "int?[]";
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        text.Append(type + " a = " + (overList ? "new() { 1, 2, 3 }" : "{ 1, 2, 3 }") + ";\n");
        text.Append(type + " none = null!;\n");
        text.Append("int? value = 9;\nint?[] more = { 6 };\nList<int?> moreList = new() { 6 };\n");
        text.Append("int?[] noArray = null!;\nList<int?> noList = null!;\n");
        text.Append("Console.WriteLine(value + \" \" + more.Length + \" \" + moreList.Count);\n");
        text.Append("GC.KeepAlive(none);\nGC.KeepAlive(noArray);\nGC.KeepAlive(noList);\n");
        foreach (var block in blocks)
        {
            text.Append("Console.WriteLine(\"--\");\ntry { Console.WriteLine(string.Join(\",\", ");
            text.Append(block.NullRoot ? "none" : "a").Append(block.Chain).Append(".ToArray())); }\n");
            text.Append("catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.ParamName); }\n");
        }

        return text.Append('\n').Append(Trace).ToString();
    }

    private static string[] FormsOf(char letter) => letter switch
    {
        'A' or 'P' => Items,
        'C' => Operands,
        _ => Delegates,
    };

    private static WrapperArgumentBlock Block(string operators, bool nullRoot, IReadOnlyList<string> forms)
    {
        var chain = string.Concat(operators.Select((letter, link) => Link(letter, link, forms[link])));
        var expected = Expected(operators, nullRoot, forms);
        return new WrapperArgumentBlock(nullRoot, chain, expected, Refused(operators, forms));
    }

    private static string Link(char letter, int link, string form)
    {
        var name = link.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var argument = letter switch
        {
            'W' => "T.Arg<Func<int?, bool>>(\"@\", " + (form == "null" ? Literal : "x => x != 7") + ")",
            'S' => "T.Arg<Func<int?, int?>>(\"@\", " + (form == "null" ? Literal : "x => x + 1") + ")",
            _ => form,
        };
        return "." + Method(letter) + "(" + argument.Replace("@", name, StringComparison.Ordinal) + ")";
    }

    private static string Method(char letter) => letter switch
    {
        'W' => "Where",
        'S' => "Select",
        'A' => "Append",
        'P' => "Prepend",
        _ => "Concat",
    };

    private static string Expected(string operators, bool nullRoot, IReadOnlyList<string> forms)
    {
        var lines = new List<string>();
        for (var link = 0; link < operators.Length; link++)
        {
            if (Logs(operators[link], forms[link]))
            {
                lines.Add("arg " + link.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            if (Thrown(operators[link], forms[link], nullRoot && link == 0) is { } name)
            {
                lines.Add("ANE " + name);
                break;
            }
        }

        return string.Join(';', lines);
    }

    private static bool Logs(char letter, string form) =>
        letter is 'W' or 'S' || form.StartsWith("T.", StringComparison.Ordinal);

    private static string? Thrown(char letter, string form, bool nullSource) =>
        nullSource ? NullSource(letter) : NullArgument(letter, form);

    private static string NullSource(char letter) => letter == 'C' ? "first" : "source";

    private static string? NullArgument(char letter, string form) => letter switch
    {
        'C' when form is "noArray" or "noList" or Literal => "second",
        'W' when form == "null" => "predicate",
        'S' when form == "null" => "selector",
        _ => null,
    };

    // The first link the table has no edge for: a lambda after a wrapper, or an operand after a lambda.
    private static string Refused(string operators, IReadOnlyList<string> forms)
    {
        if (forms.Contains(Literal))
        {
            return "Concat";
        }

        var at = Enumerable.Range(0, operators.Length).FirstOrDefault(
            link => operators[link] is 'W' or 'S'
                ? operators[..link].Any(letter => letter is 'A' or 'P' or 'C')
                : operators[link] == 'C' && operators[..link].Any(letter => letter is 'W' or 'S'),
            -1);
        return at < 0 ? "ToArray" : Method(operators[at]);
    }
}
