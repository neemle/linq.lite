# LINQ-21 first-result checkpoint

The fixture host rewrites the original exact `int[]` Where/Select/Any sample and direct parameterless array Any/Count calls. Soft retains other invocation regions; Strict rejects remaining bound Enumerable/Queryable invocations, identifiable method groups, and query expressions in the host's final syntax trees. The report and generator fixture remain experimental. The explicit `ITypedPlan` and `InMemoryProvider` execute a supplied typed plan without constructing an expression tree.

This is not the requested complete first result. The host still only accepts its fixture layout, lacks MSBuild integration and general query planning, and the typed plan is manually supplied: Queryable-to-plan lowering is absent. Lists, general IEnumerable, other operator families, query syntax, method groups, async and PLINQ are not implemented. Strict's audit is incomplete and is not a trustworthy production gate. The fixture pattern is narrow and requires further semantic analysis. No general zero-allocation, compatibility, or provider claims are established.

The specification requires exactly Soft and Strict product modes, while its P0 experiment also calls for Baseline comparisons; Baseline here is a test-only host mode. Its full v1 scope exceeds this first-result checkpoint; unsupported paths remain fallback or rejection, not claimed implementations.

Debt: section 701 tests and 702.1 coverage over the run's surface, plus section 5.8 gates. Settlement remains: green product/test build, measured coverage meeting 702.1, then architecture and duplicate review. Section 802 and 803 security gates remain required; no release or Done claim is made.
