namespace LinqLite.Integration.Tests;

// The consumer program of ReleaseWalkerTests. After every call of a site, the object in the free slot of the site and
// every object reachable from it through _spare, _prev and Sibling must hold no delegate and no source.
internal static class ReleaseWalkerProgram
{
    private const string Support = """
        static class Arg
        {
            public static int Null = -1;

            public static int Throw = -1;

            public static Func<T, T> S<T>(int link) => (Func<T, T>)(object)(Null == link
                ? null!
                : Throw == link ? (Func<int, int>)(x => throw new InvalidOperationException("selector " + link))
                : x => x);

            public static Func<T, bool> P<T>(int link) => (Func<T, bool>)(object)(Null == link
                ? null!
                : Throw == link ? (Func<int, bool>)(x => throw new InvalidOperationException("predicate " + link))
                : x => true);
        }

        static class Probe
        {
            const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            public static void Check(string name, int links, Func<int[], int> fused, Func<int[], int> linq)
            {
                var some = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
                var before = Filled();
                fused(some);
                var slots = Filled().Where(slot => !before.Contains(slot)).ToList();
                if (slots.Count == 0) Console.WriteLine("~LEAK " + name + " no slot filled by a call");
                Verify(name + " success", slots);
                foreach (var link in Enumerable.Range(0, links + 1))
                {
                    foreach (var throwing in new[] { false, true })
                    {
                        var mode = (throwing ? "throw@" : "null@") + link;
                        Arg.Null = throwing ? -1 : link;
                        Arg.Throw = throwing ? link : -1;
                        var got = Outcome(fused, some);
                        var want = Outcome(linq, some);
                        Arg.Null = -1;
                        Arg.Throw = -1;
                        if (got != want) Console.WriteLine("~OUTCOME " + name + " " + mode + " " + got + " " + want);
                        Verify(name + " " + mode, slots);
                        fused(some);
                        Verify(name + " " + mode + " then success", slots);
                    }
                }

                Console.WriteLine("ok " + name);
            }

            static string Outcome(Func<int[], int> call, int[] source)
            {
                try { return "result " + call(source); }
                catch (Exception e)
                {
                    return e.GetType().Name + "|" + (e as ArgumentException)?.ParamName + "|" + e.Message;
                }
            }

            static List<FieldInfo> Filled()
            {
                var found = new List<FieldInfo>();
                foreach (var type in typeof(Arg).Assembly.GetTypes())
                {
                    if (type.Name.IndexOf("__", StringComparison.Ordinal) < 0) continue;
                    var closed = type.IsGenericTypeDefinition ? type.MakeGenericType(Ints(type)) : type;
                    foreach (var field in closed.GetFields(Statics))
                        if (field.IsDefined(typeof(ThreadStaticAttribute), false) && field.GetValue(null) is not null)
                            found.Add(field);
                }

                return found;
            }

            static Type[] Ints(Type open)
            {
                var all = new Type[open.GetGenericArguments().Length];
                Array.Fill(all, typeof(int));
                return all;
            }

            static void Verify(string label, List<FieldInfo> slots)
            {
                foreach (var slot in slots)
                {
                    var root = slot.GetValue(null);
                    if (root is null)
                        Console.WriteLine("~LEAK " + label + " " + slot.DeclaringType!.Name + " slot is empty");
                    if (root is not null) Walk(label, root);
                }
            }

            static void Walk(string label, object root)
            {
                var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
                var pending = new Stack<object>();
                pending.Push(root);
                while (pending.Count > 0)
                {
                    var item = pending.Pop();
                    if (!seen.Add(item)) continue;
                    foreach (var field in item.GetType().GetFields(Fields))
                    {
                        var value = field.FieldType.IsValueType ? null : field.GetValue(item);
                        if (value is null) continue;
                        if (field.Name is "_spare" or "_prev" or "Sibling") pending.Push(value);
                        else Console.WriteLine("~LEAK " + label + " " + item.GetType().Name + " " + field.Name);
                    }
                }
            }
        }
        """;

    public static string Source(IReadOnlyList<string> shapes, bool generic)
    {
        var type = generic ? "T" : "int";
        string Argument(int link, bool select) => "Arg." + (select ? "S" : "P") + "<" + type + ">(" + link + ")";
        return SiteText.Program(shapes, generic, Support, Argument, Run);
    }

    private static string Run(string label, string ops, string fused, string linq) =>
        "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => true;\n"
        + "        Probe.Check(\"" + label + "\", " + ops.Length + ", x => " + fused + ", x => " + linq + ");\n";
}
