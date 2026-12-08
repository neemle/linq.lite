# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 5154c09a6fbdad414ee14ad66de8114f9f7862c7
- run: 48071279367 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 14:01:20
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 9V74 80-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 880.5 | 12950.2 | 881.8 | 12981.6 | 14.72x | 0.000 | 144.000 | 75 / 75 | 84592 / 5790 |
| where-captured-count | filter/project/aggregate | Compiled | 143.8 | 1536.2 | 144.0 | 1537.8 | 10.68x | 0.000 | 0.000 | 75 / 75 | 521877 / 48814 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.4 | 13206.8 | 443.6 | 13490.1 | 30.41x | 0.000 | 88.000 | 75 / 76 | 169287 / 5380 |
| where-select-toarray | filter/project/aggregate | Compiled | 1058.3 | 14270.8 | 1082.1 | 14309.7 | 13.22x | 2024.000 | 2168.000 | 75 / 75 | 65358 / 4838 |
| orderby-toarray | sort | Compiled | 4646.2 | 33725.4 | 4668.9 | 33887.5 | 7.26x | 4024.000 | 16288.000 | 75 / 75 | 16148 / 2181 |
| orderby-first | sort | Compiled | 1006.1 | 27495.8 | 1007.0 | 27644.2 | 27.45x | 0.000 | 12264.000 | 64 / 75 | 63585 / 2726 |
| distinct-toarray | set operators | Compiled | 3218.0 | 20109.0 | 3227.7 | 21090.4 | 6.53x | 4216.000 | 62680.000 | 75 / 75 | 23494 / 3434 |
| intersect-toarray | set operators | Compiled | 2728.6 | 17102.5 | 2750.9 | 17540.1 | 6.38x | 2216.000 | 10640.000 | 76 / 74 | 26592 / 4233 |
| except-count | set operators | Compiled | 2910.4 | 16513.3 | 2917.9 | 16750.7 | 5.74x | 192.000 | 26320.000 | 74 / 71 | 25784 / 4076 |
| union-toarray | set operators | Compiled | 4715.5 | 26200.6 | 4724.6 | 27119.7 | 5.74x | 4216.000 | 62720.000 | 75 / 68 | 15776 / 2554 |
| join-toarray | join | Compiled | 7104.4 | 37395.3 | 7173.2 | 38484.1 | 5.36x | 10168.000 | 56536.000 | 75 / 74 | 10485 / 1920 |
| join-count | join | Compiled | 5286.5 | 34276.9 | 5318.5 | 35084.8 | 6.60x | 6144.000 | 52512.000 | 75 / 75 | 14092 / 2134 |
| groupby-select-key | group-by | Compiled | 3026.1 | 20172.4 | 3028.1 | 20476.1 | 6.76x | 496.000 | 32176.000 | 75 / 72 | 24843 / 3445 |
| groupby-count | group-by | Compiled | 2892.3 | 18272.6 | 2897.1 | 18854.9 | 6.51x | 80.000 | 31704.000 | 75 / 66 | 25928 / 3721 |
| todictionary | ToDictionary | Compiled | 6492.4 | 6663.6 | 6549.3 | 6730.8 | 1.03x | 22192.000 | 22192.000 | 75 / 76 | 11451 / 10727 |
| sum-selector | numeric terminals | Compiled | 418.3 | 7388.5 | 418.6 | 7394.8 | 17.67x | 0.000 | 32.000 | 74 / 75 | 181224 / 9449 |
| average-selector | numeric terminals | Compiled | 520.4 | 7116.5 | 520.9 | 7121.6 | 13.67x | 0.000 | 32.000 | 75 / 75 | 143395 / 10527 |
| max-selector | numeric terminals | Compiled | 1220.7 | 7403.7 | 1222.8 | 7415.3 | 6.06x | 0.000 | 32.000 | 75 / 75 | 61652 / 10127 |
| any-predicate | search terminals | Compiled | 42.8 | 448.3 | 43.1 | 448.5 | 10.41x | 0.000 | 0.000 | 75 / 75 | 1739101 / 167368 |
| first-predicate | search terminals | Compiled | 39.3 | 414.5 | 39.3 | 415.2 | 10.56x | 0.000 | 0.000 | 67 / 75 | 1905864 / 180261 |
| count-predicate | search terminals | Compiled | 143.7 | 1535.0 | 143.8 | 1536.4 | 10.68x | 0.000 | 0.000 | 75 / 75 | 522249 / 48822 |
| aggregate-seed | search terminals | Compiled | 333.9 | 1369.6 | 334.0 | 1370.8 | 4.10x | 0.000 | 0.000 | 75 / 75 | 223531 / 54752 |
| append-sum | kept on the BCL | Compiled | 830.2 | 15120.6 | 832.2 | 15402.7 | 18.51x | 0.000 | 88.000 | 75 / 66 | 68158 / 4124 |
| union-sum | kept on the BCL | Compiled | 11000.9 | 24930.4 | 11009.0 | 25389.5 | 2.31x | 256.000 | 58696.000 | 75 / 75 | 6084 / 2705 |
| sequenceequal | kept on the BCL | Compiled | 3.8 | 73.0 | 3.8 | 73.6 | 19.27x | 0.000 | 120.000 | 75 / 74 | 19643182 / 996179 |
| tolookup-count | kept on the BCL | Compiled | 10379.1 | 12438.1 | 10480.6 | 12908.5 | 1.23x | 12992.000 | 13024.000 | 74 / 76 | 7051 / 5783 |
| chunk-count | kept on the BCL | Compiled | 2.7 | 1125.3 | 2.7 | 1179.4 | 432.32x | 0.000 | 6464.000 | 75 / 71 | 27475646 / 59850 |

