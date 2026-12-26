using LinqLite.Emit;
using LinqLite.Emit.Core;
using LinqLite.Integration.Tests;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;
using Xunit;

namespace LinqLite.Integration;

// Every sink of the new core, written as a kernel over an array and run against System.Linq.
public sealed class CoreSinkTests
{
    private const string Generics = "global::System.Collections.Generic.";

    private const string Kernel = " Walk(";

    private static readonly string[] Numbers =
        ["int", "long", "float", "double", "decimal", "int?", "long?", "float?", "double?", "decimal?"];

    private static readonly string[] Elements = ["int", "string", "(int, int)", "global::P.Box", "global::P.Num"];

    private static readonly Dictionary<string, string> Values = new()
    {
        ["int"] = "x * 3 % 7",
        ["long"] = "x * 3L % 7",
        ["float"] = "x % 5 == 0 ? float.NaN : x % 7 == 0 ? -0.0f : x % 4 - 1f",
        ["double"] = "x % 5 == 0 ? double.NaN : x % 7 == 0 ? -0.0 : x % 4 - 1.0",
        ["decimal"] = "x % 4 * 1.10m - 1m",
        ["string"] = "x % 3 == 0 ? null : \"s\" + x % 4",
        ["(int, int)"] = "(x % 3, x % 4)",
        ["byte"] = "(byte)(x % 5)",
        ["global::P.Box"] = "x % 3 == 0 ? null : new global::P.Box(x % 4, x)",
        ["global::P.Num"] = "new global::P.Num(x % 4, x)",
    };

    private const string Support = """
        namespace P
        {
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Globalization;
            using System.Linq;

            public sealed record Box(int Rank, int Id) : IComparable<Box>
            {
                public int CompareTo(Box other) => Rank.CompareTo(other.Rank);
                public override string ToString() => "B" + Rank + "." + Id;
            }

            public readonly record struct Num(int Rank, int Id) : IComparable<Num>
            {
                public int CompareTo(Num other) => Rank.CompareTo(other.Rank);
                public override string ToString() => "N" + Rank + "." + Id;
            }

            public sealed class Order<T> : IComparer<T>
            {
                public int Compare(T a, T b) =>
                    Program.Logged("o", a, b, Program.Rank(a).CompareTo(Program.Rank(b)));
            }

            public sealed class Equality<T> : IEqualityComparer<T>
            {
                public bool Equals(T a, T b) => Program.Logged("e", a, b, Program.Rank(a) % 9 == Program.Rank(b) % 9);
                public int GetHashCode(T value) => Program.Logged("h", value, value, Program.Rank(value) % 9);
            }

            public sealed class Seq<T>(List<T> items) : IEnumerable<T>
            {
                public IEnumerator<T> GetEnumerator() { Program.Log.Add("g"); return Walked(); }
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

                private IEnumerator<T> Walked()
                {
                    try
                    {
                        foreach (var item in items)
                        {
                            Program.Log.Add("m" + Program.Show(item));
                            yield return item;
                        }
                    }
                    finally { Program.Log.Add("d"); }
                }
            }

            public static partial class Program
            {
                internal static readonly List<string> Log = new();
                private static int compared, failed;

                public static bool Where(int x)
                {
                    Log.Add("w" + x);
                    return x == 13 ? throw new InvalidOperationException() : x % 2 == 1 || x > 30;
                }

                public static Func<int, T> Map<T>(Func<int, T> map) => x =>
                {
                    Log.Add("s" + x);
                    return x == 13 ? throw new NotSupportedException() : map(x);
                };

                public static Func<T, T> Pass<T>() => v => { Log.Add("t" + Show(v)); return v; };
                public static Func<T, bool> Keep<T>() => v => { Log.Add("q" + Show(v)); return Rank(v) % 5 != 1; };
                public static Func<T, bool> Test<T>(int n) => v => { Log.Add("p" + Show(v)); return Rank(v) % n == 0; };
                public static Func<T, R> Convert<T, R>(Func<int, R> map) => v => { Log.Add("c"); return map(Rank(v)); };
                public static Func<T, T> Echo<T>() => v => { Log.Add("k" + Show(v)); return v; };
                public static Func<T, T, T> Larger<T>() => (a, b) => Logged("f", a, b, Rank(a) < Rank(b) ? b : a);
                public static Func<string, T, string> Joined<T>() => (a, v) => { Log.Add("a"); return a + Show(v); };
                public static Func<string, int> Length() => a => { Log.Add("r" + a); return a.Length; };

                public static int Rank(object value) => Show(value).Sum(letter => letter);

                public static TResult Logged<T, TResult>(string call, T a, T b, TResult answer)
                {
                    Log.Add(call + Show(a) + ":" + Show(b));
                    return answer;
                }

                public static List<T> Made<T>(Func<IEnumerable<T>> chain)
                {
                    try { return chain().ToList(); }
                    catch (Exception) { return new List<T>(); }
                }

                public static string Show(object value) => value switch
                {
                    null => "null",
                    string text => "'" + text,
                    IEnumerable items => Listed(value, items),
                    IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
                    _ => value.ToString(),
                };

                // The items in order, and the room a list, a set or a dictionary was made with.
                private static string Listed(object value, IEnumerable items)
                {
                    var type = value.GetType();
                    var sized = type.GetMethod("EnsureCapacity", new[] { typeof(int) });
                    var room = sized?.Invoke(value, new object[] { 0 })
                        ?? type.GetProperty("Capacity")?.GetValue(value);
                    return type.Name + "[" + string.Join(";", items.Cast<object>().Select(Show)) + "]" + room;
                }

                private static string Outcome(Func<object> query)
                {
                    Log.Clear();
                    string answer;
                    try { answer = Show(query()); }
                    catch (Exception error)
                    {
                        answer = "!" + error.GetType().Name + " " + (error as ArgumentException)?.ParamName;
                    }

                    return answer + " | " + string.Join(",", Log);
                }

                public static void Main()
                {
                    int[][] sets =
                    {
                        new int[0], new[] { 1, 2, 3, 4, 5 }, new[] { 3 }, new[] { 2, 4, 6 },
                        new[] { 5, 0, 7, 10, 15, 3, 3 }, new[] { 7, 9, 5, 21 }, new[] { 1, 13, 5 },
                        Enumerable.Range(20, 40).ToArray(),
                    };
                    foreach (var data in sets)
                    {
                        foreach (var one in Cases)
                        {
                            one(data);
                        }
                    }

                    Console.WriteLine("compared " + compared + " failed " + failed);
                }

                private static void Same(string label, Func<object> kernel, Func<object> linq)
                {
                    var made = Outcome(kernel);
                    var expected = Outcome(linq);
                    compared++;
                    if (made != expected && failed++ < 12)
                    {
                        Console.WriteLine(label + "\n  kernel " + made + "\n  linq   " + expected);
                    }
                }
            }
        }
        """;

