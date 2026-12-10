# Units: reference class to unit

A unit is one state of the chain plan for the root kind `T[]`. Each state stands for one iterator class of the System.Linq reference implementation (dotnet/runtime, branch `release/10.0`, `src/libraries/System.Linq/src/System/Linq`, files `Where.cs` and `Select.cs`; `main` is identical for these classes). The classes are only read upstream; this file describes them in our own words.

A chain is the fold of its operators over the start state of its root. When a step has no unit, the whole chain has no unit and is refused (all or nothing).

## How the reference decides

- `Where` over an array source builds the where iterator, unless the array is empty, which yields a cached empty result with the same values.
- `Select` over an array source builds the select iterator, with the same empty-array shortcut.
- Over a where iterator, `Where` builds a where iterator whose predicate is both predicates joined by and; `Select` builds the where-select iterator that keeps the predicate and the selector.
- Over a select iterator, `Select` builds a select iterator whose selector is the two selectors composed. `Where` is not overridden there, so the reference falls back to a generic enumerable where iterator, which is outside this piece.
- Over a where-select iterator, `Select` builds a where-select iterator with the selectors composed. `Where` falls back to the generic enumerable where iterator, which is outside this piece.
- The terminals Count, Sum and ToList each consume the chain in a single pass over the source. The start state is the array itself and has no terminal of its own.

## Table

Cells name the next state, `no unit`, or the terminal answer.

| State | Reference class | Where | Select | Count | Sum | ToList |
| --- | --- | --- | --- | --- | --- | --- |
| ArrayRoot | none | ArrayWhere | ArraySelect | no unit | no unit | no unit |
| ArrayWhere | ArrayWhereIterator | ArrayWhere | ArrayWhereSelect | SinglePass | SinglePass | SinglePass |
| ArraySelect | ArraySelectIterator | no unit | ArraySelect | SinglePass | SinglePass | SinglePass |
| ArrayWhereSelect | ArrayWhereSelectIterator | no unit | ArrayWhereSelect | SinglePass | SinglePass | SinglePass |
