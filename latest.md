# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 9ff21b4b05a07f2487f17de0ebe504cc238e71c2
- run: 48133071834 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 19:00:33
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
| where-select-sum | filter/project/aggregate | Compiled | 853.0 | 11783.2 | 855.8 | 11796.0 | 13.78x | 0.000 | 144.000 | 75 / 69 | 87789 / 5821 |
| where-captured-count | filter/project/aggregate | Compiled | 78.3 | 1536.5 | 78.4 | 1538.8 | 19.62x | 0.000 | 0.000 | 73 / 75 | 970678 / 48795 |
| select-captured-sum | filter/project/aggregate | Compiled | 555.2 | 13751.1 | 556.6 | 13768.9 | 24.74x | 0.000 | 88.000 | 73 / 75 | 131883 / 5430 |
| where-select-toarray | filter/project/aggregate | Compiled | 1058.2 | 14303.5 | 1079.7 | 14358.5 | 13.30x | 2024.000 | 2168.000 | 74 / 75 | 68865 / 4818 |
| orderby-toarray | sort | Compiled | 4582.2 | 34278.1 | 4588.3 | 34536.9 | 7.53x | 4024.000 | 16288.000 | 74 / 75 | 15913 / 2181 |
| orderby-first | sort | Compiled | 1004.5 | 27727.7 | 1006.4 | 27813.4 | 27.64x | 0.000 | 12264.000 | 73 / 73 | 72249 / 2642 |
| distinct-toarray | set operators | Compiled | 3220.6 | 21856.6 | 3238.7 | 22437.8 | 6.93x | 4216.000 | 62680.000 | 75 / 75 | 22859 / 3344 |
| intersect-toarray | set operators | Compiled | 2652.6 | 17095.6 | 2668.2 | 17557.0 | 6.58x | 2216.000 | 10640.000 | 75 / 72 | 27930 / 4083 |
| except-count | set operators | Compiled | 2861.7 | 16646.5 | 2872.2 | 16754.0 | 5.83x | 192.000 | 26320.000 | 75 / 72 | 26100 / 4302 |
| union-toarray | set operators | Compiled | 4697.1 | 27280.5 | 4706.3 | 29120.3 | 6.19x | 4216.000 | 62720.000 | 75 / 74 | 15995 / 2556 |
| join-toarray | join | Compiled | 7118.1 | 38505.6 | 7187.5 | 39079.8 | 5.44x | 10168.000 | 56536.000 | 74 / 73 | 10117 / 1873 |
| join-count | join | Compiled | 5292.9 | 34288.6 | 5322.0 | 34846.1 | 6.55x | 6144.000 | 52512.000 | 75 / 72 | 13976 / 2101 |
| groupby-select-key | group-by | Compiled | 3018.9 | 20812.5 | 3027.7 | 20883.8 | 6.90x | 496.000 | 32176.000 | 74 / 72 | 24601 / 3513 |
| groupby-count | group-by | Compiled | 2899.1 | 19325.0 | 2902.2 | 19397.8 | 6.68x | 80.000 | 31704.000 | 72 / 72 | 25696 / 3757 |
| todictionary | ToDictionary | Compiled | 6797.9 | 6913.3 | 6918.9 | 7016.4 | 1.01x | 22192.000 | 22192.000 | 74 / 75 | 10967 / 10499 |
| sum-selector | numeric terminals | Compiled | 444.6 | 7937.3 | 445.0 | 7960.9 | 17.89x | 0.000 | 32.000 | 72 / 75 | 164768 / 9443 |
| average-selector | numeric terminals | Compiled | 825.0 | 7390.8 | 826.0 | 7398.6 | 8.96x | 0.000 | 32.000 | 75 / 75 | 90398 / 10256 |
| max-selector | numeric terminals | Compiled | 1132.2 | 7676.4 | 1136.2 | 7681.3 | 6.76x | 0.000 | 32.000 | 74 / 73 | 65189 / 9745 |
| any-predicate | search terminals | Compiled | 47.2 | 448.2 | 49.6 | 448.4 | 9.05x | 0.000 | 0.000 | 66 / 75 | 1464311 / 167384 |
| first-predicate | search terminals | Compiled | 39.3 | 414.6 | 39.3 | 415.1 | 10.56x | 0.000 | 0.000 | 73 / 75 | 1864776 / 180385 |
| count-predicate | search terminals | Compiled | 78.2 | 1535.6 | 80.5 | 1536.3 | 19.09x | 0.000 | 0.000 | 74 / 75 | 978095 / 48863 |
| aggregate-seed | search terminals | Compiled | 444.7 | 1369.6 | 444.9 | 1370.7 | 3.08x | 0.000 | 0.000 | 73 / 75 | 164980 / 54746 |
| append-sum | kept on the BCL | Compiled | 1099.5 | 15130.5 | 1101.9 | 15242.6 | 13.83x | 0.000 | 88.000 | 75 / 73 | 89359 / 4788 |
| union-sum | kept on the BCL | Compiled | 11329.5 | 25603.7 | 11694.3 | 26260.0 | 2.25x | 256.000 | 58696.000 | 76 / 75 | 6518 / 2754 |
| sequenceequal | kept on the BCL | Compiled | 3.5 | 72.9 | 3.5 | 73.6 | 20.76x | 0.000 | 120.000 | 75 / 75 | 19618497 / 1013260 |
| tolookup-count | kept on the BCL | Compiled | 10524.9 | 12882.6 | 10560.6 | 13167.3 | 1.25x | 12992.000 | 13024.000 | 75 / 76 | 7101 / 5777 |
| chunk-count | kept on the BCL | Compiled | 2.7 | 1121.6 | 2.7 | 1140.4 | 417.86x | 0.000 | 6464.000 | 75 / 75 | 24879018 / 60763 |

