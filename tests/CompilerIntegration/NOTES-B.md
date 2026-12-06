# Slice B notes

Specification interpretation: Strict succeeds only when every LINQ region is compiled; Soft keeps any unproved region in its original form.

The unsupported corpus deliberately retains the broad operator and semantic cases as engine gaps until Strict can compile them: Where, Select, SelectMany, Take, Skip, OrderBy, OrderByDescending, ThenBy, ThenByDescending, Distinct, Reverse, ToArray, ToList, First, FirstOrDefault, Single, Any (predicate), All, Count (predicate), Sum, Min, Max, Average, Contains, AsQueryable and Queryable.Where. The unknown provider is always a Strict error; the user-defined Where is a semantic identity check, not an Enumerable operator.

The initial laboratory host rejected these operator shapes; the host is being changed concurrently, so this list is a snapshot rather than a claim that every overload remains unsupported. The allocation probe measures a warmed chain together with array Any and Count; its allocation line is compared numerically and excluded from the semantic line comparison.
