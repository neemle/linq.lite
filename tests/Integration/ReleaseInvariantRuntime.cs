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
        enum R { Normal, Null, Max }

        enum K { Normal, Null, Throw1, Throw2, Max }

        static partial class P
        {
            public static bool Capture;

            public static readonly HashSet<string> Prefixes = new();

            public static readonly int[] Calls = new int[8];

            public static int[] Arr(R r) => r == R.Null ? null! : Fill(r);

            public static List<int> Lst(R r) => r == R.Null ? null! : new List<int>(Fill(r));

            public static string Fmt(int value) => value.ToString();

            public static string Fmt(List<int> list) => "[" + string.Join(",", list) + "]";

            public static Func<int, bool> W(int link, K mode) =>
                mode == K.Null ? null! : x => { Enter(link, mode); return x % 5 != 0; };

            public static Func<int, int> S(int link, K mode) =>
                mode == K.Null ? null! : x => { Enter(link, mode); return mode == K.Max ? int.MaxValue : x + 1; };

            static int[] Fill(R r) => r == R.Max
                ? new[] { int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, 1, 1 }
                : new[] { 1, 2, 3, 4, 5, 6, 7, 8 };

            static void Enter(int link, K mode)
            {
                Calls[link]++;
                if (Capture) Note();
                if (mode == K.Throw1 && Calls[link] == 1 || mode == K.Throw2 && Calls[link] == 2)
                    throw new InvalidOperationException("boom " + link);
            }

            static void Note()
            {
                foreach (var frame in new StackTrace().GetFrames())
                {
                    var type = frame.GetMethod()?.DeclaringType;
                    if (type?.Namespace != "Neemle.LinqLite.Generated") continue;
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

            static List<Type> carriers = new();

            public static void Shape(string name, string ops, bool toList, bool sum, Func<R, Delegate?[], string> go)
            {
                Prefixes.Clear();
                carriers = new();
                Capture = true;
                Attempt(name, ops, toList, go, "warm", R.Normal, Modes(ops, -1, K.Normal));
                Capture = false;
                carriers = Find();
                Console.WriteLine("~CARRIERS " + name + " " + carriers.Count);
                Verify(name + " warm");
                Attempt(name, ops, toList, go, "null-root", R.Null, Modes(ops, -1, K.Normal));
                for (var link = 0; link < ops.Length; link++)
                    foreach (var mode in new[] { K.Null, K.Throw1, K.Throw2 })
                        Attempt(name, ops, toList, go, mode + "@" + link, R.Normal, Modes(ops, link, mode));
                if (!sum) return;
                var last = ops.LastIndexOf('S');
                Attempt(name, ops, toList, go, "overflow", last < 0 ? R.Max : R.Normal, Modes(ops, last, K.Max));
            }

            static K[] Modes(string ops, int link, K mode)
            {
                var modes = new K[ops.Length];
                if (link >= 0) modes[link] = mode;
                return modes;
            }

            static Delegate?[] Build(string ops, K[] modes)
            {
                var all = new Delegate?[ops.Length];
                for (var link = 0; link < ops.Length; link++)
                    all[link] = ops[link] == 'W' ? W(link, modes[link]) : S(link, modes[link]);
                return all;
            }

            static void Attempt(
                string name, string ops, bool toList, Func<R, Delegate?[], string> go, string fault, R root, K[] modes)
            {
                var pooled = toList ? Cycle() : null;
                Array.Clear(Calls);
                string outcome;
                try { outcome = "ok " + go(root, Build(ops, modes)); }
                catch (Exception e) { outcome = "threw " + Describe(e); }
                Console.WriteLine(name + " " + fault + " " + outcome + " calls " + string.Join(",", Calls));
                if (pooled is not null && !ReferenceEquals(pooled, Cycle()))
                    Console.WriteLine("~POOL " + name + " " + fault);
                Verify(name + " " + fault);
            }

            static string Describe(Exception e) =>
                e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName + "|" + e.Message;

            static int[] Cycle()
            {
                var buffer = ArrayPool<int>.Shared.Rent(8);
                ArrayPool<int>.Shared.Return(buffer);
                return buffer;
            }

            static List<Type> Find()
            {
                var found = new List<Type>();
                foreach (var type in typeof(P).Assembly.GetTypes())
                {
                    var cut = type.Name.IndexOf("__", StringComparison.Ordinal);
                    if (cut < 0 || !Prefixes.Contains(type.Name[..(cut + 2)])) continue;
                    var closed = type.IsGenericTypeDefinition ? type.MakeGenericType(Ints(type)) : type;
                    if (closed.GetField("t_free", Statics) is not null) found.Add(closed);
                }

                return found;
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
                foreach (var type in carriers)
                {
                    var slot = type.GetField("t_free", Statics)!.GetValue(null);
                    if (slot is null) Console.WriteLine("~LEAK " + label + " " + Short(type) + " slot");
                    if (slot is null) continue;
                    foreach (var field in type.GetFields(Fields))
                        if (!field.FieldType.IsValueType && field.GetValue(slot) is not null)
                            Console.WriteLine("~LEAK " + label + " " + Short(type) + " " + field.Name);
                }
            }
        }

        """;
}