    [Fact]
    public void EveryTerminalKindHasASinkOrANamedRefusal()
    {
        var kinds = Enum.GetValues<TerminalKind>();

        Assert.All(kinds, kind => Assert.NotEqual(CoreSinks.Has(kind), CoreSinks.Refusal(kind) is not null));
        Assert.All(kinds.Where(CoreSinks.Has), kind => Assert.Equal(kind, CoreSinks.Of(kind).Kind));
        Assert.Equal(
            [TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault],
            kinds.Where(kind => CoreSinks.Refusal(kind) is not null).Order());
    }

    [Fact]
    public void NoSinkReadsAStageASourceOrThePlan()
    {
        var files = Directory.GetFiles(Path.Join(RepoRoot.Find(), "src", "Emit", "Core", "Sinks"), "*.cs");
        var neighbours = "StageNode SourceNode PlanSegment CorePlan ChainPlan ChainShape CoreStages CoreSources"
            .Split(' ');

        Assert.All(files, file => Assert.All(
            neighbours, name => Assert.DoesNotContain(name, File.ReadAllText(file), StringComparison.Ordinal)));
    }

    [Fact]
    public void EverySinkAnswersAsSystemLinqDoes()
    {
        var cases = Cases().ToArray();
        var document = NodeFactory.Document(Emitter.Version, Emitter.Annotated, [.. cases.Select(Unit)]) with
        {
            NullableContext = NullableMode.Omit,
        };

        Assert.Null(ModelCheck.Fault(document));
        Assert.Equal(
            Enum.GetValues<TerminalKind>().Where(CoreSinks.Has),
            cases.Select(one => one.Kind).Distinct().Order());

        var run = Harness.Classic(document.Render() + "\n" + Support + "\n" + Program(cases));
        var told = run.Failure + run.Output + string.Join("\n", run.Diagnostics.Take(8));

        Assert.True(run.Output.Contains("failed 0", StringComparison.Ordinal), told);
    }

