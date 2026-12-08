# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: ea6f12e2c9d4e364e12bbb72eef55183adaddbdc
- run: 48010208686 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 07:43:13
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
| where-select-sum | filter/project/aggregate | Compiled | 1063.4 | 9518.1 | 1072.1 | 9551.0 | 8.91x | 0.000 | 144.000 | 73 / 74 | 68179 / 7754 |
| where-captured-count | filter/project/aggregate | Compiled | 112.1 | 1431.3 | 112.4 | 1434.0 | 12.76x | 0.000 | 0.000 | 72 / 75 | 637495 / 52404 |
| select-captured-sum | filter/project/aggregate | Compiled | 424.3 | 9172.7 | 425.3 | 9188.6 | 21.60x | 0.000 | 88.000 | 75 / 75 | 174873 / 8168 |
| where-select-toarray | filter/project/aggregate | Compiled | 1181.1 | 12004.7 | 1185.0 | 12052.9 | 10.17x | 2024.000 | 2168.000 | 52 / 74 | 44296 / 6160 |
| orderby-toarray | sort | Compiled | 3892.3 | 29115.6 | 3902.9 | 29383.7 | 7.53x | 4024.000 | 16288.000 | 73 / 73 | 19105 / 2499 |
| orderby-first | sort | Compiled | 795.6 | 23145.2 | 796.1 | 23205.6 | 29.15x | 0.000 | 12264.000 | 75 / 75 | 94425 / 3232 |
| distinct-toarray | set operators | Compiled | 2813.7 | 21978.4 | 2824.1 | 22206.0 | 7.86x | 4216.000 | 62680.000 | 75 / 75 | 26551 / 3373 |
| intersect-toarray | set operators | Compiled | 2486.7 | 15195.8 | 2505.7 | 15266.9 | 6.09x | 2216.000 | 10640.000 | 75 / 75 | 30085 / 4921 |
| except-count | set operators | Compiled | 2422.1 | 14965.9 | 2435.1 | 15060.7 | 6.18x | 192.000 | 26320.000 | 75 / 74 | 30826 / 4926 |
| union-toarray | set operators | Compiled | 3911.0 | 26566.9 | 3948.4 | 26739.0 | 6.77x | 4216.000 | 62720.000 | 75 / 74 | 19053 / 2759 |
| join-toarray | join | Compiled | 20401.7 | 34257.5 | 20444.7 | 34417.3 | 1.68x | 56312.000 | 56536.000 | 75 / 75 | 3629 / 2179 |
| join-count | join | Compiled | 18049.1 | 28670.3 | 18093.0 | 28781.1 | 1.59x | 52288.000 | 52512.000 | 75 / 75 | 4126 / 2597 |
| groupby-select-key | group-by | Compiled | 4307.0 | 20392.4 | 4327.1 | 20490.6 | 4.74x | 6416.000 | 32176.000 | 76 / 75 | 17341 / 3662 |
| groupby-count | group-by | Compiled | 4033.6 | 18060.4 | 4050.2 | 18180.3 | 4.49x | 6000.000 | 31704.000 | 75 / 75 | 18421 / 4117 |
| todictionary | ToDictionary | Compiled | 5561.2 | 6727.2 | 5596.1 | 6804.3 | 1.22x | 22192.000 | 22192.000 | 74 / 76 | 13324 / 11124 |
| sum-selector | numeric terminals | Compiled | 277.6 | 4690.3 | 277.7 | 4701.3 | 16.93x | 0.000 | 32.000 | 75 / 74 | 266526 / 15838 |
| average-selector | numeric terminals | Compiled | 428.4 | 4933.6 | 428.9 | 4937.9 | 11.51x | 0.000 | 32.000 | 75 / 74 | 173993 / 15145 |
| max-selector | numeric terminals | Compiled | 930.3 | 5034.3 | 939.5 | 5050.2 | 5.38x | 0.000 | 32.000 | 75 / 75 | 80460 / 14842 |
| any-predicate | search terminals | Compiled | 49.4 | 347.3 | 49.4 | 348.7 | 7.06x | 0.000 | 0.000 | 75 / 74 | 1510945 / 213728 |
| first-predicate | search terminals | Compiled | 44.9 | 331.9 | 45.1 | 333.4 | 7.39x | 0.000 | 0.000 | 76 / 75 | 1677192 / 230506 |
| count-predicate | search terminals | Compiled | 107.9 | 1436.9 | 108.3 | 1443.8 | 13.34x | 0.000 | 0.000 | 74 / 74 | 680248 / 51511 |
| aggregate-seed | search terminals | Compiled | 274.9 | 1045.5 | 275.1 | 1049.9 | 3.82x | 0.000 | 0.000 | 75 / 75 | 271477 / 70940 |
| append-sum | kept on the BCL | Compiled | 4691.6 | 9691.2 | 4700.6 | 9718.7 | 2.07x | 32.000 | 88.000 | 74 / 74 | 15865 / 7498 |
| union-sum | kept on the BCL | Compiled | 19893.2 | 25924.1 | 19977.0 | 26363.0 | 1.32x | 58688.000 | 58696.000 | 75 / 71 | 3804 / 2646 |
| sequenceequal | kept on the BCL | Compiled | 3.1 | 59.4 | 3.2 | 59.8 | 18.94x | 0.000 | 120.000 | 75 / 73 | 23632544 / 1250659 |
| tolookup-count | kept on the BCL | Compiled | 6656.3 | 10189.7 | 6699.8 | 10217.8 | 1.53x | 12992.000 | 13024.000 | 75 / 75 | 11149 / 7370 |
| chunk-count | kept on the BCL | Fallback | 1285.1 | 1256.9 | 1293.7 | 1266.8 | 0.98x | 6464.000 | 6464.000 | 74 / 74 | 57213 / 58726 |

## Change since the previous report

Previous report: commit 04b85b4b17e8e77a1c12d5dd6621ac690b267c1e, run 48005180372 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.85x -> 8.91x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 12.77x -> 12.76x | 6.97x -> 6.97x | 0.000 -> 0.000 |
| select-captured-sum | 21.77x -> 21.60x | 10.63x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 10.19x -> 10.17x | 6.04x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.42x -> 7.53x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 28.93x -> 29.15x | 25.35x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.52x -> 7.86x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.02x -> 6.09x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.11x -> 6.18x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.83x -> 6.77x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.67x -> 1.68x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.61x -> 1.59x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 4.71x -> 4.74x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 4.49x -> 4.49x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.19x -> 1.22x | 1.18x -> 1.17x | 22192.000 -> 22192.000 |
| sum-selector | 16.90x -> 16.93x | 6.60x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.53x -> 11.51x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.37x -> 5.38x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.02x -> 7.06x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.34x -> 7.39x | 4.70x -> 4.69x | 0.000 -> 0.000 |
| count-predicate | 13.29x -> 13.34x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.82x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.07x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.35x -> 1.32x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 18.13x -> 18.94x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.01x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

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
| where-captured-count | 1797 | 12520 | 6.97x |
| select-captured-sum | 8033 | 85345 | 10.62x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 85793 | 217990 | 2.54x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101629 | 1.17x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3498 | 4.69x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2914 instructions in 40 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 114 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
