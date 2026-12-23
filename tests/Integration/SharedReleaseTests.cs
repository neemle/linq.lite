using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SharedReleaseTests
{
    private const string Both = """
        static partial class P
        {
            public static string Both(Func<string> first, Func<string> second) => One(first) + " " + One(second);

            static string One(Func<string> run)
            {
                Array.Clear(Calls);
                try { return run(); }
                catch (Exception e) { return "threw " + Describe(e); }
            }
        }

        """;

    private const string Go = "    public static string Go(";

    private static readonly string[] Closed = ["W", "S", "WS", "SW"];

    private static readonly string[] WhereOnly = ["W", "WW"];

    public static TheoryData<bool, bool, string> Batches
    {
        get
        {
            var data = new TheoryData<bool, bool, string>();
            foreach (var generic in new[] { false, true })
            {
                var terminals = ReleaseShapes.Terminals.Where(terminal => !generic || !ReleaseShapes.OverInt(terminal));
                foreach (var terminal in terminals)
                {
                    data.Add(generic, false, terminal);
                    data.Add(generic, true, terminal);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Batches))]
    public void TwoSitesOfOneShapeFailLikeSystemLinqAndLeaveBothSlotsFreeWithNothingKept(
        bool generic,
        bool overList,
        string terminal)
    {
        var shapes = (generic ? WhereOnly : Closed)
            .Select(operators => new ReleaseShape(operators, terminal, overList, generic)).ToArray();
        var source = Source(shapes);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(shapes.Length, generated.GeneratedSources.Length);
        Assert.Equal(2 * shapes.Sum(shape => shape.Links + 1), Parity.InterceptorCount(generated));
        Assert.Equal(Lines(classic.Output, probes: false), Lines(generated.Output, probes: false));
        Assert.Equal(
            shapes.Select(shape => "~CARRIERS " + shape.Name + " 2").ToArray(),
            Lines(generated.Output, probes: true));
    }

    private static string[] Lines(string output, bool probes) =>
        [.. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith('~') == probes)];

    private static string Source(ReleaseShape[] shapes)
    {
        var text = new StringBuilder(ReleaseInvariantRuntime.Header);
        for (var index = 0; index < shapes.Length; index++)
        {
            text.AppendLine(shapes[index].Registration(index));
        }

        text.AppendLine().Append(ReleaseInvariantRuntime.Support).Append(ReleaseInvariantRuntime.Checks).Append(Both);
        for (var index = 0; index < shapes.Length; index++)
        {
            text.AppendLine(Twin(shapes[index].Declaration(index)));
        }

        return text.ToString();
    }

    private static string Twin(string declaration)
    {
        var go = declaration.IndexOf(Go, StringComparison.Ordinal);
        var run = declaration[declaration.IndexOf("    public static ", StringComparison.Ordinal)..go];
        var from = declaration.IndexOf("=> ", go, StringComparison.Ordinal) + 3;
        var call = declaration[from..declaration.LastIndexOf(';')];
        return declaration[..go]
            + run.Replace(" Run", " Again", StringComparison.Ordinal)
            + "    public static string Go(R r, Delegate?[] d) => P.Both(\n        () => " + call
            + ",\n        () => " + call.Replace("P.Fmt(Run", "P.Fmt(Again", StringComparison.Ordinal) + ");\n}\n";
    }
}