    [Fact]
    public void ThePlannedSitesAnswerAsSystemLinqDoes()
    {
        var switched = new Dictionary<string, string>
        { ["LinqLiteEnabled"] = "true", ["LinqLiteEmbedded"] = "false", ["LinqLiteCore"] = "true" };
        var run = Parity.AssertIntercepted(Harness.Classic(Planned), Harness.Run(Planned, switched));

        Assert.Equal(17, run.GeneratedSources.Count(text => text.Contains(Kernel, StringComparison.Ordinal)));
    }

    private static IEnumerable<Case> Cases() => Counting().Concat(Summing()).Concat(Folding()).Concat(Searching())
        .Concat(Picking()).Concat(Extremes()).Concat(Ordered()).Concat(Collecting()).Concat(Keyed())
        .Concat(Comparing());

    private static IEnumerable<Case> Of(TerminalKind kind, string element, string result, params Given[] given)
    {
        string[] shapes = element == "int" ? ["W", "WW", "S", "WS", "SQ", "WSTQ"] : ["S", "WS", "SQ", "WSTQ"];
        return shapes.Select(shape => new Case(kind, shape, element, result, given));
    }

    private static string Func(params string[] types) => "global::System.Func<" + string.Join(", ", types) + ">";

    private static string Value(string type) => type.EndsWith('?')
        ? "x % 3 == 0 ? (" + type + ")null : " + Values[type[..^1]]
        : Values[type];

    private static Given Predicate(string element, int of = 3) =>
        new("predicate", Func(element, "bool"), $"P.Program.Test<{element}>({of})");

    private static Given Converting(string name, string element, string result) =>
        new(name, Func(element, result), $"P.Program.Convert<{element}, {result}>(x => {Value(result)})");

    private static Given Ordering(string type, string value = "new P.Order<{0}>()") =>
        new("comparer", Generics + "IComparer<" + type + ">",
            value.Replace("{0}", type, StringComparison.Ordinal));

    private static Given Equating(string type, string value = "new P.Equality<{0}>()") =>
        new("comparer", Generics + "IEqualityComparer<" + type + ">",
            value.Replace("{0}", type, StringComparison.Ordinal));

    private static IEnumerable<Case> Counting() => Elements.SelectMany(element => new[]
    {
        Of(TerminalKind.Count, element, "int"),
        Of(TerminalKind.LongCount, element, "long"),
        Of(TerminalKind.CountPredicate, element, "int", Predicate(element)),
        Of(TerminalKind.LongCountPredicate, element, "long", Predicate(element)),
    }).SelectMany(cases => cases);

    private static string Averaged(string number) => number switch
    {
        "int" or "long" => "double",
        "int?" or "long?" => "double?",
        _ => number,
    };

    private static IEnumerable<Case> Summing() => Numbers.SelectMany(number => new[]
    {
        Of(number == "int" ? TerminalKind.Sum : TerminalKind.SumNumber, number, number),
        Of(TerminalKind.SumSelector, "int", number, Converting("selector", "int", number)),
        Of(TerminalKind.Average, number, Averaged(number)),
        Of(TerminalKind.AverageSelector, "int", Averaged(number), Converting("selector", "int", number)),
    }).SelectMany(cases => cases);

    private static IEnumerable<Case> Folding() => Elements.SelectMany(element =>
    {
        var seed = new Given("seed", "string", "\"seed\"");
        var joined = new Given("func", Func("string", element, "string"), $"P.Program.Joined<{element}>()");
        var length = new Given("resultSelector", Func("string", "int"), "P.Program.Length()");
        var larger = new Given("func", Func(element, element, element), $"P.Program.Larger<{element}>()");
        return Of(TerminalKind.Aggregate, element, element, larger)
            .Concat(Of(TerminalKind.AggregateSeed, element, "string", seed, joined))
            .Concat(Of(TerminalKind.AggregateSelector, element, "int", seed, joined, length));
    });

