# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 8d82eeafc3f1930dac7525b1bbd313309cb8b254
- run: 47977278502 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 03:42:48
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
| where-select-sum | filter/project/aggregate | Compiled | 880.5 | 12329.3 | 881.2 | 12341.1 | 14.00x | 0.000 | 144.000 | 75 / 75 | 84884 / 6169 |
| where-captured-count | filter/project/aggregate | Compiled | 496.6 | 1536.5 | 503.3 | 1539.3 | 3.06x | 0.000 | 0.000 | 75 / 75 | 148237 / 48677 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.4 | 13493.7 | 443.7 | 13760.7 | 31.02x | 0.000 | 88.000 | 75 / 75 | 168609 / 5559 |
| where-select-toarray | filter/project/aggregate | Compiled | 1024.0 | 14643.0 | 1099.9 | 14883.2 | 13.53x | 2024.000 | 2168.000 | 75 / 75 | 71061 / 5149 |
| orderby-toarray | sort | Compiled | 25112.5 | 33946.0 | 25278.3 | 34220.7 | 1.35x | 8096.000 | 16288.000 | 75 / 75 | 2977 / 2136 |
| orderby-first | sort | Compiled | 1005.1 | 27408.5 | 1005.5 | 27517.4 | 27.37x | 0.000 | 12264.000 | 74 / 74 | 74692 / 2680 |
| distinct-toarray | set operators | Compiled | 5897.4 | 19960.5 | 5949.0 | 20876.6 | 3.51x | 21792.000 | 62680.000 | 69 / 71 | 10957 / 3149 |
| intersect-toarray | set operators | Compiled | 8203.4 | 16942.3 | 8307.0 | 17226.7 | 2.07x | 10512.000 | 10640.000 | 75 / 72 | 8596 / 4166 |
| except-count | set operators | Compiled | 9338.6 | 16872.6 | 9434.7 | 17389.3 | 1.84x | 26192.000 | 26320.000 | 70 / 76 | 7016 / 4384 |
| union-toarray | set operators | Compiled | 12086.2 | 24950.4 | 12101.2 | 26185.5 | 2.16x | 62688.000 | 62720.000 | 75 / 68 | 5836 / 2685 |
| join-toarray | join | Compiled | 20417.0 | 37421.0 | 20421.9 | 37725.5 | 1.85x | 56312.000 | 56536.000 | 74 / 75 | 3352 / 1883 |
| join-count | join | Compiled | 17690.4 | 34441.6 | 17746.2 | 34584.0 | 1.95x | 52288.000 | 52512.000 | 74 / 72 | 4078 / 2092 |
| groupby-select-key | group-by | Compiled | 13926.8 | 19717.0 | 14000.6 | 19796.1 | 1.41x | 32016.000 | 32176.000 | 73 / 76 | 5288 / 3493 |
| groupby-count | group-by | Compiled | 4275.7 | 18091.9 | 4295.9 | 18152.9 | 4.23x | 6000.000 | 31704.000 | 62 / 73 | 16986 / 3673 |
| todictionary | ToDictionary | Compiled | 6319.6 | 6619.8 | 6363.4 | 6643.9 | 1.04x | 22192.000 | 22192.000 | 74 / 74 | 10995 / 10980 |
| sum-selector | numeric terminals | Compiled | 419.2 | 6576.6 | 419.6 | 6845.8 | 16.31x | 0.000 | 32.000 | 76 / 78 | 181292 / 11322 |
| average-selector | numeric terminals | Compiled | 520.8 | 6573.1 | 521.1 | 6579.2 | 12.63x | 0.000 | 32.000 | 74 / 74 | 143238 / 11310 |
| max-selector | numeric terminals | Compiled | 1216.6 | 6859.0 | 1217.7 | 6864.7 | 5.64x | 0.000 | 32.000 | 75 / 75 | 61579 / 10933 |
| any-predicate | search terminals | Compiled | 100.6 | 448.3 | 101.5 | 448.5 | 4.42x | 0.000 | 0.000 | 77 / 75 | 753752 / 167203 |
| first-predicate | search terminals | Compiled | 71.9 | 414.7 | 72.0 | 415.1 | 5.76x | 0.000 | 0.000 | 75 / 75 | 1035661 / 180517 |
| count-predicate | search terminals | Compiled | 494.4 | 1534.8 | 504.5 | 1537.1 | 3.05x | 0.000 | 0.000 | 75 / 75 | 150890 / 48823 |
| aggregate-seed | search terminals | Compiled | 283.7 | 1369.4 | 284.0 | 1370.7 | 4.83x | 0.000 | 0.000 | 75 / 75 | 262111 / 54677 |
| append-sum | kept on the BCL | Compiled | 6024.2 | 15093.3 | 6030.1 | 15351.8 | 2.55x | 32.000 | 88.000 | 75 / 76 | 12436 / 4952 |
| union-sum | kept on the BCL | Compiled | 16546.6 | 24010.8 | 16856.7 | 24091.6 | 1.43x | 58688.000 | 58696.000 | 74 / 74 | 4382 / 2833 |
| sequenceequal | kept on the BCL | Compiled | 4.1 | 71.7 | 4.1 | 72.3 | 17.64x | 0.000 | 120.000 | 94 / 74 | 22847447 / 968755 |
| tolookup-count | kept on the BCL | Compiled | 10233.1 | 12261.8 | 10314.4 | 12323.7 | 1.19x | 12992.000 | 13024.000 | 75 / 75 | 7266 / 5799 |
| chunk-count | kept on the BCL | Fallback | 1069.2 | 1120.0 | 1078.8 | 1149.7 | 1.07x | 6464.000 | 6464.000 | 73 / 70 | 67727 / 61056 |