## Change since the previous report

Previous report: commit 38a5c8379368b354f9cca3da72d058a6c3afdc22, run 48127150005 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.55x -> 13.78x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 14.27x -> 19.62x | 6.98x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 14.34x -> 24.74x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 10.16x -> 13.30x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.17x -> 7.53x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.29x -> 27.64x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.76x -> 6.93x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.07x -> 6.58x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.18x -> 5.83x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.74x -> 6.19x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.59x -> 5.44x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.01x -> 6.55x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.32x -> 6.90x | 4.29x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.58x -> 6.68x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.19x -> 1.01x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 10.18x -> 17.89x | 5.11x -> 5.13x | 0.000 -> 0.000 |
| average-selector | 8.27x -> 8.96x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 4.66x -> 6.76x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.58x -> 9.05x | 4.25x -> 4.29x | 0.000 -> 0.000 |
| first-predicate | 7.40x -> 10.56x | 4.73x -> 4.70x | 0.000 -> 0.000 |
| count-predicate | 12.99x -> 19.09x | 7.00x -> 7.17x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.08x | 2.20x -> 1.57x | 0.000 -> 0.000 |
| append-sum | 12.19x -> 13.83x | 6.00x -> 6.02x | 0.000 -> 0.000 |
| union-sum | 3.11x -> 2.25x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.93x -> 20.76x | 11.01x -> 10.41x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.25x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 483.78x -> 417.86x | 473.19x -> 472.25x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.01x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18028 | 83726 | 4.64x |
| where-captured-count | 1799 | 12562 | 6.98x |
| select-captured-sum | 10033 | 85382 | 8.51x |
| where-select-toarray | 15632 | 94604 | 6.05x |
| orderby-toarray | 77284 | 548126 | 7.09x |
| orderby-first | 19036 | 483491 | 25.40x |
| distinct-toarray | 48939 | 232254 | 4.75x |
| intersect-toarray | 48865 | 185855 | 3.80x |
| except-count | 47770 | 208428 | 4.36x |
| union-toarray | 72519 | 297937 | 4.11x |
| join-toarray | 115787 | 389192 | 3.36x |
| join-count | 90273 | 370365 | 4.10x |
| groupby-select-key | 50748 | 218021 | 4.30x |
| groupby-count | 48498 | 204260 | 4.21x |
| todictionary | 86509 | 101665 | 1.18x |
| sum-selector | 8994 | 46127 | 5.13x |
| average-selector | 14012 | 47138 | 3.36x |
| max-selector | 21026 | 55131 | 2.62x |
| any-predicate | 923 | 3957 | 4.29x |
| first-predicate | 753 | 3540 | 4.70x |
| count-predicate | 1757 | 12592 | 7.17x |
| aggregate-seed | 7024 | 11024 | 1.57x |
| append-sum | 16024 | 96399 | 6.02x |
| union-sum | 112931 | 290229 | 2.57x |
| sequenceequal | 60 | 624 | 10.41x |
| tolookup-count | 105953 | 147087 | 1.39x |
| chunk-count | 34 | 15998 | 472.25x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3121 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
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
| LinqLiteDemo_LinqLiteGenerated__Query9 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 46 |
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
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca46a, code of the binary 0x4000 to 0xe8567) | | | | | | | | | | |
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
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7a6a, code of the binary 0x4000 to 0xe8567) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query14` | 50440 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c937a, code of the binary 0x4000 to 0xe8567) | | | | | | | | | | |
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
| append-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query4` | 16058 | 46 | 0.0 | 0.0 | 0.0 | 5012 | 0.0 | 3.0 | 0.0 | 0.0 |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c752c, code of the binary 0x4000 to 0xe8567) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__24`, `LinqLiteDemo_Program__Main` | 60.0 | 427 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 57.0 | 4.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e06a0, code of the binary 0x4000 to 0xe8567) | | | | | | | | | | |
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
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca46a, code of the binary 0x4000 to 0xe8567) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8090 to 0x40e2473, code of the binary 0x4000 to 0xec0d7) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7a6a, code of the binary 0x4000 to 0xe8567) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c937a, code of the binary 0x4000 to 0xe8567) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x630f0 to 0x40e41dd, code of the binary 0x4000 to 0xec0d7) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x630f0 to 0x40e46f1, code of the binary 0x4000 to 0xec0d7) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x630f0 to 0x40e3e9f, code of the binary 0x4000 to 0xec0d7) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c752c, code of the binary 0x4000 to 0xe8567) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e06a0, code of the binary 0x4000 to 0xe8567) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x8090 to 0x40ea2dd, code of the binary 0x4000 to 0xec0d7) |

### Workloads where the library side is not leaner

None.

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