## Change since the previous report

Previous report: commit b897211ba6c732cb9fb468f7c30c3756d4e0cd20, run 48064707588 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.38x -> 14.72x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.68x -> 10.68x | 6.96x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 31.60x -> 30.41x | 10.59x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 13.94x -> 13.22x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.28x -> 7.26x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.25x -> 27.45x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.42x -> 6.53x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.62x -> 6.38x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.80x -> 5.74x | 4.37x -> 4.37x | 192.000 -> 192.000 |
| union-toarray | 5.88x -> 5.74x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.58x -> 5.36x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.30x -> 6.60x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 6.57x -> 6.76x | 4.30x -> 4.29x | 496.000 -> 496.000 |
| groupby-count | 6.40x -> 6.51x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.00x -> 1.03x | 1.18x -> 1.17x | 22192.000 -> 22192.000 |
| sum-selector | 18.99x -> 17.67x | 6.54x -> 6.57x | 0.000 -> 0.000 |
| average-selector | 13.66x -> 13.67x | 4.67x -> 4.71x | 0.000 -> 0.000 |
| max-selector | 6.09x -> 6.06x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 10.45x -> 10.41x | 4.31x -> 4.27x | 0.000 -> 0.000 |
| first-predicate | 10.56x -> 10.56x | 4.73x -> 4.72x | 0.000 -> 0.000 |
| count-predicate | 10.68x -> 10.68x | 7.00x -> 6.98x | 0.000 -> 0.000 |
| aggregate-seed | 4.10x -> 4.10x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 14.47x -> 18.51x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.30x -> 2.31x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.01x -> 19.27x | 11.07x -> 11.63x | 0.000 -> 0.000 |
| tolookup-count | 1.23x -> 1.23x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 438.46x -> 432.32x | 473.34x -> 473.04x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.03x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83721 | 5.57x |
| where-captured-count | 1799 | 12562 | 6.98x |
| select-captured-sum | 8038 | 85345 | 10.62x |
| where-select-toarray | 15627 | 94604 | 6.05x |
| orderby-toarray | 77279 | 548131 | 7.09x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 48934 | 232191 | 4.74x |
| intersect-toarray | 48860 | 185860 | 3.80x |
| except-count | 47737 | 208391 | 4.37x |
| union-toarray | 72477 | 297969 | 4.11x |
| join-toarray | 115792 | 389218 | 3.36x |
| join-count | 90273 | 370365 | 4.10x |
| groupby-select-key | 50753 | 217958 | 4.29x |
| groupby-count | 48466 | 204250 | 4.21x |
| todictionary | 86519 | 101629 | 1.17x |
| sum-selector | 7025 | 46132 | 6.57x |
| average-selector | 10010 | 47102 | 4.71x |
| max-selector | 19052 | 55136 | 2.89x |
| any-predicate | 918 | 3916 | 4.27x |
| first-predicate | 743 | 3503 | 4.72x |
| count-predicate | 1800 | 12561 | 6.98x |
| aggregate-seed | 5019 | 11056 | 2.20x |
| append-sum | 16061 | 96399 | 6.00x |
| union-sum | 112968 | 290266 | 2.57x |
| sequenceequal | 60 | 697 | 11.63x |
| tolookup-count | 105990 | 147087 | 1.39x |
| chunk-count | 34 | 16025 | 473.04x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3101 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query22 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 105 |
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
