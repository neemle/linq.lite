# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 51dcd96b63dc1832ee0b528fc7d75250961acbe7
- run: 47941591368 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 23:21:10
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
| where-select-sum | filter/project/aggregate | Compiled | 881.1 | 12406.8 | 882.3 | 12422.4 | 14.08x | 0.000 | 144.000 | 75 / 75 | 84888 / 5745 |
| where-captured-count | filter/project/aggregate | Compiled | 488.9 | 1536.0 | 502.4 | 1537.3 | 3.06x | 0.000 | 0.000 | 74 / 75 | 147622 / 48837 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.3 | 13201.7 | 443.6 | 13203.9 | 29.76x | 0.000 | 88.000 | 75 / 75 | 169326 / 5680 |
| where-select-toarray | filter/project/aggregate | Compiled | 1018.9 | 14585.6 | 1037.3 | 14908.9 | 14.37x | 2024.000 | 2168.000 | 74 / 75 | 71307 / 5033 |
| orderby-toarray | sort | Compiled | 25127.7 | 33861.6 | 25223.0 | 33986.4 | 1.35x | 8096.000 | 16288.000 | 75 / 73 | 2972 / 2209 |
| orderby-first | sort | Compiled | 1005.5 | 27564.5 | 1006.2 | 27765.6 | 27.59x | 0.000 | 12264.000 | 72 / 75 | 74540 / 2715 |
| distinct-toarray | set operators | Compiled | 7269.0 | 21154.6 | 7419.1 | 21408.1 | 2.89x | 21792.000 | 62680.000 | 75 / 75 | 10275 / 3486 |
| intersect-toarray | set operators | Compiled | 8456.3 | 17902.2 | 8581.1 | 18039.9 | 2.10x | 10512.000 | 10640.000 | 75 / 73 | 8771 / 4034 |
| except-count | set operators | Compiled | 9414.8 | 16483.0 | 9643.0 | 17424.8 | 1.81x | 26192.000 | 26320.000 | 73 / 74 | 7776 / 4141 |
| union-toarray | set operators | Compiled | 12434.8 | 27279.8 | 12876.9 | 27856.4 | 2.16x | 62688.000 | 62720.000 | 77 / 74 | 6018 / 2673 |
| join-toarray | join | Compiled | 20322.2 | 38220.6 | 20790.7 | 39707.3 | 1.91x | 56312.000 | 56536.000 | 73 / 72 | 3514 / 1892 |
| join-count | join | Compiled | 17520.3 | 34564.3 | 17801.3 | 35057.7 | 1.97x | 52288.000 | 52512.000 | 74 / 71 | 4189 / 2032 |
| groupby-select-key | group-by | Compiled | 13964.4 | 20156.7 | 14179.0 | 20260.0 | 1.43x | 32016.000 | 32176.000 | 75 / 75 | 5231 / 3688 |
| groupby-count | group-by | Compiled | 4303.8 | 18741.2 | 4326.7 | 18859.0 | 4.36x | 6000.000 | 31704.000 | 74 / 73 | 17049 / 3988 |
| todictionary | ToDictionary | Compiled | 6746.1 | 6839.3 | 6846.1 | 6908.9 | 1.01x | 22192.000 | 22192.000 | 73 / 75 | 10824 / 10912 |
| sum-selector | numeric terminals | Compiled | 417.4 | 6568.8 | 417.7 | 6573.4 | 15.74x | 0.000 | 32.000 | 74 / 75 | 181157 / 11420 |
| average-selector | numeric terminals | Compiled | 520.2 | 6295.3 | 520.6 | 6300.1 | 12.10x | 0.000 | 32.000 | 75 / 75 | 143449 / 11875 |
| max-selector | numeric terminals | Compiled | 1215.8 | 6856.9 | 1217.6 | 6863.5 | 5.64x | 0.000 | 32.000 | 75 / 75 | 61568 / 10927 |
| any-predicate | search terminals | Compiled | 101.5 | 448.2 | 103.4 | 448.6 | 4.34x | 0.000 | 0.000 | 70 / 75 | 680539 / 166995 |
| first-predicate | search terminals | Compiled | 71.8 | 414.1 | 71.9 | 414.9 | 5.77x | 0.000 | 0.000 | 75 / 74 | 1039973 / 181007 |
| count-predicate | search terminals | Compiled | 492.8 | 1534.9 | 504.1 | 1535.5 | 3.05x | 0.000 | 0.000 | 74 / 75 | 146038 / 48788 |
| aggregate-seed | search terminals | Compiled | 283.6 | 1369.4 | 284.1 | 1370.5 | 4.82x | 0.000 | 0.000 | 75 / 75 | 264282 / 54780 |
| append-sum | kept on the BCL | Fallback | 15236.8 | 14523.2 | 15360.4 | 14537.5 | 0.95x | 88.000 | 88.000 | 76 / 72 | 4983 / 4953 |
| union-sum | kept on the BCL | Fallback | 23762.5 | 24995.4 | 24719.1 | 25660.7 | 1.04x | 58696.000 | 58696.000 | 70 / 76 | 2769 / 2956 |
| sequenceequal | kept on the BCL | Compiled | 3.3 | 74.3 | 3.3 | 75.3 | 22.72x | 0.000 | 120.000 | 76 / 73 | 23899168 / 987910 |
| tolookup-count | kept on the BCL | Compiled | 10378.9 | 12928.6 | 10486.5 | 12997.2 | 1.24x | 12992.000 | 13024.000 | 75 / 76 | 7115 / 5624 |
| chunk-count | kept on the BCL | Fallback | 1057.7 | 1153.1 | 1076.9 | 1179.9 | 1.10x | 6464.000 | 6464.000 | 75 / 70 | 69866 / 61314 |

