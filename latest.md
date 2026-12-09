# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: f940625697692b9d43d87ec2580d77fa1e3d5a60
- run: 48227770567 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-09 04:37:03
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
| where-select-sum | filter/project/aggregate | Compiled | 1054.0 | 13057.6 | 1056.8 | 13090.9 | 12.39x | 0.000 | 144.000 | 64 / 75 | 60529 / 5740 |
| where-captured-count | filter/project/aggregate | Compiled | 164.2 | 1775.9 | 164.6 | 1779.2 | 10.81x | 0.000 | 0.000 | 75 / 72 | 456887 / 42252 |
| select-captured-sum | filter/project/aggregate | Compiled | 650.0 | 13472.5 | 651.0 | 13490.8 | 20.72x | 0.000 | 88.000 | 73 / 75 | 111650 / 5552 |
| where-select-toarray | filter/project/aggregate | Compiled | 1459.6 | 15832.5 | 1495.9 | 15993.7 | 10.69x | 2024.000 | 2168.000 | 73 / 75 | 48816 / 4631 |
| orderby-toarray | sort | Compiled | 5738.4 | 39931.4 | 5763.4 | 40002.1 | 6.94x | 4024.000 | 16288.000 | 74 / 75 | 12917 / 1844 |
| orderby-first | sort | Compiled | 1180.2 | 31752.1 | 1181.6 | 31957.7 | 27.05x | 0.000 | 12264.000 | 75 / 74 | 63796 / 2291 |
| distinct-toarray | set operators | Compiled | 3934.9 | 24889.1 | 4015.8 | 25049.5 | 6.24x | 4216.000 | 62680.000 | 76 / 71 | 19244 / 2827 |
| intersect-toarray | set operators | Compiled | 3338.4 | 19700.3 | 3361.4 | 20320.3 | 6.05x | 2216.000 | 10640.000 | 75 / 77 | 22141 / 3835 |
| except-count | set operators | Compiled | 3450.2 | 18012.5 | 3455.9 | 18051.6 | 5.22x | 192.000 | 26320.000 | 75 / 71 | 21693 / 4144 |
| union-toarray | set operators | Compiled | 5702.5 | 31854.7 | 5728.7 | 32193.8 | 5.62x | 4216.000 | 62720.000 | 72 / 74 | 12649 / 2306 |
| join-toarray | join | Compiled | 8578.3 | 46341.9 | 8666.4 | 46919.3 | 5.41x | 10168.000 | 56536.000 | 76 / 75 | 8708 / 1610 |
| join-count | join | Compiled | 6281.6 | 39524.1 | 6345.9 | 39717.0 | 6.26x | 6144.000 | 52512.000 | 72 / 75 | 11380 / 1910 |
| groupby-select-key | group-by | Compiled | 3532.7 | 24637.4 | 3538.2 | 25136.4 | 7.10x | 496.000 | 32176.000 | 75 / 75 | 21232 / 3095 |
| groupby-count | group-by | Compiled | 3249.3 | 21444.6 | 3267.1 | 21785.7 | 6.67x | 80.000 | 31704.000 | 75 / 74 | 22980 / 3427 |
| todictionary | ToDictionary | Compiled | 6429.4 | 8339.3 | 6453.5 | 8383.6 | 1.30x | 22192.000 | 22192.000 | 75 / 75 | 11621 / 8962 |
| sum-selector | numeric terminals | Compiled | 507.2 | 6861.7 | 507.7 | 6881.8 | 13.55x | 0.000 | 32.000 | 75 / 77 | 148111 / 11399 |
| average-selector | numeric terminals | Compiled | 940.9 | 6860.9 | 943.3 | 6878.3 | 7.29x | 0.000 | 32.000 | 75 / 75 | 79646 / 10914 |
| max-selector | numeric terminals | Compiled | 1440.4 | 6937.5 | 1441.9 | 6948.5 | 4.82x | 0.000 | 32.000 | 75 / 75 | 51683 / 10788 |
| any-predicate | search terminals | Compiled | 76.4 | 510.5 | 76.5 | 510.8 | 6.68x | 0.000 | 0.000 | 76 / 75 | 992383 / 146946 |
| first-predicate | search terminals | Compiled | 44.8 | 471.9 | 44.9 | 472.7 | 10.53x | 0.000 | 0.000 | 72 / 75 | 1594666 / 158091 |
| count-predicate | search terminals | Compiled | 88.0 | 1770.5 | 88.2 | 1772.1 | 20.09x | 0.000 | 0.000 | 75 / 75 | 852031 / 42370 |
| aggregate-seed | search terminals | Compiled | 508.8 | 1560.9 | 509.7 | 1563.0 | 3.07x | 0.000 | 0.000 | 76 / 75 | 148745 / 48008 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1659.4 | 17943.7 | 1661.1 | 17972.3 | 10.82x | 0.000 | 408.000 | 75 / 75 | 45490 / 4163 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 2553.5 | 2552.5 | 2558.1 | 2558.2 | 1.00x | 0.000 | 0.000 | 75 / 75 | 29433 / 29318 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7826.9 | 7827.9 | 7850.2 | 7856.0 | 1.00x | 32.000 | 32.000 | 75 / 75 | 9520 / 9536 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1651.9 | 1657.3 | 1659.8 | 1660.1 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45225 / 44904 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1651.3 | 1657.3 | 1658.7 | 1661.4 | 1.00x | 0.000 | 0.000 | 75 / 75 | 44963 / 45100 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3826.6 | 17738.6 | 3830.1 | 17784.8 | 4.64x | 0.000 | 408.000 | 74 / 75 | 19316 / 4209 |
| append-sum | kept on the BCL | Compiled | 323.9 | 14994.0 | 324.9 | 15031.9 | 46.26x | 0.000 | 88.000 | 75 / 75 | 230996 / 4711 |
| union-sum | kept on the BCL | Compiled | 12098.9 | 30630.6 | 12315.4 | 30807.2 | 2.50x | 256.000 | 58696.000 | 76 / 75 | 5978 / 2322 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 78.0 | 5.0 | 78.1 | 15.69x | 0.000 | 120.000 | 75 / 75 | 15073471 / 923206 |
| tolookup-count | kept on the BCL | Compiled | 11543.1 | 28389.9 | 11573.6 | 28811.6 | 2.49x | 12992.000 | 13024.000 | 74 / 74 | 6459 / 2529 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1367.1 | 3.7 | 1373.4 | 368.12x | 0.000 | 6464.000 | 75 / 72 | 20115858 / 52454 |

