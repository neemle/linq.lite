# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: df22cdf53d8d8408810ba0bb47dc7e5f162a1aed
- run: 47950229287 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 00:15:25
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: INTEL(R) XEON(R) PLATINUM 8573C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 890.8 | 10727.3 | 903.4 | 10747.0 | 11.90x | 0.000 | 144.000 | 73 / 75 | 81654 / 6977 |
| where-captured-count | filter/project/aggregate | Compiled | 798.6 | 1642.9 | 802.5 | 1682.2 | 2.10x | 0.000 | 0.000 | 74 / 74 | 94002 / 44043 |
| select-captured-sum | filter/project/aggregate | Compiled | 452.6 | 10313.6 | 454.3 | 10522.7 | 23.16x | 0.000 | 88.000 | 75 / 75 | 165833 / 7173 |
| where-select-toarray | filter/project/aggregate | Compiled | 1239.0 | 14217.4 | 1257.3 | 14313.9 | 11.38x | 2024.000 | 2168.000 | 47 / 75 | 37186 / 5260 |
| orderby-toarray | sort | Compiled | 21984.9 | 32740.6 | 22105.5 | 32945.0 | 1.49x | 8096.000 | 16288.000 | 73 / 74 | 3377 / 2255 |
| orderby-first | sort | Compiled | 1109.5 | 25904.6 | 1133.3 | 26146.0 | 23.07x | 0.000 | 12264.000 | 75 / 75 | 66415 / 2887 |
| distinct-toarray | set operators | Compiled | 5455.0 | 21794.8 | 5620.5 | 22901.9 | 4.07x | 21792.000 | 62680.000 | 65 / 73 | 11420 / 3165 |
| intersect-toarray | set operators | Compiled | 8214.0 | 16836.3 | 8462.6 | 17020.7 | 2.01x | 10512.000 | 10640.000 | 77 / 76 | 9161 / 4444 |
| except-count | set operators | Compiled | 9821.6 | 16732.3 | 10246.7 | 16848.6 | 1.64x | 26192.000 | 26320.000 | 73 / 76 | 6925 / 4449 |
| union-toarray | set operators | Compiled | 12808.8 | 28423.1 | 13593.5 | 28594.3 | 2.10x | 62688.000 | 62720.000 | 69 / 73 | 5141 / 2562 |
| join-toarray | join | Compiled | 20615.6 | 41586.6 | 21082.8 | 42066.0 | 2.00x | 56312.000 | 56536.000 | 75 / 78 | 3467 / 1844 |
| join-count | join | Compiled | 18885.8 | 34925.8 | 19332.4 | 35135.7 | 1.82x | 52288.000 | 52512.000 | 73 / 74 | 3709 / 2136 |
| groupby-select-key | group-by | Compiled | 13348.7 | 23343.7 | 13848.2 | 23502.7 | 1.70x | 32016.000 | 32176.000 | 78 / 75 | 5481 / 3199 |
| groupby-count | group-by | Compiled | 4236.4 | 20438.7 | 4256.7 | 20655.6 | 4.85x | 6000.000 | 31704.000 | 75 / 68 | 17536 / 3287 |
| todictionary | ToDictionary | Compiled | 4751.7 | 6314.5 | 4923.8 | 6679.6 | 1.36x | 22192.000 | 22192.000 | 65 / 71 | 12839 / 10697 |
| sum-selector | numeric terminals | Compiled | 303.3 | 5263.9 | 304.7 | 5337.9 | 17.52x | 0.000 | 32.000 | 75 / 73 | 247359 / 13974 |
| average-selector | numeric terminals | Compiled | 571.4 | 5636.0 | 573.4 | 5660.9 | 9.87x | 0.000 | 32.000 | 74 / 76 | 130746 / 13455 |
| max-selector | numeric terminals | Compiled | 922.5 | 5571.5 | 924.1 | 5643.1 | 6.11x | 0.000 | 32.000 | 75 / 75 | 81075 / 13677 |
| any-predicate | search terminals | Compiled | 112.2 | 374.1 | 112.6 | 375.2 | 3.33x | 0.000 | 0.000 | 75 / 74 | 671360 / 197012 |
| first-predicate | search terminals | Compiled | 92.4 | 360.6 | 93.2 | 362.6 | 3.89x | 0.000 | 0.000 | 77 / 76 | 821115 / 207993 |
| count-predicate | search terminals | Compiled | 832.5 | 1631.7 | 839.2 | 1655.9 | 1.97x | 0.000 | 0.000 | 75 / 74 | 89533 / 44973 |
| aggregate-seed | search terminals | Compiled | 299.2 | 1128.8 | 300.5 | 1131.5 | 3.76x | 0.000 | 0.000 | 74 / 74 | 247644 / 64860 |
| append-sum | kept on the BCL | Fallback | 10335.2 | 11727.2 | 10443.8 | 11811.1 | 1.13x | 88.000 | 88.000 | 74 / 73 | 7066 / 5738 |
| union-sum | kept on the BCL | Fallback | 22547.9 | 27043.3 | 23545.4 | 27335.2 | 1.16x | 58696.000 | 58696.000 | 69 / 73 | 2928 / 2546 |
| sequenceequal | kept on the BCL | Compiled | 3.7 | 70.9 | 4.1 | 71.5 | 17.37x | 0.000 | 120.000 | 63 / 76 | 15253715 / 1022110 |
| tolookup-count | kept on the BCL | Compiled | 7160.4 | 10984.2 | 7249.2 | 11029.1 | 1.52x | 12992.000 | 13024.000 | 73 / 71 | 10217 / 5997 |
| chunk-count | kept on the BCL | Fallback | 1034.5 | 1275.4 | 1074.2 | 1327.5 | 1.24x | 6464.000 | 6464.000 | 62 / 66 | 59343 / 47829 |

