# Benchmarks: the library against plain System.Linq (LINQ-97)

Where to read the newest numbers: https://github.com/neemle/linq.lite/blob/benchmarks/latest.md (written only by the `benchmark-publish` job of a push to `main`; `history/` on the same branch keeps one file per run). Every CI run of the `benchmark` job also prints the report in its log and in its job summary.

## What is measured

The demo application `samples/LinqLiteDemo` is built twice from the same `Program.cs`: with the Linq.Lite rewrite (Soft) and, as `samples/LinqLiteDemoBaseline`, through plain `System.Linq`. Both are published NativeAOT as one static file (linux musl) and measured from `FROM scratch` containers, so the numbers are those of the real native result. The workloads cover the operator families: filter/project/aggregate, sort, set operators, join, group-by, ToDictionary, numeric terminals, search terminals (`samples/LinqLiteDemo/Program.cs`).

- Time: per workload a warm-up, a calibration that scales the iteration count until one window lasts at least the target (75 ms by default; typically tens of thousands to hundreds of thousands of operations), then 9 windows. ns/op is reported as the minimum and the median over the windows, with the window time and the operations per window. The whole sequence runs twice, interleaved with the other build, and the better figures are kept.
- Allocation: exact bytes per operation (`GC.GetAllocatedBytesForCurrentThread`, the minimum over the windows, as in the efficiency fixtures of `eng/scripts/Verify.cs`). The check `library <= plain` for every workload, and equal results, FAIL the job.
- CPU work (instructions and cycles per operation), three ways, each labelled in the report:
  1. dynamic, hardware counters: the binary opens `perf_event_open` itself (user mode, its own thread). A hosted VM normally exposes no PMU and a container needs `CAP_PERFMON`, so this is expected to say `unavailable(... errno N ...)`; the report prints the reason instead of omitting the column.
  2. dynamic, deterministic: valgrind `callgrind` (`Ir`, instructions executed) over the whole process, each workload run with 2 and with 12 iterations, the difference divided by 10. The tool lives in a throwaway Dockerfile target (`instr`) that is never shipped. If the tool cannot run the static NativeAOT binary the report says so.
  3. static: `nm` and `objdump -d` count the machine instructions of the compiled query code in each binary (the generated helpers against the System.Linq methods linked in). This is code size, not work per operation, and is never compared with the dynamic numbers.

## Noise

A GitHub-hosted runner is a shared VM: the ns/op of one run moves by several percent (occasionally more) with the neighbours, and the minimum and the median differ for that reason. Time is therefore informational and no check depends on it. Allocation and the `Ir` counts do not depend on the load. Compare the ratio columns across runs, not single ns/op values.
