using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class InstrManifests
{
    public static IReadOnlyList<string> RealNames()
    {
        return ExpectedNames.Read(RepoRoot.Find());
    }

    public static ScenarioMeasure Row(string name, string mark = "zero", long offAot = 50, long onAot = 25)
    {
        long[] nets = [300, 200, offAot, onAot];
        var runs = InstrBinaries.Labels.Select((label, i) => new RunCount(label, 1000, 1000 + nets[i])).ToList();
        return new ScenarioMeasure(name, mark, runs);
    }

    public static ScenarioMeasure JitRow(string name, string mark, long offJit, long onJit)
    {
        long[] nets = [offJit, onJit, 50, 25];
        var runs = InstrBinaries.Labels.Select((label, i) => new RunCount(label, 1000, 1000 + nets[i])).ToList();
        return new ScenarioMeasure(name, mark, runs);
    }

    public static LegManifest Leg(IReadOnlyList<string> names, int index, int count)
    {
        var owned = names.Where((_, position) => position % count == index).ToList();
        var rows = owned.Select(n => Row(n)).ToList();
        return new LegManifest(new ShardSpec(index, count), 100, new LegHost("valgrind-test", "cpu-test"), owned, rows);
    }

    public static List<LegManifest> Legs(IReadOnlyList<string> names, int count)
    {
        return Enumerable.Range(0, count).Select(i => Leg(names, i, count)).ToList();
    }
}
