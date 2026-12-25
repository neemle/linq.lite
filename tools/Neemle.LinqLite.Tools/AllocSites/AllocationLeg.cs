using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

// What one oracle leg hands to the gate over all legs: how many chains it read and which entry matched where.
internal sealed record AllocationLeg(
    [property: JsonRequired] int Chains,
    [property: JsonRequired] IReadOnlyList<EntryMatch> Matches);
