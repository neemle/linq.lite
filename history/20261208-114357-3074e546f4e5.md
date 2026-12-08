# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 3074e546f4e58e2db8096c20c0140a74f0001859
- run: 48049532878 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 11:43:57
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 7763 64-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1003.6 | 13961.7 | 1006.1 | 14025.0 | 13.94x | 0.000 | 144.000 | 75 / 75 | 74179 / 5372 |
| where-captured-count | filter/project/aggregate | Compiled | 164.2 | 1776.9 | 164.8 | 1780.1 | 10.80x | 0.000 | 0.000 | 75 / 75 | 455096 / 42234 |
| select-captured-sum | filter/project/aggregate | Compiled | 528.2 | 14105.6 | 555.2 | 14133.7 | 25.46x | 0.000 | 88.000 | 74 / 74 | 137940 / 5156 |
| where-select-toarray | filter/project/aggregate | Compiled | 1514.1 | 17076.8 | 1532.4 | 17130.1 | 11.18x | 2024.000 | 2168.000 | 71 / 74 | 46320 / 4312 |
| orderby-toarray | sort | Compiled | 5976.0 | 40537.7 | 6139.8 | 40723.2 | 6.63x | 4024.000 | 16288.000 | 76 / 75 | 12264 / 1830 |
| orderby-first | sort | Compiled | 1181.3 | 31939.1 | 1182.3 | 32237.2 | 27.27x | 0.000 | 12264.000 | 75 / 75 | 63759 / 2313 |
| distinct-toarray | set operators | Compiled | 4116.9 | 30750.2 | 4372.6 | 31678.1 | 7.24x | 4216.000 | 62680.000 | 69 / 75 | 17489 / 2360 |
| intersect-toarray | set operators | Compiled | 3413.3 | 22136.7 | 3421.1 | 22232.5 | 6.50x | 2216.000 | 10640.000 | 75 / 76 | 21964 / 3397 |
| except-count | set operators | Compiled | 3445.0 | 23294.8 | 3461.4 | 23412.0 | 6.76x | 192.000 | 26320.000 | 75 / 75 | 21725 / 3209 |
| union-toarray | set operators | Compiled | 5894.0 | 37976.5 | 5907.8 | 39035.5 | 6.61x | 4216.000 | 62720.000 | 75 / 73 | 12676 / 1875 |
| join-toarray | join | Compiled | 8919.3 | 48658.3 | 8950.1 | 48935.8 | 5.47x | 10168.000 | 56536.000 | 74 / 75 | 8307 / 1528 |
| join-count | join | Compiled | 6472.2 | 41713.7 | 6495.5 | 41978.4 | 6.46x | 6144.000 | 52512.000 | 75 / 74 | 11505 / 1779 |
| groupby-select-key | group-by | Compiled | 3473.0 | 25444.2 | 3493.7 | 25585.4 | 7.32x | 496.000 | 32176.000 | 75 / 74 | 21503 / 2923 |
| groupby-count | group-by | Compiled | 3266.3 | 22544.8 | 3280.1 | 22676.7 | 6.91x | 80.000 | 31704.000 | 74 / 75 | 22701 / 3301 |
| todictionary | ToDictionary | Compiled | 7119.0 | 8661.5 | 7255.1 | 8863.0 | 1.22x | 22192.000 | 22192.000 | 72 / 74 | 9942 / 8533 |
| sum-selector | numeric terminals | Compiled | 324.8 | 7365.6 | 325.7 | 7493.3 | 23.01x | 0.000 | 32.000 | 75 / 74 | 230457 / 9937 |
| average-selector | numeric terminals | Compiled | 564.7 | 7493.2 | 565.2 | 7817.5 | 13.83x | 0.000 | 32.000 | 75 / 78 | 133103 / 9985 |
| max-selector | numeric terminals | Compiled | 1343.3 | 7693.6 | 1344.2 | 7879.2 | 5.86x | 0.000 | 32.000 | 75 / 72 | 55754 / 9917 |
| any-predicate | search terminals | Compiled | 73.0 | 510.9 | 73.0 | 511.2 | 7.00x | 0.000 | 0.000 | 75 / 75 | 1027720 / 146824 |
| first-predicate | search terminals | Compiled | 45.2 | 472.3 | 45.2 | 473.1 | 10.47x | 0.000 | 0.000 | 75 / 75 | 1658243 / 158834 |
| count-predicate | search terminals | Compiled | 164.3 | 1771.6 | 164.5 | 2701.6 | 16.42x | 0.000 | 0.000 | 75 / 114 | 456643 / 42298 |
| aggregate-seed | search terminals | Compiled | 324.4 | 1561.3 | 324.9 | 1563.6 | 4.81x | 0.000 | 0.000 | 75 / 75 | 231459 / 47987 |
| append-sum | kept on the BCL | Compiled | 946.3 | 14994.8 | 955.4 | 15015.9 | 15.72x | 0.000 | 88.000 | 75 / 75 | 78939 / 4903 |
| union-sum | kept on the BCL | Compiled | 12556.3 | 37769.3 | 12719.5 | 37940.3 | 2.98x | 256.000 | 58696.000 | 75 / 71 | 5883 / 1762 |
| sequenceequal | kept on the BCL | Compiled | 5.3 | 83.0 | 5.3 | 83.3 | 15.76x | 0.000 | 120.000 | 71 / 75 | 14121728 / 865763 |
| tolookup-count | kept on the BCL | Compiled | 11908.5 | 15234.9 | 11971.0 | 15312.4 | 1.28x | 12992.000 | 13024.000 | 75 / 75 | 6254 / 4763 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1552.9 | 3.7 | 1643.2 | 440.18x | 0.000 | 6464.000 | 75 / 76 | 20040121 / 47349 |

