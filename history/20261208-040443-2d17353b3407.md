# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 2d17353b340711c7e8bf3cbb322c0dfba1d201d4
- run: 47981442310 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 04:04:42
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
| where-select-sum | filter/project/aggregate | Compiled | 1098.7 | 9523.3 | 1101.3 | 9540.0 | 8.66x | 0.000 | 144.000 | 75 / 75 | 67867 / 7857 |
| where-captured-count | filter/project/aggregate | Compiled | 654.7 | 1431.9 | 661.8 | 1433.3 | 2.17x | 0.000 | 0.000 | 74 / 75 | 112028 / 52300 |
| select-captured-sum | filter/project/aggregate | Compiled | 421.8 | 9183.1 | 422.2 | 9190.9 | 21.77x | 0.000 | 88.000 | 75 / 75 | 177752 / 8152 |
| where-select-toarray | filter/project/aggregate | Compiled | 1165.2 | 12034.9 | 1184.2 | 12076.9 | 10.20x | 2024.000 | 2168.000 | 52 / 75 | 43949 / 6189 |
| orderby-toarray | sort | Compiled | 3925.5 | 28402.3 | 3932.9 | 28565.7 | 7.26x | 4024.000 | 16288.000 | 76 / 74 | 19551 / 2546 |
| orderby-first | sort | Compiled | 791.1 | 23022.7 | 792.0 | 23112.2 | 29.18x | 0.000 | 12264.000 | 75 / 75 | 94462 / 3263 |
| distinct-toarray | set operators | Compiled | 6122.7 | 21602.0 | 6150.0 | 21878.7 | 3.56x | 21792.000 | 62680.000 | 75 / 75 | 12261 / 3442 |
| intersect-toarray | set operators | Compiled | 7389.7 | 14969.6 | 7398.8 | 15002.4 | 2.03x | 10512.000 | 10640.000 | 75 / 75 | 10179 / 4957 |
| except-count | set operators | Compiled | 9688.0 | 14928.8 | 9799.0 | 14961.2 | 1.53x | 26192.000 | 26320.000 | 74 / 75 | 7584 / 5006 |
| union-toarray | set operators | Compiled | 15666.5 | 26370.3 | 15733.5 | 26696.1 | 1.70x | 62688.000 | 62720.000 | 74 / 75 | 4727 / 2808 |
| join-toarray | join | Compiled | 19658.6 | 33838.0 | 19735.0 | 33939.8 | 1.72x | 56312.000 | 56536.000 | 75 / 74 | 3815 / 2170 |
| join-count | join | Compiled | 17633.8 | 28254.5 | 17678.4 | 28373.9 | 1.61x | 52288.000 | 52512.000 | 75 / 75 | 4221 / 2613 |
| groupby-select-key | group-by | Compiled | 12874.0 | 20362.8 | 12972.0 | 20398.7 | 1.57x | 32016.000 | 32176.000 | 75 / 75 | 5807 / 3661 |
| groupby-count | group-by | Compiled | 4158.8 | 17985.9 | 4176.0 | 18063.0 | 4.33x | 6000.000 | 31704.000 | 75 / 75 | 17924 / 4138 |
| todictionary | ToDictionary | Compiled | 5526.8 | 6619.8 | 5556.7 | 6646.5 | 1.20x | 22192.000 | 22192.000 | 74 / 75 | 13348 / 11217 |
| sum-selector | numeric terminals | Compiled | 277.9 | 4694.2 | 278.2 | 4699.9 | 16.90x | 0.000 | 32.000 | 75 / 75 | 269428 / 15966 |
| average-selector | numeric terminals | Compiled | 430.9 | 4949.9 | 431.4 | 4959.1 | 11.50x | 0.000 | 32.000 | 75 / 75 | 174484 / 15076 |
| max-selector | numeric terminals | Compiled | 920.7 | 5032.1 | 921.2 | 5035.2 | 5.47x | 0.000 | 32.000 | 75 / 75 | 81387 / 14880 |
| any-predicate | search terminals | Compiled | 97.3 | 346.7 | 97.4 | 346.9 | 3.56x | 0.000 | 0.000 | 75 / 75 | 771520 / 216354 |
| first-predicate | search terminals | Compiled | 75.4 | 328.1 | 75.5 | 330.9 | 4.38x | 0.000 | 0.000 | 75 / 75 | 991832 / 229277 |
| count-predicate | search terminals | Compiled | 641.2 | 1435.4 | 691.9 | 1438.0 | 2.08x | 0.000 | 0.000 | 70 / 75 | 101959 / 51245 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1044.9 | 275.6 | 1046.0 | 3.80x | 0.000 | 0.000 | 75 / 75 | 272728 / 71825 |
| append-sum | kept on the BCL | Compiled | 4429.6 | 9672.2 | 4433.4 | 9690.3 | 2.19x | 32.000 | 88.000 | 75 / 75 | 16937 / 7750 |
| union-sum | kept on the BCL | Compiled | 19576.4 | 25290.6 | 19706.8 | 26051.1 | 1.32x | 58688.000 | 58696.000 | 75 / 72 | 3789 / 2886 |
| sequenceequal | kept on the BCL | Compiled | 2.8 | 58.7 | 2.9 | 59.1 | 20.51x | 0.000 | 120.000 | 74 / 75 | 27900521 / 1237579 |
| tolookup-count | kept on the BCL | Compiled | 6643.5 | 10114.9 | 6666.4 | 10137.5 | 1.52x | 12992.000 | 13024.000 | 75 / 75 | 11255 / 7434 |
| chunk-count | kept on the BCL | Fallback | 1247.3 | 1221.2 | 1252.0 | 1231.7 | 0.98x | 6464.000 | 6464.000 | 73 / 73 | 58244 / 59847 |

## Change since the previous report

Previous report: commit 8d82eeafc3f1930dac7525b1bbd313309cb8b254, run 47977278502 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.00x -> 8.66x | 5.58x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 3.06x -> 2.17x | 2.27x -> 2.28x | 0.000 -> 0.000 |
| select-captured-sum | 31.02x -> 21.77x | 10.64x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 13.53x -> 10.20x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.35x -> 7.26x | 1.65x -> 7.09x | 8096.000 -> 4024.000 |
| orderby-first | 27.37x -> 29.18x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.51x -> 3.56x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.07x -> 2.03x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.84x -> 1.53x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.16x -> 1.70x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.85x -> 1.72x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.95x -> 1.61x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.41x -> 1.57x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.23x -> 4.33x | 2.54x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.04x -> 1.20x | 1.18x -> 1.17x | 22192.000 -> 22192.000 |
| sum-selector | 16.31x -> 16.90x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 12.63x -> 11.50x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.64x -> 5.47x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 4.42x -> 3.56x | 2.39x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 5.76x -> 4.38x | 2.39x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 3.05x -> 2.08x | 2.26x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 4.83x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.55x -> 2.19x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.43x -> 1.32x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 17.64x -> 20.51x | 10.70x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.19x -> 1.52x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.07x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12594 | 2.28x |
| select-captured-sum | 8033 | 85345 | 10.62x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130103 | 185860 | 1.43x |
| except-count | 151942 | 208391 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86558 | 101665 | 1.17x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2697 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
