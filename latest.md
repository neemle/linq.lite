# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 9c0ef525cf0c6b4008757e87c0c9aa922e7c0d20
- run: 48022781143 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 09:15:26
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
| where-select-sum | filter/project/aggregate | Compiled | 1101.6 | 9542.3 | 1102.9 | 9570.2 | 8.68x | 0.000 | 144.000 | 75 / 75 | 68106 / 7849 |
| where-captured-count | filter/project/aggregate | Compiled | 110.7 | 1434.0 | 111.1 | 1436.7 | 12.93x | 0.000 | 0.000 | 77 / 75 | 695708 / 52160 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.3 | 9195.0 | 423.7 | 9201.0 | 21.71x | 0.000 | 88.000 | 75 / 75 | 177484 / 8144 |
| where-select-toarray | filter/project/aggregate | Compiled | 1177.5 | 12036.6 | 1198.5 | 12085.1 | 10.08x | 2024.000 | 2168.000 | 53 / 75 | 44213 / 6208 |
| orderby-toarray | sort | Compiled | 3877.9 | 28787.5 | 3891.9 | 28917.7 | 7.43x | 4024.000 | 16288.000 | 75 / 74 | 19243 / 2574 |
| orderby-first | sort | Compiled | 793.6 | 23098.0 | 796.5 | 23222.6 | 29.15x | 0.000 | 12264.000 | 75 / 75 | 94250 / 3249 |
| distinct-toarray | set operators | Compiled | 2841.2 | 22194.0 | 2856.2 | 22376.8 | 7.83x | 4216.000 | 62680.000 | 75 / 74 | 26324 / 3370 |
| intersect-toarray | set operators | Compiled | 2524.5 | 15146.9 | 2533.0 | 15249.9 | 6.02x | 2216.000 | 10640.000 | 75 / 75 | 29565 / 4923 |
| except-count | set operators | Compiled | 2321.5 | 15107.0 | 2325.4 | 15160.1 | 6.52x | 192.000 | 26320.000 | 75 / 74 | 32452 / 4844 |
| union-toarray | set operators | Compiled | 3931.2 | 26960.4 | 3965.7 | 27232.2 | 6.87x | 4216.000 | 62720.000 | 75 / 74 | 18903 / 2737 |
| join-toarray | join | Compiled | 6247.5 | 34540.2 | 6268.2 | 34575.4 | 5.52x | 10168.000 | 56536.000 | 75 / 74 | 12033 / 2141 |
| join-count | join | Compiled | 4850.4 | 28944.9 | 4866.6 | 29076.9 | 5.97x | 6144.000 | 52512.000 | 74 / 75 | 15196 / 2588 |
| groupby-select-key | group-by | Compiled | 4376.8 | 20475.1 | 4389.1 | 20581.3 | 4.69x | 6416.000 | 32176.000 | 72 / 75 | 16502 / 3632 |
| groupby-count | group-by | Compiled | 4190.8 | 18222.9 | 4206.1 | 18299.6 | 4.35x | 6000.000 | 31704.000 | 75 / 74 | 17844 / 4112 |
| todictionary | ToDictionary | Compiled | 5614.4 | 6784.5 | 5627.2 | 6816.5 | 1.21x | 22192.000 | 22192.000 | 75 / 74 | 13284 / 10903 |
| sum-selector | numeric terminals | Compiled | 278.9 | 4731.6 | 279.4 | 4745.0 | 16.98x | 0.000 | 32.000 | 75 / 75 | 268634 / 15798 |
| average-selector | numeric terminals | Compiled | 431.9 | 4963.0 | 432.7 | 5002.1 | 11.56x | 0.000 | 32.000 | 72 / 75 | 167167 / 14982 |
| max-selector | numeric terminals | Compiled | 925.6 | 5068.0 | 927.8 | 5080.8 | 5.48x | 0.000 | 32.000 | 75 / 75 | 81193 / 14744 |
| any-predicate | search terminals | Compiled | 52.8 | 349.0 | 53.0 | 350.0 | 6.60x | 0.000 | 0.000 | 75 / 75 | 1406271 / 215488 |
| first-predicate | search terminals | Compiled | 44.6 | 332.4 | 44.7 | 334.0 | 7.47x | 0.000 | 0.000 | 74 / 75 | 1650974 / 223636 |
| count-predicate | search terminals | Compiled | 112.3 | 1446.0 | 113.1 | 1460.1 | 12.91x | 0.000 | 0.000 | 77 / 76 | 685233 / 51853 |
| aggregate-seed | search terminals | Compiled | 275.2 | 1050.9 | 276.6 | 1053.4 | 3.81x | 0.000 | 0.000 | 75 / 75 | 271087 / 71031 |
| append-sum | kept on the BCL | Compiled | 917.3 | 9747.0 | 994.1 | 9762.1 | 9.82x | 0.000 | 88.000 | 74 / 75 | 78621 / 7654 |
| union-sum | kept on the BCL | Compiled | 7778.1 | 25727.1 | 7809.4 | 25945.8 | 3.32x | 256.000 | 58696.000 | 74 / 75 | 9558 / 2888 |
| sequenceequal | kept on the BCL | Compiled | 3.0 | 58.4 | 3.1 | 59.2 | 19.35x | 0.000 | 120.000 | 74 / 75 | 24806721 / 1261901 |
| tolookup-count | kept on the BCL | Compiled | 6693.3 | 10200.3 | 6740.5 | 10225.0 | 1.52x | 12992.000 | 13024.000 | 75 / 73 | 11180 / 7111 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1231.1 | 2.6 | 1248.2 | 479.88x | 0.000 | 6464.000 | 75 / 74 | 28722207 / 58570 |

## Change since the previous report

Previous report: commit 3d42d9e014d7e3f37ffdbf8a831f83df7a8b654b, run 48018942781 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.63x -> 8.68x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 19.89x -> 12.93x | 7.00x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 27.93x -> 21.71x | 10.64x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 11.80x -> 10.08x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.05x -> 7.43x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.47x -> 29.15x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.32x -> 7.83x | 4.74x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.32x -> 6.02x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.56x -> 6.52x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.87x -> 6.87x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.41x -> 5.52x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.38x -> 5.97x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 3.89x -> 4.69x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 3.98x -> 4.35x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.39x -> 1.21x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 22.09x -> 16.98x | 6.57x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.21x -> 11.56x | 4.67x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.64x -> 5.48x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 7.00x -> 6.60x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 10.44x -> 7.47x | 4.55x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 10.78x -> 12.91x | 7.02x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 4.81x -> 3.81x | 2.22x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.40x -> 9.82x | 2.09x -> 6.00x | 32.000 -> 0.000 |
| union-sum | 2.50x -> 3.32x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.34x -> 19.35x | 6.98x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.29x -> 1.52x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 396.60x -> 479.88x | 409.84x -> 470.08x | 0.000 -> 0.000 |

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
| orderby-first | 19034 | 483486 | 25.40x |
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
