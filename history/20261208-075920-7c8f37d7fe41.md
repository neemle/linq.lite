# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 7c8f37d7fe41d4c5a765d0d66015ba977334aa0d
- run: 48010371260 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 07:59:19
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 9V45 96-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 626.3 | 7056.4 | 665.6 | 7390.0 | 11.10x | 0.000 | 144.000 | 76 / 69 | 113994 / 9240 |
| where-captured-count | filter/project/aggregate | Compiled | 101.4 | 1492.6 | 106.0 | 1532.3 | 14.46x | 0.000 | 0.000 | 77 / 75 | 736859 / 55659 |
| select-captured-sum | filter/project/aggregate | Compiled | 310.2 | 6851.0 | 313.0 | 7088.3 | 22.64x | 0.000 | 88.000 | 72 / 70 | 230726 / 10472 |
| where-select-toarray | filter/project/aggregate | Compiled | 622.1 | 9014.6 | 638.4 | 9399.6 | 14.72x | 2024.000 | 2168.000 | 72 / 74 | 114376 / 7909 |
| orderby-toarray | sort | Compiled | 2944.0 | 23199.7 | 3006.9 | 23835.8 | 7.93x | 4024.000 | 16288.000 | 75 / 72 | 24586 / 3023 |
| orderby-first | sort | Compiled | 659.3 | 17992.7 | 666.9 | 18427.0 | 27.63x | 0.000 | 12264.000 | 74 / 33 | 110874 / 4061 |
| distinct-toarray | set operators | Compiled | 1832.6 | 13102.8 | 1901.6 | 13390.6 | 7.04x | 4216.000 | 62680.000 | 72 / 75 | 35827 / 5737 |
| intersect-toarray | set operators | Compiled | 1913.8 | 11795.5 | 1977.6 | 12150.4 | 6.14x | 2216.000 | 10640.000 | 76 / 30 | 37091 / 2490 |
| except-count | set operators | Compiled | 1743.3 | 10130.5 | 1898.0 | 10391.7 | 5.48x | 192.000 | 26320.000 | 78 / 74 | 40844 / 7049 |
| union-toarray | set operators | Compiled | 2558.1 | 17526.5 | 2641.0 | 18018.8 | 6.82x | 4216.000 | 62720.000 | 74 / 71 | 26345 / 3959 |
| join-toarray | join | Compiled | 4137.4 | 24978.2 | 4184.3 | 25454.7 | 6.08x | 10168.000 | 56536.000 | 74 / 72 | 16757 / 2848 |
| join-count | join | Compiled | 3029.6 | 21580.8 | 3083.4 | 21991.0 | 7.13x | 6144.000 | 52512.000 | 73 / 75 | 23450 / 3394 |
| groupby-select-key | group-by | Compiled | 3086.4 | 16603.0 | 3140.7 | 17026.6 | 5.42x | 6416.000 | 32176.000 | 74 / 76 | 22388 / 4655 |
| groupby-count | group-by | Compiled | 2869.5 | 14930.9 | 2928.3 | 15235.5 | 5.20x | 6000.000 | 31704.000 | 75 / 73 | 24440 / 4801 |
| todictionary | ToDictionary | Compiled | 3113.9 | 4277.4 | 3173.5 | 4333.6 | 1.37x | 22192.000 | 22192.000 | 77 / 74 | 22787 / 16836 |
| sum-selector | numeric terminals | Compiled | 238.8 | 3663.6 | 247.0 | 3739.6 | 15.14x | 0.000 | 32.000 | 78 / 74 | 315462 / 19689 |
| average-selector | numeric terminals | Compiled | 291.1 | 3833.0 | 292.4 | 3967.2 | 13.57x | 0.000 | 32.000 | 73 / 75 | 248410 / 19022 |
| max-selector | numeric terminals | Compiled | 767.2 | 3865.1 | 774.2 | 4299.1 | 5.55x | 0.000 | 32.000 | 75 / 76 | 98844 / 17229 |
| any-predicate | search terminals | Compiled | 38.0 | 510.7 | 38.7 | 516.6 | 13.34x | 0.000 | 0.000 | 72 / 75 | 1869590 / 146554 |
| first-predicate | search terminals | Compiled | 19.3 | 311.9 | 21.3 | 314.1 | 14.74x | 0.000 | 0.000 | 73 / 75 | 3775749 / 240055 |
| count-predicate | search terminals | Compiled | 90.9 | 1187.0 | 92.1 | 1283.6 | 13.94x | 0.000 | 0.000 | 74 / 66 | 807763 / 51569 |
| aggregate-seed | search terminals | Compiled | 253.7 | 1357.7 | 254.3 | 1403.0 | 5.52x | 0.000 | 0.000 | 74 / 76 | 291625 / 55156 |
| append-sum | kept on the BCL | Compiled | 3125.7 | 6965.9 | 3298.4 | 7051.3 | 2.14x | 32.000 | 88.000 | 75 / 77 | 22846 / 10954 |
| union-sum | kept on the BCL | Compiled | 12909.8 | 15929.5 | 12965.7 | 16343.8 | 1.26x | 58688.000 | 58696.000 | 73 / 64 | 5732 / 4224 |
| sequenceequal | kept on the BCL | Compiled | 2.6 | 43.3 | 2.7 | 44.0 | 16.59x | 0.000 | 120.000 | 69 / 68 | 26937330 / 1537074 |
| tolookup-count | kept on the BCL | Compiled | 4841.5 | 8553.6 | 4914.9 | 8743.5 | 1.78x | 12992.000 | 13024.000 | 76 / 71 | 15456 / 8046 |
| chunk-count | kept on the BCL | Fallback | 807.3 | 752.6 | 842.9 | 768.6 | 0.91x | 6464.000 | 6464.000 | 75 / 76 | 88386 / 96276 |

