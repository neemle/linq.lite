# Units: reference class to unit

A unit is one state of the chain plan for one of the two root kinds, `T[]` and `List<T>` (a root whose static type is exactly `List<T>`, never a type derived from it). Each state stands for one iterator class of the System.Linq reference implementation (dotnet/runtime, branches `release/10.0` and `main`, `src/libraries/System.Linq/src/System/Linq`, files `Where.cs`, `Select.cs`, `Where.SpeedOpt.cs` and `Select.SpeedOpt.cs`; `main` is identical for these classes). The classes are only read upstream; this file describes them in our own words.

A chain is the fold of its operators and its terminal over the start state of its root. `UnitTable.Fold` returns a result that carries either the final state, or a refusal reason with the zero-based index of the failing link. When a step has no unit, the whole chain is refused (all or nothing) as `LinkOutsideUnitTable` and the failing link is that step. A terminal with no answer, including a terminal called directly on the bare array root, is refused the same way, and the terminal is the failing link: its index is the number of operators.

The Emit types are public because Emit ships inside the analyzer assembly and the Generator reads them across assemblies.

## How the reference decides

- `Where` over an array source builds the where iterator, unless the array is empty, which yields a cached empty result with the same values.
- `Select` over an array source builds the select iterator, with the same empty-array shortcut.
- Over a where iterator, `Where` builds a where iterator whose predicate is both predicates joined by and; `Select` builds the where-select iterator that keeps the predicate and the selector.
- Over a select iterator, `Select` builds a select iterator whose selector is the two selectors composed. `Where` is not overridden there, so the reference falls back to a generic enumerable where iterator, which is outside this piece.
- Over a where-select iterator, `Select` builds a where-select iterator with the selectors composed. `Where` falls back to the generic enumerable where iterator, which is outside this piece.
- A `List<T>` source follows the same rules with the list classes: `Where` builds the list where iterator, `Select` the list select iterator, and the transitions between them are those of the array classes. There is no empty-list shortcut (the reference gives the cached empty result only for an empty array). The reference builds the list classes only in a run that is not size-optimised; the size-optimised build (NativeAOT with the size preference) builds its index-based iterator for any list, and the answers are the same.
- The list classes answer Count and ToList over a snapshot span of the list (`CollectionsMarshal.AsSpan`), so those two terminals make no version check, and they answer Sum through the list enumerator, which throws `InvalidOperationException` when the list changes during the enumeration. The fused terminals do the same. A list that is changed from inside its own lambda is outside the contract (decision D6): no test and no oracle chain does it.
- The terminals Count, Sum and ToList each consume the chain in a single pass over the source, so each has its own fused emission: `FusedCount`, `FusedSum`, `FusedToList`. The start state is the root itself (the array or the list) and has no terminal of its own.
- The empty-array shortcut of the reference (a cached empty result) is decided at run time by the first interceptor, which falls back to the classic path (LINQ-218). It is not part of the plan.
- The indexed overloads of `Where` and `Select` (the predicate or selector takes the element and its index) have no operator entry. They are outside the unit table, and the front end (LINQ-204) refuses them as `LinkOutsideUnitTable` on the argument type.

## Table

Cells name the next state, `no unit`, or the terminal answer.

| State | Reference class | Where | Select | Count | Sum | ToList |
| --- | --- | --- | --- | --- | --- | --- |
| ArrayRoot | none | ArrayWhere | ArraySelect | no unit | no unit | no unit |
| ArrayWhere | ArrayWhereIterator | ArrayWhere | ArrayWhereSelect | FusedCount | FusedSum | FusedToList |
| ArraySelect | ArraySelectIterator | no unit | ArraySelect | FusedCount | FusedSum | FusedToList |
| ArrayWhereSelect | ArrayWhereSelectIterator | no unit | ArrayWhereSelect | FusedCount | FusedSum | FusedToList |
| ListRoot | none | ListWhere | ListSelect | no unit | no unit | no unit |
| ListWhere | ListWhereIterator | ListWhere | ListWhereSelect | FusedCount | FusedSum | FusedToList |
| ListSelect | ListSelectIterator | no unit | ListSelect | FusedCount | FusedSum | FusedToList |
| ListWhereSelect | ListWhereSelectIterator | no unit | ListWhereSelect | FusedCount | FusedSum | FusedToList |

