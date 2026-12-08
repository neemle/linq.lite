# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 947b6618cbbc2a0417e47b185350af728948dbd1
- run: 47982066229 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 04:29:00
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
| where-select-sum | filter/project/aggregate | Compiled | 1099.7 | 9498.7 | 1101.3 | 9519.4 | 8.64x | 0.000 | 144.000 | 75 / 75 | 68127 / 7854 |
| where-captured-count | filter/project/aggregate | Compiled | 665.1 | 1432.5 | 666.2 | 1434.6 | 2.15x | 0.000 | 0.000 | 75 / 75 | 112866 / 52192 |
| select-captured-sum | filter/project/aggregate | Compiled | 421.7 | 9177.9 | 421.9 | 9186.8 | 21.78x | 0.000 | 88.000 | 75 / 75 | 177743 / 8163 |
| where-select-toarray | filter/project/aggregate | Compiled | 1092.1 | 12013.7 | 1146.7 | 12032.8 | 10.49x | 2024.000 | 2168.000 | 52 / 73 | 45330 / 6183 |
| orderby-toarray | sort | Compiled | 3695.5 | 28371.6 | 3750.0 | 28643.8 | 7.64x | 4024.000 | 16288.000 | 63 / 72 | 16729 / 2521 |
| orderby-first | sort | Compiled | 790.3 | 22280.2 | 790.7 | 22571.2 | 28.55x | 0.000 | 12264.000 | 73 / 74 | 92182 / 3230 |
| distinct-toarray | set operators | Compiled | 5390.5 | 19748.4 | 5521.8 | 19959.8 | 3.61x | 21792.000 | 62680.000 | 70 / 71 | 12672 / 3391 |
| intersect-toarray | set operators | Compiled | 7028.8 | 14520.2 | 7141.3 | 14651.6 | 2.05x | 10512.000 | 10640.000 | 76 / 76 | 10623 / 5113 |
| except-count | set operators | Compiled | 8779.7 | 14006.2 | 8857.3 | 14055.3 | 1.59x | 26192.000 | 26320.000 | 73 / 74 | 8187 / 5092 |
| union-toarray | set operators | Compiled | 13194.1 | 24357.9 | 13354.9 | 24583.4 | 1.84x | 62688.000 | 62720.000 | 73 / 74 | 5743 / 2940 |
| join-toarray | join | Compiled | 18238.2 | 32592.6 | 18462.3 | 32910.4 | 1.78x | 56312.000 | 56536.000 | 73 / 74 | 4028 / 2253 |
| join-count | join | Compiled | 16328.5 | 27411.9 | 16531.0 | 27586.2 | 1.67x | 52288.000 | 52512.000 | 72 / 74 | 4257 / 2663 |
| groupby-select-key | group-by | Compiled | 12229.8 | 19378.9 | 12323.0 | 19539.6 | 1.59x | 32016.000 | 32176.000 | 71 / 74 | 5756 / 3764 |
| groupby-count | group-by | Compiled | 3947.7 | 17118.9 | 3998.4 | 17299.9 | 4.33x | 6000.000 | 31704.000 | 74 / 75 | 18749 / 4162 |
| todictionary | ToDictionary | Compiled | 4656.1 | 5837.6 | 4681.1 | 5870.3 | 1.25x | 22192.000 | 22192.000 | 69 / 72 | 14381 / 11294 |
| sum-selector | numeric terminals | Compiled | 278.1 | 4692.5 | 278.2 | 4695.1 | 16.88x | 0.000 | 32.000 | 75 / 75 | 269645 / 15971 |
| average-selector | numeric terminals | Compiled | 430.8 | 4939.7 | 431.4 | 4957.3 | 11.49x | 0.000 | 32.000 | 75 / 75 | 173296 / 15125 |
| max-selector | numeric terminals | Compiled | 918.8 | 5024.3 | 919.8 | 5026.3 | 5.46x | 0.000 | 32.000 | 75 / 75 | 81552 / 14900 |
| any-predicate | search terminals | Compiled | 97.2 | 346.6 | 97.4 | 346.8 | 3.56x | 0.000 | 0.000 | 74 / 75 | 769328 / 215741 |
| first-predicate | search terminals | Compiled | 75.4 | 328.1 | 75.5 | 330.9 | 4.38x | 0.000 | 0.000 | 75 / 75 | 991047 / 225753 |
| count-predicate | search terminals | Compiled | 640.1 | 1444.9 | 736.1 | 1458.4 | 1.98x | 0.000 | 0.000 | 85 / 74 | 115476 / 50974 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1044.9 | 275.5 | 1045.9 | 3.80x | 0.000 | 0.000 | 74 / 75 | 269079 / 71712 |
| append-sum | kept on the BCL | Compiled | 4426.8 | 9668.5 | 4433.2 | 9677.5 | 2.18x | 32.000 | 88.000 | 75 / 75 | 16919 / 7739 |
| union-sum | kept on the BCL | Compiled | 17356.2 | 23542.2 | 17777.6 | 23779.3 | 1.34x | 58688.000 | 58696.000 | 69 / 67 | 3769 / 2777 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 57.2 | 2.9 | 57.6 | 19.59x | 0.000 | 120.000 | 72 / 76 | 24439387 / 1329879 |
| tolookup-count | kept on the BCL | Compiled | 6269.5 | 9653.9 | 6283.2 | 9769.0 | 1.55x | 12992.000 | 13024.000 | 71 / 76 | 11274 / 7641 |
| chunk-count | kept on the BCL | Fallback | 1083.3 | 1076.9 | 1107.4 | 1099.1 | 0.99x | 6464.000 | 6464.000 | 73 / 74 | 60109 / 65530 |

## Change since the previous report

Previous report: commit 2d17353b340711c7e8bf3cbb322c0dfba1d201d4, run 47981442310 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.66x -> 8.64x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.17x -> 2.15x | 2.28x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.77x -> 21.78x | 10.62x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.20x -> 10.49x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.26x -> 7.64x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.18x -> 28.55x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.56x -> 3.61x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.03x -> 2.05x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.53x -> 1.59x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.70x -> 1.84x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.72x -> 1.78x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.61x -> 1.67x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.57x -> 1.59x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.33x -> 4.33x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.20x -> 1.25x | 1.17x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.90x -> 16.88x | 6.56x -> 6.53x | 0.000 -> 0.000 |
| average-selector | 11.50x -> 11.49x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.47x -> 5.46x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 3.56x | 2.39x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.38x -> 4.38x | 2.33x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 2.08x -> 1.98x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.19x -> 2.18x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.32x -> 1.34x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 20.51x -> 19.59x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.52x -> 1.55x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.98x -> 0.99x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.99x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77281 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130103 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7065 | 46127 | 6.53x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55100 | 2.89x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242426 | 290234 | 1.20x |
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
