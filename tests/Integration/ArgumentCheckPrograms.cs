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
        text.AppendLine("catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.GetType().FullName + \" \" + "
            + "e.ParamName + \" \" + e.Message); }");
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
            text.Append('.').Append(check.Operators[link] == 'W' ? "Where" : "Select").Append('(')
                .Append(Argument(check, link, nullLink)).Append(')');
        }

        text.Append('.').Append(check.Method).Append('(');
        if (check.Folds)
        {
            text.Append(FoldArguments(check, nullLink));
        }
        else if (check.HasTerminalArgument)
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

    private static string FoldArguments(ArgumentCheckCase check, int nullLink)
    {
        var both = check.AlsoNullTerminal && nullLink != NoNull;
        var func = nullLink == check.Links || both
            ? NullFold(check)
            : "T.A" + FoldTypes(check) + "(\"" + check.Links + "\", " + Fold(check) + ")";
        var seeded = (check.Seeds ? "100, " : string.Empty) + func;
        if (!check.Selects)
        {
            return seeded;
        }

        return seeded + ", " + (nullLink == check.Links + 1 ? NullResult(check) : Result(check));
    }

    private static string Accumulator(ArgumentCheckCase check) =>
        check.Seeds ? "int" : check.ElementAt(check.Links);

    private static string FoldTypes(ArgumentCheckCase check) =>
        check.Generic ? "<" + Accumulator(check) + ", " + check.ElementAt(check.Links) + ">" : string.Empty;

    private static string FoldDelegate(ArgumentCheckCase check) =>
        "Func<" + Accumulator(check) + ", " + check.ElementAt(check.Links) + ", " + Accumulator(check) + ">";

    private static string Fold(ArgumentCheckCase check) => check.Shape switch
    {
        "variable" => "g",
        "static-group" => "T.G" + FoldTypes(check),
        "capturing" => "(x, y) => T.G(x, y, bias)",
        _ => "(x, y) => T.G(x, y)",
    };

    private static string Result(ArgumentCheckCase check) => check.Shape switch
    {
        "variable" => "r",
        "static-group" => "T.R",
        "capturing" => "x => T.R(x + bias)",
        _ => "x => T.R(x)",
    };

    private static string NullFold(ArgumentCheckCase check) =>
        check.Shape == "variable" ? "ng" : "(" + FoldDelegate(check) + ")null!";

    private static string NullResult(ArgumentCheckCase check) =>
        check.Shape == "variable" ? "nr" : "(Func<int, int>)null!";

    private static string FoldVariables(ArgumentCheckCase check)
    {
        if (!check.Folds)
        {
            return string.Empty;
        }

        var type = FoldDelegate(check);
        var text = "\n" + type + " g = (x, y) => T.G(x, y);";
        var nulls = NullLinks(check).ToHashSet();
        text += nulls.Contains(check.Links) ? "\n" + type + " ng = null!;" : string.Empty;
        if (!check.Selects)
        {
            return text;
        }

        text += "\nFunc<int, int> r = x => T.R(x);";
        return nulls.Contains(check.Links + 1) ? text + "\nFunc<int, int> nr = null!;" : text;
    }

    private static string ValueArgument(ArgumentCheckCase check) => check.Method switch
    {
        "ElementAt" or "ElementAtOrDefault" => "0",
        "Contains" => "default!",
        _ => string.Empty,
    };

    private static string Argument(ArgumentCheckCase check, int link, int nullLink)
    {
        if (link == nullLink)
        {
            return NullArgument(check, link);
        }

        return "T.A" + (check.Generic ? "<" + check.ElementAt(link) + ">" : string.Empty)
            + "(\"" + link + "\", " + Delegate(check, link) + ")";
    }

    private static string Prelude(ArgumentCheckCase check)
    {
        if (check.Shape == CallShapes.CapturingName)
        {
            return check.Generic ? string.Empty : "var bias = args.Length;";
        }

        if (check.Shape != CallShapes.VariableName)
        {
            return string.Empty;
        }

        var text = CallShapes.DelegateVariables(check.Element, string.Empty);
        if (check.Generic)
        {
            text += "\n" + CallShapes.DelegateVariables("int", "i");
        }

        text += FoldVariables(check);
        var stages = NullLinks(check).Where(link => !check.Folds || link < check.Links);
        foreach (var link in stages.DistinctBy(link => Variable(check, link)))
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
        Snippet(CallShapes.Named(CallShapes.VariableName), check, link)
        + (check.ElementAt(link) == "int" && check.Generic ? "i" : string.Empty);

    private static string Snippet(CallShape shape, ArgumentCheckCase check, int link) =>
        (check.IsPredicate(link), check.Generic) switch
        {
            (true, false) => shape.Where,
            (true, true) => shape.GenericWhere,
            (false, false) => shape.Select,
            (false, true) => shape.GenericSelect,
        };

    private static string NullArgument(ArgumentCheckCase check, int link)
    {
        if (check.Shape == CallShapes.VariableName)
        {
            return "n" + Variable(check, link);
        }

        var type = check.IsPredicate(link) ? "bool" : "int";
        return "(Func<" + check.ElementAt(link) + ", " + type + ">)null!";
    }

    private static string Delegate(ArgumentCheckCase check, int link) =>
        check.Shape == CallShapes.VariableName
            ? Variable(check, link)
            : Snippet(CallShapes.Named(check.Shape), check, link);

    private static string Print(ArgumentCheckCase check, string chain) =>
        check.Terminal is "ToList" or "ToArray"
            ? "Console.WriteLine(string.Join(\",\", " + chain + "));"
            : "Console.WriteLine(" + chain + ");";

    public const string Tracing = """
        static class T
        {
            public static Func<int, bool> A(string name, Func<int, bool> f)
                { Console.WriteLine("arg " + name); return f; }
            public static Func<int, int> A(string name, Func<int, int> f)
                { Console.WriteLine("arg " + name); return f; }
            public static Func<int, int, int> A(string name, Func<int, int, int> f)
                { Console.WriteLine("arg " + name); return f; }
            public static int G(int x, int y) => G(x, y, 0);
            public static int G(int x, int y, int bias)
                { Console.WriteLine("g" + x + "," + y); return x * 7 + y + bias; }
            public static int R(int x) { Console.WriteLine("r" + x); return x - 1; }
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

            public static Func<TAcc, E, TAcc> A<TAcc, E>(string name, Func<TAcc, E, TAcc> f)
            {
                Console.WriteLine("arg " + name);
                return f;
            }

            public static TAcc G<TAcc, E>(TAcc x, E y) => G(x, y, 0);

            public static TAcc G<TAcc, E>(TAcc x, E y, int bias)
            {
                Console.WriteLine("g" + x + "," + y);
                return (TAcc)(object)(Convert.ToInt32(x) * 7 + Convert.ToInt32(y) + bias);
            }

            public static int R(int x) { Console.WriteLine("r" + x); return x - 1; }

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