## Emission

`Emitter.Emit` turns a plan into one Composer document: a file-local static class with one interceptor per link, one file-local carrier class that moves the root and the arguments from the first link to the terminal, and the file-local `InterceptsLocationAttribute`. The terminal runs one fused loop over the array: a where step skips the element, a select step feeds the next step, and Count adds one (checked) while Sum adds the value (checked). Count still calls the last selector, as the reference does.

ToList over the three states has two shapes, and both end in a list whose Count and Capacity are the ones the reference gives. A chain of only select steps knows the result size up front: the list is created with the array length as its capacity and set to that count, and the loop writes each selected value into the list's span (the reference selects straight into a list of the source length). A chain with at least one where step does not know the size: the loop writes the surviving values into a buffer rented from the shared array pool at the array length, then one list of exactly the surviving count is created and filled from the buffer, and the buffer goes back to the pool, cleared when the element type can hold references (the reference collects into pooled chunks and then builds a list of exactly the collected count, and an empty result gives an empty list). The buffer goes back to the pool in a finally block, so a lambda that throws does not leak it (the reference builds its chunks without a finally and drops them on a throw, which costs it only small pieces, while here the dropped piece would scale with the source, so the return is guarded). The buffer has the source length and comes from the shared pool, and the pool may keep a large buffer after a sparse where over a huge source, which is the one cost where the reference grows in segments; there is no cap. The list is the one allocation the terminal is allowed: measurements of the chain count the bytes beyond the result list.

Over a `List<T>` root the carrier holds the list and the terminal does the same work with the list in place of the array. Count and ToList take the span of the list once (`CollectionsMarshal.AsSpan`) and loop over it, and the size of the sized and of the buffered ToList is the length of that span; Sum loops over the list itself, so its enumerator makes the version check. The three states are the three list reference classes, and everything said above about the order of the lambda calls, the checked arithmetic, the argument checks and the release of the carrier holds for them. The capacity of a ToList result is outside the identity contract (D6): the list states give the capacity the array states give, which the oracle never compares.

ToList called directly on the bare array or list root has no unit and stays refused (`LinkOutsideUnitTable`): the reference has its own path there and there is nothing to fuse. For an empty array the loop gives a list of capacity zero, the same list the reference gives.

Only Count and Sum over `int`, and ToList, are emitted. Anything else is refused by `Emitter.Check`, and `Emitter.Emit` throws for it with a message that names the reason and the failing link.

A call that throws while the argument of a later link is evaluated, after the first link has run, leaves the carrier of that call site out of its free slot, because only the terminal and the later-link null check put it back. The next call of the same site then builds one new carrier (40 bytes for the array and the list root) and puts it in the slot, and every call after it is back to 0 bytes; the dropped carrier is ordinary garbage. A loop of throwing calls therefore costs one carrier per throw on top of the exception, which is less than System.Linq spends on its iterators. This is accepted behaviour (`ThrowingArgumentTests`).

## Generic call sites

A call site inside a generic method, a generic local function or a method of a generic type has types that mention a type parameter of its context (`a.Select(f).Sum()` over a `T[]`). An interceptor of such a call can name nothing but its own type parameters, and it must have the arity of the method it intercepts (`Where` one, `Select` two, `Count` and `ToList` one, `Sum` none), so the emitter writes the whole chain over type parameters of its own and never names a type of the call site. The emitted code reads `T0` for the element type of the root and `T1` for the element type after the select; the call site binds them to whatever the caller passes (a value type, a reference type, a type built from several parameters, a second type parameter), so one emission serves every instantiation, and the constraints of the enclosing method are neither read nor repeated.

