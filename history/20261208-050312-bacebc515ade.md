# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: bacebc515adecc1e22159c247aebcb525b602ce2
- run: 47989168914 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 05:03:12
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
| where-select-sum | filter/project/aggregate | Compiled | 1099.0 | 9533.9 | 1102.1 | 9543.1 | 8.66x | 0.000 | 144.000 | 75 / 75 | 68193 / 7852 |
| where-captured-count | filter/project/aggregate | Compiled | 113.3 | 1433.7 | 113.5 | 1435.6 | 12.65x | 0.000 | 0.000 | 76 / 75 | 669698 / 52297 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.2 | 9190.3 | 422.5 | 9196.8 | 21.77x | 0.000 | 88.000 | 75 / 75 | 177394 / 8143 |
| where-select-toarray | filter/project/aggregate | Compiled | 1156.0 | 12030.4 | 1166.4 | 12068.0 | 10.35x | 2024.000 | 2168.000 | 53 / 75 | 45795 / 6180 |
| orderby-toarray | sort | Compiled | 3896.0 | 28997.5 | 3903.2 | 29188.4 | 7.48x | 4024.000 | 16288.000 | 73 / 73 | 18739 / 2511 |
| orderby-first | sort | Compiled | 790.6 | 23035.0 | 791.3 | 23091.0 | 29.18x | 0.000 | 12264.000 | 75 / 75 | 94458 / 3237 |
| distinct-toarray | set operators | Compiled | 2803.7 | 21712.6 | 2810.5 | 21936.6 | 7.81x | 4216.000 | 62680.000 | 74 / 75 | 26464 / 3404 |
| intersect-toarray | set operators | Compiled | 2495.0 | 14946.2 | 2501.0 | 15002.5 | 6.00x | 2216.000 | 10640.000 | 75 / 75 | 29774 / 4934 |
| except-count | set operators | Compiled | 2300.6 | 14911.2 | 2305.5 | 14948.6 | 6.48x | 192.000 | 26320.000 | 74 / 75 | 32210 / 4993 |
| union-toarray | set operators | Compiled | 3893.3 | 26255.7 | 3910.5 | 26465.3 | 6.77x | 4216.000 | 62720.000 | 75 / 75 | 19250 / 2831 |
| join-toarray | join | Compiled | 19692.3 | 33798.9 | 19829.3 | 33927.4 | 1.71x | 56312.000 | 56536.000 | 75 / 74 | 3773 / 2171 |
| join-count | join | Compiled | 17476.6 | 28331.9 | 17568.8 | 28442.0 | 1.62x | 52288.000 | 52512.000 | 75 / 75 | 4249 / 2644 |
| groupby-select-key | group-by | Compiled | 12988.3 | 20136.6 | 13081.5 | 20247.1 | 1.55x | 32016.000 | 32176.000 | 73 / 75 | 5769 / 3703 |
| groupby-count | group-by | Compiled | 4104.5 | 17999.8 | 4130.4 | 18086.2 | 4.38x | 6000.000 | 31704.000 | 75 / 75 | 18121 / 4155 |
| todictionary | ToDictionary | Compiled | 5483.9 | 6387.6 | 5528.6 | 6457.6 | 1.17x | 22192.000 | 22192.000 | 74 / 74 | 13302 / 11409 |
| sum-selector | numeric terminals | Compiled | 278.0 | 4698.6 | 278.3 | 4706.2 | 16.91x | 0.000 | 32.000 | 75 / 75 | 268759 / 15881 |
| average-selector | numeric terminals | Compiled | 429.2 | 4958.8 | 429.8 | 4964.7 | 11.55x | 0.000 | 32.000 | 75 / 75 | 174708 / 15098 |
| max-selector | numeric terminals | Compiled | 932.7 | 5033.0 | 934.7 | 5042.1 | 5.39x | 0.000 | 32.000 | 75 / 75 | 80493 / 14882 |
| any-predicate | search terminals | Compiled | 49.4 | 346.9 | 49.5 | 347.1 | 7.02x | 0.000 | 0.000 | 75 / 75 | 1515090 / 216413 |
| first-predicate | search terminals | Compiled | 44.9 | 329.7 | 45.1 | 331.7 | 7.36x | 0.000 | 0.000 | 76 / 75 | 1677900 / 225412 |
| count-predicate | search terminals | Compiled | 108.1 | 1436.9 | 108.2 | 1439.5 | 13.31x | 0.000 | 0.000 | 75 / 75 | 689528 / 52014 |
| aggregate-seed | search terminals | Compiled | 275.5 | 1046.0 | 275.9 | 1047.1 | 3.80x | 0.000 | 0.000 | 75 / 75 | 271865 / 71576 |
| append-sum | kept on the BCL | Compiled | 4430.5 | 9677.6 | 4435.9 | 9689.8 | 2.18x | 32.000 | 88.000 | 74 / 75 | 16781 / 7742 |
| union-sum | kept on the BCL | Compiled | 18497.8 | 25316.2 | 18656.2 | 26294.0 | 1.41x | 58688.000 | 58696.000 | 72 / 75 | 3876 / 2848 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 58.2 | 3.0 | 58.9 | 19.67x | 0.000 | 120.000 | 74 / 74 | 24228659 / 1265862 |
| tolookup-count | kept on the BCL | Compiled | 6606.9 | 10100.7 | 6617.9 | 10129.9 | 1.53x | 12992.000 | 13024.000 | 75 / 75 | 11295 / 7394 |
| chunk-count | kept on the BCL | Fallback | 1199.5 | 1193.5 | 1219.6 | 1213.0 | 0.99x | 6464.000 | 6464.000 | 74 / 73 | 60960 / 61047 |

## Change since the previous report

Previous report: commit c9b76abc81b9a77ce13b63d682e7b0c7db835bd5, run 47986353501 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.32x -> 8.66x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.16x -> 12.65x | 2.27x -> 6.87x | 0.000 -> 0.000 |
| select-captured-sum | 21.76x -> 21.77x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.56x -> 10.35x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.62x -> 7.48x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 28.74x -> 29.18x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.21x -> 7.81x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.97x -> 6.00x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.89x -> 6.48x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.46x -> 6.77x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.76x -> 1.71x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.62x -> 1.62x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.60x -> 1.55x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.36x -> 4.38x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.28x -> 1.17x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.89x -> 16.91x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.50x -> 11.55x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.39x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 7.02x | 2.39x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 4.36x -> 7.36x | 2.33x -> 4.69x | 0.000 -> 0.000 |
| count-predicate | 2.22x -> 13.31x | 2.27x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.18x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.33x -> 1.41x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 17.52x -> 19.67x | 9.86x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.55x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.96x -> 0.99x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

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
| where-captured-count | 1828 | 12557 | 6.87x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389184 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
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
| chunk-count | 16021 | 16066 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2959 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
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
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
