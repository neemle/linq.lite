# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: f232c776bf44a5d25ccfe0e17aa91007dbc251a4
- run: 47996134986 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 06:01:55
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
| where-select-sum | filter/project/aggregate | Compiled | 1100.0 | 9543.0 | 1107.5 | 9554.8 | 8.63x | 0.000 | 144.000 | 75 / 75 | 67399 / 7873 |
| where-captured-count | filter/project/aggregate | Compiled | 113.4 | 1432.9 | 113.5 | 1435.3 | 12.64x | 0.000 | 0.000 | 76 / 75 | 667277 / 52107 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.1 | 9188.6 | 422.7 | 9202.2 | 21.77x | 0.000 | 88.000 | 75 / 75 | 176731 / 8141 |
| where-select-toarray | filter/project/aggregate | Compiled | 1165.7 | 12030.5 | 1199.3 | 12110.0 | 10.10x | 2024.000 | 2168.000 | 53 / 75 | 45605 / 6235 |
| orderby-toarray | sort | Compiled | 3864.8 | 28507.2 | 3881.3 | 28688.8 | 7.39x | 4024.000 | 16288.000 | 74 / 72 | 19058 / 2520 |
| orderby-first | sort | Compiled | 792.0 | 22978.3 | 792.8 | 23074.9 | 29.11x | 0.000 | 12264.000 | 75 / 75 | 93814 / 3252 |
| distinct-toarray | set operators | Compiled | 2799.0 | 21292.5 | 2817.6 | 21393.5 | 7.59x | 4216.000 | 62680.000 | 75 / 74 | 26452 / 3388 |
| intersect-toarray | set operators | Compiled | 2502.6 | 14934.2 | 2506.4 | 14976.9 | 5.98x | 2216.000 | 10640.000 | 74 / 75 | 29497 / 5014 |
| except-count | set operators | Compiled | 2299.9 | 14882.9 | 2309.2 | 14995.9 | 6.49x | 192.000 | 26320.000 | 75 / 75 | 32378 / 5011 |
| union-toarray | set operators | Compiled | 3904.1 | 26055.0 | 3919.5 | 26448.8 | 6.75x | 4216.000 | 62720.000 | 75 / 75 | 19080 / 2835 |
| join-toarray | join | Compiled | 19688.7 | 33942.0 | 19898.7 | 34062.7 | 1.71x | 56312.000 | 56536.000 | 74 / 74 | 3782 / 2208 |
| join-count | join | Compiled | 17478.2 | 28160.0 | 17560.4 | 28293.2 | 1.61x | 52288.000 | 52512.000 | 75 / 75 | 4281 / 2638 |
| groupby-select-key | group-by | Compiled | 12929.8 | 20147.2 | 13022.5 | 20209.6 | 1.55x | 32016.000 | 32176.000 | 75 / 75 | 5739 / 3726 |
| groupby-count | group-by | Compiled | 4121.4 | 17930.6 | 4131.5 | 17985.7 | 4.35x | 6000.000 | 31704.000 | 75 / 75 | 18295 / 4197 |
| todictionary | ToDictionary | Compiled | 5563.4 | 6532.7 | 5624.6 | 6559.0 | 1.17x | 22192.000 | 22192.000 | 73 / 74 | 12955 / 11388 |
| sum-selector | numeric terminals | Compiled | 278.2 | 4700.7 | 278.6 | 4704.8 | 16.89x | 0.000 | 32.000 | 75 / 75 | 269284 / 15939 |
| average-selector | numeric terminals | Compiled | 429.5 | 4935.0 | 429.9 | 4959.8 | 11.54x | 0.000 | 32.000 | 75 / 75 | 174678 / 15171 |
| max-selector | numeric terminals | Compiled | 937.6 | 5030.3 | 938.7 | 5035.2 | 5.36x | 0.000 | 32.000 | 75 / 75 | 79939 / 14882 |
| any-predicate | search terminals | Compiled | 49.4 | 347.0 | 49.5 | 347.4 | 7.02x | 0.000 | 0.000 | 75 / 75 | 1511654 / 215966 |
| first-predicate | search terminals | Compiled | 44.9 | 330.7 | 45.1 | 332.3 | 7.37x | 0.000 | 0.000 | 76 / 75 | 1688259 / 226235 |
| count-predicate | search terminals | Compiled | 108.1 | 1438.2 | 108.2 | 1440.1 | 13.31x | 0.000 | 0.000 | 74 / 75 | 687260 / 52167 |
| aggregate-seed | search terminals | Compiled | 275.8 | 1047.4 | 276.2 | 1048.9 | 3.80x | 0.000 | 0.000 | 75 / 75 | 272412 / 71652 |
| append-sum | kept on the BCL | Compiled | 4433.8 | 9681.7 | 4442.7 | 9698.7 | 2.18x | 32.000 | 88.000 | 63 / 74 | 14081 / 7735 |
| union-sum | kept on the BCL | Compiled | 19008.4 | 25025.3 | 19363.4 | 25253.4 | 1.30x | 58688.000 | 58696.000 | 74 / 74 | 3809 / 2839 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 59.8 | 3.0 | 60.5 | 20.23x | 0.000 | 120.000 | 73 / 76 | 24271188 / 1253961 |
| tolookup-count | kept on the BCL | Compiled | 6586.8 | 10102.6 | 6614.4 | 10111.2 | 1.53x | 12992.000 | 13024.000 | 75 / 75 | 11371 / 7421 |
| chunk-count | kept on the BCL | Fallback | 1197.0 | 1180.4 | 1208.0 | 1184.9 | 0.98x | 6464.000 | 6464.000 | 73 / 72 | 60608 / 58847 |

## Change since the previous report

Previous report: commit 65019f0f631c6ee48a6f6ba2985fa70d84385362, run 47990906474 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 10.37x -> 8.63x | 5.58x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 13.95x -> 12.64x | 7.01x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 23.15x -> 21.77x | 10.67x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 11.22x -> 10.10x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.82x -> 7.39x | 7.10x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 23.07x -> 29.11x | 25.35x -> 25.45x | 0.000 -> 0.000 |
| distinct-toarray | 6.55x -> 7.59x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.92x -> 5.98x | 3.80x -> 3.81x | 2216.000 -> 2216.000 |
| except-count | 5.04x -> 6.49x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.72x -> 6.75x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.75x -> 1.71x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.59x -> 1.61x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.58x -> 1.55x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.73x -> 4.35x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.22x -> 1.17x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 17.37x -> 16.89x | 6.53x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 9.81x -> 11.54x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.51x -> 5.36x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.84x -> 7.02x | 4.05x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 9.54x -> 7.37x | 4.99x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 13.80x -> 13.31x | 7.12x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.77x -> 3.80x | 2.22x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.43x -> 2.18x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.32x -> 1.30x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 17.99x -> 20.23x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.51x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.97x -> 0.98x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1797 | 12557 | 6.99x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19000 | 483486 | 25.45x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48843 | 185860 | 3.81x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 921 | 3920 | 4.25x |
| first-predicate | 746 | 3535 | 4.74x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2959 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