## Change since the previous report

Previous report: commit 62246c06fd8f85effb6ecf1f07c258c18f91c0c5, run 47937576627 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.35x -> 14.08x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 3.06x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.79x -> 29.76x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.24x -> 14.37x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.43x -> 1.35x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.17x -> 27.59x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 3.61x -> 2.89x | 2.30x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.99x -> 2.10x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.49x -> 1.81x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.73x -> 2.16x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.82x -> 1.91x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.72x -> 1.97x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.59x -> 1.43x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.49x -> 4.36x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.19x -> 1.01x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.89x -> 15.74x | 6.56x -> 6.53x | 0.000 -> 0.000 |
| average-selector | 11.47x -> 12.10x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.47x -> 5.64x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 4.34x | 2.39x -> 2.35x | 0.000 -> 0.000 |
| first-predicate | 4.41x -> 5.77x | 2.39x -> 2.36x | 0.000 -> 0.000 |
| count-predicate | 1.95x -> 3.05x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 4.82x | 2.20x -> 2.18x | 0.000 -> 0.000 |
| append-sum | 1.06x -> 0.95x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.16x -> 1.04x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 19.55x -> 22.72x | 21.38x -> 9.14x | 0.000 -> 0.000 |
| tolookup-count | 1.54x -> 1.24x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.05x -> 1.10x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 3 rows kept on the BCL (identical framework code in both builds) differ by 0.95x to 1.10x; a compiled row inside that band is not distinguishable from the BCL by time.

- todictionary: compiled, speed-up 1.01x, bytes 22192.000 against 22192.000
- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.95x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.04x, bytes 58696.000 against 58696.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.10x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15028 | 83721 | 5.57x |
| where-captured-count | 5535 | 12562 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94609 | 6.06x |
| orderby-toarray | 332068 | 548126 | 1.65x |
| orderby-first | 19041 | 483486 | 25.39x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130108 | 185860 | 1.43x |
| except-count | 151979 | 208418 | 1.37x |
| union-toarray | 200250 | 297974 | 1.49x |
| join-toarray | 271353 | 389155 | 1.43x |
| join-count | 245602 | 370355 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80579 | 204250 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7060 | 46127 | 6.53x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55173 | 2.90x |
| any-predicate | 1671 | 3925 | 2.35x |
| first-predicate | 1514 | 3566 | 2.36x |
| count-predicate | 5524 | 12524 | 2.27x |
| aggregate-seed | 5063 | 11056 | 2.18x |
| append-sum | 96404 | 96404 | 1.00x |
| union-sum | 290262 | 290239 | 1.00x |
| sequenceequal | 68 | 624 | 9.14x |
| tolookup-count | 105965 | 147092 | 1.39x |
| chunk-count | 16016 | 16061 | 1.00x |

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
