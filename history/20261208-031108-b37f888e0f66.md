# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: b37f888e0f661b8d6809ab7d868e8466aadde6e0
- run: 47973554199 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 03:11:08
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
| where-select-sum | filter/project/aggregate | Compiled | 1001.4 | 13801.8 | 1010.4 | 13821.5 | 13.68x | 0.000 | 144.000 | 75 / 75 | 74487 / 5378 |
| where-captured-count | filter/project/aggregate | Compiled | 584.1 | 1775.5 | 599.4 | 1779.1 | 2.97x | 0.000 | 0.000 | 76 / 75 | 126287 / 42162 |
| select-captured-sum | filter/project/aggregate | Compiled | 554.6 | 14095.0 | 555.2 | 14128.1 | 25.45x | 0.000 | 88.000 | 75 / 74 | 135245 / 5264 |
| where-select-toarray | filter/project/aggregate | Compiled | 1448.1 | 17068.0 | 1456.3 | 17125.3 | 11.76x | 2024.000 | 2168.000 | 72 / 75 | 50967 / 4402 |
| orderby-toarray | sort | Compiled | 29129.2 | 40139.5 | 29521.0 | 40247.1 | 1.36x | 8096.000 | 16288.000 | 74 / 74 | 2555 / 1830 |
| orderby-first | sort | Compiled | 1170.2 | 31986.0 | 1172.9 | 32107.6 | 27.37x | 0.000 | 12264.000 | 74 / 75 | 63181 / 2329 |
| distinct-toarray | set operators | Compiled | 6743.4 | 25205.1 | 6926.8 | 25254.9 | 3.65x | 21792.000 | 62680.000 | 75 / 76 | 11012 / 2928 |
| intersect-toarray | set operators | Compiled | 10671.9 | 20712.2 | 10852.0 | 21065.7 | 1.94x | 10512.000 | 10640.000 | 76 / 72 | 6989 / 3479 |
| except-count | set operators | Compiled | 12323.2 | 19466.7 | 12455.3 | 19607.1 | 1.57x | 26192.000 | 26320.000 | 74 / 75 | 5920 / 3738 |
| union-toarray | set operators | Compiled | 15622.7 | 32290.7 | 15828.8 | 33049.1 | 2.09x | 62688.000 | 62720.000 | 75 / 75 | 4767 / 2224 |
| join-toarray | join | Compiled | 26200.2 | 47090.0 | 26351.5 | 47513.7 | 1.80x | 56312.000 | 56536.000 | 73 / 74 | 2766 / 1544 |
| join-count | join | Compiled | 23296.9 | 40974.6 | 23457.9 | 41286.8 | 1.76x | 52288.000 | 52512.000 | 71 / 74 | 3124 / 1776 |
| groupby-select-key | group-by | Compiled | 17173.1 | 24872.9 | 17470.7 | 25342.0 | 1.45x | 32016.000 | 32176.000 | 75 / 74 | 4321 / 2858 |
| groupby-count | group-by | Compiled | 5503.2 | 21873.3 | 5566.7 | 22528.1 | 4.05x | 6000.000 | 31704.000 | 74 / 72 | 13349 / 3144 |
| todictionary | ToDictionary | Compiled | 6065.6 | 8346.9 | 6138.9 | 8392.5 | 1.37x | 22192.000 | 22192.000 | 75 / 75 | 12254 / 8596 |
| sum-selector | numeric terminals | Compiled | 324.7 | 7174.1 | 325.2 | 7188.3 | 22.10x | 0.000 | 32.000 | 75 / 75 | 230409 / 10441 |
| average-selector | numeric terminals | Compiled | 564.8 | 7483.3 | 565.2 | 7508.2 | 13.28x | 0.000 | 32.000 | 75 / 75 | 133390 / 9585 |
| max-selector | numeric terminals | Compiled | 1344.3 | 7869.4 | 1345.4 | 7880.1 | 5.86x | 0.000 | 32.000 | 75 / 75 | 55458 / 9523 |
| any-predicate | search terminals | Compiled | 113.1 | 510.7 | 113.2 | 511.5 | 4.52x | 0.000 | 0.000 | 75 / 75 | 665036 / 146851 |
| first-predicate | search terminals | Compiled | 90.1 | 472.2 | 90.2 | 472.9 | 5.24x | 0.000 | 0.000 | 75 / 75 | 829902 / 158758 |
| count-predicate | search terminals | Compiled | 585.4 | 1769.5 | 599.7 | 1772.7 | 2.96x | 0.000 | 0.000 | 74 / 75 | 123107 / 42386 |
| aggregate-seed | search terminals | Compiled | 324.3 | 1560.5 | 324.8 | 1562.6 | 4.81x | 0.000 | 0.000 | 75 / 75 | 230130 / 47966 |
| append-sum | kept on the BCL | Compiled | 6862.9 | 14989.6 | 6878.5 | 15313.5 | 2.23x | 32.000 | 88.000 | 75 / 77 | 10856 / 5002 |
| union-sum | kept on the BCL | Compiled | 22021.2 | 30135.4 | 22185.5 | 30422.8 | 1.37x | 58688.000 | 58696.000 | 74 / 76 | 3384 / 2489 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 79.4 | 5.0 | 80.0 | 16.08x | 0.000 | 120.000 | 75 / 72 | 15018562 / 902438 |
| tolookup-count | kept on the BCL | Compiled | 11534.6 | 14780.8 | 11625.6 | 15001.1 | 1.29x | 12992.000 | 13024.000 | 76 / 75 | 6502 / 5010 |
| chunk-count | kept on the BCL | Fallback | 1453.5 | 1463.3 | 1498.7 | 1475.7 | 0.98x | 6464.000 | 6464.000 | 75 / 70 | 51122 / 51699 |

