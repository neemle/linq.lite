# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: a094f9a699e8f3b1fbe11bc88c95c719c1c7fde3
- run: 48160405712 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 21:21:57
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
| where-select-sum | filter/project/aggregate | Compiled | 612.4 | 7430.0 | 616.3 | 7490.6 | 12.15x | 0.000 | 144.000 | 75 / 73 | 120009 / 8983 |
| where-captured-count | filter/project/aggregate | Compiled | 104.5 | 1491.8 | 105.5 | 1534.7 | 14.54x | 0.000 | 0.000 | 73 / 75 | 687231 / 46304 |
| select-captured-sum | filter/project/aggregate | Compiled | 383.9 | 7109.7 | 387.5 | 7232.2 | 18.66x | 0.000 | 88.000 | 74 / 74 | 191761 / 8106 |
| where-select-toarray | filter/project/aggregate | Compiled | 636.3 | 9379.9 | 675.6 | 9636.4 | 14.26x | 2024.000 | 2168.000 | 70 / 73 | 102955 / 7501 |
| orderby-toarray | sort | Compiled | 3084.0 | 23709.2 | 3100.7 | 23898.9 | 7.71x | 4024.000 | 16288.000 | 75 / 72 | 23731 / 2883 |
| orderby-first | sort | Compiled | 676.9 | 19215.0 | 681.9 | 19438.8 | 28.51x | 0.000 | 12264.000 | 75 / 74 | 108888 / 3797 |
| distinct-toarray | set operators | Compiled | 1985.5 | 13944.1 | 2028.1 | 14636.2 | 7.22x | 4216.000 | 62680.000 | 74 / 75 | 36234 / 5114 |
| intersect-toarray | set operators | Compiled | 2068.1 | 12897.2 | 2087.5 | 13049.0 | 6.25x | 2216.000 | 10640.000 | 75 / 75 | 35635 / 5730 |
| except-count | set operators | Compiled | 1862.5 | 11274.3 | 1890.7 | 11438.5 | 6.05x | 192.000 | 26320.000 | 75 / 46 | 39891 / 4010 |
| union-toarray | set operators | Compiled | 2758.5 | 18161.2 | 2788.0 | 18416.6 | 6.61x | 4216.000 | 62720.000 | 74 / 73 | 25979 / 4033 |
| join-toarray | join | Compiled | 4262.2 | 26873.5 | 4348.9 | 27322.6 | 6.28x | 10168.000 | 56536.000 | 74 / 72 | 16955 / 2782 |
| join-count | join | Compiled | 3138.0 | 23107.4 | 3194.7 | 23547.2 | 7.37x | 6144.000 | 52512.000 | 74 / 74 | 23100 / 3222 |
| groupby-select-key | group-by | Compiled | 2002.0 | 16625.3 | 2031.3 | 16766.3 | 8.25x | 496.000 | 32176.000 | 74 / 76 | 36049 / 4511 |
| groupby-count | group-by | Compiled | 1938.4 | 15733.7 | 1958.7 | 15942.3 | 8.14x | 80.000 | 31704.000 | 75 / 76 | 37002 / 4775 |
| todictionary | ToDictionary | Compiled | 3530.0 | 4422.6 | 3585.3 | 4488.7 | 1.25x | 22192.000 | 22192.000 | 75 / 73 | 20775 / 16656 |
| sum-selector | numeric terminals | Compiled | 262.2 | 3810.1 | 264.6 | 3858.2 | 14.58x | 0.000 | 32.000 | 74 / 75 | 276891 / 19528 |
| average-selector | numeric terminals | Compiled | 484.1 | 4094.5 | 487.7 | 4326.9 | 8.87x | 0.000 | 32.000 | 67 / 71 | 128986 / 16336 |
| max-selector | numeric terminals | Compiled | 795.3 | 4386.4 | 801.3 | 4394.1 | 5.48x | 0.000 | 32.000 | 76 / 75 | 91611 / 15383 |
| any-predicate | search terminals | Compiled | 39.5 | 397.6 | 39.9 | 399.5 | 10.01x | 0.000 | 0.000 | 75 / 75 | 1851787 / 137191 |
| first-predicate | search terminals | Compiled | 19.9 | 313.7 | 20.9 | 316.7 | 15.17x | 0.000 | 0.000 | 72 / 76 | 3425718 / 176691 |
| count-predicate | search terminals | Compiled | 93.6 | 1253.6 | 94.3 | 1355.7 | 14.37x | 0.000 | 0.000 | 74 / 68 | 770733 / 50222 |
| aggregate-seed | search terminals | Compiled | 286.3 | 1318.1 | 287.0 | 1429.6 | 4.98x | 0.000 | 0.000 | 69 / 74 | 251174 / 44087 |
| append-sum | kept on the BCL | Compiled | 3124.4 | 7199.7 | 3144.4 | 7251.8 | 2.31x | 32.000 | 88.000 | 73 / 75 | 19639 / 7465 |
| union-sum | kept on the BCL | Compiled | 6036.3 | 17240.1 | 6084.2 | 17384.7 | 2.86x | 256.000 | 58696.000 | 77 / 63 | 11466 / 3859 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 44.0 | 2.9 | 44.5 | 15.28x | 0.000 | 120.000 | 84 / 72 | 27932108 / 1610788 |
| tolookup-count | kept on the BCL | Compiled | 5230.5 | 8891.3 | 5338.8 | 9009.1 | 1.69x | 12992.000 | 13024.000 | 77 / 75 | 14185 / 8372 |
| chunk-count | kept on the BCL | Compiled | 2.2 | 767.9 | 2.2 | 773.7 | 354.57x | 0.000 | 6464.000 | 67 / 73 | 31053736 / 94244 |