    private static IEnumerable<Case> Searching() => Elements.SelectMany(element =>
    {
        var held = new Given("value", element, "made.Count > 1 ? made[1] : default");
        var missing = new Given("value", element, $"default({element})");
        return new[]
        {
            Of(TerminalKind.Any, element, "bool"),
            Of(TerminalKind.AnyPredicate, element, "bool", Predicate(element)),
            Of(TerminalKind.AllPredicate, element, "bool", Predicate(element, 1)),
            Of(TerminalKind.AllPredicate, element, "bool", Predicate(element)),
            Of(TerminalKind.Contains, element, "bool", held),
            Of(TerminalKind.Contains, element, "bool", missing),
            Of(TerminalKind.ContainsComparer, element, "bool", held, Equating(element)),
            Of(TerminalKind.ContainsComparer, element, "bool", held, Equating(element, "null")),
        }.SelectMany(cases => cases);
    });

    private static IEnumerable<Case> Picking() => Elements.SelectMany(element =>
    {
        var fallback = new Given("defaultValue", element, $"P.Program.Map<{element}>(x => {Value(element)})(98)");
        var rare = Predicate(element, 11);
        return new[]
        {
            Picked(element, TerminalKind.First, TerminalKind.Single),
            Picked(element, TerminalKind.FirstOrDefault, TerminalKind.SingleOrDefault),
            Picked(element, TerminalKind.FirstOrDefault, TerminalKind.SingleOrDefault, fallback),
            Picked(element, TerminalKind.FirstPredicate, TerminalKind.SinglePredicate, rare),
            Picked(element, TerminalKind.FirstOrDefaultPredicate, TerminalKind.SingleOrDefaultPredicate, rare),
            Picked(element, TerminalKind.FirstOrDefaultPredicate, TerminalKind.LastPredicate, Predicate(element)),
            Of(TerminalKind.LastOrDefaultPredicate, element, element, rare),
            Of(TerminalKind.LastOrDefaultPredicate, element, element, Predicate(element), fallback),
            Of(TerminalKind.SingleOrDefaultPredicate, element, element, rare, fallback),
        }.SelectMany(cases => cases);
    });

    private static IEnumerable<Case> Picked(string element, TerminalKind one, TerminalKind two, params Given[] given) =>
        Of(one, element, element, given).Concat(Of(two, element, element, given));

    private static IEnumerable<Case> Extremes() => Numbers.SelectMany(number => new[]
    {
        Of(number == "int" ? TerminalKind.Min : TerminalKind.MinNumber, number, number),
        Of(number == "int" ? TerminalKind.Max : TerminalKind.MaxNumber, number, number),
        Of(TerminalKind.MinSelector, "int", number, Converting("selector", "int", number)),
        Of(TerminalKind.MaxSelector, "int", number, Converting("selector", "int", number)),
    }).SelectMany(cases => cases);

    private static IEnumerable<Case> Ordered() => Elements.Append("byte").SelectMany(element =>
    {
        var projected = Converting("selector", "int", element);
        return new[]
        {
            Of(TerminalKind.MinElement, element, element),
            Of(TerminalKind.MaxElement, element, element),
            Of(TerminalKind.MinComparer, element, element, Ordering(element)),
            Of(TerminalKind.MaxComparer, element, element, Ordering(element)),
            Of(TerminalKind.MaxComparer, element, element, Ordering(element, "null")),
            element == "int" ? [] : Of(TerminalKind.MinProjected, "int", element, projected),
            element == "int" ? [] : Of(TerminalKind.MaxProjected, "int", element, projected),
        }.SelectMany(cases => cases).Concat(ByKey(element));
    });

    private static IEnumerable<Case> ByKey(string key)
    {
        var selector = Converting("keySelector", "string", key);
        return new[]
        {
            Of(TerminalKind.MinBy, "string", "string", selector),
            Of(TerminalKind.MaxBy, "string", "string", selector),
            Of(TerminalKind.MinBy, "int", "int", Converting("keySelector", "int", key)),
            Of(TerminalKind.MinByComparer, "string", "string", selector, Ordering(key)),
            Of(TerminalKind.MaxByComparer, "string", "string", selector, Ordering(key, "null")),
        }.SelectMany(cases => cases);
    }

    private static IEnumerable<Case> Collecting() => Elements.SelectMany(element =>
    {
        var set = Generics + "HashSet<" + element + ">";
        return new[]
        {
            Of(TerminalKind.ToArray, element, element + "[]"),
            Of(TerminalKind.ToList, element, Generics + "List<" + element + ">"),
            Of(TerminalKind.ToHashSet, element, set),
            Of(TerminalKind.ToHashSet, element, set, Equating(element)),
        }.SelectMany(cases => cases);
    });