The carriers are the carriers of the non-generic emission, generic in those type parameters, and each keeps its own free slot in a `[ThreadStatic]` field of the generic class, so the key of the slot is the instantiation: a call of `F<int>` and a call of `F<string>` take different carriers, and so do `F<string>` and `F<object>`. A chain of Where stages followed by Count or ToList is one carrier `Carrier<T0>` that the terminal reads back by its own type parameter, exactly as in the non-generic emission. A chain with a Select ends in a terminal that cannot name the carrier: the terminal of `a.Select(f).Sum()` is `Sum(IEnumerable<int>)` and names no type parameter of the enclosing method. Such a chain keeps its Where stages in a carrier `Prefix<T0>` (absent when the select is the first link), the first Select converts it into `Carrier<T0, T1>`, which holds the root, the where delegates and the selector and implements one small internal interface of the terminal (`IFusedCount`, `IFusedSum` or `IFusedToList<T1>`) with the fused loop of the non-generic emission, and the terminal interceptor casts its argument to that interface and calls it. Sum is the one place that needs a value of the concrete type: the selector of a Sum chain returns `int`, so it is stored as a `Func<T0, int>` after one cast through `object`, and the loop adds the values with checked arithmetic as the non-generic loop does.

Because the emission never writes a type of the call site, a constraint or a type built from the type parameters is never a reason to refuse. A type parameter that allows a ref struct, an anonymous type or an inaccessible type is refused earlier as `TypeNotNameable`, as in the non-generic emission.

An experiment before the design (LINQ-212) wrote the interceptors by hand for `Select.Sum`, `Where.Select.Sum` and `Select.Count` over `T[]`, and measured 0 bytes per call after warm-up for an `int` and for a `string` element. The emitted code is proved over both roots, five element kinds (a value type, a reference type, a reference type reached through array covariance, a nullable value type and a user struct), a second type parameter, a type built from two parameters, methods of generic types, generic local functions, and one site called with alternating instantiations: Count and Sum allocate 0 bytes per call after warm-up and ToList allocates what the same chain over the closed element type allocates, under JIT in the integration tests, and the demo scenarios `generic-*` assert the same under JIT and static NativeAOT in CI.

A chain with a second Select (`Select.Select`) inside a generic method is still refused as `GenericPlanNotEmitted`: the second select would need the types of every earlier link, which no interceptor can name; a follow-up emits such chains by letting each later select consume the elements an earlier carrier hands on. Everything else the emitter emits at a non-generic site it emits at a generic one.

## Support check

`Emitter.Check` is the one public check of a whole plan. It returns a `FoldResult`: the final state when the plan is accepted, otherwise a refusal reason and the failing link. `Emitter.Emit` calls the same check and throws only for a plan the check refused, so the front end and the emitter cannot disagree; the front end calls the check on every plan and never relies on an exception.

The failing link is the zero-based index of the operator that is refused. The terminal is the link after the last operator (its index is the number of operators). A refusal about the root itself has the failing link -1.

- `RootTypeNotSupported`: a root kind outside `T[]` and `List<T>`; it is reported by the front end and `Emitter.Check` never returns it.
- `LinkOutsideUnitTable`: an operator or a terminal has no unit for the state before it; the failing link is that link.
- `NoTerminal`: reserved for an unterminated chain; the failing link is the terminal position.
- `QuerySyntax`: reserved for a query-syntax expression.
- `RootElementNotSupported`: the root element type cannot be carried (tuple syntax, a multi-dimensional array, or text the emitter does not understand); the failing link is -1.
- `TerminalNotEmitted`: the terminal has a unit but no emission yet (Sum over a type other than `int`); the failing link is the terminal; only a plan built by hand reaches it, because the front end refuses a Sum over another type earlier as `LinkOutsideUnitTable`.
- `GenericPlanNotEmitted`: a plan with type parameters has a second Select; the failing link is the second Select.
- `TypeTextNotSupported`: the text of a type the emitter must write (an argument type, a result element type, the terminal result type or a constraint) is not understood; the failing link is the operator or the terminal that owns the text, or -1 for a constraint.
- `ChainShapeNotSupported`: the chain is not one whole expression the front end can intercept (a conditional access, or a terminal that is continued with a member access); it is reported by the front end and `Emitter.Check` never returns it.
- `TypeNotNameable`: a type of the chain cannot be written in generated code (an anonymous type, a file-local type, an inaccessible type, or a type parameter that allows a ref struct); it is reported by the front end and `Emitter.Check` never returns it.
- `LocationNotInterceptable`: the compiler offers no interceptable location for a link; it is reported by the front end and `Emitter.Check` never returns it.