## Change since the previous report

Previous report: commit c6cdce1db399b412aa64b7f150382d10a4f9d87c, run 47971239641 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.31x -> 13.68x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.97x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.74x -> 25.45x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.27x -> 11.76x | 6.06x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.42x -> 1.36x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.13x -> 27.37x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.57x -> 3.65x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.94x -> 1.94x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.50x -> 1.57x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.70x -> 2.09x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.69x -> 1.80x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.59x -> 1.76x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.55x -> 1.45x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.43x -> 4.05x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.20x -> 1.37x | 1.18x -> 1.17x | 22192.000 -> 22192.000 |
| sum-selector | 16.90x -> 22.10x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.50x -> 13.28x | 4.69x -> 4.70x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.86x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.57x -> 4.52x | 2.39x -> 2.40x | 0.000 -> 0.000 |
| first-predicate | 4.39x -> 5.24x | 2.33x -> 2.38x | 0.000 -> 0.000 |
| count-predicate | 1.96x -> 2.96x | 2.27x -> 2.29x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 4.81x | 2.20x -> 2.18x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.23x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.32x -> 1.37x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 18.76x -> 16.08x | 10.44x -> 9.86x | 0.000 -> 0.000 |
| tolookup-count | 1.52x -> 1.29x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.03x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83762 | 5.57x |
| where-captured-count | 5530 | 12552 | 2.27x |
| select-captured-sum | 8038 | 85418 | 10.63x |
| where-select-toarray | 15619 | 94567 | 6.05x |
| orderby-toarray | 332068 | 548121 | 1.65x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100702 | 232186 | 2.31x |
| intersect-toarray | 130103 | 185865 | 1.43x |
| except-count | 151942 | 208418 | 1.37x |
| union-toarray | 200256 | 297933 | 1.49x |
| join-toarray | 271358 | 389150 | 1.43x |
| join-count | 245596 | 370324 | 1.51x |
| groupby-select-key | 168147 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86559 | 101665 | 1.17x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47175 | 4.70x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1633 | 3920 | 2.40x |
| first-predicate | 1486 | 3535 | 2.38x |
| count-predicate | 5491 | 12556 | 2.29x |
| aggregate-seed | 5063 | 11056 | 2.18x |
| append-sum | 46190 | 96404 | 2.09x |
| union-sum | 242495 | 290271 | 1.20x |
| sequenceequal | 63 | 624 | 9.86x |
| tolookup-count | 105960 | 147055 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2520 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 222 |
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
