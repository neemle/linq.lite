using System.Globalization;
using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ProgramWriter
{
    public static string Write(IReadOnlyList<ChainSpec> chains)
    {
        var groups = chains.GroupBy(chain => chain.State).ToList();
        var text = new StringBuilder();
        text.Append("#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nnamespace Oracle;\n\n");
        text.Append(EntryClass(groups.Select(group => ClassName(group.Key)))).Append('\n');
        text.Append(Support.Source).Append('\n');
        foreach (var group in groups)
        {
            text.Append('\n').Append(StateClass(group.Key, group.ToList()));
        }

        return text.ToString();
    }

    private static string ClassName(UnitState state) => state.Name + "Chains";

    private static string EntryClass(IEnumerable<string> classes)
    {
        var text = new StringBuilder("internal static class Program\n{\n    private static int Main()\n    {\n");
        foreach (var name in classes)
        {
            text.Append("        foreach (var record in ").Append(name).Append(".Run())\n        {\n            Console.WriteLine(record);\n        }\n\n");
        }

        return text.Append("        return 0;\n    }\n}\n").ToString();
    }

    private static string StateClass(UnitState state, IReadOnlyList<ChainSpec> chains)
    {
        var text = new StringBuilder("internal static class ").Append(ClassName(state)).Append("\n{\n    public static string[] Run() =>\n    [\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append("        ").Append(MethodName(i)).Append("(),\n");
        }

        text.Append("    ];\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append('\n').Append(Method(MethodName(i), chains[i]));
        }

        return text.Append("}\n").ToString();
    }

    private static string MethodName(int index) => "C" + index.ToString("0000", CultureInfo.InvariantCulture);

    private static string Method(string name, ChainSpec chain)
    {
        var id = "\"" + chain.Id + "\"";
        return "    private static string " + name + "()\n    {\n        Trace.Reset(" + chain.Entry.Arming + ");\n        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = " + ChainText.Root(chain) + ";\n"
            + "            var before = Trace.Snapshot(source);\n"
            + "            var result = " + ChainText.Expression(chain) + ";\n"
            + "            return Trace.Record(" + id + ", Trace.Show(result) + Trace.Guard(source, result, before));\n"
            + "        }\n        catch (Exception e)\n        {\n"
            + "            return Trace.Record(" + id + ", Trace.Failure(e));\n"
            + "        }\n    }\n";
    }
}