    private static IEnumerable<Case> Keyed() => Elements.SelectMany(element =>
    {
        var own = new Given("keySelector", Func(element, element), $"P.Program.Echo<{element}>()");
        var other = new Given("keySelector", Func(element, "int"), $"P.Program.Convert<{element}, int>(x => x)");
        var text = new Given("elementSelector", Func(element, "string"), Converting("x", element, "string").Value);
        var map = Generics + "Dictionary<" + element + ", " + element + ">";
        var ranked = Generics + "Dictionary<int, " + element + ">";
        return new[]
        {
            Of(TerminalKind.ToDictionary, element, map, own),
            Of(TerminalKind.ToDictionary, element, map, own, Equating(element)),
            Of(TerminalKind.ToDictionary, element, ranked, other),
            Of(TerminalKind.ToDictionaryElements, element, Generics + "Dictionary<int, string>", other, text),
            Of(TerminalKind.ToDictionaryElements, element,
                Generics + "Dictionary<" + element + ", string>", own, text, Equating(element)),
        }.SelectMany(cases => cases);
    });

    private static IEnumerable<Case> Comparing() => Elements.SelectMany(element =>
    {
        var type = Generics + "IEnumerable<" + element + ">";
        string[] seconds =
        [
            $"new P.Seq<{element}>(made)",
            $"new P.Seq<{element}>(made.Take(made.Count - 1).ToList())",
            $"new P.Seq<{element}>(made.Append(default).ToList())",
            "made",
            "made.Skip(1).ToArray()",
            $"new HashSet<{element}>(made)",
        ];
        var compared = seconds.SelectMany(second =>
            Of(TerminalKind.SequenceEqual, element, "bool", new Given("second", type, second)));
        var equated = Of(TerminalKind.SequenceEqual, element, "bool",
            new Given("second", type, seconds[0]), Equating(element));
        return compared.Concat(equated);
    });

    private static StageNode[] Stages(Case one) => [.. one.Shape.Select((letter, link) =>
    {
        var input = letter is 'W' or 'S' ? "int" : one.Element;
        var output = letter == 'W' ? "int" : one.Element;
        var filters = letter is 'W' or 'Q';
        var lambda = new LambdaBinding(Func(input, filters ? "bool" : output), filters ? "predicate" : "selector");
        return new StageNode(
            link, filters ? OperatorKind.Where : OperatorKind.Select, input, output, lambda, null!);
    })];

    private static CsNamespace Unit(Case one, int at)
    {
        var segment = new PlanSegment(new SourceNode(SourceKind.Array, "int"), EquatableArray.From(Stages(one)));
        var arguments = one.Given.Select(given => new TerminalArgument(given.Name, given.Type));
        var node = new SinkNode(one.Kind, one.Result, null!, EquatableArray.From(arguments));
        var plan = new CorePlan([segment], node);
        var result = TypeText.Parse(one.Result);
        var type = Cs.Document(Emitter.Version).Class("Kernel").Modifier("public").Static();
        var write = type.Method(result, "Write").Public().Static().Parameter(TypeText.Parse("int[]"), "items");
        write = segment.Stages.Aggregate(
            write, (method, stage) => method.Parameter(TypeText.Parse(stage.Lambda.DelegateType), stage.Local));
        write = one.Given.Aggregate(write, (method, given) => method.Parameter(TypeText.Parse(given.Type), given.Name));

        type = write.Body([.. KernelWriter.Body(plan)]).End();
        var empty = type.Method(result, "Empty").Public().Static();
        empty = one.Given.Aggregate(empty, (method, given) => method.Parameter(TypeText.Parse(given.Type), given.Name));

        type = empty.Body(CoreSinks.Of(one.Kind).Empty(node, TypeText.Parse(plan.Element))).End();
        return NodeFactory.Namespace(
            "Kernels" + at, Emitter.Imports, [.. KernelWriter.Helpers(plan), type.End().Build().Types[0]]);
    }

    private static string Lambda(char letter, string element) => letter switch
    {
        'W' => "(Func<int, bool>)P.Program.Where",
        'S' => $"P.Program.Map<{element}>(x => {Value(element)})",
        'T' => $"P.Program.Pass<{element}>()",
        _ => $"P.Program.Keep<{element}>()",
    };

