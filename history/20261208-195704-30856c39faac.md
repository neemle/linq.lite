# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 30856c39faacf0a5cbd443ae3e7a500a7baf31aa
- run: 48144274035 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 19:57:02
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
| where-select-sum | filter/project/aggregate | Compiled | 851.6 | 12150.0 | 852.7 | 12497.0 | 14.66x | 0.000 | 144.000 | 75 / 70 | 87795 / 5792 |
| where-captured-count | filter/project/aggregate | Compiled | 143.8 | 1535.9 | 144.0 | 1537.6 | 10.67x | 0.000 | 0.000 | 75 / 75 | 520589 / 48793 |
| select-captured-sum | filter/project/aggregate | Compiled | 562.8 | 13487.1 | 564.0 | 13766.1 | 24.41x | 0.000 | 88.000 | 75 / 76 | 132530 / 5447 |
| where-select-toarray | filter/project/aggregate | Compiled | 1096.4 | 14449.7 | 1158.7 | 14578.5 | 12.58x | 2024.000 | 2168.000 | 76 / 75 | 64854 / 5172 |
| orderby-toarray | sort | Compiled | 4946.3 | 34671.4 | 4954.8 | 35184.1 | 7.10x | 4024.000 | 16288.000 | 75 / 74 | 14224 / 2115 |
| orderby-first | sort | Compiled | 1005.8 | 27826.5 | 1006.6 | 27945.8 | 27.76x | 0.000 | 12264.000 | 75 / 74 | 74581 / 2660 |
| distinct-toarray | set operators | Compiled | 3208.8 | 22086.6 | 3235.0 | 23369.6 | 7.22x | 4216.000 | 62680.000 | 75 / 68 | 23279 / 3184 |
| intersect-toarray | set operators | Compiled | 2715.7 | 18075.7 | 2736.0 | 18443.3 | 6.74x | 2216.000 | 10640.000 | 74 / 74 | 27714 / 4039 |
| except-count | set operators | Compiled | 2906.3 | 17165.4 | 2918.0 | 17356.9 | 5.95x | 192.000 | 26320.000 | 75 / 72 | 25660 / 4205 |
| union-toarray | set operators | Compiled | 4714.2 | 27880.7 | 4725.1 | 28466.4 | 6.02x | 4216.000 | 62720.000 | 75 / 73 | 15943 / 2581 |
| join-toarray | join | Compiled | 7208.0 | 38570.4 | 7239.5 | 39019.7 | 5.39x | 10168.000 | 56536.000 | 75 / 73 | 10366 / 1864 |
| join-count | join | Compiled | 5334.5 | 34368.6 | 5351.2 | 35199.9 | 6.58x | 6144.000 | 52512.000 | 74 / 74 | 13890 / 2126 |
| groupby-select-key | group-by | Compiled | 3024.1 | 21476.7 | 3030.4 | 22004.7 | 7.26x | 496.000 | 32176.000 | 69 / 75 | 24829 / 3457 |
| groupby-count | group-by | Compiled | 2893.8 | 20239.3 | 2895.7 | 20320.9 | 7.02x | 80.000 | 31704.000 | 75 / 75 | 25920 / 3681 |
| todictionary | ToDictionary | Compiled | 7297.6 | 7071.5 | 7416.9 | 7286.0 | 0.98x | 22192.000 | 22192.000 | 75 / 75 | 10211 / 10269 |
| sum-selector | numeric terminals | Compiled | 444.3 | 7394.0 | 444.7 | 7666.8 | 17.24x | 0.000 | 32.000 | 72 / 75 | 168270 / 9449 |
| average-selector | numeric terminals | Compiled | 825.8 | 6575.6 | 826.4 | 6582.4 | 7.97x | 0.000 | 32.000 | 75 / 67 | 90859 / 10157 |
| max-selector | numeric terminals | Compiled | 1128.9 | 6862.1 | 1134.8 | 6865.3 | 6.05x | 0.000 | 32.000 | 73 / 75 | 66018 / 9777 |
| any-predicate | search terminals | Compiled | 47.6 | 448.0 | 48.1 | 448.4 | 9.32x | 0.000 | 0.000 | 76 / 75 | 1478155 / 167438 |
| first-predicate | search terminals | Compiled | 39.3 | 414.6 | 39.3 | 414.8 | 10.55x | 0.000 | 0.000 | 75 / 74 | 1906372 / 180964 |
| count-predicate | search terminals | Compiled | 80.5 | 1534.8 | 80.7 | 1535.6 | 19.02x | 0.000 | 0.000 | 71 / 75 | 977351 / 48888 |
| aggregate-seed | search terminals | Compiled | 444.1 | 1369.3 | 445.2 | 1369.7 | 3.08x | 0.000 | 0.000 | 74 / 75 | 166089 / 54817 |
| append-sum | kept on the BCL | Compiled | 832.2 | 13799.0 | 1103.2 | 15893.3 | 14.41x | 0.000 | 88.000 | 100 / 75 | 90186 / 4786 |
| union-sum | kept on the BCL | Compiled | 11013.1 | 25669.4 | 11832.8 | 26176.5 | 2.21x | 256.000 | 58696.000 | 77 / 75 | 6791 / 2765 |
| sequenceequal | kept on the BCL | Compiled | 3.8 | 72.1 | 3.8 | 75.4 | 19.72x | 0.000 | 120.000 | 75 / 75 | 18331000 / 1000712 |
| tolookup-count | kept on the BCL | Compiled | 10613.8 | 12932.0 | 10636.3 | 12981.8 | 1.22x | 12992.000 | 13024.000 | 75 / 75 | 7051 / 5812 |
| chunk-count | kept on the BCL | Compiled | 3.0 | 1162.4 | 3.0 | 1173.5 | 390.77x | 0.000 | 6464.000 | 75 / 68 | 25010359 / 57818 |

