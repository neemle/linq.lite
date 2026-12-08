# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 5024533b1f627984ccc158d12eae7b4fb7830b74
- run: 48175320654 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 22:40:02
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
| where-select-sum | filter/project/aggregate | Compiled | 850.9 | 11880.1 | 852.6 | 11920.5 | 13.98x | 0.000 | 144.000 | 75 / 74 | 87942 / 5735 |
| where-captured-count | filter/project/aggregate | Compiled | 143.6 | 1536.4 | 143.9 | 1538.4 | 10.69x | 0.000 | 0.000 | 75 / 75 | 522124 / 48707 |
| select-captured-sum | filter/project/aggregate | Compiled | 570.7 | 13205.6 | 572.5 | 13496.4 | 23.57x | 0.000 | 88.000 | 76 / 76 | 133163 / 5432 |
| where-select-toarray | filter/project/aggregate | Compiled | 1152.1 | 14858.1 | 1168.4 | 14917.5 | 12.77x | 2024.000 | 2168.000 | 71 / 75 | 60518 / 4831 |
| orderby-toarray | sort | Compiled | 4616.3 | 34043.6 | 4626.1 | 34198.3 | 7.39x | 4024.000 | 16288.000 | 75 / 74 | 15875 / 2182 |
| orderby-first | sort | Compiled | 1005.6 | 27733.5 | 1006.4 | 27833.7 | 27.66x | 0.000 | 12264.000 | 75 / 74 | 74657 / 2648 |
| distinct-toarray | set operators | Compiled | 3224.7 | 20602.8 | 3255.4 | 21746.9 | 6.68x | 4216.000 | 62680.000 | 74 / 75 | 22880 / 3491 |
| intersect-toarray | set operators | Compiled | 2751.5 | 17334.8 | 2781.2 | 17922.0 | 6.44x | 2216.000 | 10640.000 | 72 / 74 | 26230 / 4155 |
| except-count | set operators | Compiled | 2912.3 | 16594.4 | 2919.9 | 17221.8 | 5.90x | 192.000 | 26320.000 | 75 / 74 | 25729 / 4308 |
| union-toarray | set operators | Compiled | 4719.3 | 28796.8 | 4730.2 | 29469.9 | 6.23x | 4216.000 | 62720.000 | 75 / 75 | 15869 / 2555 |
| join-toarray | join | Compiled | 7197.4 | 38919.8 | 7220.3 | 39226.4 | 5.43x | 10168.000 | 56536.000 | 75 / 74 | 10387 / 1816 |
| join-count | join | Compiled | 5333.3 | 34316.1 | 5362.1 | 35127.0 | 6.55x | 6144.000 | 52512.000 | 75 / 69 | 13991 / 2111 |
| groupby-select-key | group-by | Compiled | 3021.8 | 20643.3 | 3033.1 | 20794.6 | 6.86x | 496.000 | 32176.000 | 72 / 73 | 24492 / 3499 |
| groupby-count | group-by | Compiled | 2894.2 | 18796.0 | 2901.3 | 19124.9 | 6.59x | 80.000 | 31704.000 | 75 / 75 | 25909 / 3924 |
| todictionary | ToDictionary | Compiled | 7627.9 | 7051.0 | 7736.3 | 7119.4 | 0.92x | 22192.000 | 22192.000 | 75 / 74 | 9313 / 10444 |
| sum-selector | numeric terminals | Compiled | 444.5 | 7388.8 | 445.1 | 7426.0 | 16.68x | 0.000 | 32.000 | 72 / 73 | 162605 / 9237 |
| average-selector | numeric terminals | Compiled | 825.9 | 7393.1 | 827.7 | 7396.0 | 8.94x | 0.000 | 32.000 | 75 / 75 | 90930 / 10131 |
| max-selector | numeric terminals | Compiled | 1135.3 | 7679.3 | 1136.1 | 7687.7 | 6.77x | 0.000 | 32.000 | 74 / 75 | 64657 / 9754 |
| any-predicate | search terminals | Compiled | 48.0 | 448.3 | 51.1 | 448.6 | 8.78x | 0.000 | 0.000 | 71 / 75 | 1536954 / 167347 |
| first-predicate | search terminals | Compiled | 39.3 | 414.9 | 39.3 | 415.3 | 10.56x | 0.000 | 0.000 | 75 / 75 | 1903972 / 180924 |
| count-predicate | search terminals | Compiled | 78.8 | 1535.4 | 80.7 | 1536.0 | 19.03x | 0.000 | 0.000 | 76 / 75 | 941149 / 48858 |
| aggregate-seed | search terminals | Compiled | 444.9 | 1369.5 | 446.1 | 1370.3 | 3.07x | 0.000 | 0.000 | 75 / 75 | 167822 / 54770 |
| append-sum | kept on the BCL | Compiled | 5479.0 | 15139.5 | 5714.9 | 15161.0 | 2.65x | 32.000 | 88.000 | 78 / 75 | 13642 / 4788 |
| union-sum | kept on the BCL | Compiled | 11416.2 | 25441.3 | 11679.3 | 25916.2 | 2.22x | 256.000 | 58696.000 | 76 / 72 | 6532 / 2626 |
| sequenceequal | kept on the BCL | Compiled | 3.8 | 70.5 | 3.8 | 74.0 | 19.35x | 0.000 | 120.000 | 75 / 73 | 19637725 / 993436 |
| tolookup-count | kept on the BCL | Compiled | 10565.3 | 12407.4 | 10597.7 | 12767.9 | 1.20x | 12992.000 | 13024.000 | 75 / 76 | 7109 / 5816 |
| chunk-count | kept on the BCL | Compiled | 2.7 | 1083.4 | 2.7 | 1114.3 | 407.88x | 0.000 | 6464.000 | 75 / 69 | 27522522 / 62369 |

