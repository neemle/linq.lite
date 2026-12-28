namespace LinqLite.Integration.Tests;

internal static class ReleaseInvariantRuntime
{
    public const string Header = """
        using System;
        using System.Buffers;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;
        using System.Reflection;

        """;

    public const string Support = """
        enum R { Normal, Null, Max, Empty, Long }

        enum K { Normal, Null, Throw1, Throw2, Max, Early1, Early2, Reject, Change, Cut, Dead }

        static partial class P
        {
            public static bool Capture;

            public static readonly HashSet<string> Prefixes = new();

            public static readonly int[] Calls = new int[8];

            public static int[] Arr(R r) => r == R.Null ? null! : Fill(r);

            public static List<int>? Current;

            public static List<int> Lst(R r) => r == R.Null ? null! : Current = new List<int>(Fill(r));

            public static string Fmt(int value) => value.ToString();

            public static string Fmt(bool value) => value ? "true" : "false";

            public static string Fmt(List<int> list) => "[" + string.Join(",", list) + "]";

            public static Func<int, bool> W(int link, K mode) =>
                mode == K.Null ? null! : x => { Enter(link, mode); return mode != K.Reject && x % 5 != 0; };

            public static Func<int, int> S(int link, K mode) =>
                mode == K.Null ? null! : x => { Enter(link, mode); return mode == K.Max ? int.MaxValue : x + 1; };

            public static Func<int, int, bool> X(int link, K mode) =>
                mode == K.Null ? null! : (x, i) =>
                {
                    Enter(link, mode);
                    return mode != K.Reject && unchecked(x + i) % 7 != 0;
                };

            public static Func<int, int, int> Y(int link, K mode) =>
                mode == K.Null ? null! : (x, i) =>
                {
                    Enter(link, mode);
                    return mode == K.Max ? int.MaxValue : unchecked(x + i + 2);
                };

            public static Func<int> N(int link, K mode, char op) => () =>
            {
                Enter(link, mode);
                return mode == K.Dead ? 0 : mode == K.Cut ? (op == 'K' ? 100 : 0) : op == 'K' ? 1 : 6;
            };

            public static Func<int, bool> T(int link, K mode, string term) =>
                mode == K.Null ? null! : x => { Enter(link, mode); return Decide(term, mode, Calls[link], x); };

            public static Func<int, int, int> F(int link, K mode) =>
                mode == K.Null ? null! : (a, x) => { Enter(link, mode); return unchecked(a * 31 + x); };

            public static Func<int, int> Q(int link, K mode) =>
                mode == K.Null ? null! : a => { Enter(link, mode); return a - 1; };

            static bool Decide(string term, K mode, int call, int x)
            {
                var early = mode == K.Early1 && call == 1 || mode == K.Early2 && call == 2;
                return term == "Count" ? x % 2 == 0 : term == "Any" ? early : !early;
            }

            static int[] Upto(int length)
            {
                var all = new int[length];
                for (var at = 0; at < length; at++) all[at] = at + 1;
                return all;
            }

            static int[] Fill(R r) => r == R.Max
                ? new[] { int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, 1, 1 }
                : r == R.Empty ? new int[0]
                : r == R.Long ? Upto(60)
                : new[] { 1, 2, 3, 4, 5, 6, 7, 8 };

            static void Enter(int link, K mode)
            {
                Calls[link]++;
                if (Capture) Note();
                if (mode == K.Change && Calls[link] == 1) Current!.Clear();
                if (mode == K.Throw1 && Calls[link] == 1 || mode == K.Throw2 && Calls[link] == 2)
                    throw new InvalidOperationException("boom " + link);
            }

            static void Note()
            {
                foreach (var frame in new StackTrace().GetFrames())
                {
                    var type = frame.GetMethod()?.DeclaringType;
                    if (type?.Namespace is not { } scope) continue;
                    if (!scope.StartsWith("Neemle.LinqLite.Generated.", StringComparison.Ordinal)) continue;
                    Prefixes.Add(type.Name[..(type.Name.IndexOf("__", StringComparison.Ordinal) + 2)]);
                }
            }
        }

        """;

