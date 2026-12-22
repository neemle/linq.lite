using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ArgumentCheckPrograms
{
    public static string Source(ArgumentCheckCase check)
    {
        var text = new StringBuilder();
        text.AppendLine("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n");
        if (check.Generic)
        {
            text.AppendLine(check.RootType + " a = " + check.RootValue + ";");
            text.AppendLine("G.Run(a, null!, args.Length);\n");
            text.AppendLine("static class G\n{");
            var parameters = check.ParameterType + " a, " + check.ParameterType + " none, int bias";
            text.AppendLine("public static void Run<E>(" + parameters + ")\n{");
        }
        else
        {
            text.AppendLine(check.RootType + " a = " + check.RootValue + ";");
        }

        text.AppendLine(Prelude(check));
        var nullRoot = check.NullLink == ArgumentCheckCase.Root;
        if (nullRoot && !check.Generic)
        {
            text.AppendLine(check.RootType + " none = null!;");
        }

        text.AppendLine("try { " + Print(check, Chain(check, nullRoot ? "none" : "a", check.NullLink)) + " }");
        text.AppendLine("catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.GetType().FullName + \" \" + e.ParamName + \" \" + e.Message); }");
        text.AppendLine("Console.WriteLine(\"again\");");
        text.AppendLine(Again(check));
        text.AppendLine(check.Generic ? "}\n}\n" + GenericTracing : Tracing);
        return text.ToString();
    }

    private const int NoNull = -2;

    private static string Again(ArgumentCheckCase check)
    {
        var print = Print(check, Chain(check, "a", NoNull));
        return check.Method.StartsWith("Single", StringComparison.Ordinal)
            ? "try { " + print + " }\ncatch (InvalidOperationException e) { Console.WriteLine(\"IOE \" + e.Message); }"
            : print;
    }

    public static string Chain(ArgumentCheckCase check, string root, int nullLink)
    {
        var text = new StringBuilder(root);
        for (var link = 0; link < check.Links; link++)
        {
            text.Append('.').Append(check.Operators[link] == 'W' ? "Where" : "Select").Append('(').Append(Argument(check, link, nullLink)).Append(')');
        }

        text.Append('.').Append(check.Method).Append('(');
        if (check.HasTerminalArgument)
        {
            var terminalNull = nullLink == check.Links || (check.AlsoNullTerminal && nullLink != NoNull);
            text.Append(Argument(check, check.Links, terminalNull ? check.Links : NoNull));
        }
        else
        {
            text.Append(ValueArgument(check));
        }

        return text.Append(')').ToString();
    }

    private static string ValueArgument(ArgumentCheckCase check) => check.Method switch
    {
        "ElementAt" or "ElementAtOrDefault" => "0",
        "Contains" => "default!",
        _ => string.Empty,
    };

    private static string Argument(ArgumentCheckCase check, int link, int nullLink)
    {
        var isWhere = check.IsPredicate(link);
        if (link == nullLink)
        {
            return NullArgument(check, link);
        }

        return "T.A" + (check.Generic ? "<" + check.ElementAt(link) + ">" : string.Empty)
            + "(\"" + link + "\", " + Delegate(check, link, isWhere) + ")";
    }

    private static string Prelude(ArgumentCheckCase check)
    {
        if (check.Shape == "capturing")
        {
            return check.Generic ? string.Empty : "var bias = args.Length;";
        }

        if (check.Shape != "variable")
        {
            return string.Empty;
        }

        var element = check.Element;
        var text = "Func<" + element + ", bool> p = x => T.P(x);\nFunc<" + element + ", int> f = x => T.F(x);";
        if (check.Generic)
        {
            text += "\nFunc<int, int> fi = x => T.F(x);\nFunc<int, bool> pi = x => T.P(x);";
        }

        foreach (var link in NullLinks(check).DistinctBy(link => Variable(check, link)))
        {
            var type = check.IsPredicate(link) ? "bool" : "int";
            text += "\nFunc<" + check.ElementAt(link) + ", " + type + "> n" + Variable(check, link) + " = null!;";
        }

        return text;
    }

    private static IEnumerable<int> NullLinks(ArgumentCheckCase check)
    {
        if (check.NullLink != ArgumentCheckCase.Root)
        {
            yield return check.NullLink;
        }

        if (check.AlsoNullTerminal)
        {
            yield return check.Links;
        }
    }

    private static string Variable(ArgumentCheckCase check, int link) =>
        (check.IsPredicate(link) ? "p" : "f")
        + (check.ElementAt(link) == "int" && check.Generic ? "i" : string.Empty);

    private static string NullArgument(ArgumentCheckCase check, int link)
    {
        if (check.Shape == "variable")
        {
            return "n" + Variable(check, link);
        }

        var type = check.IsPredicate(link) ? "bool" : "int";
        return "(Func<" + check.ElementAt(link) + ", " + type + ">)null!";
    }

    private static string Delegate(ArgumentCheckCase check, int link, bool isWhere) => (check.Shape, isWhere) switch
    {
        ("variable", _) => Variable(check, link),
        ("static-group", true) => "T.P",
        ("static-group", false) => "T.F",
        ("capturing", true) => check.Generic ? "x => T.P(x, bias)" : "x => T.P(x + bias)",
        ("capturing", false) => check.Generic ? "x => T.F(x, bias)" : "x => T.F(x + bias)",
        (_, true) => "x => T.P(x)",
        (_, false) => "x => T.F(x)",
    };

    private static string Print(ArgumentCheckCase check, string chain) =>
        check.Terminal is "ToList" or "ToArray"
            ? "Console.WriteLine(string.Join(\",\", " + chain + "));"
            : "Console.WriteLine(" + chain + ");";

    public const string Tracing = """
        static class T
        {
            public static Func<int, bool> A(string name, Func<int, bool> f) { Console.WriteLine("arg " + name); return f; }
            public static Func<int, int> A(string name, Func<int, int> f) { Console.WriteLine("arg " + name); return f; }
            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }
            public static int F(int x) { Console.WriteLine("f" + x); return x * 3; }
        }
        """;

    public const string GenericTracing = """
        static class T
        {
            public static Func<E, bool> A<E>(string name, Func<E, bool> f)
            {
                Console.WriteLine("arg " + name);
                return f;
            }

            public static Func<E, int> A<E>(string name, Func<E, int> f)
            {
                Console.WriteLine("arg " + name);
                return f;
            }

            public static bool P<E>(E x) => P(x, 0);
            public static int F<E>(E x) => F(x, 0);
            public static bool P<E>(E x, int bias)
            {
                var v = Convert.ToInt32(x) + bias;
                Console.WriteLine("p" + v);
                return v % 2 == 1;
            }

            public static int F<E>(E x, int bias)
            {
                var v = Convert.ToInt32(x) + bias;
                Console.WriteLine("f" + v);
                return v * 3;
            }
        }
        """;
}