## Change since the previous report

Previous report: commit a094f9a699e8f3b1fbe11bc88c95c719c1c7fde3, run 48160405712 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.15x -> 13.98x | 4.63x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 14.54x -> 10.69x | 6.98x -> 6.86x | 0.000 -> 0.000 |
| select-captured-sum | 18.66x -> 23.57x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 14.26x -> 12.77x | 6.07x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.71x -> 7.39x | 7.09x -> 7.10x | 4024.000 -> 4024.000 |
| orderby-first | 28.51x -> 27.66x | 25.39x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.22x -> 6.68x | 4.74x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.25x -> 6.44x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.05x -> 5.90x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.61x -> 6.23x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 6.28x -> 5.43x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 7.37x -> 6.55x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.25x -> 6.86x | 4.30x -> 4.29x | 496.000 -> 496.000 |
| groupby-count | 8.14x -> 6.59x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.25x -> 0.92x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 14.58x -> 16.68x | 5.09x -> 5.13x | 0.000 -> 0.000 |
| average-selector | 8.87x -> 8.94x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 5.48x -> 6.77x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 10.01x -> 8.78x | 4.11x -> 4.24x | 0.000 -> 0.000 |
| first-predicate | 15.17x -> 10.56x | 4.69x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 14.37x -> 19.03x | 6.86x -> 6.99x | 0.000 -> 0.000 |
| aggregate-seed | 4.98x -> 3.07x | 1.58x -> 1.57x | 0.000 -> 0.000 |
| append-sum | 2.31x -> 2.65x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 2.86x -> 2.22x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 15.28x -> 19.35x | 11.02x -> 10.94x | 0.000 -> 0.000 |
| tolookup-count | 1.69x -> 1.20x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 354.57x -> 407.88x | 476.82x -> 473.74x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 0.92x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18038 | 83757 | 4.64x |
| where-captured-count | 1832 | 12557 | 6.86x |
| select-captured-sum | 10033 | 85382 | 8.51x |
| where-select-toarray | 15627 | 94609 | 6.05x |
| orderby-toarray | 77247 | 548126 | 7.10x |
| orderby-first | 19031 | 483486 | 25.40x |
| distinct-toarray | 48939 | 232223 | 4.75x |
| intersect-toarray | 48860 | 185824 | 3.80x |
| except-count | 47764 | 208418 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 115792 | 389191 | 3.36x |
| join-count | 90273 | 370392 | 4.10x |
| groupby-select-key | 50753 | 217953 | 4.29x |
| groupby-count | 48471 | 204250 | 4.21x |
| todictionary | 89550 | 101665 | 1.14x |
| sum-selector | 8999 | 46127 | 5.13x |
| average-selector | 14039 | 47133 | 3.36x |
| max-selector | 21058 | 55136 | 2.62x |
| any-predicate | 918 | 3889 | 4.24x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12551 | 6.99x |
| aggregate-seed | 7024 | 11056 | 1.57x |
| append-sum | 46143 | 96404 | 2.09x |
| union-sum | 112931 | 290239 | 2.57x |
| sequenceequal | 60 | 656 | 10.94x |
| tolookup-count | 105921 | 147092 | 1.39x |
| chunk-count | 34 | 16025 | 473.74x |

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