## Change since the previous report

Previous report: commit 9ff21b4b05a07f2487f17de0ebe504cc238e71c2, run 48133071834 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.78x -> 14.66x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 19.62x -> 10.67x | 6.98x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 24.74x -> 24.41x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 13.30x -> 12.58x | 6.05x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.53x -> 7.10x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.64x -> 27.76x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.93x -> 7.22x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.58x -> 6.74x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.83x -> 5.95x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.19x -> 6.02x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.44x -> 5.39x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.55x -> 6.58x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 6.90x -> 7.26x | 4.30x -> 4.29x | 496.000 -> 496.000 |
| groupby-count | 6.68x -> 7.02x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.01x -> 0.98x | 1.18x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 17.89x -> 17.24x | 5.13x -> 5.13x | 0.000 -> 0.000 |
| average-selector | 8.96x -> 7.97x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 6.76x -> 6.05x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 9.05x -> 9.32x | 4.29x -> 4.24x | 0.000 -> 0.000 |
| first-predicate | 10.56x -> 10.55x | 4.70x -> 4.68x | 0.000 -> 0.000 |
| count-predicate | 19.09x -> 19.02x | 7.17x -> 6.85x | 0.000 -> 0.000 |
| aggregate-seed | 3.08x -> 3.08x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| append-sum | 13.83x -> 14.41x | 6.02x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.25x -> 2.21x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 20.76x -> 19.72x | 10.41x -> 11.07x | 0.000 -> 0.000 |
| tolookup-count | 1.25x -> 1.22x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 417.86x -> 390.77x | 472.25x -> 478.36x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 0.98x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83726 | 4.64x |
| where-captured-count | 1799 | 12557 | 6.98x |
| select-captured-sum | 10033 | 85377 | 8.51x |
| where-select-toarray | 15627 | 94635 | 6.06x |
| orderby-toarray | 77321 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48934 | 232223 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47764 | 208422 | 4.36x |
| union-toarray | 72487 | 297933 | 4.11x |
| join-toarray | 115797 | 389150 | 3.36x |
| join-count | 90268 | 370360 | 4.10x |
| groupby-select-key | 50748 | 217953 | 4.29x |
| groupby-count | 48471 | 204255 | 4.21x |
| todictionary | 89513 | 101660 | 1.14x |
| sum-selector | 8995 | 46132 | 5.13x |
| average-selector | 14044 | 47138 | 3.36x |
| max-selector | 21058 | 55136 | 2.62x |
| any-predicate | 923 | 3916 | 4.24x |
| first-predicate | 748 | 3498 | 4.68x |
| count-predicate | 1831 | 12551 | 6.85x |
| aggregate-seed | 7060 | 11051 | 1.57x |
| append-sum | 16066 | 96404 | 6.00x |
| union-sum | 112894 | 290235 | 2.57x |
| sequenceequal | 60 | 661 | 11.07x |
| tolookup-count | 105958 | 147124 | 1.39x |
| chunk-count | 34 | 16030 | 478.36x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3130 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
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
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca48a, code of the binary 0x4000 to 0xe8587) | | | | | | | | | | |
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
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7a8a, code of the binary 0x4000 to 0xe8587) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query14` | 50440 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c939a, code of the binary 0x4000 to 0xe8587) | | | | | | | | | | |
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
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c754c, code of the binary 0x4000 to 0xe8587) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__24`, `LinqLiteDemo_Program__Main` | 60.0 | 427 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 57.0 | 4.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e06c0, code of the binary 0x4000 to 0xe8587) | | | | | | | | | | |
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
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6d60 to 0x40ca48a, code of the binary 0x4000 to 0xe8587) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8090 to 0x40e2473, code of the binary 0x4000 to 0xec0d7) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8090 to 0x40e9a11, code of the binary 0x4000 to 0xec0d7) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f20 to 0x40c7a8a, code of the binary 0x4000 to 0xe8587) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8090 to 0x40e45e8, code of the binary 0x4000 to 0xec0d7) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8090 to 0x40eb05c, code of the binary 0x4000 to 0xec0d7) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8090 to 0x40ea307, code of the binary 0x4000 to 0xec0d7) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f20 to 0x40c939a, code of the binary 0x4000 to 0xe8587) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x630f0 to 0x40e41dd, code of the binary 0x4000 to 0xec0d7) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x630f0 to 0x40e46f1, code of the binary 0x4000 to 0xec0d7) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x630f0 to 0x40e3e9f, code of the binary 0x4000 to 0xec0d7) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630f0 to 0x40e40ce, code of the binary 0x4000 to 0xec0d7) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62f80 to 0x40c754c, code of the binary 0x4000 to 0xe8587) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x630f0 to 0x40e2e65, code of the binary 0x4000 to 0xec0d7) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f20 to 0x40e06c0, code of the binary 0x4000 to 0xe8587) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x8090 to 0x40ea2dd, code of the binary 0x4000 to 0xec0d7) |

### Workloads where the library side is not leaner

None.

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