## Change since the previous report

Previous report: commit 51dcd96b63dc1832ee0b528fc7d75250961acbe7, run 47941591368 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.08x -> 11.90x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 3.06x -> 2.10x | 2.27x -> 2.26x | 0.000 -> 0.000 |
| select-captured-sum | 29.76x -> 23.16x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 14.37x -> 11.38x | 6.06x -> 6.04x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.35x -> 1.49x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 27.59x -> 23.07x | 25.39x -> 25.45x | 0.000 -> 0.000 |
| distinct-toarray | 2.89x -> 4.07x | 2.31x -> 2.30x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.10x -> 2.01x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.81x -> 1.64x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.16x -> 2.10x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.91x -> 2.00x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.97x -> 1.82x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.43x -> 1.70x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.36x -> 4.85x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.01x -> 1.36x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 15.74x -> 17.52x | 6.53x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 12.10x -> 9.87x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.64x -> 6.11x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 4.34x -> 3.33x | 2.35x -> 2.35x | 0.000 -> 0.000 |
| first-predicate | 5.77x -> 3.89x | 2.36x -> 2.35x | 0.000 -> 0.000 |
| count-predicate | 3.05x -> 1.97x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 4.82x -> 3.76x | 2.18x -> 2.22x | 0.000 -> 0.000 |
| append-sum | 0.95x -> 1.13x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.04x -> 1.16x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 22.72x -> 17.37x | 9.14x -> 24.09x | 0.000 -> 0.000 |
| tolookup-count | 1.24x -> 1.52x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.10x -> 1.24x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 3 rows kept on the BCL (identical framework code in both builds) differ by 1.13x to 1.24x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.13x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.16x, bytes 58696.000 against 58696.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.24x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83762 | 5.57x |
| where-captured-count | 5567 | 12594 | 2.26x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15656 | 94604 | 6.04x |
| orderby-toarray | 332030 | 548126 | 1.65x |
| orderby-first | 18999 | 483522 | 25.45x |
| distinct-toarray | 100776 | 232223 | 2.30x |
| intersect-toarray | 130103 | 185824 | 1.43x |
| except-count | 151979 | 208422 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271390 | 389187 | 1.43x |
| join-count | 245596 | 370397 | 1.51x |
| groupby-select-key | 168114 | 217953 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86484 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47102 | 4.69x |
| max-selector | 19008 | 55173 | 2.90x |
| any-predicate | 1671 | 3920 | 2.35x |
| first-predicate | 1518 | 3571 | 2.35x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 4989 | 11056 | 2.22x |
| append-sum | 96442 | 96404 | 1.00x |
| union-sum | 290193 | 290271 | 1.00x |
| sequenceequal | 26 | 624 | 24.09x |
| tolookup-count | 105960 | 147124 | 1.39x |
| chunk-count | 16021 | 15993 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2202 instructions in 37 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query13 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
