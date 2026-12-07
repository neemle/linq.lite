# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: c296f040ff022f9fbc36fe64583df5faaf006619
- run: 47927602031 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 22:02:17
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
| where-select-sum | filter/project/aggregate | Compiled | 1058.7 | 9552.4 | 1071.3 | 9569.8 | 8.93x | 0.000 | 144.000 | 74 / 75 | 69160 / 7850 |
| where-captured-count | filter/project/aggregate | Compiled | 659.2 | 1434.4 | 667.2 | 1436.3 | 2.15x | 0.000 | 0.000 | 75 / 75 | 111602 / 52195 |
| select-captured-sum | filter/project/aggregate | Compiled | 424.9 | 9188.3 | 425.6 | 9224.3 | 21.68x | 0.000 | 88.000 | 75 / 75 | 176735 / 8158 |
| where-select-toarray | filter/project/aggregate | Compiled | 1179.2 | 12118.9 | 1195.2 | 12168.7 | 10.18x | 2024.000 | 2168.000 | 54 / 75 | 44941 / 6137 |
| orderby-toarray | sort | Compiled | 22849.9 | 28868.1 | 23130.2 | 28997.0 | 1.25x | 8096.000 | 16288.000 | 72 / 73 | 3111 / 2545 |
| orderby-first | sort | Compiled | 793.8 | 23096.1 | 795.7 | 23234.4 | 29.20x | 0.000 | 12264.000 | 75 / 71 | 93814 / 3063 |
| distinct-toarray | set operators | Compiled | 6153.8 | 21846.9 | 6184.4 | 22071.3 | 3.57x | 21792.000 | 62680.000 | 73 / 71 | 11847 / 3194 |
| intersect-toarray | set operators | Compiled | 7824.3 | 15070.6 | 7859.6 | 15104.8 | 1.92x | 10512.000 | 10640.000 | 75 / 75 | 9482 / 4909 |
| except-count | set operators | Compiled | 10300.3 | 14927.8 | 10403.7 | 15022.5 | 1.44x | 26192.000 | 26320.000 | 75 / 75 | 7166 / 4990 |
| union-toarray | set operators | Compiled | 15438.2 | 26268.9 | 15475.3 | 26466.6 | 1.71x | 62688.000 | 62720.000 | 75 / 74 | 4816 / 2868 |
| join-toarray | join | Compiled | 19711.3 | 34049.6 | 19844.1 | 34163.6 | 1.72x | 56312.000 | 56536.000 | 75 / 75 | 3761 / 2183 |
| join-count | join | Compiled | 17823.4 | 28535.2 | 17917.6 | 28747.7 | 1.60x | 52288.000 | 52512.000 | 75 / 74 | 4206 / 2558 |
| groupby-select-key | group-by | Compiled | 12963.4 | 20446.6 | 13039.8 | 20603.4 | 1.58x | 32016.000 | 32176.000 | 75 / 71 | 5798 / 3689 |
| groupby-count | group-by | Compiled | 4115.3 | 18006.9 | 4126.8 | 18098.2 | 4.39x | 6000.000 | 31704.000 | 74 / 74 | 18003 / 4136 |
| todictionary | ToDictionary | Compiled | 5447.6 | 6568.3 | 5534.3 | 6583.8 | 1.19x | 22192.000 | 22192.000 | 75 / 74 | 13579 / 11162 |
| sum-selector | numeric terminals | Compiled | 278.9 | 4689.7 | 280.5 | 4713.1 | 16.80x | 0.000 | 32.000 | 76 / 75 | 267958 / 15919 |
| average-selector | numeric terminals | Compiled | 431.4 | 4945.4 | 432.9 | 4964.5 | 11.47x | 0.000 | 32.000 | 75 / 75 | 172149 / 15068 |
| max-selector | numeric terminals | Compiled | 924.8 | 5026.4 | 927.8 | 5028.9 | 5.42x | 0.000 | 32.000 | 75 / 75 | 80859 / 14909 |
| any-predicate | search terminals | Compiled | 97.3 | 346.2 | 98.3 | 346.5 | 3.52x | 0.000 | 0.000 | 75 / 75 | 759643 / 216859 |
| first-predicate | search terminals | Compiled | 75.8 | 328.7 | 76.0 | 332.3 | 4.37x | 0.000 | 0.000 | 75 / 75 | 988854 / 228847 |
| count-predicate | search terminals | Compiled | 653.4 | 1433.0 | 732.5 | 1437.5 | 1.96x | 0.000 | 0.000 | 74 / 75 | 101323 / 51872 |
| aggregate-seed | search terminals | Compiled | 276.5 | 1043.3 | 276.8 | 1046.9 | 3.78x | 0.000 | 0.000 | 75 / 75 | 270355 / 71396 |
| append-sum | kept on the BCL | Fallback | 9154.7 | 9661.1 | 9169.6 | 9666.6 | 1.05x | 88.000 | 88.000 | 75 / 75 | 8187 / 7751 |
| union-sum | kept on the BCL | Fallback | 23283.2 | 25780.1 | 23419.8 | 26110.6 | 1.11x | 58696.000 | 58696.000 | 74 / 72 | 3221 / 2768 |
| sequenceequal | kept on the BCL | Fallback | 57.0 | 59.4 | 57.2 | 59.9 | 1.05x | 120.000 | 120.000 | 74 / 76 | 1247136 / 1262906 |
| tolookup-count | kept on the BCL | Fallback | 10126.3 | 10096.2 | 10155.2 | 10156.7 | 1.00x | 13024.000 | 13024.000 | 75 / 72 | 7437 / 7085 |
| chunk-count | kept on the BCL | Fallback | 1279.1 | 1236.3 | 1286.7 | 1245.2 | 0.97x | 6464.000 | 6464.000 | 73 / 74 | 56955 / 60274 |