## Change since the previous report

Previous report: commit acb5bb072096efce51da4537863081e3eb0b64d6, run 48043715474 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.99x -> 13.94x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.69x -> 10.80x | 6.95x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 31.51x -> 25.46x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 13.38x -> 11.18x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.55x -> 6.63x | 7.10x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.57x -> 27.27x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 6.41x -> 7.24x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.47x -> 6.50x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.84x -> 6.76x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.92x -> 6.61x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.55x -> 5.47x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.60x -> 6.46x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.12x -> 7.32x | 4.30x -> 4.29x | 496.000 -> 496.000 |
| groupby-count | 6.58x -> 6.91x | 4.22x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.00x -> 1.22x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 17.43x -> 23.01x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 12.68x -> 13.83x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.61x -> 5.86x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 10.40x -> 7.00x | 4.24x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 10.54x -> 10.47x | 4.73x -> 4.78x | 0.000 -> 0.000 |
| count-predicate | 10.66x -> 16.42x | 7.00x -> 7.02x | 0.000 -> 0.000 |
| aggregate-seed | 4.10x -> 4.81x | 2.20x -> 2.19x | 0.000 -> 0.000 |
| append-sum | 14.35x -> 15.72x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.20x -> 2.98x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.38x -> 15.76x | 11.33x -> 9.60x | 0.000 -> 0.000 |
| tolookup-count | 1.22x -> 1.28x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 323.02x -> 440.18x | 470.08x -> 470.08x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1799 | 12557 | 6.98x |
| select-captured-sum | 8028 | 85345 | 10.63x |
| where-select-toarray | 15632 | 94604 | 6.05x |
| orderby-toarray | 77284 | 548126 | 7.09x |
| orderby-first | 19041 | 483486 | 25.39x |
| distinct-toarray | 48944 | 232228 | 4.74x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208428 | 4.36x |
| union-toarray | 72477 | 297938 | 4.11x |
| join-toarray | 115792 | 389182 | 3.36x |
| join-count | 90268 | 370360 | 4.10x |
| groupby-select-key | 50758 | 217990 | 4.29x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7035 | 46127 | 6.56x |
| average-selector | 10047 | 47138 | 4.69x |
| max-selector | 19047 | 55141 | 2.89x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 748 | 3571 | 4.78x |
| count-predicate | 1790 | 12556 | 7.02x |
| aggregate-seed | 5024 | 11019 | 2.19x |
| append-sum | 16061 | 96404 | 6.00x |
| union-sum | 112931 | 290239 | 2.57x |
| sequenceequal | 68 | 656 | 9.60x |
| tolookup-count | 105948 | 147082 | 1.39x |
| chunk-count | 34 | 16030 | 470.08x |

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
