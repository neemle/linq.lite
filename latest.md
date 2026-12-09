# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: f894bb37afdfb27bf844068fa61ba78a94da527e
- run: 48283441914 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-09 10:54:06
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
| where-select-sum | filter/project/aggregate | Compiled | 1055.0 | 13025.5 | 1056.6 | 13735.5 | 13.00x | 0.000 | 144.000 | 75 / 75 | 71343 / 5196 |
| where-captured-count | filter/project/aggregate | Compiled | 164.2 | 1775.9 | 164.5 | 1780.4 | 10.82x | 0.000 | 0.000 | 72 / 75 | 438408 / 42155 |
| select-captured-sum | filter/project/aggregate | Compiled | 650.2 | 15047.5 | 651.2 | 15066.3 | 23.14x | 0.000 | 88.000 | 73 / 75 | 111478 / 4984 |
| where-select-toarray | filter/project/aggregate | Compiled | 1444.0 | 15828.9 | 1461.4 | 16783.6 | 11.48x | 2024.000 | 2168.000 | 74 / 73 | 51823 / 4325 |
| orderby-toarray | sort | Compiled | 5742.8 | 40090.0 | 5769.0 | 40807.7 | 7.07x | 4024.000 | 16288.000 | 75 / 74 | 13049 / 1840 |
| orderby-first | sort | Compiled | 1180.5 | 31845.6 | 1182.6 | 32092.3 | 27.14x | 0.000 | 12264.000 | 75 / 75 | 63614 / 2345 |
| distinct-toarray | set operators | Compiled | 3894.5 | 25218.8 | 4093.4 | 25798.2 | 6.30x | 4216.000 | 62680.000 | 63 / 72 | 15099 / 2785 |
| intersect-toarray | set operators | Compiled | 3334.9 | 19841.2 | 3362.7 | 20572.8 | 6.12x | 2216.000 | 10640.000 | 75 / 69 | 22239 / 3784 |
| except-count | set operators | Compiled | 3447.6 | 18189.7 | 3456.1 | 18446.9 | 5.34x | 192.000 | 26320.000 | 71 / 74 | 21617 / 3811 |
| union-toarray | set operators | Compiled | 5701.4 | 32320.0 | 5726.3 | 32905.1 | 5.75x | 4216.000 | 62720.000 | 74 / 76 | 12988 / 2252 |
| join-toarray | join | Compiled | 8558.7 | 47240.9 | 8605.9 | 47740.6 | 5.55x | 10168.000 | 56536.000 | 75 / 76 | 8773 / 1582 |
| join-count | join | Compiled | 6269.9 | 40783.1 | 6299.6 | 41333.8 | 6.56x | 6144.000 | 52512.000 | 75 / 74 | 11912 / 1786 |
| groupby-select-key | group-by | Compiled | 3476.0 | 24001.3 | 3486.6 | 24204.7 | 6.94x | 496.000 | 32176.000 | 75 / 75 | 21522 / 3105 |
| groupby-count | group-by | Compiled | 3260.3 | 21144.0 | 3267.5 | 21274.2 | 6.51x | 80.000 | 31704.000 | 75 / 73 | 23061 / 3511 |
| todictionary | ToDictionary | Compiled | 6341.6 | 8247.6 | 6371.0 | 8317.6 | 1.31x | 22192.000 | 22192.000 | 73 / 74 | 11380 / 9080 |
| sum-selector | numeric terminals | Compiled | 507.4 | 6864.4 | 507.7 | 6879.1 | 13.55x | 0.000 | 32.000 | 75 / 75 | 147047 / 10901 |
| average-selector | numeric terminals | Compiled | 941.1 | 6874.0 | 942.0 | 6887.4 | 7.31x | 0.000 | 32.000 | 70 / 72 | 79696 / 9183 |
| max-selector | numeric terminals | Compiled | 1440.8 | 7130.2 | 1443.6 | 7271.0 | 5.04x | 0.000 | 32.000 | 73 / 75 | 50906 / 9445 |
| any-predicate | search terminals | Compiled | 76.4 | 510.4 | 76.6 | 511.0 | 6.67x | 0.000 | 0.000 | 76 / 75 | 986507 / 146679 |
| first-predicate | search terminals | Compiled | 44.9 | 472.0 | 44.9 | 472.7 | 10.52x | 0.000 | 0.000 | 75 / 75 | 1670572 / 158558 |
| count-predicate | search terminals | Compiled | 88.0 | 1770.4 | 88.2 | 1772.6 | 20.10x | 0.000 | 0.000 | 75 / 71 | 848457 / 40065 |
| aggregate-seed | search terminals | Compiled | 509.0 | 1560.8 | 509.5 | 1563.0 | 3.07x | 0.000 | 0.000 | 76 / 75 | 148393 / 47837 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1658.3 | 17983.3 | 1662.6 | 18063.1 | 10.86x | 0.000 | 408.000 | 75 / 75 | 45186 / 3970 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 2556.6 | 2553.5 | 2562.7 | 2560.4 | 1.00x | 0.000 | 0.000 | 75 / 75 | 29126 / 29299 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7836.3 | 8130.6 | 7877.3 | 8143.7 | 1.03x | 32.000 | 32.000 | 75 / 75 | 9535 / 9153 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1658.8 | 1657.2 | 1660.9 | 1660.0 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45338 / 45257 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1655.2 | 1657.6 | 1660.8 | 1662.3 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45344 / 45031 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3826.1 | 18064.5 | 3828.0 | 18080.7 | 4.72x | 0.000 | 408.000 | 74 / 75 | 19584 / 4149 |
| append-sum | kept on the BCL | Compiled | 327.3 | 15446.9 | 331.9 | 16258.7 | 48.99x | 0.000 | 88.000 | 74 / 76 | 230543 / 4612 |
| union-sum | kept on the BCL | Compiled | 12120.3 | 30778.5 | 12287.8 | 31231.8 | 2.54x | 256.000 | 58696.000 | 76 / 74 | 6202 / 2306 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 79.3 | 5.0 | 79.6 | 16.00x | 0.000 | 120.000 | 75 / 75 | 15069933 / 926954 |
| tolookup-count | kept on the BCL | Compiled | 11483.7 | 14198.0 | 11564.9 | 14295.2 | 1.24x | 12992.000 | 13024.000 | 74 / 71 | 6410 / 4942 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1358.7 | 3.7 | 1370.1 | 367.22x | 0.000 | 6464.000 | 75 / 70 | 20115601 / 51099 |

