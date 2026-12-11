using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ArgumentCheckPrograms
{
    public static string Source(ArgumentCheckCase check)
    {
        var text = new StringBuilder();
        text.AppendLine("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n");
        text.AppendLine(check.RootType + " a = " + check.RootValue + ";");
        text.AppendLine(Prelude(check));
        if (check.NullLink == ArgumentCheckCase.Root)
        {
            text.AppendLine(check.RootType + " none = null!;");
        }

        text.AppendLine("try { " + Print(check, Chain(check, check.NullLink == ArgumentCheckCase.Root ? "none" : "a", check.NullLink)) + " }");
        text.AppendLine("catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.GetType().FullName + \" \" + e.ParamName + \" \" + e.Message); }");
        text.AppendLine("Console.WriteLine(\"again\");");
        text.AppendLine(Print(check, Chain(check, "a", -2)));
        text.AppendLine(Tracing);
        return text.ToString();
    }

    public static string Chain(ArgumentCheckCase check, string root, int nullLink)
    {
        var text = new StringBuilder(root);
        for (var link = 0; link < check.Links; link++)
        {
            text.Append('.').Append(check.Operators[link] == 'W' ? "Where" : "Select").Append('(').Append(Argument(check, link, nullLink)).Append(')');
        }

        return text.Append('.').Append(check.Terminal).Append("()").ToString();
    }

    private static string Argument(ArgumentCheckCase check, int link, int nullLink)
    {
        var isWhere = check.Operators[link] == 'W';
        if (link == nullLink)
        {
            return NullArgument(check.Shape, isWhere);
        }

        return "T.A(\"" + link + "\", " + Delegate(check.Shape, isWhere) + ")";
    }

    private static string Prelude(ArgumentCheckCase check)
    {
        if (check.Shape == "capturing")
        {
            return "var bias = args.Length;";
        }

        if (check.Shape != "variable")
        {
            return string.Empty;
        }

        var text = "Func<int, bool> p = x => T.P(x);\nFunc<int, int> f = x => T.F(x);";
        if (check.NullLink == ArgumentCheckCase.Root)
        {
            return text;
        }

        return text + (check.Operators[check.NullLink] == 'W' ? "\nFunc<int, bool> np = null!;" : "\nFunc<int, int> nf = null!;");
    }

    private static string NullArgument(string shape, bool isWhere) => shape switch
    {
        "variable" => isWhere ? "np" : "nf",
        _ => isWhere ? "(Func<int, bool>)null!" : "(Func<int, int>)null!",
    };

    private static string Delegate(string shape, bool isWhere) => (shape, isWhere) switch
    {
        ("variable", true) => "p",
        ("variable", false) => "f",
        ("static-group", true) => "T.P",
        ("static-group", false) => "T.F",
        ("capturing", true) => "x => T.P(x + bias)",
        ("capturing", false) => "x => T.F(x + bias)",
        (_, true) => "x => T.P(x)",
        (_, false) => "x => T.F(x)",
    };

    private static string Print(ArgumentCheckCase check, string chain) =>
        check.Terminal == "ToList" ? "Console.WriteLine(string.Join(\",\", " + chain + "));" : "Console.WriteLine(" + chain + ");";

    public const string Tracing = """
        static class T
        {
            public static Func<int, bool> A(string name, Func<int, bool> f) { Console.WriteLine("arg " + name); return f; }
            public static Func<int, int> A(string name, Func<int, int> f) { Console.WriteLine("arg " + name); return f; }
            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }
            public static int F(int x) { Console.WriteLine("f" + x); return x * 3; }
        }
        """;
}
