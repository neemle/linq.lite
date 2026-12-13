namespace LinqLite.Integration.Tests;

internal static class GenericPrograms
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Counter = """
        static class Calls
        {
            public static int N;

            public static readonly string[] Names = ["u", "vv", "www"];

            public static R Tick<R>(R value)
            {
                N++;
                return value;
            }
        }
        """;

    public static string Output(GenericShape shape, GenericElement element, bool overList, int length) =>
        Header + element.Declaration(overList, length) + "\n"
        + Delegates(element, shape) + "\n"
        + Print(shape, element, "G.Run" + element.Arguments(shape) + "(a, p, g, i, r" + Extra(shape) + ")")
        + "Console.WriteLine(\"calls \" + Calls.N);\n"
        + Print(shape, element, "G.Run" + element.Arguments(shape) + "(a, p, g, i, r" + Extra(shape) + ")")
        + "Console.WriteLine(\"calls \" + Calls.N);\n\n"
        + Method(shape, overList) + "\n" + Counter + "\n" + element.Declarations;

    public static string Allocation(GenericShape shape, GenericElement element, bool overList, bool generic)
    {
        var arguments = generic ? element.Arguments(shape) : string.Empty;
        var call = "G.Run" + arguments + "(a, p, g, i, r" + Extra(shape) + ");";
        return Header + element.Declaration(overList, 20) + "\n"
            + Delegates(element, shape) + "\n"
            + "for (var n = 0; n < 500; n++) " + call + "\n"
            + "var worsts = new long[3];\nvar totals = new long[3];\n"
            + "for (var pass = 0; pass < 3; pass++)\n{\n"
            + "    for (var n = 0; n < 1000; n++)\n    {\n"
            + "        var before = GC.GetAllocatedBytesForCurrentThread();\n"
            + "        " + call + "\n"
            + "        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
            + "        totals[pass] += bytes;\n"
            + "        if (bytes > worsts[pass]) worsts[pass] = bytes;\n"
            + "    }\n"
            + "}\n"
            + "Array.Sort(worsts);\nArray.Sort(totals);\n"
            + "Console.WriteLine(worsts[1] + \" \" + totals[1]);\n\n"
            + Method(shape, overList, generic ? null : element) + "\n" + Counter + "\n" + element.Declarations;
    }

    private const string ProbeTypes = """
        interface IFS<T> { }
        interface IFC { }
        sealed class CBox<T> : IEnumerable<T>, IFS<T>, IFC
        {
            public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }
        static class Ctl
        {
            public static object K1<T>(IEnumerable<T> s) => (T[])s;
            public static object K2<T>(IEnumerable<T> s) => (CBox<T>)s;
            public static object K3<T>(IEnumerable<T> s) => (IFS<T>)s;
            public static object K4<T>(IEnumerable<T> s) => (IFC)s;
            public static object K5<T>(object o) => (T)o;
            public static object K9<T>(IEnumerable<T> s)
            {
                var filler = new byte[512];
                return filler.Length > 0 ? (IFS<T>)s : filler;
            }
            public static object K6<T>()
            {
                var c = TS<T>.t_free ?? new TS<T>();
                TS<T>.t_free = null;
                c._source = null;
                TS<T>.t_free = c;
                return c;
            }
            public static object K7<T>()
            {
                var buffer = System.Buffers.ArrayPool<T>.Shared.Rent(20);
                System.Buffers.ArrayPool<T>.Shared.Return(buffer, true);
                return buffer;
            }
            public static object K8<T>()
            {
                var c = TS2<T, T>.t_free ?? new TS2<T, T>();
                TS2<T, T>.t_free = null;
                c._source = null;
                TS2<T, T>.t_free = c;
                return c;
            }
        }

        static class RHand
        {
            public static List<T1> Run<T0, T1>(T0[] a, Func<T0, bool> p, Func<T0, T1> g) =>
                RIx.ToList2(RIx.Select1(RIx.Where0(a, p), g));
        }
        sealed class RPrefix<T0> : IEnumerable<T0>
        {
            [ThreadStatic]
            internal static RPrefix<T0>? t_free;
            internal T0[]? _source;
            internal Func<T0, bool>? _where0;
            IEnumerator<T0> IEnumerable<T0>.GetEnumerator() => throw new NotSupportedException();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new NotSupportedException();
        }
        interface IRFusedToList<T1>
        {
            List<T1> ToList();
        }
        sealed class RCarrier<T0, T1> : IEnumerable<T1>, IRFusedToList<T1>
        {
            [ThreadStatic]
            internal static RCarrier<T0, T1>? t_free;
            internal T0[]? _source;
            internal Func<T0, bool>? _where0;
            internal Func<T0, T1>? _select1;
            IEnumerator<T1> IEnumerable<T1>.GetEnumerator() => throw new NotSupportedException();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new NotSupportedException();
            public List<T1> ToList()
            {
                RCarrier<T0, T1> chain = this;
                T0[] items = chain._source!;
                Func<T0, bool> where0 = chain._where0!;
                Func<T0, T1> select1 = chain._select1!;
                chain._source = null;
                chain._where0 = null;
                chain._select1 = null;
                RCarrier<T0, T1>.t_free = chain;
                var buffer = System.Buffers.ArrayPool<T1>.Shared.Rent(items.Length);
                var count = 0;
                try
                {
                    foreach (T0 item in items)
                    {
                        if (!where0(item))
                        {
                            continue;
                        }

                        T1 value1 = select1(item);
                        buffer[count] = value1;
                        count++;
                    }

                    List<T1> toList = new List<T1>(count);
                    System.Runtime.InteropServices.CollectionsMarshal.SetCount(toList, count);
                    new ReadOnlySpan<T1>(buffer, 0, count).CopyTo(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(toList));
                    return toList;
                }
                finally
                {
                    System.Buffers.ArrayPool<T1>.Shared.Return(buffer, System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T1>());
                }
            }
        }
        static class RIx
        {
            public static IEnumerable<T0> Where0<T0>(IEnumerable<T0> source, Func<T0, bool> predicate)
            {
                ArgumentNullException.ThrowIfNull(source);
                ArgumentNullException.ThrowIfNull(predicate);
                RPrefix<T0> chain = RPrefix<T0>.t_free ?? new RPrefix<T0>();
                RPrefix<T0>.t_free = null;
                chain._source = (T0[])source;
                chain._where0 = predicate;
                return chain;
            }
            public static IEnumerable<T1> Select1<T0, T1>(IEnumerable<T0> source, Func<T0, T1> selector)
            {
                RPrefix<T0> prefix = (RPrefix<T0>)source;
                if (selector == null)
                {
                    throw new ArgumentNullException("selector");
                }

                RCarrier<T0, T1> chain = RCarrier<T0, T1>.t_free ?? new RCarrier<T0, T1>();
                RCarrier<T0, T1>.t_free = null;
                chain._source = prefix._source;
                chain._where0 = prefix._where0;
                chain._select1 = selector;
                prefix._source = null;
                prefix._where0 = null;
                RPrefix<T0>.t_free = prefix;
                return chain;
            }
            public static List<T1> ToList2<T1>(IEnumerable<T1> source) => ((IRFusedToList<T1>)source).ToList();
        }
        sealed class TS<T>
        {
            [ThreadStatic]
            internal static TS<T>? t_free;
            internal T[]? _source;
        }
        sealed class TS2<T0, T1>
        {
            [ThreadStatic]
            internal static TS2<T0, T1>? t_free;
            internal T0[]? _source;
        }
        """;

    public static string ProbeAllocation(GenericShape shape, GenericElement element, bool overList)
    {
        var call = "G.Run" + element.Arguments(shape) + "(a, p, g, i, r" + Extra(shape) + ");";
        var type = element.Type;
        return Header + element.Declaration(overList, 20) + "\n"
            + Delegates(element, shape) + "\n"
            + "for (var n = 0; n < 500; n++) " + call + "\n"
            + "var events = new List<string>();\n"
            + "IEnumerable<" + type + "> arrSeq = new " + type + "[1];\n"
            + "IEnumerable<" + type + "> boxSeq = new CBox<" + type + ">();\n"
            + "object sample = default(" + type + ")!;\n"
            + "long before, bytes;\n"
            + "for (var pass = 0; pass < 30; pass++)\n{\n"
            + "    var collections = GC.CollectionCount(0);\n"
            + "    for (var n = 0; n < 2000; n++)\n    {\n"
            + "        if (pass % 2 == 0)\n        {\n"
            + Step("product", call)
            + Controls(type)
            + "        }\n        else\n        {\n"
            + Controls(type)
            + Step("product", call)
            + "        }\n"
            + "    }\n"
            + "    if (GC.CollectionCount(0) != collections && events.Count < 80)\n"
            + "        events.Add(\"pass \" + pass + \" collections \" + (GC.CollectionCount(0) - collections));\n"
            + "}\n"
            + "foreach (var line in events) Console.WriteLine(line);\n"
            + "Console.WriteLine(\"done\");\n\n"
            + Method(shape, overList) + "\n" + Counter + "\n" + element.Declarations + "\n" + ProbeTypes;
    }

    private static string Controls(string type) =>
        Step("controlK1", "Ctl.K1<" + type + ">(arrSeq);")
        + Step("controlK2", "Ctl.K2<" + type + ">(boxSeq);")
        + Step("controlK3", "Ctl.K3<" + type + ">(boxSeq);")
        + Step("controlK4", "Ctl.K4<" + type + ">(boxSeq);")
        + Step("controlK5", "Ctl.K5<" + type + ">(sample);")
        + Step("controlK6", "Ctl.K6<" + type + ">();")
        + Step("controlK7", "Ctl.K7<" + type + ">();")
        + Step("controlK8", "Ctl.K8<" + type + ">();")
        + Step("controlK9", "Ctl.K9<" + type + ">(boxSeq);")
        + Step("controlReplica", "RHand.Run<" + type + ", " + type + ">(a, p, g);");

    private static string Step(string tag, string call) =>
        "        before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "        " + call + "\n"
        + "        bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "        if (bytes >= " + (tag == "product" || tag == "controlK9" || tag == "controlReplica" ? "4096" : "1") + " && events.Count < 80)\n"
        + "            events.Add(\"alloc " + tag + " pass \" + pass + \" call \" + n + \" bytes \" + bytes + \" ticks \" + DateTime.UtcNow.Ticks + \" gc \" + GC.CollectionCount(0));\n";

    public static string Method(GenericShape shape, bool overList, GenericElement? control = null)
    {
        var element = control?.Type ?? "E";
        var text = "static class G\n{\n    public static " + shape.Result + " Run"
            + (control is null ? shape.TypeParameters : string.Empty) + "("
            + (overList ? "List<@E>" : "@E[]") + " a, " + shape.Parameters + ")\n"
            + "        => " + shape.Chain + "." + shape.Terminal + "(" + shape.Argument + ");\n}\n";
        var other = control is null ? "U" : "string";
        return text.Replace("@E", element, StringComparison.Ordinal).Replace("@U", other, StringComparison.Ordinal);
    }

    private static string Delegates(GenericElement element, GenericShape shape) =>
        "Func<" + element.Type + ", bool> p = " + element.Predicate + ";\n"
        + "Func<" + element.Type + ", " + element.Type + "> g = " + element.Same + ";\n"
        + "Func<" + element.Type + ", int> i = " + element.ToInt + ";\n"
        + "Func<int, bool> r = x => Calls.Tick((x & 2) == 0);\n"
        + (shape.Second
            ? "Func<" + element.Type + ", string> h = " + element.ToOther + ";\n"
                + "Func<string, int> k = s => Calls.Tick(s.Length);\n"
                + "Func<string, bool> q = s => Calls.Tick(s.Length > 1);\n"
            : string.Empty);

    private static string Extra(GenericShape shape) => shape.Second ? ", h, k, q" : string.Empty;

    private static string Print(GenericShape shape, GenericElement element, string call) =>
        shape.IsList
            ? "Console.WriteLine(string.Join(\",\", " + call + "));\n"
            : "Console.WriteLine(" + call + ");\n";
}