    public const string Checks = """
        static partial class P
        {
            const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            static List<FieldInfo> slots = new();

            static string Term = string.Empty;

            public static void Shape(
                string name, string ops, bool toList, bool sum, string term, Func<R, Delegate?[], string> go,
                string stopper = "", bool list = false)
            {
                Term = term;
                Prefixes.Clear();
                slots = new();
                var before = Filled();
                Capture = true;
                Attempt(name, ops, toList, go, "warm", R.Normal, Modes(ops, -1, K.Normal));
                Capture = false;
                slots = Find();
                if (slots.Count == 0)
                    foreach (var slot in Filled())
                        if (!before.Contains(slot)) slots.Add(slot);
                Console.WriteLine("~CARRIERS " + name + " " + slots.Count);
                Verify(name + " warm");
                // The builder holds eight elements before it rents, so only a longer root shows a buffer come back.
                if (toList) Returned(name, ops, go, "long", R.Long, Modes(ops, -1, K.Normal), null);
                Attempt(name, ops, toList, go, "null-root", R.Null, Modes(ops, -1, K.Normal));
                for (var link = 0; link < ops.Length; link++)
                    foreach (var mode in Counted(ops[link])
                        ? new[] { K.Throw1, K.Cut, K.Dead }
                        : new[] { K.Null, K.Throw1, K.Throw2 })
                        Attempt(name, ops, toList, go, mode + "@" + link, R.Normal, Modes(ops, link, mode));
                for (var link = ops.Length; link < ops.Length + Delegates; link++)
                    foreach (var mode in link == ops.Length ? TerminalModes() : new[] { K.Null, K.Throw1 })
                        Attempt(name, ops, toList, go, mode + "@" + link, R.Normal, Modes(ops, link, mode));
                if (stopper != string.Empty)
                {
                    Attempt(name, ops, toList, go, "empty", R.Empty, Modes(ops, -1, K.Normal));
                    for (var link = 0; link < ops.Length; link++)
                        if (ops[link] is 'W' or 'X')
                            Attempt(name, ops, toList, go, "Reject@" + link, R.Normal, Modes(ops, link, K.Reject));
                }

                if (list)
                {
                    for (var link = 0; link < ops.Length + Delegates; link++)
                        Attempt(name, ops, toList, go, "Change@" + link, R.Normal, Modes(ops, link, K.Change));
                    Attempt(name, ops, toList, go, "again", R.Normal, Modes(ops, -1, K.Normal));
                }

                if (!sum) return;
                var last = ops.LastIndexOfAny(new[] { 'S', 'Y' });
                Attempt(name, ops, toList, go, "overflow", last < 0 ? R.Max : R.Normal, Modes(ops, last, K.Max));
            }

            // A count, an item and the element of an operand are int arguments, not delegates.
            static bool Counted(char op) => op is 'K' or 'T' or 'A' or 'P' or 'C' or 'L';

            // A count that throws leaves the carrier with the abandoned chain: a normal call fills the slot again.
            static void Refill(string ops, int link, K mode, Func<R, Delegate?[], string> go)
            {
                if (mode != K.Throw1 || link < 0 || !Counted(ops[link])) return;
                try { go(R.Normal, Build(ops, Modes(ops, -1, K.Normal))); }
                catch (Exception) { }
            }

            static int Delegates => Term == string.Empty ? 0 : Term == "AggregateSelector" ? 2 : 1;

            static bool Folding => Term.StartsWith("Aggregate", StringComparison.Ordinal);

            static K[] TerminalModes() =>
                Term == string.Empty ? new K[0]
                : Term == "Count" || Folding ? new[] { K.Null, K.Throw1, K.Throw2 }
                : new[] { K.Null, K.Throw1, K.Throw2, K.Early1, K.Early2 };

            static K[] Modes(string ops, int link, K mode)
            {
                var modes = new K[ops.Length + 2];
                if (link >= 0) modes[link] = mode;
                return modes;
            }

            static Delegate? Lambda(int link, char op, K mode) => op switch
            {
                'W' => W(link, mode),
                'S' => S(link, mode),
                'X' => X(link, mode),
                _ => Y(link, mode),
            };

            static Delegate?[] Build(string ops, K[] modes)
            {
                var all = new Delegate?[ops.Length + Delegates];
                for (var link = 0; link < ops.Length; link++)
                    all[link] = Counted(ops[link])
                        ? N(link, modes[link], ops[link])
                        : Lambda(link, ops[link], modes[link]);
                if (Folding) all[ops.Length] = F(ops.Length, modes[ops.Length]);
                else if (Term != string.Empty) all[ops.Length] = T(ops.Length, modes[ops.Length], Term);
                if (Delegates == 2) all[ops.Length + 1] = Q(ops.Length + 1, modes[ops.Length + 1]);
                return all;
            }

            static void Attempt(
                string name, string ops, bool toList, Func<R, Delegate?[], string> go, string fault, R root, K[] modes)
            {
                if (toList) Returned(name, ops, go, fault, root, modes, name + " " + fault);
                else Measured(ops, go, root, modes, name + " " + fault);
                Verify(name + " " + fault);
            }

            // A buffer is lost only when the witness is still there; while a trim took both, the run is repeated.
            static void Returned(
                string name,
                string ops,
                Func<R, Delegate?[], string> go,
                string fault,
                R root,
                K[] modes,
                string? label)
            {
                var (kept, held) = Measured(ops, go, root, modes, label);
                for (var tries = 0; !kept && !held && tries < 32; tries++)
                    (kept, held) = Measured(ops, go, root, modes, null);
                if (!kept) Console.WriteLine("~POOL " + name + " " + fault + (held ? "" : " unsettled"));
            }

            // A trim under memory pressure empties every bucket; no chain here rents one of the witness's length.
            static (bool Kept, bool Held) Measured(
                string ops, Func<R, Delegate?[], string> go, R root, K[] modes, string? label)
            {
                var witness = Cycle(4096);
                var (first, second) = (Cycle(16), Cycle(32));
                Array.Clear(Calls);
                string outcome;
                try { outcome = "ok " + go(root, Build(ops, modes)); }
                catch (Exception e) { outcome = "threw " + Describe(e); }
                if (label is not null) Console.WriteLine(label + " " + outcome + " calls " + string.Join(",", Calls));
                var at = Array.FindIndex(modes, 0, ops.Length, mode => mode == K.Throw1);
                Refill(ops, at, K.Throw1, go);
                var kept = ReferenceEquals(first, Cycle(16)) && ReferenceEquals(second, Cycle(32));
                return (kept, ReferenceEquals(witness, Cycle(4096)));
            }

            static string Describe(Exception e) =>
                e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName + "|" + e.Message;

            static int[] Cycle(int length)
            {
                var buffer = ArrayPool<int>.Shared.Rent(length);
                ArrayPool<int>.Shared.Return(buffer);
                return buffer;
            }

            static List<FieldInfo> Find()
            {
                var found = new List<FieldInfo>();
                foreach (var type in typeof(P).Assembly.GetTypes())
                {
                    var cut = type.Name.IndexOf("__", StringComparison.Ordinal);
                    if (cut < 0 || !Prefixes.Contains(type.Name[..(cut + 2)])) continue;
                    found.AddRange(Slots(type));
                }

                return found;
            }

            static List<FieldInfo> Filled()
            {
                var found = new List<FieldInfo>();
                foreach (var type in typeof(P).Assembly.GetTypes())
                {
                    if (type.Name.IndexOf("__", StringComparison.Ordinal) < 0) continue;
                    foreach (var slot in Slots(type))
                        if (slot.GetValue(null) is not null) found.Add(slot);
                }

                return found;
            }

            static IEnumerable<FieldInfo> Slots(Type type)
            {
                var closed = type.IsGenericTypeDefinition ? type.MakeGenericType(Ints(type)) : type;
                foreach (var field in closed.GetFields(Statics))
                    if (field.Name.StartsWith("s_free")
                        && !field.DeclaringType!.Name.StartsWith("Wide"))
                        yield return field;
            }

            static Type[] Ints(Type open)
            {
                var all = new Type[open.GetGenericArguments().Length];
                Array.Fill(all, typeof(int));
                return all;
            }

            static string Short(Type type) => type.Name[(type.Name.IndexOf("__", StringComparison.Ordinal) + 2)..];

            static void Verify(string label)
            {
                foreach (var free in slots)
                {
                    var type = free.FieldType;
                    var slot = free.GetValue(null);
                    if (slot is null) Console.WriteLine("~LEAK " + label + " " + Short(type) + " slot");
                    if (slot is null) continue;
                    foreach (var field in type.GetFields(Fields))
                        if (!field.FieldType.IsValueType && field.Name != "_spare" && field.GetValue(slot) is not null)
                            Console.WriteLine("~LEAK " + label + " " + Short(type) + " " + field.Name);
                }
            }
        }

        """;
}
