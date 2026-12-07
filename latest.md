# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 7bf59c8962c864745fa16d21f18b13aaafb729e6
- run: 47894553945 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 18:57:16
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
| where-select-sum | filter/project/aggregate | Compiled | 1056.5 | 9534.9 | 1066.3 | 9541.0 | 8.95x | 0.000 | 144.000 | 74 / 75 | 69197 / 7888 |
| where-captured-count | filter/project/aggregate | Compiled | 655.4 | 1432.6 | 656.6 | 1434.5 | 2.18x | 0.000 | 0.000 | 73 / 75 | 111254 / 52181 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.0 | 9177.7 | 422.8 | 9182.2 | 21.72x | 0.000 | 88.000 | 74 / 75 | 177174 / 8159 |
| where-select-toarray | filter/project/aggregate | Compiled | 1168.3 | 12026.5 | 1178.3 | 12089.4 | 10.26x | 2024.000 | 2168.000 | 52 / 74 | 44064 / 6151 |
| orderby-toarray | sort | Compiled | 22825.7 | 28519.7 | 22990.0 | 28843.5 | 1.25x | 8096.000 | 16288.000 | 72 / 74 | 3118 / 2503 |
| orderby-first | sort | Compiled | 792.6 | 23059.4 | 793.8 | 23133.0 | 29.14x | 0.000 | 12264.000 | 74 / 75 | 94357 / 3223 |
| distinct-toarray | set operators | Compiled | 6113.9 | 21706.8 | 6119.3 | 21842.8 | 3.57x | 21792.000 | 62680.000 | 75 / 75 | 12176 / 3401 |
| intersect-toarray | set operators | Compiled | 7707.3 | 14967.1 | 7801.2 | 14972.8 | 1.92x | 10512.000 | 10640.000 | 75 / 75 | 9695 / 4934 |
| except-count | set operators | Compiled | 10121.4 | 14976.5 | 10326.2 | 15024.2 | 1.45x | 26192.000 | 26320.000 | 75 / 75 | 7308 / 4995 |
| union-toarray | set operators | Compiled | 14633.5 | 26255.6 | 14747.3 | 26468.7 | 1.79x | 62688.000 | 62720.000 | 73 / 75 | 4939 / 2766 |
| join-toarray | join | Compiled | 19250.8 | 33986.4 | 19362.2 | 34067.0 | 1.76x | 56312.000 | 56536.000 | 75 / 75 | 3929 / 2199 |
| join-count | join | Compiled | 17429.8 | 28491.4 | 17550.7 | 28588.2 | 1.63x | 52288.000 | 52512.000 | 74 / 75 | 4226 / 2619 |
| groupby-select-key | group-by | Compiled | 12715.6 | 20374.3 | 12812.1 | 20430.9 | 1.59x | 32016.000 | 32176.000 | 73 / 74 | 5683 / 3635 |
| groupby-count | group-by | Compiled | 4066.4 | 18087.7 | 4097.2 | 18129.2 | 4.42x | 6000.000 | 31704.000 | 75 / 74 | 18288 / 4078 |
| todictionary | ToDictionary | Compiled | 5454.7 | 6619.7 | 5500.1 | 6627.0 | 1.20x | 22192.000 | 22192.000 | 74 / 74 | 13442 / 11145 |
| sum-selector | numeric terminals | Compiled | 278.5 | 4705.8 | 278.9 | 4712.9 | 16.90x | 0.000 | 32.000 | 75 / 75 | 269979 / 15919 |
| average-selector | numeric terminals | Compiled | 430.7 | 4956.8 | 432.0 | 4966.0 | 11.50x | 0.000 | 32.000 | 75 / 75 | 173758 / 15066 |
| max-selector | numeric terminals | Compiled | 921.5 | 5034.6 | 922.8 | 5041.3 | 5.46x | 0.000 | 32.000 | 75 / 75 | 80757 / 14882 |
| any-predicate | search terminals | Compiled | 97.5 | 346.8 | 97.8 | 347.2 | 3.55x | 0.000 | 0.000 | 75 / 75 | 769207 / 216358 |
| first-predicate | search terminals | Compiled | 75.3 | 330.4 | 75.5 | 332.1 | 4.40x | 0.000 | 0.000 | 75 / 75 | 991552 / 226450 |
| count-predicate | search terminals | Compiled | 643.0 | 1436.7 | 732.6 | 1440.4 | 1.97x | 0.000 | 0.000 | 78 / 74 | 106632 / 49999 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1045.1 | 275.8 | 1046.6 | 3.80x | 0.000 | 0.000 | 75 / 75 | 271974 / 71782 |
| append-sum | kept on the BCL | Fallback | 9133.4 | 9677.6 | 9153.9 | 9691.8 | 1.06x | 88.000 | 88.000 | 75 / 75 | 8214 / 7731 |
| union-sum | kept on the BCL | Fallback | 22935.2 | 25295.9 | 23110.5 | 25804.8 | 1.12x | 58696.000 | 58696.000 | 74 / 73 | 3181 / 2826 |
| sequenceequal | kept on the BCL | Fallback | 55.3 | 58.0 | 55.7 | 58.3 | 1.05x | 120.000 | 120.000 | 75 / 74 | 1352619 / 1269216 |
| tolookup-count | kept on the BCL | Fallback | 10069.2 | 10098.1 | 10088.4 | 10144.8 | 1.01x | 13024.000 | 13024.000 | 74 / 75 | 7382 / 7408 |
| chunk-count | kept on the BCL | Fallback | 1228.9 | 1208.4 | 1245.3 | 1222.6 | 0.98x | 6464.000 | 6464.000 | 73 / 72 | 58673 / 60605 |

## Change since the previous report

Previous report: commit 7c34276a472fa048db8a4a254565ff82114f30dc, run 47877615663 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 4.41x -> 8.95x | 3.58x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | new row | - -> 2.27x | - -> 0.000 |
| select-captured-sum | new row | - -> 10.63x | - -> 0.000 |
| where-select-toarray | 4.63x -> 10.26x | 3.76x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.31x -> 1.25x | 1.62x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 13.69x -> 29.14x | 18.56x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.29x -> 3.57x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.95x -> 1.92x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.40x -> 1.45x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.61x -> 1.79x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.69x -> 1.76x | 1.36x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.55x -> 1.63x | 1.37x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.57x -> 1.59x | 1.26x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.35x -> 4.42x | 2.39x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.18x -> 1.20x | 1.00x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 4.25x -> 16.90x | 4.59x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 3.41x -> 11.50x | 3.61x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 3.04x -> 5.46x | 2.39x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 1.23x -> 3.55x | 1.00x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 1.02x -> 4.40x | 1.08x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 1.00x -> 1.97x | 1.00x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 1.25x -> 3.80x | 1.10x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 1.13x -> 1.06x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.04x -> 1.12x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.04x -> 1.05x | 1.01x -> 1.01x | 120.000 -> 120.000 |
| tolookup-count | 1.02x -> 1.01x | 1.00x -> 1.00x | 13024.000 -> 13024.000 |
| chunk-count | 0.98x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.98x to 1.12x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.06x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.12x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.05x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.01x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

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
| distinct-toarray | 100739 | 232225 | 2.31x |
| intersect-toarray | 130100 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200263 | 297938 | 1.49x |
| join-toarray | 271362 | 389187 | 1.43x |
| join-count | 245605 | 370360 | 1.51x |
| groupby-select-key | 168155 | 218026 | 1.30x |
| groupby-count | 80591 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 96404 | 96436 | 1.00x |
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
