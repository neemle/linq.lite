using LinqLite.Emit;
using LinqLite.Emit.Core;
using LinqLite.Integration.Tests;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;
using Xunit;

namespace LinqLite.Integration;

// The seams the later families use, each filled by a role of this test and its kernel run against System.Linq.
public sealed class CoreSeamTests
{
    private const string Test = "global::System.Func<int, bool>";

    private const string Map = "global::System.Func<int, int>";

    private const string Indexed = "global::System.Func<int, int, int>";

    private const string Many = "global::System.Func<int, int[]>";

    private const string Sequence = "global::System.Collections.Generic.IEnumerable<int>";

    private const string List = "global::System.Collections.Generic.List<int>";

    private const string Support = """
        namespace P
        {
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            public sealed class Seq(string name, int[] items) : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() { Program.Log.Add(name + "g"); return Walked(); }
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

                private IEnumerator<int> Walked()
                {
                    try
                    {
                        foreach (var item in items)
                        {
                            Program.Log.Add(name + item);
                            yield return item;
                        }
                    }
                    finally { Program.Log.Add(name + "d"); }
                }
            }

            public static partial class Program
            {
                public static readonly List<string> Log = new();
                private static int compared, failed, released, gathered;

                public static void Release() => released++;

                private static bool Keep(string name, int x, int of)
                {
                    Log.Add(name + x);
                    return x == 13 ? throw new InvalidOperationException() : x % of != 0;
                }

                private static int Turn(string name, int x, int answer)
                {
                    Log.Add(name + x);
                    return x == 13 ? throw new NotSupportedException() : answer;
                }

                private static string Outcome(Func<object> query)
                {
                    Log.Clear();
                    string answer;
                    try
                    {
                        var made = query();
                        var room = made is List<int> list ? " room " + list.Capacity : "";
                        answer = made is IEnumerable<int> many ? string.Join(";", many) + room : made.ToString();
                    }
                    catch (Exception error) { answer = "!" + error.GetType().Name; }

                    return answer + " | " + string.Join(",", Log);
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

                public static void Main()
                {
                    // Never empty: the frame leaves an empty array to System.Linq before a kernel is called.
                    int[][] sets =
                    {
                        new[] { 1, 2, 3, 4, 5 }, new[] { 5 }, new[] { 6, 3, 9 }, new[] { 2, 4, 1, 8, 7 },
                        new[] { 1, 13, 5 }, Enumerable.Range(1, 9).ToArray(),
                    };
                    foreach (var data in sets)
                    {
                        foreach (var one in Cases)
                        {
                            one(data);
                        }
                    }

                    Console.WriteLine("compared " + compared + " failed " + failed);
                    Console.WriteLine("released " + (released == gathered ? "every time" : released + "/" + gathered));
                }
            }
        }
        """;

    private static readonly CoreRoles Roles = new(
        kind => kind switch
        {
            OperatorKind.TakeWhile => new Stopping(),
            OperatorKind.SelectIndexed => new Positioned(),
            OperatorKind.SelectMany => new Flattening(),
            OperatorKind.DefaultIfEmpty => new Defaulting(),
            OperatorKind.Zip => new Pairing(),
            OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat => new Passing(kind),
            _ => CoreStages.Of(kind),
        },
        _ => new Turning());

