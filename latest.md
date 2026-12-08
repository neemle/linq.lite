# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 65019f0f631c6ee48a6f6ba2985fa70d84385362
- run: 47990906474 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 05:18:45
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: INTEL(R) XEON(R) PLATINUM 8573C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1192.8 | 12480.0 | 1205.5 | 12500.9 | 10.37x | 0.000 | 144.000 | 76 / 75 | 63742 / 5965 |
| where-captured-count | filter/project/aggregate | Compiled | 141.9 | 1979.0 | 142.1 | 1982.3 | 13.95x | 0.000 | 0.000 | 75 / 75 | 524248 / 37887 |
| select-captured-sum | filter/project/aggregate | Compiled | 524.9 | 12133.1 | 525.5 | 12165.5 | 23.15x | 0.000 | 88.000 | 74 / 75 | 142749 / 6173 |
| where-select-toarray | filter/project/aggregate | Compiled | 1426.6 | 16505.6 | 1474.9 | 16548.8 | 11.22x | 2024.000 | 2168.000 | 51 / 75 | 34122 / 4534 |
| orderby-toarray | sort | Compiled | 4827.7 | 37696.6 | 4853.4 | 37939.3 | 7.82x | 4024.000 | 16288.000 | 65 / 65 | 13398 / 1709 |
| orderby-first | sort | Compiled | 1265.1 | 29826.0 | 1302.1 | 30037.6 | 23.07x | 0.000 | 12264.000 | 74 / 75 | 57200 / 2500 |
| distinct-toarray | set operators | Compiled | 3984.5 | 26371.2 | 4046.0 | 26489.6 | 6.55x | 4216.000 | 62680.000 | 74 / 75 | 18216 / 2815 |
| intersect-toarray | set operators | Compiled | 3294.7 | 19516.9 | 3305.7 | 19564.4 | 5.92x | 2216.000 | 10640.000 | 74 / 75 | 22472 / 3830 |
| except-count | set operators | Compiled | 3668.3 | 19080.0 | 3805.1 | 19187.0 | 5.04x | 192.000 | 26320.000 | 76 / 75 | 19693 / 3927 |
| union-toarray | set operators | Compiled | 5540.5 | 32544.8 | 5704.9 | 32646.3 | 5.72x | 4216.000 | 62720.000 | 75 / 76 | 13249 / 2313 |
| join-toarray | join | Compiled | 27511.3 | 47833.0 | 27565.9 | 48326.6 | 1.75x | 56312.000 | 56536.000 | 74 / 73 | 2698 / 1559 |
| join-count | join | Compiled | 25052.3 | 39845.7 | 25136.8 | 39999.4 | 1.59x | 52288.000 | 52512.000 | 74 / 75 | 2962 / 1881 |
| groupby-select-key | group-by | Compiled | 16990.5 | 26760.2 | 17055.5 | 26927.8 | 1.58x | 32016.000 | 32176.000 | 75 / 75 | 4404 / 2783 |
| groupby-count | group-by | Compiled | 4948.8 | 23454.7 | 4977.6 | 23520.4 | 4.73x | 6000.000 | 31704.000 | 64 / 73 | 12766 / 3121 |
| todictionary | ToDictionary | Compiled | 6602.4 | 7951.5 | 6615.1 | 8059.6 | 1.22x | 22192.000 | 22192.000 | 73 / 75 | 11043 / 9348 |
| sum-selector | numeric terminals | Compiled | 352.7 | 5922.2 | 353.5 | 6139.5 | 17.37x | 0.000 | 32.000 | 75 / 74 | 211832 / 12060 |
| average-selector | numeric terminals | Compiled | 662.5 | 6422.0 | 663.3 | 6507.2 | 9.81x | 0.000 | 32.000 | 75 / 76 | 112986 / 11677 |
| max-selector | numeric terminals | Compiled | 1177.6 | 6516.3 | 1188.3 | 6544.0 | 5.51x | 0.000 | 32.000 | 75 / 75 | 62821 / 11526 |
| any-predicate | search terminals | Compiled | 55.5 | 435.2 | 55.6 | 435.6 | 7.84x | 0.000 | 0.000 | 75 / 75 | 1347086 / 172310 |
| first-predicate | search terminals | Compiled | 43.9 | 418.9 | 44.0 | 419.6 | 9.54x | 0.000 | 0.000 | 74 / 75 | 1701916 / 179171 |
| count-predicate | search terminals | Compiled | 134.5 | 1864.4 | 135.2 | 1865.9 | 13.80x | 0.000 | 0.000 | 80 / 71 | 595053 / 38180 |
| aggregate-seed | search terminals | Compiled | 347.7 | 1311.3 | 348.6 | 1312.7 | 3.77x | 0.000 | 0.000 | 75 / 75 | 213750 / 57114 |
| append-sum | kept on the BCL | Compiled | 5392.7 | 13583.9 | 5657.8 | 13733.0 | 2.43x | 32.000 | 88.000 | 76 / 76 | 13127 / 5519 |
| union-sum | kept on the BCL | Compiled | 23227.9 | 30571.7 | 23331.2 | 30773.8 | 1.32x | 58688.000 | 58696.000 | 75 / 74 | 3224 / 2440 |
| sequenceequal | kept on the BCL | Compiled | 4.2 | 83.0 | 4.6 | 83.3 | 17.99x | 0.000 | 120.000 | 74 / 74 | 15899680 / 894595 |
| tolookup-count | kept on the BCL | Compiled | 8379.9 | 12613.0 | 8398.4 | 12672.1 | 1.51x | 12992.000 | 13024.000 | 74 / 75 | 8963 / 5949 |
| chunk-count | kept on the BCL | Fallback | 1681.4 | 1631.6 | 1688.5 | 1642.8 | 0.97x | 6464.000 | 6464.000 | 75 / 74 | 44534 / 45144 |

