# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 044c67f31da41a1e4ccec883fc472574ce08e574
- run: 47933388337 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 22:34:54
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6975P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1110.6 | 9529.7 | 1113.8 | 9551.6 | 8.58x | 0.000 | 144.000 | 75 / 75 | 67555 / 7869 |
| where-captured-count | filter/project/aggregate | Compiled | 658.4 | 1432.3 | 667.0 | 1434.2 | 2.15x | 0.000 | 0.000 | 76 / 75 | 113311 / 52400 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.6 | 9175.7 | 423.4 | 9184.1 | 21.69x | 0.000 | 88.000 | 75 / 75 | 177388 / 8175 |
| where-select-toarray | filter/project/aggregate | Compiled | 1191.7 | 12063.1 | 1272.7 | 12091.5 | 9.50x | 2024.000 | 2168.000 | 57 / 75 | 44723 / 6174 |
| orderby-toarray | sort | Compiled | 22950.0 | 28783.9 | 23118.7 | 29009.1 | 1.25x | 8096.000 | 16288.000 | 72 / 73 | 3156 / 2497 |
| orderby-first | sort | Compiled | 791.6 | 22945.3 | 793.3 | 23077.0 | 29.09x | 0.000 | 12264.000 | 75 / 75 | 94397 / 3235 |
| distinct-toarray | set operators | Compiled | 6192.5 | 21217.1 | 6217.6 | 21320.4 | 3.43x | 21792.000 | 62680.000 | 75 / 73 | 12117 / 3436 |
| intersect-toarray | set operators | Compiled | 7498.2 | 14920.5 | 7511.2 | 14957.3 | 1.99x | 10512.000 | 10640.000 | 75 / 75 | 9980 / 5005 |
| except-count | set operators | Compiled | 10017.8 | 14937.6 | 10143.0 | 14959.7 | 1.47x | 26192.000 | 26320.000 | 74 / 75 | 7439 / 4985 |
| union-toarray | set operators | Compiled | 15426.3 | 26735.0 | 15670.2 | 26901.5 | 1.72x | 62688.000 | 62720.000 | 74 / 74 | 4688 / 2768 |
| join-toarray | join | Compiled | 19140.0 | 34061.6 | 19190.6 | 34168.6 | 1.78x | 56312.000 | 56536.000 | 75 / 75 | 3916 / 2148 |
| join-count | join | Compiled | 17134.4 | 28473.7 | 17200.5 | 28539.2 | 1.66x | 52288.000 | 52512.000 | 75 / 75 | 4354 / 2606 |
| groupby-select-key | group-by | Compiled | 12860.4 | 20387.7 | 12887.9 | 20429.6 | 1.59x | 32016.000 | 32176.000 | 70 / 72 | 5784 / 3518 |
| groupby-count | group-by | Compiled | 4017.5 | 18127.7 | 4024.8 | 18181.1 | 4.52x | 6000.000 | 31704.000 | 74 / 75 | 18473 / 4120 |
| todictionary | ToDictionary | Compiled | 5480.2 | 6400.1 | 5566.0 | 6598.8 | 1.19x | 22192.000 | 22192.000 | 75 / 75 | 13397 / 11295 |
| sum-selector | numeric terminals | Compiled | 278.3 | 4696.9 | 278.6 | 4698.8 | 16.87x | 0.000 | 32.000 | 75 / 75 | 269572 / 15977 |
| average-selector | numeric terminals | Compiled | 429.4 | 4955.6 | 430.4 | 4961.7 | 11.53x | 0.000 | 32.000 | 75 / 75 | 174616 / 15125 |
| max-selector | numeric terminals | Compiled | 936.8 | 5033.6 | 939.2 | 5039.5 | 5.37x | 0.000 | 32.000 | 75 / 75 | 79973 / 14861 |
| any-predicate | search terminals | Compiled | 97.4 | 347.0 | 97.6 | 347.1 | 3.56x | 0.000 | 0.000 | 75 / 75 | 770108 / 214475 |
| first-predicate | search terminals | Compiled | 74.9 | 328.8 | 75.1 | 331.8 | 4.42x | 0.000 | 0.000 | 75 / 76 | 1000091 / 229439 |
| count-predicate | search terminals | Compiled | 732.2 | 1436.4 | 733.4 | 1439.9 | 1.96x | 0.000 | 0.000 | 75 / 75 | 105909 / 51998 |
| aggregate-seed | search terminals | Compiled | 275.6 | 1045.9 | 275.8 | 1047.8 | 3.80x | 0.000 | 0.000 | 75 / 75 | 272157 / 71727 |
| append-sum | kept on the BCL | Fallback | 8961.1 | 9690.1 | 8975.5 | 9703.5 | 1.08x | 88.000 | 88.000 | 75 / 75 | 8330 / 7738 |
| union-sum | kept on the BCL | Fallback | 22454.2 | 25203.0 | 22576.6 | 25640.5 | 1.14x | 58696.000 | 58696.000 | 75 / 74 | 3319 / 2892 |
| sequenceequal | kept on the BCL | Fallback | 57.2 | 57.8 | 57.5 | 58.0 | 1.01x | 120.000 | 120.000 | 74 / 74 | 1240969 / 1282576 |
| tolookup-count | kept on the BCL | Compiled | 6590.0 | 10071.9 | 6605.0 | 10105.9 | 1.53x | 12992.000 | 13024.000 | 75 / 73 | 11373 / 7197 |
| chunk-count | kept on the BCL | Fallback | 1173.7 | 1132.2 | 1184.7 | 1162.1 | 0.98x | 6464.000 | 6464.000 | 72 / 72 | 60932 / 61651 |

