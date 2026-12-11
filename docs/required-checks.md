# Required status checks of main

The contexts are the job names as they appear on a green run, matrix legs included: `channels`, `lint`, `style`, `build (10.0.x)`, `build (11.0.x)`, `pack (10.0.x)`, `pack (11.0.x)`, `test (10.0.x)`, `test (11.0.x)`, `demo-jit (10.0.x)`, `demo-jit (11.0.x)`, `demo-aot (10.0.x)`, `demo-aot (11.0.x)`, `oracle (10.0.x)`, `oracle (11.0.x)`, `measure (10.0.x)`, `measure (11.0.x)`, `instr (10.0.x)`, `instr (11.0.x)`.

The legs come from the `channels` job (`scripts/channels.sh`): the 10 LTS floor and the latest released channel of the dotnet releases index. When a new major SDK is released the matrix picks it up with no edit, and the contexts of the new leg names are added with the command below (the retired ones are removed with the DELETE form of the same endpoint).

`channels` is required too: a failed probe skips every job after it, and a skipped required check does not block a merge. `demo-aot-extra` (the plain PublishAot variant without the size preference, and the arm64 hosted runner) is non-gating and is not listed.

A new job is added to the list once, after its first green run, by the repository owner (or an agent holding the owner's rights) with one command. It is not part of CI and needs no admin token there.

Read the list first:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks
```

Add the contexts (the endpoint appends and keeps every other check and field):

```
gh api -X POST repos/neemle/linq.lite/branches/main/protection/required_status_checks/contexts --input - <<< '["channels","demo-aot (10.0.x)","demo-aot (11.0.x)"]'
```

Remove a retired context (the DELETE form of the same endpoint, same input form):

```
gh api -X DELETE repos/neemle/linq.lite/branches/main/protection/required_status_checks/contexts --input - <<< '["demo-aot (11.0.x)"]'
```

When the latest channel moves, add the contexts of the new leg names first and remove the old ones only after the first green main run on the new legs, because a required leg that never reports blocks every merge.

Read it back and confirm every context above is listed:

```
gh api repos/neemle/linq.lite/branches/main/protection/required_status_checks --jq .contexts
```

# The demo

`scripts/demo-jit.sh` builds `samples/Demo` from the packed `Neemle.LinqLite` (restored from the `artifacts` folder, the local feed) twice, with `-p:LinqLiteEnabled=false` and with the generator on, runs both in JIT and compares each output with `samples/Demo/expected.txt`. Locally: `dotnet pack src/Package -c Release -o artifacts`, then `scripts/demo-jit.sh`.

The same script then runs `scripts/demo-report.sh` on the error logs of both builds (the demo lists `report.globalconfig` in `GlobalAnalyzerConfigFiles`, which turns the three Info ids of the interception report on, and `scripts/consumer.sh` passes `-p:ErrorLog`; the build stays at 0 warnings and 0 errors under `-warnaserror`). The expected counts are computed, never typed: each scenario named in `expected.txt` is found in `Program.cs`, and its chain parts are the calls on its line other than `Where` and `Select` (a `ToArray` or `Distinct` in the middle of a scenario splits it into more chains, each its own entry). A scenario named `refused-` expects every part refused, any other scenario expects every part intercepted except the `ToArray` part, which is refused. The `Distinct` part is refused too, and so is every part after a `Distinct`, so a scenario with a `Distinct` must be named `refused-` and the script fails with that rule otherwise. The check fails unless each scenario line carries exactly those counts of `LQL0001` and `LQL0002` entries, no entry lies outside a scenario line, every operator and terminal named in the header of the table of `units.md` occurs in a scenario, and the generator-off build reports no `LQL0001` entry. It also counts the `InterceptsLocation` attributes of the generated sources of the generator-on build and fails unless the count equals the calls of the intercepted chains (every call of an intercepted chain is one interceptor), so plans lost at emission fail the stage although the report and the output are unchanged. Scenario lines hold only the chain: no call inside a lambda and no nested chain, because every call name on the line is a chain part; a call outside the operators of the table plus `ToArray` and `Distinct` makes the script fail with the line and the call name, and an entry outside the expected counts fails with a message that says the same.

`scripts/demo-aot.sh` takes the channel, the mode (off, on or both), an image name and run arguments. It publishes the same demo with NativeAOT, size-optimised and fully static (musl, `StaticExecutable`, `InvariantGlobalization`) through `docker/demo-aot.Dockerfile`, copies the one binary into a `FROM scratch` image, checks that the image holds one file and that the binary is static, runs it and compares the output with `expected.txt`. The channel picks the SDK image by tag. `OPTIMIZATION` (empty for the plain variant) and `MSBUILD_EXTRA` are environment inputs; run arguments go to the binary and skip the comparison. It needs docker on an x64 or arm64 Linux host: the NativeAOT musl build is not done on an Apple-silicon laptop, CI runs it.

# The oracle

`tests/Oracle/Gen` writes one console program in which every transition and terminal of the unit table is a tracing chain over a fixed corpus (arrays of length 0, 1, 2 and 5, a predicate that throws on 7, a selector that throws on -2, a Sum overflow and a null source). `scripts/oracle.sh` runs the generator, builds `tests/Oracle/Run` (the program as a consumer of the packed `Neemle.LinqLite`, like the demo) twice through `scripts/consumer.sh`, once with `-p:LinqLiteEnabled=false` (plain System.Linq of the running SDK, so no expected file exists that could go stale) and once with the generator on, each with its own `NUGET_PACKAGES`, runs both in JIT and compares the outputs with `cmp`. A record is the chain id, the result or the exception type (with the `ParamName` for argument exceptions, never the message) and the lambda calls made. The script fails on any difference and names the first differing record, when the records of either build do not equal the printed chain count, or when the generated sources do not equal the chain count. Locally: `dotnet pack src/Package -c Release -o artifacts`, then `scripts/oracle.sh`.

# The measurement

`scripts/demo-jit.sh --measure` and `scripts/demo-aot.sh <channel> both <name> --measure` pass the argument to the demo, which runs every scenario of `samples/Demo/Program.cs` once as usual (standard output stays equal to `expected.txt`, the JIT script still compares it) and then repeats each one 200 times as a warm-up and then in three independent passes of 1000 measured calls, one call at a time with `GC.GetAllocatedBytesForCurrentThread`. Standard error gets one line per scenario, `name bytes gate`, where bytes is the median of the three pass maxima (a pass maximum is the most any single call of that pass allocated, so a scenario reports more than 0 only when it allocated in at least two of the three passes) and gate is the mark of the scenario in the demo source, the one place that sets it: `zero` (non-capturing lambdas, a terminal that returns no collection), `nomore` (the ToList scenarios: bytes with the generator on at or below off) or `info`. A JIT run with arguments sets `DOTNET_TieredPGO=0` and `DOTNET_TieredCompilation=0` for the run only, so tier-0 code is not measured. A scenario that allocated in exactly one pass of three prints a line `note <name> allocated in one pass of three, pass maxima ...` to standard error (the script repeats it in the job summary) and does not fail the gate: the policy only filters a one-off event on the measured thread, and a scenario that allocates in two passes fails as before.

<<<<<<< HEAD
`scripts/measure-alloc.sh <channel>` (CI job `measure`, after `demo-aot`) runs both scripts, takes the scenario names from `expected.txt` and checks that each run printed exactly those names in that order, writes the table (scenario, gate, off JIT, on JIT, off NativeAOT, on NativeAOT; NativeAOT size-optimised, static musl) and the binary sizes to the job summary, and fails when a `zero` scenario shows more than 0 bytes with the generator on in either run or a `nomore` scenario shows more with the generator on than off. A new scenario is a new line in the demo and in `expected.txt` and needs no script edit. The `one-` and `hundred-` ToList lines print no capacity: the System.Linq of NativeAOT grows the list by doubling (capacity 4 and 128) where the JIT one sizes it exactly (1 and 97), so one expected file cannot hold both. Nothing is compared across runs. The NativeAOT rows need docker on a Linux host; locally only the JIT rows run: `scripts/demo-jit.sh --measure`.

# The instruction count

`scripts/measure-instr.sh <channel>` (CI job `instr`, after `measure`) counts the CPU instructions of every demo scenario with the generator off and on, in JIT and in static NativeAOT, and fails when a gated NativeAOT scenario executes more instructions with the generator on than off. The instrument is valgrind cachegrind (perf is not used: hosted runners differ in whether they expose hardware counters). The job installs it with a visible `sudo apt-get update` and `sudo apt-get install -y valgrind` under `set -e`, prints `valgrind --version` and `lscpu`, and fails when the package cannot be installed.

`scripts/count-instr.sh <dir> <command...>` runs one command as `valgrind --tool=cachegrind --cache-sim=no --cachegrind-out-file=<dir>/cg.out.%p <command>`, fails unless the exit code is 0 and exactly one non-empty out file exists, and prints the instruction count Ir read from the `I refs` line. The demo runs one scenario N times with `Demo --repeat <scenario> <N>` (standard output is `name gate sink`; the four runs of a scenario must print the same line). Each scenario of each binary runs with N=0 and with N=200000, and the figure per call is the difference divided by N, so the startup of the runtime and the process cancels. `INSTR_CALLS` overrides N.

The NativeAOT binary is the static musl binary extracted on the host from the scratch image of `scripts/demo-aot.sh` (`DEMO_OUT` names the directory that receives `<mode>/Demo`), size-optimised, so the off column is the size-optimised System.Linq. The JIT binaries run with `DOTNET_TieredCompilation=0` and `DOTNET_TieredPGO=0` (default tiering is not repeatable) and are informational: they are printed and never fail the job. The gate covers the scenarios marked `zero` or `nomore`; `info` scenarios are printed only. The comparison is strict (no tolerance) and only inside one run, never against a stored baseline. The table in the job summary has the scenario, its gate, the four per-call figures and the NativeAOT ratio on over off, and names the instrument and the host CPU model.
=======
`scripts/measure-alloc.sh <channel>` (CI job `measure`, after `demo-aot`) runs both scripts, takes the scenario names from `expected.txt` and checks that each run printed exactly those names in that order, writes the table (scenario, gate, off JIT, on JIT, off NativeAOT, on NativeAOT; NativeAOT size-optimised, static musl) and the binary sizes to the job summary, and fails when a `zero` scenario shows more than 0 bytes with the generator on in either run or a `nomore` scenario shows more with the generator on than off. A new scenario is a new line in the demo and in `expected.txt` and needs no script edit. `closure-cached-where-select-sum` captures only a top-level local, so the compiler keeps one closure and caches its delegates and nothing is allocated per call for it; `varying-capture-where-select-sum` captures a method parameter that changes per call, so a closure and two delegates are created per call; both are `info` and the second is never `zero`. Capturing lambdas created per call still allocate their closure and delegates at the call site; the generator removes the iterator and enumerator allocations only. The `one-` and `hundred-` ToList lines print no capacity: the System.Linq of NativeAOT grows the list by doubling (capacity 4 and 128) where the JIT one sizes it exactly (1 and 97), so one expected file cannot hold both. Nothing is compared across runs. The NativeAOT rows need docker on a Linux host; locally only the JIT rows run: `scripts/demo-jit.sh --measure`.
>>>>>>> origin/main
