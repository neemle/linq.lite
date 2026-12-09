# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 5a00b69a87370269ff4492f2fa8b2e89f493eacb
- run: 48201702626 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-09 01:19:31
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
| where-select-sum | filter/project/aggregate | Compiled | 1095.7 | 8462.8 | 1101.4 | 8473.4 | 7.69x | 0.000 | 144.000 | 75 / 75 | 67909 / 8856 |
| where-captured-count | filter/project/aggregate | Compiled | 112.8 | 1431.9 | 113.1 | 1432.9 | 12.67x | 0.000 | 0.000 | 73 / 75 | 647337 / 52288 |
| select-captured-sum | filter/project/aggregate | Compiled | 639.9 | 8655.8 | 640.8 | 8662.3 | 13.52x | 0.000 | 88.000 | 75 / 75 | 116879 / 8648 |
| where-select-toarray | filter/project/aggregate | Compiled | 1106.8 | 11032.0 | 1131.4 | 11068.7 | 9.78x | 2024.000 | 2168.000 | 51 / 74 | 45702 / 6723 |
| orderby-toarray | sort | Compiled | 3748.1 | 28456.2 | 3781.4 | 28722.8 | 7.60x | 4024.000 | 16288.000 | 71 / 74 | 18511 / 2540 |
| orderby-first | sort | Compiled | 790.4 | 22719.9 | 791.0 | 22787.2 | 28.81x | 0.000 | 12264.000 | 74 / 75 | 93707 / 3283 |
| distinct-toarray | set operators | Compiled | 2690.8 | 19059.9 | 2749.9 | 19757.9 | 7.18x | 4216.000 | 62680.000 | 73 / 68 | 26392 / 3442 |
| intersect-toarray | set operators | Compiled | 2410.7 | 13846.1 | 2453.7 | 14011.4 | 5.71x | 2216.000 | 10640.000 | 75 / 75 | 30314 / 5362 |
| except-count | set operators | Compiled | 2401.9 | 13408.5 | 2436.8 | 13599.1 | 5.58x | 192.000 | 26320.000 | 75 / 74 | 30993 / 5465 |
| union-toarray | set operators | Compiled | 3802.2 | 23598.2 | 3882.4 | 23907.3 | 6.16x | 4216.000 | 62720.000 | 75 / 73 | 19199 / 3219 |
| join-toarray | join | Compiled | 5761.2 | 33326.0 | 5836.0 | 33628.2 | 5.76x | 10168.000 | 56536.000 | 74 / 76 | 12330 / 2252 |
| join-count | join | Compiled | 4518.9 | 27550.3 | 4658.8 | 27714.0 | 5.95x | 6144.000 | 52512.000 | 76 / 74 | 16037 / 2662 |
| groupby-select-key | group-by | Compiled | 2438.3 | 19162.2 | 2440.8 | 19193.1 | 7.86x | 496.000 | 32176.000 | 75 / 74 | 30337 / 3867 |
| groupby-count | group-by | Compiled | 2374.6 | 17312.6 | 2376.0 | 17399.7 | 7.32x | 80.000 | 31704.000 | 72 / 75 | 31496 / 4302 |
| todictionary | ToDictionary | Compiled | 4938.7 | 5904.3 | 5076.8 | 5985.1 | 1.18x | 22192.000 | 22192.000 | 68 / 73 | 12889 / 12422 |
| sum-selector | numeric terminals | Compiled | 463.4 | 4162.0 | 464.2 | 4168.3 | 8.98x | 0.000 | 32.000 | 71 / 75 | 153275 / 18014 |
| average-selector | numeric terminals | Compiled | 598.9 | 4415.4 | 599.2 | 4421.6 | 7.38x | 0.000 | 32.000 | 75 / 75 | 124800 / 16931 |
| max-selector | numeric terminals | Compiled | 1069.2 | 4501.8 | 1071.2 | 4509.5 | 4.21x | 0.000 | 32.000 | 75 / 75 | 69892 / 16649 |
| any-predicate | search terminals | Compiled | 49.4 | 345.4 | 49.5 | 345.9 | 6.98x | 0.000 | 0.000 | 76 / 75 | 1530213 / 217116 |
| first-predicate | search terminals | Compiled | 44.6 | 329.5 | 44.8 | 331.6 | 7.41x | 0.000 | 0.000 | 74 / 75 | 1660610 / 226081 |
| count-predicate | search terminals | Compiled | 106.9 | 1436.9 | 107.1 | 1466.5 | 13.69x | 0.000 | 0.000 | 74 / 75 | 689078 / 52095 |
| aggregate-seed | search terminals | Compiled | 443.8 | 1041.5 | 444.4 | 1042.7 | 2.35x | 0.000 | 0.000 | 75 / 75 | 168757 / 72015 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 5872.9 | 11505.6 | 5880.7 | 11514.4 | 1.96x | 32.000 | 408.000 | 75 / 75 | 12766 / 6508 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1470.0 | 1475.2 | 1479.9 | 1479.7 | 1.00x | 0.000 | 0.000 | 75 / 75 | 50509 / 50259 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 5583.4 | 5296.3 | 5589.9 | 5303.2 | 0.95x | 32.000 | 32.000 | 75 / 75 | 13395 / 14070 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1015.6 | 1013.2 | 1016.4 | 1014.4 | 1.00x | 0.000 | 0.000 | 75 / 75 | 73701 / 73911 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1007.0 | 1005.1 | 1007.8 | 1006.1 | 1.00x | 0.000 | 0.000 | 73 / 75 | 71936 / 74576 |
| append-sum | kept on the BCL | Compiled | 4426.3 | 9128.8 | 4430.7 | 9163.7 | 2.07x | 32.000 | 88.000 | 75 / 75 | 16924 / 8204 |
| union-sum | kept on the BCL | Compiled | 8237.2 | 23372.3 | 8249.8 | 23821.2 | 2.89x | 256.000 | 58696.000 | 75 / 74 | 9089 / 3092 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 56.5 | 3.1 | 57.0 | 18.56x | 0.000 | 120.000 | 82 / 76 | 26525745 / 1318401 |
| tolookup-count | kept on the BCL | Compiled | 6470.2 | 9153.2 | 6524.9 | 9219.7 | 1.41x | 12992.000 | 13024.000 | 73 / 75 | 11044 / 8167 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1119.7 | 2.6 | 1133.1 | 437.48x | 0.000 | 6464.000 | 75 / 69 | 28998096 / 60767 |