## Change since the previous report

Previous report: commit c296f040ff022f9fbc36fe64583df5faaf006619, run 47927602031 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.93x -> 8.58x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.15x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.68x -> 21.69x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.18x -> 9.50x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.25x -> 1.25x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.20x -> 29.09x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.57x -> 3.43x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.92x -> 1.99x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.44x -> 1.47x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.71x -> 1.72x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.72x -> 1.78x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.60x -> 1.66x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.58x -> 1.59x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.39x -> 4.52x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.19x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.80x -> 16.87x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.47x -> 11.53x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.42x -> 5.37x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 3.52x -> 3.56x | 2.39x -> 2.35x | 0.000 -> 0.000 |
| first-predicate | 4.37x -> 4.42x | 2.33x -> 2.32x | 0.000 -> 0.000 |
| count-predicate | 1.96x -> 1.96x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.78x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 1.05x -> 1.08x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.11x -> 1.14x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.05x -> 1.01x | 1.01x -> 1.01x | 120.000 -> 120.000 |
| tolookup-count | 1.00x -> 1.53x | 1.00x -> 1.39x | 13024.000 -> 12992.000 |
| chunk-count | 0.97x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL (identical framework code in both builds) differ by 0.98x to 1.14x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.08x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.14x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.01x, bytes 120.000 against 120.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5532 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15623 | 94604 | 6.06x |
| orderby-toarray | 332060 | 548126 | 1.65x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100735 | 232223 | 2.31x |
| intersect-toarray | 130094 | 185860 | 1.43x |
| except-count | 151947 | 208422 | 1.37x |
| union-toarray | 200229 | 297938 | 1.49x |
| join-toarray | 271358 | 389187 | 1.43x |
| join-count | 245603 | 370360 | 1.51x |
| groupby-select-key | 168154 | 217990 | 1.30x |
| groupby-count | 80594 | 204255 | 2.53x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7030 | 46127 | 6.56x |
| average-selector | 10047 | 47138 | 4.69x |
| max-selector | 19047 | 55136 | 2.89x |
| any-predicate | 1670 | 3920 | 2.35x |
| first-predicate | 1521 | 3535 | 2.32x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 96408 | 96404 | 1.00x |
| union-sum | 290270 | 290234 | 1.00x |
| sequenceequal | 655 | 661 | 1.01x |
| tolookup-count | 105954 | 147087 | 1.39x |
| chunk-count | 16002 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2172 instructions in 37 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query12 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_IList_V__get_Item | 26 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