## Change since the previous report

Previous report: commit ea6f12e2c9d4e364e12bbb72eef55183adaddbdc, run 48010208686 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.91x -> 11.10x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 12.76x -> 14.46x | 6.97x -> 7.00x | 0.000 -> 0.000 |
| select-captured-sum | 21.60x -> 22.64x | 10.62x -> 10.67x | 0.000 -> 0.000 |
| where-select-toarray | 10.17x -> 14.72x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.53x -> 7.93x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.15x -> 27.63x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 7.86x -> 7.04x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.09x -> 6.14x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.18x -> 5.48x | 4.36x -> 4.37x | 192.000 -> 192.000 |
| union-toarray | 6.77x -> 6.82x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.68x -> 6.08x | 1.43x -> 3.36x | 56312.000 -> 10168.000 |
| join-count | 1.59x -> 7.13x | 1.51x -> 4.10x | 52288.000 -> 6144.000 |
| groupby-select-key | 4.74x -> 5.42x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 4.49x -> 5.20x | 2.53x -> 2.54x | 6000.000 -> 6000.000 |
| todictionary | 1.22x -> 1.37x | 1.17x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.93x -> 15.14x | 6.56x -> 6.59x | 0.000 -> 0.000 |
| average-selector | 11.51x -> 13.57x | 4.69x -> 4.71x | 0.000 -> 0.000 |
| max-selector | 5.38x -> 5.55x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.06x -> 13.34x | 4.25x -> 4.28x | 0.000 -> 0.000 |
| first-predicate | 7.39x -> 14.74x | 4.69x -> 4.78x | 0.000 -> 0.000 |
| count-predicate | 13.34x -> 13.94x | 7.00x -> 7.02x | 0.000 -> 0.000 |
| aggregate-seed | 3.82x -> 5.52x | 2.20x -> 2.21x | 0.000 -> 0.000 |
| append-sum | 2.07x -> 2.14x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.32x -> 1.26x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 18.94x -> 16.59x | 10.44x -> 11.33x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.78x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.98x -> 0.91x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.91x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15028 | 83726 | 5.57x |
| where-captured-count | 1792 | 12552 | 7.00x |
| select-captured-sum | 8001 | 85377 | 10.67x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77320 | 548126 | 7.09x |
| orderby-first | 19041 | 483449 | 25.39x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185892 | 3.80x |
| except-count | 47734 | 208428 | 4.37x |
| union-toarray | 72482 | 297974 | 4.11x |
| join-toarray | 115793 | 389150 | 3.36x |
| join-count | 90272 | 370360 | 4.10x |
| groupby-select-key | 85756 | 217990 | 2.54x |
| groupby-count | 80584 | 204286 | 2.54x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 6996 | 46096 | 6.59x |
| average-selector | 10008 | 47138 | 4.71x |
| max-selector | 19040 | 55141 | 2.90x |
| any-predicate | 916 | 3920 | 4.28x |
| first-predicate | 740 | 3540 | 4.78x |
| count-predicate | 1795 | 12592 | 7.02x |
| aggregate-seed | 5026 | 11093 | 2.21x |
| append-sum | 46147 | 96368 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 58 | 661 | 11.33x |
| tolookup-count | 105960 | 147118 | 1.39x |
| chunk-count | 16026 | 16025 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2966 instructions in 40 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 189 |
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
