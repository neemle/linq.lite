# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 04b85b4b17e8e77a1c12d5dd6621ac690b267c1e
- run: 48005180372 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 07:13:09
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
| where-select-sum | filter/project/aggregate | Compiled | 1061.7 | 9521.0 | 1077.4 | 9538.8 | 8.85x | 0.000 | 144.000 | 74 / 75 | 68367 / 7843 |
| where-captured-count | filter/project/aggregate | Compiled | 111.6 | 1432.5 | 112.3 | 1434.0 | 12.77x | 0.000 | 0.000 | 72 / 75 | 642684 / 52347 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.5 | 9192.5 | 423.0 | 9209.8 | 21.77x | 0.000 | 88.000 | 75 / 75 | 176424 / 8129 |
| where-select-toarray | filter/project/aggregate | Compiled | 1174.1 | 12032.1 | 1188.8 | 12113.5 | 10.19x | 2024.000 | 2168.000 | 53 / 75 | 42619 / 6167 |
| orderby-toarray | sort | Compiled | 3882.8 | 28662.2 | 3892.1 | 28865.3 | 7.42x | 4024.000 | 16288.000 | 75 / 73 | 19316 / 2539 |
| orderby-first | sort | Compiled | 795.2 | 22967.3 | 796.3 | 23034.8 | 28.93x | 0.000 | 12264.000 | 75 / 74 | 94295 / 3257 |
| distinct-toarray | set operators | Compiled | 2808.5 | 21063.2 | 2831.0 | 21287.5 | 7.52x | 4216.000 | 62680.000 | 75 / 74 | 26577 / 3489 |
| intersect-toarray | set operators | Compiled | 2475.5 | 14936.9 | 2485.3 | 14973.5 | 6.02x | 2216.000 | 10640.000 | 75 / 75 | 30075 / 5036 |
| except-count | set operators | Compiled | 2420.6 | 14735.6 | 2426.8 | 14833.7 | 6.11x | 192.000 | 26320.000 | 75 / 74 | 31053 / 5023 |
| union-toarray | set operators | Compiled | 3898.9 | 26569.0 | 3917.1 | 26742.2 | 6.83x | 4216.000 | 62720.000 | 75 / 75 | 19089 / 2807 |
| join-toarray | join | Compiled | 20243.2 | 33955.1 | 20399.8 | 34122.0 | 1.67x | 56312.000 | 56536.000 | 75 / 75 | 3665 / 2196 |
| join-count | join | Compiled | 17697.7 | 28443.6 | 17896.6 | 28767.9 | 1.61x | 52288.000 | 52512.000 | 74 / 75 | 4187 / 2642 |
| groupby-select-key | group-by | Compiled | 4336.3 | 20396.8 | 4347.3 | 20466.5 | 4.71x | 6416.000 | 32176.000 | 75 / 74 | 17309 / 3665 |
| groupby-count | group-by | Compiled | 4038.4 | 18176.6 | 4058.0 | 18226.3 | 4.49x | 6000.000 | 31704.000 | 72 / 74 | 18568 / 4087 |
| todictionary | ToDictionary | Compiled | 5551.2 | 6556.5 | 5580.4 | 6639.2 | 1.19x | 22192.000 | 22192.000 | 74 / 73 | 13375 / 11302 |
| sum-selector | numeric terminals | Compiled | 278.2 | 4700.4 | 278.7 | 4709.2 | 16.90x | 0.000 | 32.000 | 75 / 75 | 268130 / 15845 |
| average-selector | numeric terminals | Compiled | 430.4 | 4956.5 | 430.9 | 4968.7 | 11.53x | 0.000 | 32.000 | 74 / 75 | 174372 / 15076 |
| max-selector | numeric terminals | Compiled | 934.6 | 5033.9 | 938.4 | 5041.5 | 5.37x | 0.000 | 32.000 | 75 / 75 | 79644 / 14920 |
| any-predicate | search terminals | Compiled | 49.5 | 347.5 | 49.5 | 347.8 | 7.02x | 0.000 | 0.000 | 76 / 75 | 1521451 / 216055 |
| first-predicate | search terminals | Compiled | 45.1 | 330.4 | 45.2 | 332.0 | 7.34x | 0.000 | 0.000 | 76 / 75 | 1679893 / 226342 |
| count-predicate | search terminals | Compiled | 108.2 | 1438.8 | 108.4 | 1441.3 | 13.29x | 0.000 | 0.000 | 74 / 75 | 687919 / 52030 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1046.6 | 276.1 | 1047.6 | 3.79x | 0.000 | 0.000 | 75 / 75 | 270987 / 71664 |
| append-sum | kept on the BCL | Compiled | 4697.9 | 9687.8 | 4706.8 | 9697.7 | 2.06x | 32.000 | 88.000 | 75 / 75 | 15909 / 7738 |
| union-sum | kept on the BCL | Compiled | 19654.1 | 26178.6 | 19801.6 | 26687.2 | 1.35x | 58688.000 | 58696.000 | 74 / 75 | 3754 / 2818 |
| sequenceequal | kept on the BCL | Compiled | 3.2 | 58.2 | 3.2 | 58.5 | 18.13x | 0.000 | 120.000 | 72 / 72 | 22511856 / 1223481 |
| tolookup-count | kept on the BCL | Compiled | 6617.7 | 10155.8 | 6643.1 | 10182.8 | 1.53x | 12992.000 | 13024.000 | 75 / 72 | 11321 / 7112 |
| chunk-count | kept on the BCL | Fallback | 1188.4 | 1182.9 | 1214.6 | 1224.9 | 1.01x | 6464.000 | 6464.000 | 71 / 72 | 58678 / 57946 |

## Change since the previous report

Previous report: commit d5dc3662abbfe2633f7c1ba2c96e098c954d8b90, run 48001873819 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.92x -> 8.85x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 12.71x -> 12.77x | 7.13x -> 6.97x | 0.000 -> 0.000 |
| select-captured-sum | 21.79x -> 21.77x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 9.41x -> 10.19x | 6.06x -> 6.04x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.34x -> 7.42x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.79x -> 28.93x | 25.40x -> 25.35x | 0.000 -> 0.000 |
| distinct-toarray | 7.98x -> 7.52x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.92x -> 6.02x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.35x -> 6.11x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.99x -> 6.83x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.65x -> 1.67x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.56x -> 1.61x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 4.80x -> 4.71x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 4.49x -> 4.49x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.22x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.92x -> 16.90x | 6.60x -> 6.60x | 0.000 -> 0.000 |
| average-selector | 11.54x -> 11.53x | 4.71x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.36x -> 5.37x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.02x -> 7.02x | 4.29x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.36x -> 7.34x | 4.74x -> 4.70x | 0.000 -> 0.000 |
| count-predicate | 13.29x -> 13.29x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.79x | 2.22x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.10x -> 2.06x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.34x -> 1.35x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 19.29x -> 18.13x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.48x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.99x -> 1.01x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.01x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1797 | 12520 | 6.97x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15650 | 94604 | 6.04x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19073 | 483486 | 25.35x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 85793 | 217990 | 2.54x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 6991 | 46127 | 6.60x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3503 | 4.70x |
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