    // One method of the program: the chain, its arguments, then each checked argument null from the last on.
    private static string Method(Case one, int at)
    {
        var links = string.Concat(one.Shape.Select((letter, link) =>
            (letter is 'W' or 'Q' ? ".Where(s" : ".Select(s") + link + ")"));
        var stages = one.Shape.Select((letter, link) => $"var s{link} = {Lambda(letter, one.Element)};");
        var given = one.Given.Select(argument => $"{argument.Type} {argument.Name} = {argument.Value};");
        var names = one.Given.Select(argument => argument.Name).ToArray();
        var passed = one.Shape.Select((_, link) => "s" + link).Concat(names).Prepend("(int[])data.Clone()");
        var comma = string.Join(", ", names);
        var (call, label) = ($"{links}.{TerminalForms.Method(one.Kind)}({comma})", $"{one.Kind} {one.Shape} #{at}");
        var compare = $"""
            Same("{label}", kernel, () => data{call});
            Same("{label} list", kernel, () => new List<int>(data){call});
            """;
        var refused = FormSignatures.Of(TerminalForms.Argument(one.Kind)).Arguments
            .Where(argument => argument.Checked && names.Contains(argument.Name))
            .Reverse()
            .Select(argument => argument.Name + " = null;\n" + compare);
        return $$"""
            private static void Case{{at}}(int[] data)
            {
            {{string.Join("\n", stages)}}
            var made = Made(() => data{{links}});
            {{string.Join("\n", given)}}
            Func<object> kernel = data.Length == 0
                ? () => Kernels{{at}}.Kernel.Empty({{comma}})
                : () => Kernels{{at}}.Kernel.Write({{string.Join(", ", passed)}});
            {{compare}}
            {{string.Join("\n", refused)}}
            }
            """;
    }

    private static string Program(Case[] cases) => $$"""
        namespace P
        {
            using System; using System.Collections.Generic; using System.Linq;

            public static partial class Program
            {
                private static readonly Action<int[]>[] Cases =
                    { {{string.Join(", ", cases.Select((_, at) => "Case" + at))}} };

        {{string.Join("\n", cases.Select(Method))}}
            }
        }
        """;

    private const string Planned = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            private static readonly List<string> Log = new();

            private static bool Odd(int x) { Log.Add("p" + x); return x == 13 ? throw new Exception() : x % 2 == 1; }

            private static string Text(int x) { Log.Add("s" + x); return "v" + x % 4; }

            private static void Run(string label, Func<object?> query)
            {
                Log.Clear();
                try
                {
                    object? answer = query();
                    var shown = answer is IEnumerable<string> many ? string.Join(";", many) : answer?.ToString();
                    Console.WriteLine(label + " " + shown);
                }
                catch (Exception error) { Console.WriteLine(label + " " + error.GetType().Name); }

                Console.WriteLine(label + " log " + string.Join(",", Log));
            }

            public static void Main()
            {
                int[][] sets = [[1, 2, 3, 4, 5], [], [2, 4], [7], [1, 13]];
                foreach (var numbers in sets)
                {
                    Run("sum", () => numbers.Where(x => Odd(x)).Sum());
                    Run("average", () => numbers.Where(x => Odd(x)).Average());
                    Run("any", () => numbers.Where(x => Odd(x)).Any());
                    Run("any-mapped", () => numbers.Select(x => Text(x)).Any());
                    Run("first", () => numbers.Where(x => Odd(x)).First());
                    Run("first-default", () => numbers.Select(x => Text(x)).FirstOrDefault());
                    Run("single", () => numbers.Where(x => Odd(x)).Single());
                    Run("single-default", () => numbers.Select(x => Text(x)).SingleOrDefault());
                    Run("min", () => numbers.Where(x => Odd(x)).Min());
                    Run("max", () => numbers.Where(x => Odd(x)).Max());
                    Run("min-long", () => numbers.Select(x => (long)x).Min());
                    Run("max-double", () => numbers.Select(x => (double)x).Max());
                    Run("list", () => numbers.Where(x => Odd(x)).ToList());
                    Run("list-sized", () => numbers.Select(x => Text(x)).ToList());
                    Run("set", () => numbers.Select(x => Text(x)).ToHashSet());
                    Run("where-array", () => numbers.Where(x => Odd(x)).Select(x => Text(x)).ToArray());
                    Run("count", () => numbers.Select(x => Text(x)).Count());
                }
            }
        }
        """;

    private sealed record Given(string Name, string Type, string Value);

    private sealed record Case(TerminalKind Kind, string Shape, string Element, string Result, Given[] Given);
}
