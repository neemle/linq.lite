using System.Text;

// The string emission the planner uses today, for one trivial site, written the way it writes: pieces of text put together with no model between them, one flat string per helper. It is the other side of the EMIT-COST comparison of 8.7 and is not
// a second printer of the emitter: it only knows this one site (a Where, a Skip, a Take, a Select and a Count over a sequence).
internal static class OldEmission
{
    public static string Helper(int id)
    {
        var text = new StringBuilder();
        text.Append("internal static int Query").Append(id).Append("(global::System.Collections.Generic.IEnumerable<int> __source, int __skipCount, int __takeCount)\n{\n");
        text.Append("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        text.Append("bool __arg0(int value) => value % 2 == 0;\nint __arg1(int value) => value * 2;\n");
        text.Append("int __skip0 = __skipCount;\nint __remaining0 = __takeCount;\nint __count0 = 0;\n");
        text.Append("if (__remaining0 > 0)\n{\nusing (var __e = __source.GetEnumerator())\n{\nwhile (__remaining0 > 0 && __e.MoveNext())\n{\nint __item0 = __e.Current;\n");
        text.Append("if (!__arg0(__item0)) continue;\nif (__skip0 > 0) { __skip0--; continue; }\n__remaining0--;\nint __mapped0 = __arg1(__item0);\n");
        text.Append("__count0 = checked(__count0 + 1);\n}\n}\n}\nreturn __count0;\n}\n");
        return text.ToString();
    }
}
