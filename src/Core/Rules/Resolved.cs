// The BCL rules of docs/design-stage-composition.md, 3 to 5, written against v10.0.0 System.Linq (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>The chain as the BCL builds it (3.2): the top iterator, or none when the chain has no operator, and the names of the BCL classes from the source up, for the evidence.</summary>
public sealed record Resolved(Source Source, IterNode? Top, ImmutableArray<string> Chain);