## Change since the previous report

Previous report: commit b37f888e0f661b8d6809ab7d868e8466aadde6e0, run 47973554199 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.68x -> 14.00x | 5.57x -> 5.58x | 0.000 -> 0.000 |
| where-captured-count | 2.97x -> 3.06x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 25.45x -> 31.02x | 10.63x -> 10.64x | 0.000 -> 0.000 |
| where-select-toarray | 11.76x -> 13.53x | 6.05x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.36x -> 1.35x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 27.37x -> 27.37x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.65x -> 3.51x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.94x -> 2.07x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.57x -> 1.84x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.09x -> 2.16x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.80x -> 1.85x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.76x -> 1.95x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.45x -> 1.41x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.05x -> 4.23x | 2.53x -> 2.54x | 6000.000 -> 6000.000 |
| todictionary | 1.37x -> 1.04x | 1.17x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 22.10x -> 16.31x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.28x -> 12.63x | 4.70x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.86x -> 5.64x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 4.52x -> 4.42x | 2.40x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 5.24x -> 5.76x | 2.38x -> 2.39x | 0.000 -> 0.000 |
| count-predicate | 2.96x -> 3.05x | 2.29x -> 2.26x | 0.000 -> 0.000 |
| aggregate-seed | 4.81x -> 4.83x | 2.18x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.23x -> 2.55x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.37x -> 1.43x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 16.08x -> 17.64x | 9.86x -> 10.70x | 0.000 -> 0.000 |
| tolookup-count | 1.29x -> 1.19x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.98x -> 1.07x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.04x, bytes 22192.000 against 22192.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.07x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15001 | 83757 | 5.58x |
| where-captured-count | 5535 | 12552 | 2.27x |
| select-captured-sum | 8028 | 85387 | 10.64x |
| where-select-toarray | 15624 | 94609 | 6.06x |
| orderby-toarray | 332072 | 548089 | 1.65x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 100739 | 232228 | 2.31x |
| intersect-toarray | 130065 | 185829 | 1.43x |
| except-count | 151904 | 208418 | 1.37x |
| union-toarray | 200288 | 297938 | 1.49x |
| join-toarray | 271348 | 389187 | 1.43x |
| join-count | 245596 | 370328 | 1.51x |
| groupby-select-key | 168184 | 217985 | 1.30x |
| groupby-count | 80552 | 204255 | 2.54x |
| todictionary | 86522 | 101697 | 1.18x |
| sum-selector | 7028 | 46122 | 6.56x |
| average-selector | 10045 | 47133 | 4.69x |
| max-selector | 19040 | 55136 | 2.90x |
| any-predicate | 1643 | 3920 | 2.39x |
| first-predicate | 1481 | 3535 | 2.39x |
| count-predicate | 5561 | 12556 | 2.26x |
| aggregate-seed | 5021 | 11061 | 2.20x |
| append-sum | 46157 | 96441 | 2.09x |
| union-sum | 242452 | 290234 | 1.20x |
| sequenceequal | 58 | 624 | 10.70x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16016 | 16030 | 1.00x |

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