## Change since the previous report

Previous report: commit 5a00b69a87370269ff4492f2fa8b2e89f493eacb, run 48201702626 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 7.69x -> 12.39x | 4.64x -> 4.65x | 0.000 -> 0.000 |
| where-captured-count | 12.67x -> 10.81x | 6.99x -> 6.95x | 0.000 -> 0.000 |
| select-captured-sum | 13.52x -> 20.72x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 9.78x -> 10.69x | 6.05x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.60x -> 6.94x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 28.81x -> 27.05x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 7.18x -> 6.24x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.71x -> 6.05x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.58x -> 5.22x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.16x -> 5.62x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.76x -> 5.41x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.95x -> 6.26x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.86x -> 7.10x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.32x -> 6.67x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.18x -> 1.30x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 8.98x -> 13.55x | 5.11x -> 5.08x | 0.000 -> 0.000 |
| average-selector | 7.38x -> 7.29x | 3.36x -> 3.35x | 0.000 -> 0.000 |
| max-selector | 4.21x -> 4.82x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.98x -> 6.68x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.41x -> 10.53x | 4.74x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 13.69x -> 20.09x | 7.00x -> 6.87x | 0.000 -> 0.000 |
| aggregate-seed | 2.35x -> 3.07x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| append-prepend-count | 1.96x -> 10.82x | 1.76x -> 5.51x | 32.000 -> 0.000 |
| shape-old-emission | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.95x -> 1.00x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | new row | - -> 3.54x | - -> 0.000 |
| append-sum | 2.07x -> 46.26x | 2.09x -> 15.98x | 32.000 -> 0.000 |
| union-sum | 2.89x -> 2.50x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 18.56x -> 15.69x | 11.03x -> 11.67x | 0.000 -> 0.000 |
| tolookup-count | 1.41x -> 2.49x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 437.48x -> 368.12x | 477.83x -> 479.91x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 1.00x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 17996 | 83743 | 4.65x |
| where-captured-count | 1802 | 12526 | 6.95x |
| select-captured-sum | 10033 | 85378 | 8.51x |
| where-select-toarray | 15622 | 94613 | 6.06x |
| orderby-toarray | 77407 | 548124 | 7.08x |
| orderby-first | 19041 | 483486 | 25.39x |
| distinct-toarray | 48896 | 232216 | 4.75x |
| intersect-toarray | 48876 | 185860 | 3.80x |
| except-count | 47752 | 208388 | 4.36x |
| union-toarray | 72485 | 297929 | 4.11x |
| join-toarray | 115756 | 389189 | 3.36x |
| join-count | 90096 | 370358 | 4.11x |
| groupby-select-key | 50726 | 218196 | 4.30x |
| groupby-count | 48506 | 204257 | 4.21x |
| todictionary | 89564 | 101661 | 1.14x |
| sum-selector | 9066 | 46093 | 5.08x |
| average-selector | 14080 | 47141 | 3.35x |
| max-selector | 21056 | 55134 | 2.62x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3537 | 4.74x |
| count-predicate | 1827 | 12556 | 6.87x |
| aggregate-seed | 7026 | 11022 | 1.57x |
| append-prepend-count | 21843 | 120379 | 5.51x |
| shape-old-emission | 32862 | 32862 | 1.00x |
| shape-state-machine | 68237 | 68234 | 1.00x |
| shape-inline-duplicate | 21799 | 21836 | 1.00x |
| shape-local-function | 21800 | 21839 | 1.00x |
| append-prepend-captured | 42267 | 149438 | 3.54x |
| append-sum | 6033 | 96409 | 15.98x |
| union-sum | 112930 | 290286 | 2.57x |
| sequenceequal | 60 | 697 | 11.67x |
| tolookup-count | 105954 | 147051 | 1.39x |
| chunk-count | 34 | 16241 | 479.91x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3417 instructions in 43 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7321 instructions in 183 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query24 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 195 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 113 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query27 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query28 | 37 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 22 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 9 of 33 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query28` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query27` | 1793 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass1_0___Workload...` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query25`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14928 | 375 | 11.0 | 0.0 | 0.0 | 3631 | 511 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d2e1 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6dc0 to 0x40cb1aa, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533312 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query23` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query22`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47305 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query21`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48118 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47734 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8100 to 0x40e3233, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70862 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f80 to 0x40c87aa, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query17`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8100 to 0x40e53a8, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query16` | 50445 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8100 to 0x40ebe1c, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8100 to 0x40eb0c7, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f80 to 0x40ca0ba, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8100 to 0x40e521d, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 9026 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63160 to 0x40e4f9d, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query12` | 14040 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63160 to 0x40e54b1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 21053 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63160 to 0x40e4c5f, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_55` | 3913 | 95 | 322 | 322 | 0.0 | 647 | 0.0 | 10.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 741 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_56` | 3531 | 106 | 248 | 248 | 0.0 | 499 | 0.0 | 10.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_57` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 7022 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_58` | 11052 | 79 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 9.0 | 7.0 | 0.0 |
| append-prepend-count | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 21802 | 113 | 0.0 | 0.0 | 0.0 | 2641 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-prepend-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e302c, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| shape-old-emission | library | `LinqLiteDemo_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-old-emission | plain | `LinqLiteDemoBaseline_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-state-machine | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fe0 to 0x40c826c, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| shape-state-machine | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63160 to 0x40c873c, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| shape-inline-duplicate | library | `LinqLiteDemo_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-inline-duplicate | plain | `LinqLiteDemoBaseline_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | library | `LinqLiteDemo_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | plain | `LinqLiteDemoBaseline_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | library | `LinqLiteDemo_LinqLiteGenerated__Query5` | 42266 | 195 | 0.0 | 0.0 | 0.0 | 3005 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e55c1, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| append-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query4` | 6028 | 25 | 0.0 | 0.0 | 0.0 | 2003 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fe0 to 0x40c826c, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8100 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__30`, `LinqLiteDemo_Program__Main` | 60.0 | 495 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63160 to 0x40e3c25, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f80 to 0x40e13e0, code of the binary 0x4000 to 0xe92a7) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x8100 to 0x40e4b6c, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__32` | 35.0 | 474 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 67.0 | 7.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8100 to 0x40eb09d, code of the binary 0x4000 to 0xece97) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d2e1 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6dc0 to 0x40cb1aa, code of the binary 0x4000 to 0xe92a7) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8100 to 0x40e3233, code of the binary 0x4000 to 0xece97) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8100 to 0x40ea7d1, code of the binary 0x4000 to 0xece97) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f80 to 0x40c87aa, code of the binary 0x4000 to 0xe92a7) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8100 to 0x40e53a8, code of the binary 0x4000 to 0xece97) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8100 to 0x40ebe1c, code of the binary 0x4000 to 0xece97) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8100 to 0x40eb0c7, code of the binary 0x4000 to 0xece97) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f80 to 0x40ca0ba, code of the binary 0x4000 to 0xe92a7) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63160 to 0x40e4f9d, code of the binary 0x4000 to 0xece97) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63160 to 0x40e54b1, code of the binary 0x4000 to 0xece97) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63160 to 0x40e4c5f, code of the binary 0x4000 to 0xece97) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| append-prepend-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e302c, code of the binary 0x4000 to 0xece97) |
| shape-old-emission | Hand-written | same | it executes 32860 instructions per operation against 32860 |
| shape-state-machine | Hand-written | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fe0 to 0x40c826c, code of the binary 0x4000 to 0xe92a7) |
| shape-inline-duplicate | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| shape-local-function | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| append-prepend-captured | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e55c1, code of the binary 0x4000 to 0xece97) |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63160 to 0x40e4e8e, code of the binary 0x4000 to 0xece97) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fe0 to 0x40c826c, code of the binary 0x4000 to 0xe92a7) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63160 to 0x40e3c25, code of the binary 0x4000 to 0xece97) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f80 to 0x40e13e0, code of the binary 0x4000 to 0xe92a7) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8100 to 0x40eb09d, code of the binary 0x4000 to 0xece97) |

### Workloads where the library side is not leaner

- shape-old-emission (Hand-written): same; it executes 32860 instructions per operation against 32860
- shape-inline-duplicate (Hand-written): same; it executes 21796 instructions per operation against 21796
- shape-local-function (Hand-written): same; it executes 21796 instructions per operation against 21796

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, append-prepend-count, shape-state-machine, append-prepend-captured, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
