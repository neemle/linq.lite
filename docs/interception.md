# Interception report

The generator reports every chain of a compilation once: as intercepted, or as refused with a reason. A chain is a maximal fluent expression of `System.Linq.Enumerable` calls (each call is the receiver of the next), or a query-syntax expression. A chain that is not intercepted stays on System.Linq, so an equality check over it passes trivially; the report is what lets the demo and the oracle assert that a chain was really intercepted.

## Form

The report is made of compiler diagnostics reported by `ChainReportGenerator`, a second generator in the same assembly as `LinqGenerator`. It adds no source and nothing to the consumer's compiled assembly: the generated files are the same with and without a reader of the report.

All three diagnostics have severity Info and are disabled by default, so a plain build shows nothing, and `TreatWarningsAsErrors` or `-warnaserror` never changes the build result. No refusal is a warning or an error: a chain that stays classic is never a problem (the owner rule). A later item may add warnings for sites the generator could have handled and did not; they take ids from `LQL0100` upward.

| Id | Meaning | Message |
| --- | --- | --- |
| `LQL0001` | a chain was intercepted | `Intercepted Where.Select.Sum` |
| `LQL0002` | a chain was refused | `Refused [LinkOutsideUnitTable] Where.Distinct.Count at link Distinct` |
| `LQL0003` | one summary per compilation that has a chain | `Interception report: 8 chains, 4 intercepted, 4 refused (NoTerminal 1, ...)` |

The ids `LQL0001` to `LQL0099` are the report range. A chain is named by the method names of its links joined with dots; a query-syntax root is named `query`. The location of a diagnostic is the whole chain expression.

Every diagnostic carries properties for a reader that works on the compilation: `Outcome` (`Intercepted` or `Refused`) and `Chain`; a refusal also carries `Reason` (a name of the list below) and `Link` (the method name of the failing link, empty when no single link fails). The summary carries `Chains`, `Intercepted`, `Refused` and one `Reason.<Name>` count for each reason that occurred.

The generator reports nothing when it stands down (`LinqLiteEnabled` is not true, or `LinqLiteEmbedded` is true).

## Reading it in a build

Enable the three ids, for example in a `.globalconfig` that the project lists in `GlobalAnalyzerConfigFiles`, or in an `.editorconfig`:

```
is_global = true
dotnet_diagnostic.LQL0001.severity = suggestion
dotnet_diagnostic.LQL0002.severity = suggestion
dotnet_diagnostic.LQL0003.severity = suggestion
```

Set the `ErrorLog` build property to a file name and build. The compiler writes one result for each diagnostic to that file, and a script counts them with `grep -c` on that one file:

```
grep -c '"ruleId": "LQL0001"' build.sarif
grep -c '"ruleId": "LQL0002"' build.sarif
grep -c 'Refused \[NoTerminal\]' build.sarif
```

## Reasons

The reasons are the names of the closed `RefusalReason` list, in the order the report decides them: a chain gets the first that applies.

- `QuerySyntax`: the chain starts from a query-syntax expression (alone, or with calls after it).
- `ChainShapeNotSupported`: a conditional access, or a terminal that is continued with a member access.
- `LinkOutsideUnitTable`: a link is not in the unit table, and the failing link is named. This includes the indexed overloads, the static call form, a terminal with arguments, and an operator the table has no unit for after the previous ones.
- `NoTerminal`: the last link is Where or Select and nothing ends the chain.
- `RootTypeNotSupported`: the root is not a single-dimension array `T[]`.
- `RootElementNotSupported`: the root element cannot be carried (tuple syntax, a multi-dimensional array).
- `TypeTextNotSupported`: the text of a type of the chain is not understood by the emitter.
- `TypeNotNameable`: a type of the chain cannot be written in generated code.
- `LocationNotInterceptable`: the compiler offers no interceptable location for a link.
- `TerminalNotEmitted`: the terminal has a unit but no emission yet.
- `GenericPlanNotEmitted`: a call site inside a generic method that the emitter does not yet cover.

The meaning of each reason in the seam is in `units.md`. The first four are the reasons the architecture names; the rest come from the same plan and check that the front end already runs, so the report and the interception cannot disagree: a chain is reported as intercepted exactly when the front end plans it.