## Change since the previous report

Previous report: commit c416c4deb47f8fe5368dd98444c8ac21426c5d9e, run 47922342218 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.94x -> 8.93x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.16x -> 2.15x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.71x -> 21.68x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.26x -> 10.18x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.25x -> 1.25x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.11x -> 29.20x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.53x -> 3.57x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.91x -> 1.92x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.46x -> 1.44x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.91x -> 1.71x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.79x -> 1.72x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.66x -> 1.60x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.66x -> 1.58x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.49x -> 4.39x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.29x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.85x -> 16.80x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.48x -> 11.47x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.47x -> 5.42x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.55x -> 3.52x | 2.39x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.40x -> 4.37x | 2.33x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 1.96x -> 1.96x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.78x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 1.06x -> 1.05x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.09x -> 1.11x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.03x -> 1.05x | 1.01x -> 1.01x | 120.000 -> 120.000 |
| tolookup-count | 1.00x -> 1.00x | 1.00x -> 1.00x | 13024.000 -> 13024.000 |
| chunk-count | 0.92x -> 0.97x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.97x to 1.11x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.05x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.11x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.05x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.00x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.97x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15614 | 94604 | 6.06x |
| orderby-toarray | 332051 | 548126 | 1.65x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130100 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200263 | 297938 | 1.49x |
| join-toarray | 271362 | 389187 | 1.43x |
| join-count | 245605 | 370360 | 1.51x |
| groupby-select-key | 168118 | 217990 | 1.30x |
| groupby-count | 80624 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 96404 | 96404 | 1.00x |
| union-sum | 290235 | 290234 | 1.00x |
| sequenceequal | 656 | 661 | 1.01x |
| tolookup-count | 147087 | 147087 | 1.00x |
| chunk-count | 16002 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2037 instructions in 33 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query11 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__MoveNext | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__System_IDisposable_Dispose | 2 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__System_Collections_Generic_IEnumerator_V__get_Current | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
