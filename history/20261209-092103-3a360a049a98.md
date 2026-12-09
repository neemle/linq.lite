# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 3a360a049a981b92ae6aaf2ab6ff29116570d5b3
- run: 48267014105 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-09 09:21:01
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
| where-select-sum | filter/project/aggregate | Compiled | 1124.1 | 8605.5 | 1130.8 | 8613.4 | 7.62x | 0.000 | 144.000 | 75 / 75 | 66448 / 8681 |
| where-captured-count | filter/project/aggregate | Compiled | 98.5 | 1428.1 | 100.3 | 1428.5 | 14.24x | 0.000 | 0.000 | 70 / 75 | 692925 / 52485 |
| select-captured-sum | filter/project/aggregate | Compiled | 640.0 | 8628.7 | 640.5 | 8638.4 | 13.49x | 0.000 | 88.000 | 75 / 75 | 117144 / 8635 |
| where-select-toarray | filter/project/aggregate | Compiled | 1155.2 | 11109.7 | 1181.6 | 11146.7 | 9.43x | 2024.000 | 2168.000 | 52 / 75 | 44258 / 6657 |
| orderby-toarray | sort | Compiled | 3712.5 | 28452.5 | 3778.6 | 28668.3 | 7.59x | 4024.000 | 16288.000 | 75 / 74 | 19639 / 2575 |
| orderby-first | sort | Compiled | 789.9 | 22817.6 | 790.7 | 22914.5 | 28.98x | 0.000 | 12264.000 | 75 / 75 | 94839 / 3274 |
| distinct-toarray | set operators | Compiled | 2653.7 | 19758.8 | 2692.1 | 20005.3 | 7.43x | 4216.000 | 62680.000 | 75 / 70 | 27104 / 3548 |
| intersect-toarray | set operators | Compiled | 2387.4 | 14112.4 | 2402.4 | 14248.1 | 5.93x | 2216.000 | 10640.000 | 72 / 75 | 29314 / 5252 |
| except-count | set operators | Compiled | 2378.8 | 13301.8 | 2383.7 | 13478.5 | 5.65x | 192.000 | 26320.000 | 75 / 73 | 31421 / 5477 |
| union-toarray | set operators | Compiled | 3764.1 | 23826.0 | 3799.8 | 24262.8 | 6.39x | 4216.000 | 62720.000 | 74 / 72 | 19638 / 2984 |
| join-toarray | join | Compiled | 5781.2 | 31686.5 | 5913.2 | 31900.4 | 5.39x | 10168.000 | 56536.000 | 73 / 74 | 12599 / 2316 |
| join-count | join | Compiled | 4638.2 | 25821.9 | 4660.9 | 25899.7 | 5.56x | 6144.000 | 52512.000 | 74 / 75 | 15848 / 2898 |
| groupby-select-key | group-by | Compiled | 2433.6 | 18724.5 | 2438.8 | 18855.9 | 7.73x | 496.000 | 32176.000 | 75 / 75 | 30738 / 4045 |
| groupby-count | group-by | Compiled | 2367.1 | 17057.3 | 2370.5 | 17298.7 | 7.30x | 80.000 | 31704.000 | 75 / 75 | 31614 / 4490 |
| todictionary | ToDictionary | Compiled | 5209.5 | 5913.3 | 5271.5 | 5965.2 | 1.13x | 22192.000 | 22192.000 | 69 / 72 | 13460 / 12611 |
| sum-selector | numeric terminals | Compiled | 463.2 | 4164.0 | 463.5 | 4167.9 | 8.99x | 0.000 | 32.000 | 75 / 75 | 161687 / 17920 |
| average-selector | numeric terminals | Compiled | 598.7 | 4400.7 | 599.3 | 4412.8 | 7.36x | 0.000 | 32.000 | 75 / 75 | 125159 / 16923 |
| max-selector | numeric terminals | Compiled | 1069.5 | 4504.9 | 1071.6 | 4513.2 | 4.21x | 0.000 | 32.000 | 73 / 75 | 68450 / 16620 |
| any-predicate | search terminals | Compiled | 50.0 | 345.5 | 50.1 | 345.6 | 6.90x | 0.000 | 0.000 | 75 / 75 | 1506211 / 217025 |
| first-predicate | search terminals | Compiled | 46.2 | 328.4 | 46.3 | 330.6 | 7.14x | 0.000 | 0.000 | 76 / 76 | 1648607 / 227869 |
| count-predicate | search terminals | Compiled | 113.4 | 1432.9 | 113.5 | 1433.5 | 12.63x | 0.000 | 0.000 | 76 / 75 | 666919 / 52156 |
| aggregate-seed | search terminals | Compiled | 443.5 | 1042.4 | 443.9 | 1042.9 | 2.35x | 0.000 | 0.000 | 75 / 75 | 169143 / 71953 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1017.6 | 11411.7 | 1018.3 | 11428.1 | 11.22x | 0.000 | 408.000 | 75 / 75 | 73674 / 6537 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1492.8 | 1483.8 | 1498.0 | 1488.4 | 0.99x | 0.000 | 0.000 | 74 / 75 | 49990 / 50103 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 5573.3 | 5552.0 | 5643.1 | 5590.8 | 0.99x | 32.000 | 32.000 | 75 / 74 | 13373 / 13423 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1014.6 | 1015.5 | 1018.2 | 1020.4 | 1.00x | 0.000 | 0.000 | 74 / 74 | 73069 / 72638 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1017.5 | 1018.3 | 1021.8 | 1021.3 | 1.00x | 0.000 | 0.000 | 75 / 74 | 72560 / 72144 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3110.0 | 10995.6 | 3112.2 | 11006.8 | 3.54x | 0.000 | 408.000 | 75 / 75 | 24123 / 6807 |
| append-sum | kept on the BCL | Compiled | 279.3 | 9648.7 | 279.4 | 9679.5 | 34.64x | 0.000 | 88.000 | 75 / 75 | 268615 / 7777 |
| union-sum | kept on the BCL | Compiled | 7903.6 | 23220.2 | 7923.3 | 23431.1 | 2.96x | 256.000 | 58696.000 | 75 / 70 | 9497 / 2972 |
| sequenceequal | kept on the BCL | Compiled | 3.0 | 55.5 | 3.2 | 55.8 | 17.58x | 0.000 | 120.000 | 75 / 76 | 23384226 / 1346229 |
| tolookup-count | kept on the BCL | Compiled | 6400.4 | 9242.6 | 6468.3 | 9326.1 | 1.44x | 12992.000 | 13024.000 | 74 / 72 | 11240 / 7921 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1055.9 | 2.6 | 1073.2 | 415.31x | 0.000 | 6464.000 | 75 / 74 | 28993686 / 68104 |