## Change since the previous report

Previous report: commit b60eac1de1ca9f9aca9283d4b6c3c193b2655935, run 48195056470 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.81x -> 7.69x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 10.81x -> 12.67x | 6.98x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 21.68x -> 13.52x | 8.48x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 11.74x -> 9.78x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.88x -> 7.60x | 7.09x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 26.77x -> 28.81x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.62x -> 7.18x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.14x -> 5.71x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.49x -> 5.58x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.62x -> 6.16x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.45x -> 5.76x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.47x -> 5.95x | 4.10x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.07x -> 7.86x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.65x -> 7.32x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.19x -> 1.18x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 16.00x -> 8.98x | 5.13x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 9.28x -> 7.38x | 3.35x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 5.47x -> 4.21x | 2.61x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.79x -> 6.98x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 10.50x -> 7.41x | 4.75x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 20.09x -> 13.69x | 6.85x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.07x -> 2.35x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| append-prepend-count | new row | - -> 1.76x | - -> 32.000 |
| shape-old-emission | new row | - -> 1.00x | - -> 0.000 |
| shape-state-machine | new row | - -> 1.00x | - -> 32.000 |
| shape-inline-duplicate | new row | - -> 1.00x | - -> 0.000 |
| shape-local-function | new row | - -> 1.00x | - -> 0.000 |
| append-sum | 2.40x -> 2.07x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 2.36x -> 2.89x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 14.91x -> 18.56x | 11.01x -> 11.03x | 0.000 -> 0.000 |
| tolookup-count | 1.28x -> 1.41x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 384.92x -> 437.48x | 468.17x -> 477.83x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.95x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83706 | 4.64x |
| where-captured-count | 1797 | 12558 | 6.99x |
| select-captured-sum | 10033 | 85383 | 8.51x |
| where-select-toarray | 15628 | 94600 | 6.05x |
| orderby-toarray | 77448 | 548120 | 7.08x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48938 | 232217 | 4.75x |
| intersect-toarray | 48873 | 185861 | 3.80x |
| except-count | 47792 | 208422 | 4.36x |
| union-toarray | 72477 | 297934 | 4.11x |
| join-toarray | 115792 | 389248 | 3.36x |
| join-count | 90094 | 370355 | 4.11x |
| groupby-select-key | 50763 | 218184 | 4.30x |
| groupby-count | 48471 | 204261 | 4.21x |
| todictionary | 89519 | 101661 | 1.14x |
| sum-selector | 9029 | 46129 | 5.11x |
| average-selector | 14042 | 47140 | 3.36x |
| max-selector | 21056 | 55138 | 2.62x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3536 | 4.74x |
| count-predicate | 1795 | 12555 | 7.00x |
| aggregate-seed | 7026 | 11055 | 1.57x |
| append-prepend-count | 68247 | 120380 | 1.76x |
| shape-old-emission | 32862 | 32862 | 1.00x |
| shape-state-machine | 68240 | 68239 | 1.00x |
| shape-inline-duplicate | 21799 | 21799 | 1.00x |
| shape-local-function | 21800 | 21800 | 1.00x |
| append-sum | 46145 | 96408 | 2.09x |
| union-sum | 112933 | 290256 | 2.57x |
| sequenceequal | 60 | 662 | 11.03x |
| tolookup-count | 105956 | 147087 | 1.39x |
| chunk-count | 34 | 16205 | 477.83x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3282 instructions in 42 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7321 instructions in 183 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query23 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 123 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query27 | 37 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 27 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 22 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 9 of 32 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query27` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 1793 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass1_0___Workload...` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query25` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query24`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14927 | 375 | 11.0 | 0.0 | 0.0 | 3630 | 511 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d2c1 to 0x40ea651, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6db0 to 0x40caf8a, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533308 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query22` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query21`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47313 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48120 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47734 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x80e0 to 0x40e30b3, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query18`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70849 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f70 to 0x40c858a, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query16`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x80e0 to 0x40e5228, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query15` | 50447 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x80e0 to 0x40ebc9c, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query14` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x80e0 to 0x40eaf47, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f70 to 0x40c9e9a, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x80e0 to 0x40e509d, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query12` | 9026 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63140 to 0x40e4e1d, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 14040 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63140 to 0x40e5331, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 21053 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63140 to 0x40e4adf, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_54` | 3913 | 95 | 322 | 322 | 0.0 | 647 | 0.0 | 10.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 741 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_55` | 3531 | 106 | 248 | 248 | 0.0 | 499 | 0.0 | 10.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_56` | 12552 | 85 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 10.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 7022 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__1_57` | 11052 | 79 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 9.0 | 7.0 | 0.0 |
| append-prepend-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| append-prepend-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e2eac, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| shape-old-emission | library | `LinqLiteDemo_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-old-emission | plain | `LinqLiteDemoBaseline_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-state-machine | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| shape-state-machine | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63140 to 0x40c85bc, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| shape-inline-duplicate | library | `LinqLiteDemo_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-inline-duplicate | plain | `LinqLiteDemoBaseline_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | library | `LinqLiteDemo_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | plain | `LinqLiteDemoBaseline_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x80e0 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__29`, `LinqLiteDemo_Program__Main` | 60.0 | 495 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63140 to 0x40e3aa5, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f70 to 0x40e11c0, code of the binary 0x4000 to 0xe9087) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x80e0 to 0x40e49ec, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__31` | 35.0 | 474 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 67.0 | 7.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x80e0 to 0x40eaf1d, code of the binary 0x4000 to 0xecd17) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63140 to 0x40e4d0e, code of the binary 0x4000 to 0xecd17) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d2c1 to 0x40ea651, code of the binary 0x4000 to 0xecd17) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6db0 to 0x40caf8a, code of the binary 0x4000 to 0xe9087) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x80e0 to 0x40e30b3, code of the binary 0x4000 to 0xecd17) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x80e0 to 0x40ea651, code of the binary 0x4000 to 0xecd17) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7f70 to 0x40c858a, code of the binary 0x4000 to 0xe9087) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x80e0 to 0x40e5228, code of the binary 0x4000 to 0xecd17) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x80e0 to 0x40ebc9c, code of the binary 0x4000 to 0xecd17) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x80e0 to 0x40eaf47, code of the binary 0x4000 to 0xecd17) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7f70 to 0x40c9e9a, code of the binary 0x4000 to 0xe9087) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63140 to 0x40e4e1d, code of the binary 0x4000 to 0xecd17) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63140 to 0x40e5331, code of the binary 0x4000 to 0xecd17) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63140 to 0x40e4adf, code of the binary 0x4000 to 0xecd17) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| append-prepend-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) |
| shape-old-emission | Hand-written | same | it executes 32860 instructions per operation against 32860 |
| shape-state-machine | Hand-written | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) |
| shape-inline-duplicate | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| shape-local-function | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| append-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x62fd0 to 0x40c804c, code of the binary 0x4000 to 0xe9087) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63140 to 0x40e3aa5, code of the binary 0x4000 to 0xecd17) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7f70 to 0x40e11c0, code of the binary 0x4000 to 0xe9087) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x80e0 to 0x40eaf1d, code of the binary 0x4000 to 0xecd17) |

### Workloads where the library side is not leaner

- shape-old-emission (Hand-written): same; it executes 32860 instructions per operation against 32860
- shape-inline-duplicate (Hand-written): same; it executes 21796 instructions per operation against 21796
- shape-local-function (Hand-written): same; it executes 21796 instructions per operation against 21796

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, append-prepend-count, shape-state-machine, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
