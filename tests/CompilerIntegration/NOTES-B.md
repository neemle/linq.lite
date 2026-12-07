# Slice B notes

Specification interpretation: escaping deferred queries may remain unchanged in Soft; Strict succeeds only when every LINQ region is compiled.

Observed offline integration snapshot: COVERAGE: compiled=56 fallback=40 of 96 report entries. Baseline and Soft output matched, the strict-set passed Strict and matched its baseline, CorpusUnsupported failed Strict, and the warmed allocation probe measured 1,040,096 baseline bytes and 6,288 Soft bytes in the final run. The table records individual report entries, including nested sites sharing a source line.

Fallback backlog in this snapshot: deferred Where/Select; sequence-returning Where, indexed Where, Select, indexed Select, SelectMany, Take, Skip, Distinct, Reverse, sorting and ThenBy chains; null-string and anonymous projections; nested and captured queries; distinct-null and nested SelectMany; partition chains; Concat, Zip, ToDictionary, GroupBy/Select, Aggregate; double and DateTime ordering; double Min/Max with NaN, float Min/Max and nullable float Max; side-effecting lambdas; and query expressions with where/orderby, let, and join. See expected-status.txt for exact sites; changes in engine behavior require deliberate review and snapshot update.

The integration container copies the source into a writable work directory. (The pinned status table this note once described is gone: the corpus claims only the Baseline against Soft differential.)