## Change since the previous report

Previous report: commit 3a360a049a981b92ae6aaf2ab6ff29116570d5b3, run 48267014105 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 7.62x -> 13.00x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 14.24x -> 10.82x | 6.99x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 13.49x -> 23.14x | 8.48x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 9.43x -> 11.48x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.59x -> 7.07x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 28.98x -> 27.14x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.43x -> 6.30x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.93x -> 6.12x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.65x -> 5.34x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.39x -> 5.75x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.39x -> 5.55x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.56x -> 6.56x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.73x -> 6.94x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.30x -> 6.51x | 4.21x -> 4.22x | 80.000 -> 80.000 |
| todictionary | 1.13x -> 1.31x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 8.99x -> 13.55x | 5.11x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 7.36x -> 7.31x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 4.21x -> 5.04x | 2.62x -> 2.61x | 0.000 -> 0.000 |
| any-predicate | 6.90x -> 6.67x | 4.25x -> 4.28x | 0.000 -> 0.000 |
| first-predicate | 7.14x -> 10.52x | 4.74x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 12.63x -> 20.10x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 2.35x -> 3.07x | 1.57x -> 1.58x | 0.000 -> 0.000 |
| append-prepend-count | 11.22x -> 10.86x | 5.52x -> 5.51x | 0.000 -> 0.000 |
| shape-old-emission | 0.99x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.99x -> 1.03x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 3.54x -> 4.72x | 3.54x -> 3.53x | 0.000 -> 0.000 |
| append-sum | 34.64x -> 48.99x | 15.98x -> 16.07x | 0.000 -> 0.000 |
| union-sum | 2.96x -> 2.54x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 17.58x -> 16.00x | 11.00x -> 10.93x | 0.000 -> 0.000 |
| tolookup-count | 1.44x -> 1.24x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 415.31x -> 367.22x | 478.90x -> 477.83x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 1.00x to 1.03x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83706 | 4.64x |
| where-captured-count | 1797 | 12558 | 6.99x |
| select-captured-sum | 10033 | 85347 | 8.51x |
| where-select-toarray | 15622 | 94650 | 6.06x |
| orderby-toarray | 77447 | 548087 | 7.08x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48970 | 232216 | 4.74x |
| intersect-toarray | 48871 | 185855 | 3.80x |
| except-count | 47789 | 208425 | 4.36x |
| union-toarray | 72480 | 297892 | 4.11x |
| join-toarray | 115788 | 389221 | 3.36x |
| join-count | 90102 | 370327 | 4.11x |
| groupby-select-key | 50759 | 218196 | 4.30x |
| groupby-count | 48436 | 204257 | 4.22x |
| todictionary | 89527 | 101624 | 1.14x |
| sum-selector | 9029 | 46129 | 5.11x |
| average-selector | 14042 | 47141 | 3.36x |
| max-selector | 21094 | 55139 | 2.61x |
| any-predicate | 916 | 3920 | 4.28x |
| first-predicate | 746 | 3537 | 4.74x |
| count-predicate | 1795 | 12561 | 7.00x |
| aggregate-seed | 7026 | 11090 | 1.58x |
| append-prepend-count | 21843 | 120379 | 5.51x |
| shape-old-emission | 32867 | 32862 | 1.00x |
| shape-state-machine | 68274 | 68239 | 1.00x |
| shape-inline-duplicate | 21799 | 21794 | 1.00x |
| shape-local-function | 21768 | 21839 | 1.00x |
| append-prepend-captured | 42304 | 149511 | 3.53x |
| append-sum | 5996 | 96372 | 16.07x |
| union-sum | 112930 | 290280 | 2.57x |
| sequenceequal | 60 | 660 | 10.93x |
| tolookup-count | 105954 | 147051 | 1.39x |
| chunk-count | 34 | 16170 | 477.83x |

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