## Change since the previous report

Previous report: commit eb4a33ff89991f26f16a739b6fcf870a7bf7335e, run 48151032722 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.39x -> 12.15x | 4.64x -> 4.63x | 0.000 -> 0.000 |
| where-captured-count | 14.72x -> 14.54x | 7.00x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 14.31x -> 18.66x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 10.36x -> 14.26x | 6.05x -> 6.07x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.31x -> 7.71x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.09x -> 28.51x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 7.74x -> 7.22x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.08x -> 6.25x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.22x -> 6.05x | 4.37x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.77x -> 6.61x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.55x -> 6.28x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.00x -> 7.37x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.30x -> 8.25x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.55x -> 8.14x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.16x -> 1.25x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 10.10x -> 14.58x | 5.11x -> 5.09x | 0.000 -> 0.000 |
| average-selector | 8.26x -> 8.87x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 4.69x -> 5.48x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.91x -> 10.01x | 4.25x -> 4.11x | 0.000 -> 0.000 |
| first-predicate | 7.20x -> 15.17x | 4.71x -> 4.69x | 0.000 -> 0.000 |
| count-predicate | 12.64x -> 14.37x | 7.00x -> 6.86x | 0.000 -> 0.000 |
| aggregate-seed | 2.35x -> 4.98x | 1.57x -> 1.58x | 0.000 -> 0.000 |
| append-sum | 2.33x -> 2.31x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 3.14x -> 2.86x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.70x -> 15.28x | 11.01x -> 11.02x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.69x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 465.99x -> 354.57x | 473.19x -> 476.82x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18065 | 83726 | 4.63x |
| where-captured-count | 1799 | 12557 | 6.98x |
| select-captured-sum | 10028 | 85382 | 8.51x |
| where-select-toarray | 15589 | 94604 | 6.07x |
| orderby-toarray | 77284 | 548121 | 7.09x |
| orderby-first | 19041 | 483449 | 25.39x |
| distinct-toarray | 48944 | 232191 | 4.74x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208422 | 4.36x |
| union-toarray | 72477 | 297974 | 4.11x |
| join-toarray | 115755 | 389223 | 3.36x |
| join-count | 90241 | 370365 | 4.10x |
| groupby-select-key | 50753 | 217985 | 4.30x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 89513 | 101629 | 1.14x |
| sum-selector | 9069 | 46159 | 5.09x |
| average-selector | 14044 | 47131 | 3.36x |
| max-selector | 21021 | 55131 | 2.62x |
| any-predicate | 955 | 3926 | 4.11x |
| first-predicate | 748 | 3503 | 4.69x |
| count-predicate | 1832 | 12561 | 6.86x |
| aggregate-seed | 7019 | 11056 | 1.58x |
| append-sum | 46148 | 96399 | 2.09x |
| union-sum | 112931 | 290197 | 2.57x |
| sequenceequal | 60 | 661 | 11.02x |
| tolookup-count | 105916 | 147092 | 1.39x |
| chunk-count | 34 | 15998 | 476.82x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3159 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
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
| LinqLiteDemo_LinqLiteGenerated__Query4 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 37 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 22 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 6 of 27 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query25` | 1793 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass1_0___Workload...` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query24` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query23`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14931 | 375 | 11.0 | 0.0 | 0.0 | 3632 | 512 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d271 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca50a, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533314 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query21` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47302 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48117 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query18`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47734 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8090 to 0x40e2473, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query17`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70850 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7b0a, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query14` | 50440 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c941a, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8090 to 0x40e445d, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 9026 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x630f0 to 0x40e41dd, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 14040 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x630f0 to 0x40e46f1, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 21053 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x630f0 to 0x40e3e9f, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_49` | 3913 | 95 | 322 | 322 | 0.0 | 647 | 0.0 | 10.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 741 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_50` | 3531 | 106 | 248 | 248 | 0.0 | 499 | 0.0 | 10.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_51` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query5` | 7022 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_52` | 11052 | 79 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 9.0 | 7.0 | 0.0 |
| append-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x62f80 to 0x40c75cc, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c75cc, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__24`, `LinqLiteDemo_Program__Main` | 60.0 | 427 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 57.0 | 4.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e0740, code of the binary 0x4000 to 0xe8607) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x8090 to 0x40e3dac, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__26` | 35.0 | 406 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 58.0 | 4.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x8090 to 0x40ea2dd, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d271 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca50a, code of the binary 0x4000 to 0xe8607) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8090 to 0x40e2473, code of the binary 0x4000 to 0xec0d7) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7b0a, code of the binary 0x4000 to 0xe8607) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c941a, code of the binary 0x4000 to 0xe8607) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x630f0 to 0x40e41dd, code of the binary 0x4000 to 0xec0d7) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x630f0 to 0x40e46f1, code of the binary 0x4000 to 0xec0d7) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x630f0 to 0x40e3e9f, code of the binary 0x4000 to 0xec0d7) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| append-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x62f80 to 0x40c75cc, code of the binary 0x4000 to 0xe8607) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c75cc, code of the binary 0x4000 to 0xe8607) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e0740, code of the binary 0x4000 to 0xe8607) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x8090 to 0x40ea2dd, code of the binary 0x4000 to 0xec0d7) |

### Workloads where the library side is not leaner

None.

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
