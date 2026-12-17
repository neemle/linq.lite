using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record LegManifest(
    int Index,
    int Count,
    long Calls,
    string Valgrind,
    string Cpu,
    IReadOnlyList<string> Names,
    IReadOnlyList<ScenarioMeasure> Scenarios);