    private static readonly Seam[] Seams =
    [
        new("stop-then-append", TerminalKind.ToList, "d.TakeWhile(a0).Append(a1)",
            [Link(0, OperatorKind.TakeWhile, Test), Link(1, OperatorKind.Append, "int", ArgumentKind.Item)],
            "x => Keep(\"t\", x, 3)", "70")
        {
            Parts = [new SegmentPart(1, false, "append1", "int")],
        },
        new("wrapped", TerminalKind.ToList, "d.Prepend(a0).Concat(a1).Append(a2).Where(a3).Select(a4)",
            [
                Link(0, OperatorKind.Prepend, "int", ArgumentKind.Item),
                Link(1, OperatorKind.Concat, Sequence, ArgumentKind.Sequence),
                Link(2, OperatorKind.Append, "int", ArgumentKind.Item),
                Link(3, OperatorKind.Where, Test),
                Link(4, OperatorKind.Select, Map),
            ],
            "40", "new P.Seq(\"b\", new[] { 7, 3, 8 })", "90", "x => Keep(\"w\", x, 4)",
            "x => Turn(\"s\", x, x + 1)")
        {
            Parts =
            [
                new SegmentPart(0, true, "prepend0", "int"),
                new SegmentPart(1, false, "concat1", "int", SourceKind.Enumerable),
                new SegmentPart(2, false, "append2", "int"),
            ],
        },
        new("stop-across-parts", TerminalKind.ToArray, "d.TakeWhile(a0).Concat(a1).TakeWhile(a2)",
            [
                Link(0, OperatorKind.TakeWhile, Test),
                Link(1, OperatorKind.Concat, Sequence, ArgumentKind.Sequence),
                Link(2, OperatorKind.TakeWhile, Test),
            ],
            "x => Keep(\"q\", x, 3)", "new P.Seq(\"b\", new[] { 7, 3, 8 })", "x => Keep(\"r\", x, 4)")
        {
            Parts = [new SegmentPart(1, false, "concat1", "int", SourceKind.Enumerable)],
        },
        new("indexed", TerminalKind.ToList, "d.Where(a0).Select(a1)",
            [Link(0, OperatorKind.Where, Test), Link(1, OperatorKind.SelectIndexed, Indexed)],
            "x => Keep(\"w\", x, 2)", "(x, i) => Turn(\"i\", x, x * 10 + i)"),
        new("flatten-then-stop", TerminalKind.ToList, "d.SelectMany(a0).TakeWhile(a1)",
            [Link(0, OperatorKind.SelectMany, Many), Link(1, OperatorKind.TakeWhile, Test)],
            "x => { Log.Add(\"m\" + x); return new[] { x, x + 1 }; }", "x => Keep(\"t\", x, 5)"),
        new("default", TerminalKind.ToArray, "d.Where(a0).DefaultIfEmpty(a1).Select(a2)",
            [
                Link(0, OperatorKind.Where, Test),
                Link(1, OperatorKind.DefaultIfEmpty, "int", ArgumentKind.Item),
                Link(2, OperatorKind.Select, Map),
            ],
            "x => Keep(\"w\", x, 1)", "42", "x => Turn(\"s\", x, x + 1)"),
        new("zip", TerminalKind.ToList, "d.Select(a0).Zip(a1, (x, y) => x * 100 + y)",
            [Link(0, OperatorKind.Select, Map), Link(1, OperatorKind.Zip, Sequence, ArgumentKind.Sequence)],
            "x => Turn(\"s\", x, x + 1)", "new P.Seq(\"b\", new[] { 7, 3, 8 })"),
        new("barrier", TerminalKind.ToArray, "d.Where(a0).Reverse().Select(a2)",
            [Link(0, OperatorKind.Where, Test)],
            "x => Keep(\"w\", x, 4)", "x => Turn(\"s\", x, x + 1)")
        {
            Behind = Link(2, OperatorKind.Select, Map),
        },
    ];

    [Fact]
    public void EverySeamAnswersAsSystemLinqDoes()
    {
        var document = NodeFactory.Document(Emitter.Version, Emitter.Annotated, [.. Seams.Select(Unit)]) with
        {
            NullableContext = NullableMode.Omit,
        };

        Assert.Null(ModelCheck.Fault(document));
        var run = Harness.Classic(document.Render() + "\n" + Support + "\n" + Program());
        var told = run.Failure + run.Output + string.Join("\n", run.Diagnostics.Take(8)) + document.Render();

        Assert.True(run.Output.Contains("failed 0", StringComparison.Ordinal), told);
        Assert.True(run.Output.Contains("released every time", StringComparison.Ordinal), told);
    }