## Change since the previous report

Previous report: commit bacebc515adecc1e22159c247aebcb525b602ce2, run 47989168914 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.66x -> 10.37x | 5.57x -> 5.58x | 0.000 -> 0.000 |
| where-captured-count | 12.65x -> 13.95x | 6.87x -> 7.01x | 0.000 -> 0.000 |
| select-captured-sum | 21.77x -> 23.15x | 10.63x -> 10.67x | 0.000 -> 0.000 |
| where-select-toarray | 10.35x -> 11.22x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.48x -> 7.82x | 7.09x -> 7.10x | 4024.000 -> 4024.000 |
| orderby-first | 29.18x -> 23.07x | 25.40x -> 25.35x | 0.000 -> 0.000 |
| distinct-toarray | 7.81x -> 6.55x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.00x -> 5.92x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.48x -> 5.04x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.77x -> 5.72x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.71x -> 1.75x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.62x -> 1.59x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.55x -> 1.58x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.38x -> 4.73x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.17x -> 1.22x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.91x -> 17.37x | 6.56x -> 6.53x | 0.000 -> 0.000 |
| average-selector | 11.55x -> 9.81x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.39x -> 5.51x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.02x -> 7.84x | 4.25x -> 4.05x | 0.000 -> 0.000 |
| first-predicate | 7.36x -> 9.54x | 4.69x -> 4.99x | 0.000 -> 0.000 |
| count-predicate | 13.31x -> 13.80x | 7.00x -> 7.12x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.77x | 2.20x -> 2.22x | 0.000 -> 0.000 |
| append-sum | 2.18x -> 2.43x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.41x -> 1.32x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 19.67x -> 17.99x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.51x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.99x -> 0.97x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.97x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 14996 | 83726 | 5.58x |
| where-captured-count | 1797 | 12594 | 7.01x |
| select-captured-sum | 7997 | 85345 | 10.67x |
| where-select-toarray | 15619 | 94640 | 6.06x |
| orderby-toarray | 77246 | 548126 | 7.10x |
| orderby-first | 19073 | 483449 | 25.35x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47808 | 208422 | 4.36x |
| union-toarray | 72482 | 297901 | 4.11x |
| join-toarray | 271316 | 389223 | 1.43x |
| join-count | 245633 | 370397 | 1.51x |
| groupby-select-key | 168115 | 217990 | 1.30x |
| groupby-count | 80621 | 204218 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7065 | 46127 | 6.53x |
| average-selector | 10040 | 47102 | 4.69x |
| max-selector | 19009 | 55173 | 2.90x |
| any-predicate | 958 | 3884 | 4.05x |
| first-predicate | 709 | 3535 | 4.99x |
| count-predicate | 1758 | 12519 | 7.12x |
| aggregate-seed | 4989 | 11093 | 2.22x |
| append-sum | 46189 | 96409 | 2.09x |
| union-sum | 242457 | 290271 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105923 | 147092 | 1.39x |
| chunk-count | 16021 | 15993 | 1.00x |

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