## Change since the previous report

Previous report: commit 915cd5d2de71604040b3128d00eb3f6c832a7ca7, run 48251029278 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 7.63x -> 7.62x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 14.45x -> 14.24x | 6.99x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 13.48x -> 13.49x | 8.51x -> 8.48x | 0.000 -> 0.000 |
| where-select-toarray | 9.25x -> 9.43x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.47x -> 7.59x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 29.13x -> 28.98x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.73x -> 7.43x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.82x -> 5.93x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.84x -> 5.65x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.66x -> 6.39x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.33x -> 5.39x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.62x -> 5.56x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.91x -> 7.73x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.44x -> 7.30x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.18x -> 1.13x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 8.98x -> 8.99x | 5.11x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 7.37x -> 7.36x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 4.21x -> 4.21x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.91x -> 6.90x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.17x -> 7.14x | 4.74x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 12.63x -> 12.63x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 2.35x -> 2.35x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| append-prepend-count | 11.21x -> 11.22x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 0.99x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.99x -> 0.99x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 3.54x -> 3.54x | 3.54x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 34.70x -> 34.64x | 16.07x -> 15.98x | 0.000 -> 0.000 |
| union-sum | 3.10x -> 2.96x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 18.39x -> 17.58x | 11.00x -> 11.00x | 0.000 -> 0.000 |
| tolookup-count | 1.45x -> 1.44x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 433.52x -> 415.31x | 478.90x -> 478.90x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.99x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83706 | 4.64x |
| where-captured-count | 1797 | 12558 | 6.99x |
| select-captured-sum | 10071 | 85383 | 8.48x |
| where-select-toarray | 15622 | 94613 | 6.06x |
| orderby-toarray | 77447 | 548124 | 7.08x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48933 | 232216 | 4.75x |
| intersect-toarray | 48871 | 185860 | 3.80x |
| except-count | 47789 | 208425 | 4.36x |
| union-toarray | 72485 | 297927 | 4.11x |
| join-toarray | 115793 | 389189 | 3.36x |
| join-count | 90096 | 370358 | 4.11x |
| groupby-select-key | 50759 | 218196 | 4.30x |
| groupby-count | 48468 | 204257 | 4.21x |
| todictionary | 89527 | 101629 | 1.14x |
| sum-selector | 9029 | 46129 | 5.11x |
| average-selector | 14042 | 47141 | 3.36x |
| max-selector | 21056 | 55139 | 2.62x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3535 | 4.74x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 7026 | 11054 | 1.57x |
| append-prepend-count | 21806 | 120379 | 5.52x |
| shape-old-emission | 32862 | 32862 | 1.00x |
| shape-state-machine | 68242 | 68239 | 1.00x |
| shape-inline-duplicate | 21799 | 21799 | 1.00x |
| shape-local-function | 21800 | 21802 | 1.00x |
| append-prepend-captured | 42267 | 149475 | 3.54x |
| append-sum | 6033 | 96409 | 15.98x |
| union-sum | 112930 | 290249 | 2.57x |
| sequenceequal | 60 | 660 | 11.00x |
| tolookup-count | 105954 | 147087 | 1.39x |
| chunk-count | 34 | 16206 | 478.90x |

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

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