    // A link that still works over an empty array keeps the root in the frame, and nothing behind it answers short.
    [Fact]
    public void TheFrameAsksEveryLinkWhatItAnswersOverAnEmptyArray()
    {
        var site = new Location(1, "data-link", "Program.cs(5,1)");
        LinkArgument[] two =
        [
            new(ArgumentKind.Delegate, Test, "predicate"),
            new(ArgumentKind.Comparer, "object", "comparer", LinkCheck.None),
        ];
        var runs = Link(0, OperatorKind.Where, Test) with
        {
            Arguments = EquatableArray.From(two),
            OnEmptyArray = EmptyAnswer.Runs,
            Location = site,
        };
        var behind = Link(1, OperatorKind.Where, Test) with { Location = site };
        var segment = new PlanSegment(
            new SourceNode(SourceKind.Array, "int"), EquatableArray.From(new[] { runs, behind }));
        var plan = new CorePlan([segment], new SinkNode(TerminalKind.Count, "int", site));

        var text = ClosedFrame.Document(plan, "seam").Render();

        Assert.Contains("_where0_1 = comparer", text, StringComparison.Ordinal);
        Assert.DoesNotContain("comparer == null", text, StringComparison.Ordinal);
        Assert.DoesNotContain("items.Length == 0", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Array.Empty", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFrameAsksForTheViewOfWhatEndsTheFirstSegment()
    {
        var chain = EmitterPlans.Build("WSW", TerminalKind.Count) with { Core = true };
        var segments = CorePlanner.Segments(chain, SourceKind.List, kind => kind == OperatorKind.Select);
        var plan = new CorePlan(segments, new SinkNode(TerminalKind.Contains, "bool", null!));

        Assert.Equal(3, plan.Links.Length);
        Assert.Equal(SourceKind.Array, FrameSource.View(plan, _ => TerminalKind.ToArray));
        Assert.Equal(SourceKind.List, FrameSource.View(plan, _ => TerminalKind.Sum));
    }

    private static StageNode Link(
        int link,
        OperatorKind kind,
        string type,
        ArgumentKind argument = ArgumentKind.Delegate)
    {
        var passed = new LinkArgument(argument, type, "a" + link, LinkCheck.None);
        return new StageNode(link, kind, "int", "int", EquatableArray.From(new[] { passed }), null!);
    }

    private static CorePlan Planned(Seam seam)
    {
        var source = new SourceNode(SourceKind.Array, "int");
        var sink = new SinkNode(seam.Sink, seam.Sink == TerminalKind.ToList ? List : "int[]", null!);
        var first = new PlanSegment(source, EquatableArray.From(seam.Stages))
        {
            Parts = EquatableArray.From(seam.Parts),
        };
        if (seam.Behind is not { } behind)
        {
            return new CorePlan([first], sink);
        }

        var barrier = new BarrierNode(1, OperatorKind.Reverse, "int", "int", null!);
        var second = new PlanSegment(
            new SourceNode(SourceKind.Buffer, "int"), EquatableArray.From(new[] { behind }));
        return new CorePlan([first with { Barrier = barrier }, second], sink);
    }

    private static (string Type, string Name)[] Parameters(CorePlan plan) =>
    [
        ("int[]", CoreNames.Items),
        .. plan.Links.SelectMany(node => node.Arguments.Select(
            (argument, at) => (argument.Type, node.LocalOf(at)))),
    ];

    private static CsNamespace Unit(Seam seam, int at)
    {
        var plan = Planned(seam);
        var type = Cs.Document(Emitter.Version).Class("Kernel").Modifier("public").Static();
        var write = type.Method(TypeText.Parse(plan.Sink.ResultType), "Write").Public().Static();
        write = Parameters(plan).Aggregate(
            write, (method, one) => method.Parameter(TypeText.Parse(one.Type), one.Name));
        type = write.Body([.. KernelWriter.Body(plan, Roles)]).End();
        return NodeFactory.Namespace(
            "Kernels" + at,
            Emitter.Imports,
            [.. KernelWriter.Helpers(plan, Roles), type.End().Build().Types[0]]);
    }

    // The barrier's link takes no argument, so a seam's own values skip its number.
    private static string Method(Seam seam, int at)
    {
        var plan = Planned(seam);
        var links = plan.Links.Where(node => node.Arguments.Length > 0).ToArray();
        var values = links.Select((node, index) =>
            $"{node.Arguments[0].Type} a{node.Link} = {seam.Values[index]};");
        var passed = links.Select(node => "a" + node.Link).Prepend("(int[])d.Clone()");
        var barrier = seam.Behind is null ? string.Empty : "gathered += 1;";
        return $$"""
            private static void Case{{at}}(int[] d)
            {
            {{string.Join("\n", values)}}
            Same("{{seam.Name}}", () => Kernels{{at}}.Kernel.Write({{string.Join(", ", passed)}}),
                () => {{seam.Linq}}.{{TerminalForms.Method(seam.Sink)}}());
            {{barrier}}
            }
            """;
    }

    private static string Program() => $$"""
        namespace P
        {
            using System; using System.Collections.Generic; using System.Linq;

            public static partial class Program
            {
                private static readonly Action<int[]>[] Cases =
                    { {{string.Join(", ", Seams.Select((_, at) => "Case" + at))}} };

        {{string.Join("\n", Seams.Select(Method))}}
            }
        }
        """;

    private sealed record Seam(string Name, TerminalKind Sink, string Linq, StageNode[] Stages, params string[] Values)
    {
        public SegmentPart[] Parts { get; init; } = [];

        public StageNode? Behind { get; init; }
    }

    private abstract class Role(OperatorKind kind) : IStage
    {
        public OperatorKind Operator => kind;

        public EmptyAnswer OnEmptyArray => EmptyAnswer.AnswersEmpty;

        public bool Takes(IReadOnlyList<ArgumentKind> arguments) => true;

        public string? Returns(string input, string output) => null;

        public virtual Capabilities After(Capabilities before) => before with
        {
            Count = CountCost.Unknown,
            Access = AccessKind.Forward,
            LinqCount = LinqCount.None,
            Gather = Gather.Grown,
        };

        public abstract void Step(StageNode node, LoopBody body);
    }

    private sealed class Stopping() : Role(OperatorKind.TakeWhile)
    {
        public override void Step(StageNode node, LoopBody body) => body.Add(
            Cs.If(Cs.Unary(CsOperator.Not, body.Apply(node)), Cs.Body([.. body.Stop(node.Link)])));
    }

    private sealed class Positioned() : Role(OperatorKind.SelectIndexed)
    {
        public override void Step(StageNode node, LoopBody body)
        {
            var position = body.Counted(node);
            body.Map(Cs.Int, "value" + node.Link, body.Apply(node, position));
        }
    }

    private sealed class Flattening() : Role(OperatorKind.SelectMany)
    {
        public override void Step(StageNode node, LoopBody body)
        {
            var items = body.Apply(node);
            var inner = "inner" + node.Link;
            body.Open(rest => [TypeSpelling.ForEach(Cs.Int, inner, items, Cs.Body([.. rest]))]);
            body.Map(Cs.Int, "value" + node.Link, Cs.Id(inner));
        }
    }

    private sealed class Defaulting() : Role(OperatorKind.DefaultIfEmpty)
    {
        public override void Step(StageNode node, LoopBody body)
        {
            var seen = Cs.Id("seen" + node.Link);
            body.Declare(Cs.Local(Cs.Type("bool"), "seen" + node.Link, Cs.Literal(false)));
            body.Add(Cs.Statement(Cs.Assign(seen, Cs.Literal(true))));
            body.Tail(node.Link, Cs.Unary(CsOperator.Not, seen), Cs.Int, Cs.Id(node.Local));
        }
    }

    private sealed class Pairing() : Role(OperatorKind.Zip)
    {
        public override void Step(StageNode node, LoopBody body)
        {
            var name = "cursor" + node.Link;
            var cursor = Cs.Id(name);
            body.Declare(Cs.Var(name, Cs.Id(node.Local).Member("GetEnumerator").Call()));
            body.Release(Cs.Statement(cursor.Member("Dispose").Call()));
            var moved = cursor.Member("MoveNext").Call();
            body.Add(Cs.If(Cs.Unary(CsOperator.Not, moved), Cs.Body([.. body.Stop(node.Link)])));
            var scaled = Cs.Binary(CsOperator.Multiply, body.Current, Cs.Literal(100));
            body.Map(Cs.Int, "value" + node.Link, Cs.Binary(CsOperator.Add, scaled, cursor.Member("Current")));
        }
    }

    private sealed class Passing(OperatorKind kind) : Role(kind)
    {
        // A wrapper of System.Linq's grows a list as its source does, so this one keeps what it was given.
        public override Capabilities After(Capabilities before) => base.After(before) with { Gather = before.Gather };

        public override void Step(StageNode node, LoopBody body)
        {
        }
    }

    private sealed class Turning : IBarrier
    {
        private const string Held = "reversed";

        public OperatorKind Operator => OperatorKind.Reverse;

        public EmptyAnswer OnEmptyArray => EmptyAnswer.AnswersEmpty;

        public TerminalKind Reads => TerminalKind.ToArray;

        public bool Takes(IReadOnlyList<ArgumentKind> arguments) => arguments.Count == 0;

        public string? Returns(string input, string output) => null;

        public Capabilities After(Capabilities before) => before;

        public IEnumerable<CsStatement> Open(BarrierNode node, ILoopDriver driver)
        {
            var type = Cs.Generic("global::System.Collections.Generic.List", driver.Element);
            yield return Cs.Local(type, Held, NodeFactory.New(type));
        }

        public IEnumerable<CsStatement> Collect(BarrierNode node, ILoopDriver driver)
        {
            yield return driver.Walk(body => body.Add(Cs.Statement(Cs.Id(Held).Member("Add").Call(body.Current))));
        }

        public ISource Buffer(BarrierNode node) => new Backwards();

        public IEnumerable<CsStatement> Release(BarrierNode node) =>
            [Cs.Statement(NodeFactory.TypeReference(Cs.Type("global::P.Program")).Member("Release").Call())];
    }

    private sealed class Backwards : ReadSource
    {
        public override SourceKind Kind => SourceKind.Buffer;

        public override Capabilities Capabilities => new(CountCost.Free, AccessKind.Forward, ElementOrder.Source);

        public override CsType Type(SourceNode node) => TypeText.Parse(List);

        public override CsExpression Length(CsExpression items) => Cs.Id("reversed").Member("Count");

        public override CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body) =>
            Indexed(node, Cs.Id("reversed"), new LoopBounds(null, Length(items), true), body);
    }
}
