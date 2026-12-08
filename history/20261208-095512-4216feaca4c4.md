# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 4216feaca4c4cd97c2d795f66b2edae899f2f053
- run: 48029082294 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 09:55:11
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
| where-select-sum | filter/project/aggregate | Compiled | 1133.7 | 9511.1 | 1141.4 | 9528.6 | 8.35x | 0.000 | 144.000 | 74 / 75 | 62935 / 7878 |
| where-captured-count | filter/project/aggregate | Compiled | 97.0 | 1431.8 | 97.7 | 1432.9 | 14.66x | 0.000 | 0.000 | 68 / 75 | 700293 / 52385 |
| select-captured-sum | filter/project/aggregate | Compiled | 421.1 | 9169.0 | 421.5 | 9182.2 | 21.78x | 0.000 | 88.000 | 75 / 75 | 177312 / 8183 |
| where-select-toarray | filter/project/aggregate | Compiled | 1104.5 | 12007.6 | 1143.7 | 12032.5 | 10.52x | 2024.000 | 2168.000 | 51 / 75 | 44357 / 6245 |
| orderby-toarray | sort | Compiled | 3733.4 | 28276.1 | 3806.4 | 28710.9 | 7.54x | 4024.000 | 16288.000 | 66 / 73 | 19729 / 2521 |
| orderby-first | sort | Compiled | 790.5 | 22914.9 | 791.8 | 23033.4 | 29.09x | 0.000 | 12264.000 | 75 / 75 | 94740 / 3250 |
| distinct-toarray | set operators | Compiled | 2720.7 | 20119.2 | 2760.0 | 20403.2 | 7.39x | 4216.000 | 62680.000 | 74 / 70 | 26928 / 3423 |
| intersect-toarray | set operators | Compiled | 2412.0 | 14727.2 | 2424.6 | 14825.5 | 6.11x | 2216.000 | 10640.000 | 75 / 75 | 30732 / 4959 |
| except-count | set operators | Compiled | 2397.8 | 14394.8 | 2402.3 | 14508.9 | 6.04x | 192.000 | 26320.000 | 75 / 74 | 31231 / 5040 |
| union-toarray | set operators | Compiled | 3762.4 | 24983.1 | 3855.5 | 25229.7 | 6.54x | 4216.000 | 62720.000 | 75 / 75 | 19573 / 2874 |
| join-toarray | join | Compiled | 5825.9 | 33189.2 | 5886.9 | 33357.8 | 5.67x | 10168.000 | 56536.000 | 75 / 74 | 12681 / 2212 |
| join-count | join | Compiled | 4568.5 | 27787.8 | 4681.6 | 27944.2 | 5.97x | 6144.000 | 52512.000 | 75 / 76 | 16205 / 2705 |
| groupby-select-key | group-by | Compiled | 2450.1 | 19927.8 | 2455.5 | 20291.1 | 8.26x | 496.000 | 32176.000 | 75 / 72 | 30651 / 3547 |
| groupby-count | group-by | Compiled | 2372.5 | 17950.5 | 2374.4 | 18069.0 | 7.61x | 80.000 | 31704.000 | 75 / 74 | 31556 / 4066 |
| todictionary | ToDictionary | Compiled | 4947.4 | 6070.9 | 5095.9 | 6141.9 | 1.21x | 22192.000 | 22192.000 | 68 / 73 | 13423 / 11754 |
| sum-selector | numeric terminals | Compiled | 277.9 | 4701.6 | 277.9 | 4705.4 | 16.93x | 0.000 | 32.000 | 75 / 75 | 270102 / 15943 |
| average-selector | numeric terminals | Compiled | 430.8 | 4948.5 | 431.4 | 4952.7 | 11.48x | 0.000 | 32.000 | 75 / 75 | 173742 / 15130 |
| max-selector | numeric terminals | Compiled | 917.3 | 5031.2 | 918.3 | 5035.4 | 5.48x | 0.000 | 32.000 | 75 / 75 | 81502 / 14921 |
| any-predicate | search terminals | Compiled | 52.5 | 346.9 | 52.6 | 347.1 | 6.60x | 0.000 | 0.000 | 75 / 75 | 1420706 / 216370 |
| first-predicate | search terminals | Compiled | 44.1 | 328.7 | 44.6 | 331.6 | 7.44x | 0.000 | 0.000 | 75 / 75 | 1664793 / 226078 |
| count-predicate | search terminals | Compiled | 111.6 | 1436.0 | 112.0 | 1437.9 | 12.84x | 0.000 | 0.000 | 75 / 75 | 671803 / 51964 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1045.0 | 275.5 | 1045.5 | 3.79x | 0.000 | 0.000 | 75 / 75 | 271802 / 71261 |
| append-sum | kept on the BCL | Compiled | 790.6 | 9673.1 | 990.0 | 9688.7 | 9.79x | 0.000 | 88.000 | 63 / 75 | 63992 / 7744 |
| union-sum | kept on the BCL | Compiled | 8183.0 | 24886.6 | 8211.8 | 25039.0 | 3.05x | 256.000 | 58696.000 | 75 / 71 | 9147 / 2751 |
| sequenceequal | kept on the BCL | Compiled | 3.4 | 57.7 | 3.4 | 57.9 | 16.82x | 0.000 | 120.000 | 73 / 75 | 20936207 / 1266110 |
| tolookup-count | kept on the BCL | Compiled | 6377.6 | 9880.8 | 6472.2 | 9969.4 | 1.54x | 12992.000 | 13024.000 | 70 / 75 | 11329 / 7412 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1104.5 | 2.6 | 1127.6 | 434.85x | 0.000 | 6464.000 | 75 / 72 | 28965921 / 60122 |

## Change since the previous report

Previous report: commit c37c7bd55d0c96159c14726a47e1422474431424, run 48025575231 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.72x -> 8.35x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 13.06x -> 14.66x | 6.98x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 21.83x -> 21.78x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.05x -> 10.52x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.58x -> 7.54x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.42x -> 29.09x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.75x -> 7.39x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.01x -> 6.11x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.51x -> 6.04x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.91x -> 6.54x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.52x -> 5.67x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.91x -> 5.97x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 4.66x -> 8.26x | 2.54x -> 4.30x | 6416.000 -> 496.000 |
| groupby-count | 4.34x -> 7.61x | 2.53x -> 4.21x | 6000.000 -> 80.000 |
| todictionary | 1.19x -> 1.21x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.86x -> 16.93x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.45x -> 11.48x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.48x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 6.57x -> 6.60x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.38x -> 7.44x | 4.73x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 12.85x -> 12.84x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.79x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 11.31x -> 9.79x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 3.46x -> 3.05x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.21x -> 16.82x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.51x -> 1.54x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 479.44x -> 434.85x | 470.08x -> 470.08x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1799 | 12557 | 6.98x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94604 | 6.05x |
| orderby-toarray | 77284 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48939 | 232223 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 115792 | 389187 | 3.36x |
| join-count | 90273 | 370360 | 4.10x |
| groupby-select-key | 50753 | 217990 | 4.30x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7030 | 46127 | 6.56x |
| average-selector | 10047 | 47138 | 4.69x |
| max-selector | 19047 | 55136 | 2.89x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 16061 | 96404 | 6.00x |
| union-sum | 112898 | 290234 | 2.57x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105953 | 147087 | 1.39x |
| chunk-count | 34 | 16030 | 470.08x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3101 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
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
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 46 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
