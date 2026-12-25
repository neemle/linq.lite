using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// One published build of tests/Strict: how to run it and what its build printed.
internal sealed record StrictBinary(
    IReadOnlyList<string> Command,
    IReadOnlyDictionary<string, string> Variables,
    string Log);
