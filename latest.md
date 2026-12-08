# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: c37c7bd55d0c96159c14726a47e1422474431424
- run: 48025575231 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 09:36:21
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
| where-select-sum | filter/project/aggregate | Compiled | 1103.4 | 9594.2 | 1104.3 | 9631.2 | 8.72x | 0.000 | 144.000 | 75 / 75 | 67786 / 7744 |
| where-captured-count | filter/project/aggregate | Compiled | 110.5 | 1442.9 | 110.7 | 1445.8 | 13.06x | 0.000 | 0.000 | 77 / 75 | 698976 / 51960 |
| select-captured-sum | filter/project/aggregate | Compiled | 421.5 | 9178.5 | 422.3 | 9221.4 | 21.83x | 0.000 | 88.000 | 75 / 75 | 177304 / 8106 |
| where-select-toarray | filter/project/aggregate | Compiled | 1180.5 | 12167.2 | 1215.0 | 12209.6 | 10.05x | 2024.000 | 2168.000 | 54 / 75 | 44160 / 6090 |
| orderby-toarray | sort | Compiled | 3869.1 | 29346.6 | 3886.4 | 29465.0 | 7.58x | 4024.000 | 16288.000 | 75 / 74 | 19188 / 2516 |
| orderby-first | sort | Compiled | 789.3 | 23169.7 | 792.5 | 23318.6 | 29.42x | 0.000 | 12264.000 | 75 / 74 | 94821 / 3187 |
| distinct-toarray | set operators | Compiled | 2813.6 | 21653.5 | 2836.3 | 21967.3 | 7.75x | 4216.000 | 62680.000 | 75 / 74 | 26476 / 3359 |
| intersect-toarray | set operators | Compiled | 2525.3 | 15181.5 | 2537.7 | 15244.1 | 6.01x | 2216.000 | 10640.000 | 75 / 75 | 29542 / 4938 |
| except-count | set operators | Compiled | 2305.4 | 14996.0 | 2310.9 | 15046.1 | 6.51x | 192.000 | 26320.000 | 75 / 74 | 32378 / 4924 |
| union-toarray | set operators | Compiled | 3906.6 | 26942.9 | 3926.6 | 27122.4 | 6.91x | 4216.000 | 62720.000 | 75 / 75 | 19072 / 2758 |
| join-toarray | join | Compiled | 6213.4 | 34207.6 | 6229.7 | 34398.8 | 5.52x | 10168.000 | 56536.000 | 75 / 75 | 12007 / 2171 |
| join-count | join | Compiled | 4820.6 | 28609.1 | 4867.3 | 28747.9 | 5.91x | 6144.000 | 52512.000 | 75 / 75 | 15507 / 2611 |
| groupby-select-key | group-by | Compiled | 4380.9 | 20462.7 | 4396.4 | 20493.4 | 4.66x | 6416.000 | 32176.000 | 75 / 72 | 17033 / 3646 |
| groupby-count | group-by | Compiled | 4179.6 | 18208.5 | 4216.2 | 18293.0 | 4.34x | 6000.000 | 31704.000 | 75 / 74 | 17753 / 4057 |
| todictionary | ToDictionary | Compiled | 5564.0 | 6670.5 | 5603.4 | 6694.6 | 1.19x | 22192.000 | 22192.000 | 74 / 75 | 13306 / 11024 |
| sum-selector | numeric terminals | Compiled | 279.6 | 4723.5 | 280.6 | 4730.4 | 16.86x | 0.000 | 32.000 | 75 / 75 | 266594 / 15871 |
| average-selector | numeric terminals | Compiled | 433.3 | 4969.4 | 435.0 | 4982.2 | 11.45x | 0.000 | 32.000 | 75 / 75 | 173490 / 15012 |
| max-selector | numeric terminals | Compiled | 923.5 | 5029.3 | 926.4 | 5057.4 | 5.46x | 0.000 | 32.000 | 75 / 74 | 80736 / 14727 |
| any-predicate | search terminals | Compiled | 52.7 | 346.5 | 53.0 | 348.2 | 6.57x | 0.000 | 0.000 | 75 / 75 | 1407716 / 214517 |
| first-predicate | search terminals | Compiled | 44.7 | 329.3 | 45.1 | 332.6 | 7.38x | 0.000 | 0.000 | 74 / 76 | 1665442 / 227597 |
| count-predicate | search terminals | Compiled | 111.7 | 1433.7 | 112.2 | 1441.4 | 12.85x | 0.000 | 0.000 | 76 / 73 | 679028 / 50306 |
| aggregate-seed | search terminals | Compiled | 275.6 | 1047.4 | 277.1 | 1051.3 | 3.79x | 0.000 | 0.000 | 75 / 75 | 273128 / 71218 |
| append-sum | kept on the BCL | Compiled | 784.1 | 9729.8 | 861.9 | 9749.8 | 11.31x | 0.000 | 88.000 | 58 / 75 | 67437 / 7710 |
| union-sum | kept on the BCL | Compiled | 7762.8 | 26267.6 | 7778.5 | 26922.8 | 3.46x | 256.000 | 58696.000 | 74 / 74 | 9570 / 2773 |
| sequenceequal | kept on the BCL | Compiled | 3.0 | 58.7 | 3.1 | 59.0 | 19.21x | 0.000 | 120.000 | 76 / 75 | 24654876 / 1265446 |
| tolookup-count | kept on the BCL | Compiled | 6697.8 | 10165.2 | 6776.6 | 10208.3 | 1.51x | 12992.000 | 13024.000 | 74 / 72 | 10947 / 7044 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1240.3 | 2.6 | 1249.9 | 479.44x | 0.000 | 6464.000 | 75 / 72 | 28756472 / 59702 |

## Change since the previous report

Previous report: commit 9c0ef525cf0c6b4008757e87c0c9aa922e7c0d20, run 48022781143 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.68x -> 8.72x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 12.93x -> 13.06x | 6.98x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 21.71x -> 21.83x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.08x -> 10.05x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.43x -> 7.58x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.15x -> 29.42x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.83x -> 7.75x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.02x -> 6.01x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.52x -> 6.51x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.87x -> 6.91x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.52x -> 5.52x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.97x -> 5.91x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 4.69x -> 4.66x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 4.35x -> 4.34x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.21x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.98x -> 16.86x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.56x -> 11.45x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.48x -> 5.46x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 6.60x -> 6.57x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.47x -> 7.38x | 4.73x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 12.91x -> 12.85x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.81x -> 3.79x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 9.82x -> 11.31x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 3.32x -> 3.46x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.35x -> 19.21x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.52x -> 1.51x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 479.88x -> 479.44x | 470.08x -> 470.08x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1799 | 12557 | 6.98x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94604 | 6.05x |
| orderby-toarray | 77284 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48939 | 232223 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 115792 | 389187 | 3.36x |
| join-count | 90273 | 370360 | 4.10x |
| groupby-select-key | 85797 | 217990 | 2.54x |
| groupby-count | 80587 | 204255 | 2.53x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7030 | 46127 | 6.56x |
| average-selector | 10047 | 47138 | 4.69x |
| max-selector | 19047 | 55136 | 2.89x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 16061 | 96404 | 6.00x |
| union-sum | 112931 | 290234 | 2.57x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105953 | 147087 | 1.39x |
| chunk-count | 34 | 16030 | 470.08x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2996 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query22 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 114 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 46 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
