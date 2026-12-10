# Provenance

This repository is a one-to-one copy of the `System.Linq` library and its tests from the official .NET runtime sources. Copied files are byte-identical to upstream; they were copied with a plain file copy and are not edited, reformatted or renamed. Only the project files listed under "Files that are ours" are ours.

## Upstream

| | |
|---|---|
| Repository | https://github.com/dotnet/runtime |
| Tag | `v10.0.0` |
| Commit | `60629d14374c56f1cb51819049ad1fa529307f8d` |
| Fetched | shallow, sparse clone of the tag (depth 1), kept outside this repository |
| Why this tag | .NET SDK 10.0.100 (installed, pinned in `global.json`) and Microsoft.NETCore.App 10.0.0 are the GA release that corresponds to runtime tag `v10.0.0`. |

Test-infrastructure sources that dotnet/runtime pulls from NuGet (`Microsoft.DotNet.XUnitExtensions`, not published on nuget.org) were taken from the source repository that `eng/Version.Details.xml` of the runtime commit above names for that package:

| | |
|---|---|
| Repository | https://github.com/dotnet/dotnet (VMR, `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared`) |
| Commit | `f448387a0e80f2fdeaec2d2f99ace7284fe37aac` (the `Sha` of `Microsoft.DotNet.XUnitExtensions` 10.0.0-beta.25509.106 in runtime `eng/Version.Details.xml`) |

## Counts

- System.Linq sources (`src/libraries/System.Linq/src`): 81 files, of which 79 are `*.cs` (the other files are `Resources/Strings.resx` and `ILLink/ILLink.Descriptors.xml`). Upstream `System.Linq.csproj` is not copied (ours replaces it).
- System.Linq tests (`src/libraries/System.Linq/tests`): 78 files, of which 76 are `*.cs` (the other files are `ILLink.Descriptors.xml` and `default.rd.xml`). Upstream `System.Linq.Tests.csproj` is not copied (ours replaces it).
- Shared helpers linked by the upstream test csproj (`Common/tests/...`): 2 files.
- TestUtilities sources (dotnet/runtime `src/libraries/Common/tests/TestUtilities`, a ProjectReference of every upstream test project): 25 files, plus 23 files from `Common/src` that the TestUtilities csproj links. Exactly the files in the `<Compile Include>` items of the upstream TestUtilities.csproj, except the .NET Framework-only `CallerArgumentExpressionAttribute.cs`.
- Microsoft.DotNet.XUnitExtensions sources (dotnet/dotnet): 57 `*.cs` files.
- Total copied files: 266.

## Files that are ours (not upstream)

- `global.json`, `Directory.Build.props`, `LinqLite.slnx`, `.gitattributes` (`* -text`, so git never rewrites line endings of copied files)
- `src/System.Linq/System.Linq.Copy.csproj`: builds the copy as assembly `System.Linq.Copy`; the framework reference assembly `System.Linq.dll` is removed from its compile references (upstream defines `Enumerable`, `IGrouping`, `ILookup`, `IOrderedEnumerable` and `Lookup` itself).
- `src/System.Linq/SR.cs`: stand-in for the `SR` class that the dotnet/runtime build generates from `Resources/Strings.resx`; resolves the same five resource strings from the copied resx.
- `tests/System.Linq.Tests/System.Linq.Tests.csproj`: compiles the copied tests against `System.Linq.Copy`. The framework `System.Linq.dll` reference is kept but put under the extern alias `frameworklinq` (never imported by any source file), so `System.Linq.Enumerable` etc. bind to the copy while `System.Linq.Queryable` (used by the tests) still compiles. Test packages (xunit 2.9.3 `xunit.core` and `xunit.assert`, `xunit.runner.visualstudio` 3.1.5, `Microsoft.NET.Test.Sdk` 18.13.0) are pinned there; `xunit.assert` from nuget.org replaces dotnet/runtime's `Microsoft.DotNet.XUnitAssert` fork (not on nuget.org). TestUtilities sources are compiled into the test assembly, so reflection on `Enumerable` there (`PlatformDetection.IsLinqSizeOptimized`) sees the copy.
- `tests/Microsoft.DotNet.XUnitExtensions/Microsoft.DotNet.XUnitExtensions.csproj`: compiles the copied arcade sources (`ConditionalFact`, `ConditionalTheory`, `OuterLoop`, ...) against `xunit.extensibility.core`/`execution` 2.9.3.
- `PROVENANCE.md`, `THIRD-PARTY-NOTICES.md`.

## Excluded

- `tests/System.Linq.Tests/CreateOrderedEnumerableTests.cs`: copied (it exists upstream) but not compiled. Upstream `System.Linq.Tests.csproj` has no `<Compile Include>` for it, so it is not part of the upstream test run either. All other 75 upstream test `.cs` files are compiled.
- `ILLink.Descriptors.xml`, `default.rd.xml` (tests) and `ILLink/ILLink.Descriptors.xml` (src): copied, not used (trimmer/Mono-AOT descriptors, not applicable to a plain `dotnet build`).
- Not copied at all: `ref/`, `README.md`, `Directory.Build.props`, `System.Linq.slnx`, `System.Linq.csproj` and `System.Linq.Tests.csproj` of upstream System.Linq; the files of TestUtilities and Common/src that the upstream TestUtilities.csproj does not compile; `Microsoft.DotNet.XUnitExtensions.Shared` project files (`.shproj`, `.projitems`).

## Known failures of the copy

None. The last `dotnet test LinqLite.slnx` run on macOS arm64, SDK 10.0.100, runtime 10.0.0: Failed 0, Passed 52183, Skipped 8, Total 52191. The 8 skipped tests are the `[ConditionalFact(typeof(TestEnvironment), nameof(TestEnvironment.IsStressModeEnabled))]` tests, which upstream also skips outside stress mode.

## Copied files: upstream path -> local path, sha256

Paths are relative to the root of the upstream repository named in the first column (`runtime` = dotnet/runtime at the tag above, `dotnet/dotnet` = the VMR commit above) and to the root of this repository.

| Upstream repo | Upstream path | Local path | sha256 |
|---|---|---|---|
| runtime | `src/libraries/System.Linq/src/ILLink/ILLink.Descriptors.xml` | `src/System.Linq/ILLink/ILLink.Descriptors.xml` | `318cabc7f5ac0bbe8d4331de76ec76bc8c30583ddcd33c4286af14041a9f1b95` |
| runtime | `src/libraries/System.Linq/src/Resources/Strings.resx` | `src/System.Linq/Resources/Strings.resx` | `63f7c786fe8bed6a1d0771c356bde8d0336ce9b20da1060b47de06387b29b3ce` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Aggregate.cs` | `src/System.Linq/System/Linq/Aggregate.cs` | `646d0b2d40ce1646544ba469f688a5c0ad4fe210094553b9eb1d9180b89e8bb2` |
| runtime | `src/libraries/System.Linq/src/System/Linq/AggregateBy.cs` | `src/System.Linq/System/Linq/AggregateBy.cs` | `5c325c046a10be7192a4edd2caf0ea7201f99ec58b5fef24ec37e972b7d1250d` |
| runtime | `src/libraries/System.Linq/src/System/Linq/AnyAll.cs` | `src/System.Linq/System/Linq/AnyAll.cs` | `c84a1b02977de312a0ad7df0a81bdced2c9118ee85849a15c2d5c80f42f1103a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/AppendPrepend.SpeedOpt.cs` | `src/System.Linq/System/Linq/AppendPrepend.SpeedOpt.cs` | `62a75b659a3ffac1d012aec20435350a3523f515a997f27c45692e8c96d71d14` |
| runtime | `src/libraries/System.Linq/src/System/Linq/AppendPrepend.cs` | `src/System.Linq/System/Linq/AppendPrepend.cs` | `0eca22a5da28b7b1c823a3c43e6a2d3bf3a358079628e6e3637b2b3f829ef14d` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Average.cs` | `src/System.Linq/System/Linq/Average.cs` | `1b1ed53866d008da41246040f88f48e3c97ea5b26f17b36b05b3ec75006cd1c4` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Cast.SpeedOpt.cs` | `src/System.Linq/System/Linq/Cast.SpeedOpt.cs` | `7aafa8a792229716a4582def400956b61e7f623754f5b8bd5e88368ac7d70850` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Cast.cs` | `src/System.Linq/System/Linq/Cast.cs` | `42972428d3cc80521d701ab42c09915e893639dfc9309867820ab7be0234b9e5` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Chunk.cs` | `src/System.Linq/System/Linq/Chunk.cs` | `f79ca18991d4f2d693380febf50375d9b0b400d1d73d81ce86305379443b3ab4` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Concat.SpeedOpt.cs` | `src/System.Linq/System/Linq/Concat.SpeedOpt.cs` | `8ef1e6a68540d1f8eac7d42bb86ee1b51e837b94e47d75999d7cf5fa19aaa79d` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Concat.cs` | `src/System.Linq/System/Linq/Concat.cs` | `a9dae7514bc3d8766cf58ec2d96a3a92622f0d2ea8c6bcdd2896fdcbda79d296` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Contains.cs` | `src/System.Linq/System/Linq/Contains.cs` | `0d39f3edb134eb5db2070a4a216faf815cbf5c113e9f2d3628998a9648ef7ffc` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Count.cs` | `src/System.Linq/System/Linq/Count.cs` | `f3b44cb0b9ca5eef7d14b233391a99c6d77898615dc942b9475925371d569908` |
| runtime | `src/libraries/System.Linq/src/System/Linq/CountBy.cs` | `src/System.Linq/System/Linq/CountBy.cs` | `9fd8e23cac48c341dedb93b5cc46dc59c74bcaa323149d2468b257890b040d11` |
| runtime | `src/libraries/System.Linq/src/System/Linq/DebugView.cs` | `src/System.Linq/System/Linq/DebugView.cs` | `539d06db179b7beb4617417971aa76dc3008a90e43f6bd087f0fd64359ca36a9` |
| runtime | `src/libraries/System.Linq/src/System/Linq/DefaultIfEmpty.SpeedOpt.cs` | `src/System.Linq/System/Linq/DefaultIfEmpty.SpeedOpt.cs` | `b27eca92403c800742127e0d47f613c898a154af74d1e7aeedac360dcc6025ef` |
| runtime | `src/libraries/System.Linq/src/System/Linq/DefaultIfEmpty.cs` | `src/System.Linq/System/Linq/DefaultIfEmpty.cs` | `2dc853f5a17a81bc87d1117e71606e30bf759cf8aa2b235c0a70082d58cadad9` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Distinct.SpeedOpt.cs` | `src/System.Linq/System/Linq/Distinct.SpeedOpt.cs` | `7e54529da44e9c2ed6ad809e9ac892c3190f077f3be8cff2fecff1582219fbe0` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Distinct.cs` | `src/System.Linq/System/Linq/Distinct.cs` | `bdb2fa64a65c97eadf5ef0390ab91ac3699779b32dbd0af8f723e7ac238db251` |
| runtime | `src/libraries/System.Linq/src/System/Linq/ElementAt.cs` | `src/System.Linq/System/Linq/ElementAt.cs` | `48efb9e1421742b7a5b84fd6710a7648859058cd9a6660805b01a0273e09ea18` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Enumerable.cs` | `src/System.Linq/System/Linq/Enumerable.cs` | `fcd6f2b4b4e3a6efbbb2beb0031834c8dd6b0642360d45ab81247dd047b71e74` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Except.cs` | `src/System.Linq/System/Linq/Except.cs` | `cfd36bb8c57b394c1aeccd62987f6dcb9585036687751a000fefc3d739f8f7d5` |
| runtime | `src/libraries/System.Linq/src/System/Linq/First.cs` | `src/System.Linq/System/Linq/First.cs` | `9a4466410fa41925635d24982e6dbc89314cf6b04d59c4f98fb90275632c1cd8` |
| runtime | `src/libraries/System.Linq/src/System/Linq/GroupJoin.cs` | `src/System.Linq/System/Linq/GroupJoin.cs` | `71c26ce99bbb78d87016a1615763b53236080e82d2af4988169b0bf46f6c6cca` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Grouping.SpeedOpt.cs` | `src/System.Linq/System/Linq/Grouping.SpeedOpt.cs` | `63e4954276f2e75a5886680adeeab3d3adb5c27e88df4250179202c616c8e7b8` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Grouping.cs` | `src/System.Linq/System/Linq/Grouping.cs` | `a18aba637ab3cd087e33353efd96ea5eece3e11530231b86f72e59145955b819` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Index.cs` | `src/System.Linq/System/Linq/Index.cs` | `a36eee40c2ca48dff1b262555bd182ba4eda5a838a7b6184b5a05145004a3cf1` |
| runtime | `src/libraries/System.Linq/src/System/Linq/InfiniteSequence.cs` | `src/System.Linq/System/Linq/InfiniteSequence.cs` | `10db74f51c76967dc7eae87c750247fe277fd305e4d05be68d65a52dd759e4b4` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Intersect.cs` | `src/System.Linq/System/Linq/Intersect.cs` | `9a48bdcfb066f718a9847e077f41acbb3c833305724d623d1b8de627a0299c29` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Iterator.SpeedOpt.cs` | `src/System.Linq/System/Linq/Iterator.SpeedOpt.cs` | `94649f61cb8aeec9b7a2ffa7532eaf33dd715df60a4969efcbba2bf50072bdbf` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Iterator.cs` | `src/System.Linq/System/Linq/Iterator.cs` | `8644d8a8bda66ab24c04d9b3fcbdf625cd0c48739ec4956e118a7589ff83454b` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Join.cs` | `src/System.Linq/System/Linq/Join.cs` | `86f400f8723dcfc74317541f6cab53ada5a8f7b7beac266ef6ff06eb44e4eaff` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Last.cs` | `src/System.Linq/System/Linq/Last.cs` | `41781fe249596b21f2a54df372684e2f7eea3185383b37bb612848634141a00b` |
| runtime | `src/libraries/System.Linq/src/System/Linq/LeftJoin.cs` | `src/System.Linq/System/Linq/LeftJoin.cs` | `d0820bee8f6c4eb1c307529befaafde5757c456872eaee933294cbb34e43e242` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Lookup.SpeedOpt.cs` | `src/System.Linq/System/Linq/Lookup.SpeedOpt.cs` | `594527ae194ecad6468e1017096e644b43437caa8ff71c68e58bfa36cb05591a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Lookup.cs` | `src/System.Linq/System/Linq/Lookup.cs` | `390b3e88e30f8f16c10e7e2de63fcb6fe467c8e2403a9c8718d6f351d56f9f7d` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Max.cs` | `src/System.Linq/System/Linq/Max.cs` | `d51c641193e130e010cc6b95297a846707fc7c864f87abb102682c2719db68e7` |
| runtime | `src/libraries/System.Linq/src/System/Linq/MaxMin.cs` | `src/System.Linq/System/Linq/MaxMin.cs` | `7d8cca779df62f5da271d91ae7dedeffaee496af15cf32a40489f066a4041342` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Min.cs` | `src/System.Linq/System/Linq/Min.cs` | `4c5ce95b22570d617696681637818148e465829166785b5f81eff111c9178d00` |
| runtime | `src/libraries/System.Linq/src/System/Linq/OfType.SpeedOpt.cs` | `src/System.Linq/System/Linq/OfType.SpeedOpt.cs` | `924bd49846d36dd55af0b1855cf302d8e2912370609b5c856543d2baabc47f99` |
| runtime | `src/libraries/System.Linq/src/System/Linq/OfType.cs` | `src/System.Linq/System/Linq/OfType.cs` | `bd71f33fb2d17ea51a596bae9a154e291da0841bcdf29427daf3331979a4fd9e` |
| runtime | `src/libraries/System.Linq/src/System/Linq/OrderBy.cs` | `src/System.Linq/System/Linq/OrderBy.cs` | `9aabb2337f87aee16a5178682a1b236f89b636acc2abaa5be5eadd13ec46109f` |
| runtime | `src/libraries/System.Linq/src/System/Linq/OrderedEnumerable.SpeedOpt.cs` | `src/System.Linq/System/Linq/OrderedEnumerable.SpeedOpt.cs` | `6f29614bf16782d44fb821abedcd75a2fe162eb56fa14c9a2ee823422964427e` |
| runtime | `src/libraries/System.Linq/src/System/Linq/OrderedEnumerable.cs` | `src/System.Linq/System/Linq/OrderedEnumerable.cs` | `4817c5d839b1649092392976ffc78249bae487708894b487ab71316f062827d6` |
| runtime | `src/libraries/System.Linq/src/System/Linq/PartialArrayEnumerator.cs` | `src/System.Linq/System/Linq/PartialArrayEnumerator.cs` | `3c5cfb0e345daea9962b2d7f4aaee682af12a9c9ded73f5293ba6f794002e894` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Range.SpeedOpt.cs` | `src/System.Linq/System/Linq/Range.SpeedOpt.cs` | `929cad08e5309d17449ab224f3f0855a6170fd61b3023d46404f7624939ec2f0` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Range.cs` | `src/System.Linq/System/Linq/Range.cs` | `bc1addf068bdb62b3d67d1272e2397e3a9cb3af75beca77759b25880668bff6e` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Repeat.SpeedOpt.cs` | `src/System.Linq/System/Linq/Repeat.SpeedOpt.cs` | `09a4f5f67f0b7d2ead52d7944994885fcf58cb49e84cd11436ae701efd6031ec` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Repeat.cs` | `src/System.Linq/System/Linq/Repeat.cs` | `b2adb9853ad7fb33c6822d9a1415be3e56c95e7973c18fa97be3d4edf9f0c98a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Reverse.SpeedOpt.cs` | `src/System.Linq/System/Linq/Reverse.SpeedOpt.cs` | `d82c210480a2df466236fb5ceb467dddc6fedfbd0fae235584fd627a147b78b4` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Reverse.cs` | `src/System.Linq/System/Linq/Reverse.cs` | `b65860aaa4c58775c3e8e2ff5a0e6120acedd93a04a60cb368b7aa3f90a6e5c0` |
| runtime | `src/libraries/System.Linq/src/System/Linq/RightJoin.cs` | `src/System.Linq/System/Linq/RightJoin.cs` | `ebe2691ea9766a959e5227d3c4e230a48287f89d8928479b14e430a41bcd84d2` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SegmentedArrayBuilder.cs` | `src/System.Linq/System/Linq/SegmentedArrayBuilder.cs` | `31dcc2eff1902c68c1925c9c8ff83bdb74652b4d44c26e60b8d7062134ef7d32` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Select.SizeOpt.cs` | `src/System.Linq/System/Linq/Select.SizeOpt.cs` | `7981a364605a0c390007644164dd5cb44fdc996318b2e2aaa3802b1f0e5616df` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Select.SpeedOpt.cs` | `src/System.Linq/System/Linq/Select.SpeedOpt.cs` | `a3e09c23816443ff0fd8ed654fc1d976ec9e82804cdabdac79dad1aa40e21495` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Select.cs` | `src/System.Linq/System/Linq/Select.cs` | `68bce74191bd97a07e78dc18bca71b46f8fda422636e24d88f58ded418246a6a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SelectMany.SpeedOpt.cs` | `src/System.Linq/System/Linq/SelectMany.SpeedOpt.cs` | `67d99a9c26639168cbdd9985809a7c945321aaef95b7c40bccab4a37193311f5` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SelectMany.cs` | `src/System.Linq/System/Linq/SelectMany.cs` | `f93d3944f377077fd1f922d0d91e96fb77c2f83024101cb4b902f8d9b68080da` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Sequence.cs` | `src/System.Linq/System/Linq/Sequence.cs` | `bfd447ca634858adbe1ba0d1f10f74401286292a00d2f7b5968cb662026d55c3` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SequenceEqual.cs` | `src/System.Linq/System/Linq/SequenceEqual.cs` | `1f3a8a5b8cd87d94679f0dc5ac1e94d1b9d100d4058d198f653d5471f3c107fb` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Shuffle.SpeedOpt.cs` | `src/System.Linq/System/Linq/Shuffle.SpeedOpt.cs` | `1f1e106d05d8e910a95b6ea4ad1efe55c092eda222ead3a8170bc2c7cf048fd5` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Shuffle.cs` | `src/System.Linq/System/Linq/Shuffle.cs` | `b2319ced0c8c9d32878062cfbd6339d6e127a34103aa8d8e7d403afb8cb3ff50` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Single.cs` | `src/System.Linq/System/Linq/Single.cs` | `70fac6471bcb2868638b5b73ee58bb5b0a913cd08ef514d6c1420fed9468bfbb` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SingleLinkedNode.cs` | `src/System.Linq/System/Linq/SingleLinkedNode.cs` | `245610c22a3b0692b29f6089842203bca3e022fe15a4b1f9ccd232e2d82542e4` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Skip.SpeedOpt.cs` | `src/System.Linq/System/Linq/Skip.SpeedOpt.cs` | `69c6b323f7e6bad4fb2ac727b6e4f9d4e73ff4b3dff5a2923cf9eab245445565` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Skip.cs` | `src/System.Linq/System/Linq/Skip.cs` | `f649486bac61d9288121a6452ecfdd177aea6c85ab57962be940f6958fa183c3` |
| runtime | `src/libraries/System.Linq/src/System/Linq/SkipTake.SpeedOpt.cs` | `src/System.Linq/System/Linq/SkipTake.SpeedOpt.cs` | `b8266917685f9640567ee91de9e09ca8e01dba2b470592de9da314bc61aa9a15` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Sum.cs` | `src/System.Linq/System/Linq/Sum.cs` | `9c2bd6401d1a8cfae361f554c143c57d0e5d4327efa5105482e74cf34be58481` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Take.SpeedOpt.cs` | `src/System.Linq/System/Linq/Take.SpeedOpt.cs` | `3d05b81e853ffa999e387a547953405d1f4234cb382b47190c8f26b675ce6b5a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Take.cs` | `src/System.Linq/System/Linq/Take.cs` | `6e70fdaa4a47ad3d870ae93420dd19dacca3b5fddea8c8890fd9b35de5da5444` |
| runtime | `src/libraries/System.Linq/src/System/Linq/ThrowHelper.cs` | `src/System.Linq/System/Linq/ThrowHelper.cs` | `1b4992783078d70e4b19c3a2451a3156ebb1ea09e5ca26acc3fa3fdbcd71d618` |
| runtime | `src/libraries/System.Linq/src/System/Linq/ToCollection.cs` | `src/System.Linq/System/Linq/ToCollection.cs` | `0aeb8a58596bf835f7972b7688b4a0f39966e426009635dc087f313cfb161123` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Union.SpeedOpt.cs` | `src/System.Linq/System/Linq/Union.SpeedOpt.cs` | `f1c98769c0000a8d5c70f1278fde605d3fd6c645263535c613b21627cfc59751` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Union.cs` | `src/System.Linq/System/Linq/Union.cs` | `ca689f2b0505a86b4fadc3e150069cf915c38c6b6050229aa86f1f2ac5794c17` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Utilities.cs` | `src/System.Linq/System/Linq/Utilities.cs` | `79a3757311028f17ad4bcb1753f0e5cef2d0f9e4f23afc93197c7957dbc1d370` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Where.SizeOpt.cs` | `src/System.Linq/System/Linq/Where.SizeOpt.cs` | `c0f3a89c7088b6829dc74c2d9708294b72cdb17a24a8c82e65cad852c39a7d20` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Where.SpeedOpt.cs` | `src/System.Linq/System/Linq/Where.SpeedOpt.cs` | `cee0b414fcf1d76e47c38b81f70b6bc3992d2bb744c83052ba5f378f8e222109` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Where.cs` | `src/System.Linq/System/Linq/Where.cs` | `badeaf96aa902970073dbcfbb773810e5831fd2a12fce9eae8ad0304bdde2a8a` |
| runtime | `src/libraries/System.Linq/src/System/Linq/Zip.cs` | `src/System.Linq/System/Linq/Zip.cs` | `29b9938717fae7ad9f2ac7a81335aa59488cda9ab484369a6a488a2d056ab208` |
| runtime | `src/libraries/System.Linq/tests/AggregateByTests.cs` | `tests/System.Linq.Tests/AggregateByTests.cs` | `c88f313c1e116a09e4f649e1300b2188ce4b5bb2577384f8aab6a04d531f7326` |
| runtime | `src/libraries/System.Linq/tests/AggregateTests.cs` | `tests/System.Linq.Tests/AggregateTests.cs` | `1c1471259af751a08284abe1fcc1345b8b9ae40ec5b89283d2d9a01fa3ef9ead` |
| runtime | `src/libraries/System.Linq/tests/AllTests.cs` | `tests/System.Linq.Tests/AllTests.cs` | `b82d5362e9a4c6cfda2e4357f6b0877e1e6215db7ef42ef803147c3875f2ce96` |
| runtime | `src/libraries/System.Linq/tests/AnyTests.cs` | `tests/System.Linq.Tests/AnyTests.cs` | `17c42ddf06df585bae9e5256dec3e0631563ac98bb71d9ba2435a3e67a3b8cac` |
| runtime | `src/libraries/System.Linq/tests/AppendPrependTests.cs` | `tests/System.Linq.Tests/AppendPrependTests.cs` | `ba4d8e6c0d47e60764ab369222e2398b7dcf9639ee1a5717282bcc772780ef75` |
| runtime | `src/libraries/System.Linq/tests/AsEnumerableTests.cs` | `tests/System.Linq.Tests/AsEnumerableTests.cs` | `12788a2fffd8f11e8559bf131f1a67d2590cbd5faeebf35aee471793bb274626` |
| runtime | `src/libraries/System.Linq/tests/AverageTests.cs` | `tests/System.Linq.Tests/AverageTests.cs` | `b29f7918d111d4ed162b01e50d24dab5524472c176b9cd98f72f8e9d338001cd` |
| runtime | `src/libraries/System.Linq/tests/CastTests.cs` | `tests/System.Linq.Tests/CastTests.cs` | `6e8bef684de48ed16c615363ac08fd1ae38e7020f75a54851e79de960ac3653d` |
| runtime | `src/libraries/System.Linq/tests/ChunkTests.cs` | `tests/System.Linq.Tests/ChunkTests.cs` | `3acdda77ef6d311a85a4c3dd0b4ea9b90d36c2050ffd7e173c53ce21ab085889` |
| runtime | `src/libraries/System.Linq/tests/ConcatTests.cs` | `tests/System.Linq.Tests/ConcatTests.cs` | `328da31476216f2d568fb2e09cd4587c16d7007056cfe98e0d9ad97969e76632` |
| runtime | `src/libraries/System.Linq/tests/ConsistencyTests.cs` | `tests/System.Linq.Tests/ConsistencyTests.cs` | `df3b77b8a72781bd2510d990c4b3480f7d2721a630b49b5e7ab1e501d151a8f0` |
| runtime | `src/libraries/System.Linq/tests/ContainsTests.cs` | `tests/System.Linq.Tests/ContainsTests.cs` | `01879d4bec278978bb6fa936abd7b0c0d65993ce1b883d43a65acae1622c8c5f` |
| runtime | `src/libraries/System.Linq/tests/CountByTests.cs` | `tests/System.Linq.Tests/CountByTests.cs` | `46bf2d80f639d0098a036d245908e3fb519cad153c506dd0560bc06e0f76a6af` |
| runtime | `src/libraries/System.Linq/tests/CountTests.cs` | `tests/System.Linq.Tests/CountTests.cs` | `332ed476151daffa66b94ceff03adf64bc867ea7b05196804528afb072926938` |
| runtime | `src/libraries/System.Linq/tests/CreateOrderedEnumerableTests.cs` | `tests/System.Linq.Tests/CreateOrderedEnumerableTests.cs` | `518bb02d9c2011587e880858b6e53c2d1d529df1f429db014dad19d70ad70ca2` |
| runtime | `src/libraries/System.Linq/tests/DefaultIfEmptyTests.cs` | `tests/System.Linq.Tests/DefaultIfEmptyTests.cs` | `279d872ced3bd55c240f0095420bfcde364abb55a5817234c7eaa0b1b9d09624` |
| runtime | `src/libraries/System.Linq/tests/DistinctTests.cs` | `tests/System.Linq.Tests/DistinctTests.cs` | `8651340d75599129291a029036afd6e5ce13f9b7055718fc38bf6f19433d8256` |
| runtime | `src/libraries/System.Linq/tests/ElementAtOrDefaultTests.cs` | `tests/System.Linq.Tests/ElementAtOrDefaultTests.cs` | `9edcebeeaeba2d03b5f1fd95aeafcd1013b176d87908f24712530f3ef68ab8ab` |
| runtime | `src/libraries/System.Linq/tests/ElementAtTests.cs` | `tests/System.Linq.Tests/ElementAtTests.cs` | `27735a16096dd37e947c883233d07981022dc723f2ef5cc1f2ae42e1accf7f33` |
| runtime | `src/libraries/System.Linq/tests/EmptyEnumerable.cs` | `tests/System.Linq.Tests/EmptyEnumerable.cs` | `f1d318a7aa97de3015ed3c04a73951229eb75d18328b889ae4b9a300a20aa471` |
| runtime | `src/libraries/System.Linq/tests/EnumerableDebugViewTests.cs` | `tests/System.Linq.Tests/EnumerableDebugViewTests.cs` | `a92900e2a2ef211f1ab2ac3ed2c85d95c7f8ed080ed95d5e38ab00681b236a8d` |
| runtime | `src/libraries/System.Linq/tests/EnumerableTests.cs` | `tests/System.Linq.Tests/EnumerableTests.cs` | `dfdf5be4c6080fe8a520145731ee5935922829177b1ea56d30b368ff0706bf7a` |
| runtime | `src/libraries/System.Linq/tests/ExceptTests.cs` | `tests/System.Linq.Tests/ExceptTests.cs` | `d6d38883ce17cf444fc70740aa72606cf9f3769fa690bb3f59f0afc7d1b06abf` |
| runtime | `src/libraries/System.Linq/tests/FirstOrDefaultTests.cs` | `tests/System.Linq.Tests/FirstOrDefaultTests.cs` | `cb3dd5d9c5cf8baa98889ea4471cce5b3edf4f0a3e13688a096bd131dd4e22e2` |
| runtime | `src/libraries/System.Linq/tests/FirstTests.cs` | `tests/System.Linq.Tests/FirstTests.cs` | `850fee7f7d94cc004f57f8c7f906e16bd58c57aec0566b6e8949a9a1f7dad08b` |
| runtime | `src/libraries/System.Linq/tests/GroupByTests.DebuggerAttributes.cs` | `tests/System.Linq.Tests/GroupByTests.DebuggerAttributes.cs` | `f59577d397decab056bfaede39e31461d7afc1850cbd54f67137f8e8ef8dd0ca` |
| runtime | `src/libraries/System.Linq/tests/GroupByTests.cs` | `tests/System.Linq.Tests/GroupByTests.cs` | `7ae9f54082ac11297ecf2f0fd5aa84ff0b3fe42c601e4c2a5760ee5daf896b15` |
| runtime | `src/libraries/System.Linq/tests/GroupJoinTests.cs` | `tests/System.Linq.Tests/GroupJoinTests.cs` | `8f3c9b6687834b6e1e3cfcfade0f89b88d08c12872ed8b9f8b743b5617646d61` |
| runtime | `src/libraries/System.Linq/tests/ILLink.Descriptors.xml` | `tests/System.Linq.Tests/ILLink.Descriptors.xml` | `da888e7a218e62ce12d56bcbc7c0a445e159594e00768fbc9a801f9fcbbf63f0` |
| runtime | `src/libraries/System.Linq/tests/IndexTests.cs` | `tests/System.Linq.Tests/IndexTests.cs` | `73531991e2f55602cb3508650c611b44f84941e7a519d434935f991f1295ce91` |
| runtime | `src/libraries/System.Linq/tests/InfiniteSequenceTests.cs` | `tests/System.Linq.Tests/InfiniteSequenceTests.cs` | `52e904a560470202768a8ec42c969fdeed01f181069820113191a68681903fb1` |
| runtime | `src/libraries/System.Linq/tests/IntersectTests.cs` | `tests/System.Linq.Tests/IntersectTests.cs` | `8121648e797765b7d35254067591486fa7ac9809189d268b2acebce84ac7dedf` |
| runtime | `src/libraries/System.Linq/tests/JoinTests.cs` | `tests/System.Linq.Tests/JoinTests.cs` | `ed5589464f7f4850c32211942174ddf3395d8403a0167701c17461af900a499b` |
| runtime | `src/libraries/System.Linq/tests/LastOrDefaultTests.cs` | `tests/System.Linq.Tests/LastOrDefaultTests.cs` | `d4b638fc9e3f492abd059a36734352018963a2116e3e44a7e3339243b601e483` |
| runtime | `src/libraries/System.Linq/tests/LastTests.cs` | `tests/System.Linq.Tests/LastTests.cs` | `df41b08bb91f5d04b30bcf87dd4ae5e8bc09dfdda1dd75072877c19e54988052` |
| runtime | `src/libraries/System.Linq/tests/LeftJoinTests.cs` | `tests/System.Linq.Tests/LeftJoinTests.cs` | `1836ae93af6ed3d1592523238579ccc8ad802a09213b1d5dbde4db73aca444c9` |
| runtime | `src/libraries/System.Linq/tests/LifecycleTests.cs` | `tests/System.Linq.Tests/LifecycleTests.cs` | `8e0fe6ebc77f977edc9a470fbb55ded1aabe2aa08522497c51b3aa1ad9f7ca12` |
| runtime | `src/libraries/System.Linq/tests/LongCountTests.cs` | `tests/System.Linq.Tests/LongCountTests.cs` | `81e313c3869ff8e729e5a9249e6e9bdc460dca3cfa9b0c661c2ee9dd91f826ff` |
| runtime | `src/libraries/System.Linq/tests/MaxTests.cs` | `tests/System.Linq.Tests/MaxTests.cs` | `e00cb04cb0fd1af8e22de0082d21a0f715b9e7f1301a27f18586944c7989a70a` |
| runtime | `src/libraries/System.Linq/tests/MinTests.cs` | `tests/System.Linq.Tests/MinTests.cs` | `9918fda8a66ee41455d1a804b4e6b4b02a9b05cc3eaef7145800cc6bdae7bf1b` |
| runtime | `src/libraries/System.Linq/tests/OfTypeTests.cs` | `tests/System.Linq.Tests/OfTypeTests.cs` | `fd80e09100de58697047468e2e4f87c8f9b24e1562733f430e0d17f93aa03a53` |
| runtime | `src/libraries/System.Linq/tests/OrderByDescendingTests.cs` | `tests/System.Linq.Tests/OrderByDescendingTests.cs` | `786cf0326eb9356ce261612013ec5d0044c15cb453c3db4eeff74033d7ee5e78` |
| runtime | `src/libraries/System.Linq/tests/OrderByTests.cs` | `tests/System.Linq.Tests/OrderByTests.cs` | `964c2310305b9bbe554fe75cbb6598ac037d502ed236413a698f9d488cbfe381` |
| runtime | `src/libraries/System.Linq/tests/OrderDescendingTests.cs` | `tests/System.Linq.Tests/OrderDescendingTests.cs` | `80444e57de35b0adb41c6218178b1f9309e9c0126b80e79861de55dd6e2808f1` |
| runtime | `src/libraries/System.Linq/tests/OrderTests.cs` | `tests/System.Linq.Tests/OrderTests.cs` | `11650ca74a5a0075614f40bc2f9dda1a3b70bd02ad66c222f769eae49f28b533` |
| runtime | `src/libraries/System.Linq/tests/OrderedSubsetting.cs` | `tests/System.Linq.Tests/OrderedSubsetting.cs` | `00837ae8fbfc5c7efe7a28f2fe1936bc3cd9ac20ddd53557a68b8e8373dc36cc` |
| runtime | `src/libraries/System.Linq/tests/RangeTests.cs` | `tests/System.Linq.Tests/RangeTests.cs` | `fc27a81efa254d19444c62ef6ca099702dca88ebc480f2f8378c8298f48e5f5f` |
| runtime | `src/libraries/System.Linq/tests/RepeatTests.cs` | `tests/System.Linq.Tests/RepeatTests.cs` | `bdebb5c710cd008338d63e56f346486827089321c2381c7e58865a26d769a718` |
| runtime | `src/libraries/System.Linq/tests/ReverseTests.cs` | `tests/System.Linq.Tests/ReverseTests.cs` | `249867694b4e24bef02288bdb5a2583e8ce25746eb4ce0fc7ef5d8b6fb9fbf89` |
| runtime | `src/libraries/System.Linq/tests/RightJoinTests.cs` | `tests/System.Linq.Tests/RightJoinTests.cs` | `4a99f8f93c78b79a2222778f4c9831d808a653477ada1bdc9ba75bad33b690e7` |
| runtime | `src/libraries/System.Linq/tests/SelectManyTests.cs` | `tests/System.Linq.Tests/SelectManyTests.cs` | `a1a69adc0857d227879bbeebe2679d95a237bcb059ea7852c1d063935c44e004` |
| runtime | `src/libraries/System.Linq/tests/SelectTests.cs` | `tests/System.Linq.Tests/SelectTests.cs` | `b07a8d16d4226d69ecc40cb8785694437882c46d934f764871a2feaae5c5c072` |
| runtime | `src/libraries/System.Linq/tests/SequenceEqualTests.cs` | `tests/System.Linq.Tests/SequenceEqualTests.cs` | `c10bbcabb06883e44cb2ba03ddca0c854dfded8e4bf8c0e5860c2d77e6e0ff88` |
| runtime | `src/libraries/System.Linq/tests/SequenceTests.cs` | `tests/System.Linq.Tests/SequenceTests.cs` | `7cc054a843d1df1e8a6e250ebeee6948014219bd4d4faefe15ae91535f8ddf38` |
| runtime | `src/libraries/System.Linq/tests/ShortCircuitingTests.cs` | `tests/System.Linq.Tests/ShortCircuitingTests.cs` | `0e697900ad4854ef85e8907dee85a976ce0472636b50ef7c10ff9dd409de932e` |
| runtime | `src/libraries/System.Linq/tests/ShuffleTests.cs` | `tests/System.Linq.Tests/ShuffleTests.cs` | `acfb09e4be1b2b2414c633aa34891ce05d690b88365f13f8109bb77931ab3beb` |
| runtime | `src/libraries/System.Linq/tests/SingleOrDefaultTests.cs` | `tests/System.Linq.Tests/SingleOrDefaultTests.cs` | `a25d1407e5568519fc5f2bf8abf092a0cddc1fbe6dc8c012a742fa0c46f29e47` |
| runtime | `src/libraries/System.Linq/tests/SingleTests.cs` | `tests/System.Linq.Tests/SingleTests.cs` | `e27b8f52333d489e0e067c1fbf07a2c5f566f11b28032656df1873bc0e8b3eae` |
| runtime | `src/libraries/System.Linq/tests/SkipLastTests.cs` | `tests/System.Linq.Tests/SkipLastTests.cs` | `ebf92c8ff982bae6101d6086739dde0a7f124245a11768fa96d3bdf0c6c3ee0b` |
| runtime | `src/libraries/System.Linq/tests/SkipTests.cs` | `tests/System.Linq.Tests/SkipTests.cs` | `5019677d3654291e2a6945ce9b2b4a44c398832cdc2d5d7ce3393b5a169f9103` |
| runtime | `src/libraries/System.Linq/tests/SkipWhileTests.cs` | `tests/System.Linq.Tests/SkipWhileTests.cs` | `ccadf94f87fd0be468873e59db9175791c471549d7b824c3f85d855b7cac77e5` |
| runtime | `src/libraries/System.Linq/tests/SumTests.cs` | `tests/System.Linq.Tests/SumTests.cs` | `3219157d01804600e426ffd43bbcc4ee5133dd72bf03242cef67ab3f8d9dba8e` |
| runtime | `src/libraries/System.Linq/tests/TakeLastTests.cs` | `tests/System.Linq.Tests/TakeLastTests.cs` | `cca3abbb3991bea2c946dca3d4640690afaaa9d16a3a8d754416e8c89eefc69e` |
| runtime | `src/libraries/System.Linq/tests/TakeTests.cs` | `tests/System.Linq.Tests/TakeTests.cs` | `88b2cd2c102323e26e7b8cbe57613d24c9ce94109df3d18dc5b1edca48027236` |
| runtime | `src/libraries/System.Linq/tests/TakeWhileTests.cs` | `tests/System.Linq.Tests/TakeWhileTests.cs` | `85ab48b706f748c3c46f5da0048dc9916e4394737f878443fb10e8618786685f` |
| runtime | `src/libraries/System.Linq/tests/TestExtensions.cs` | `tests/System.Linq.Tests/TestExtensions.cs` | `ba5b82a28b0e6163bac6b05a627e86e7448a3a400b021f9ecd1041bfe1c2056a` |
| runtime | `src/libraries/System.Linq/tests/ThenByDescendingTests.cs` | `tests/System.Linq.Tests/ThenByDescendingTests.cs` | `fe6d8ebe75229b0625a8bb113f60eeb83ee2792cea3c217e3e2dda6f1c6a263f` |
| runtime | `src/libraries/System.Linq/tests/ThenByTests.cs` | `tests/System.Linq.Tests/ThenByTests.cs` | `b62111948d0622e3b7fe7f2b54af18aff94c2f1b05691c557eff7b54720ae271` |
| runtime | `src/libraries/System.Linq/tests/ToArrayTests.cs` | `tests/System.Linq.Tests/ToArrayTests.cs` | `01c9f76f24e90356d08c7c35bf3bdf3fddc99a497ad29266bc454043e1483f22` |
| runtime | `src/libraries/System.Linq/tests/ToDictionaryTests.cs` | `tests/System.Linq.Tests/ToDictionaryTests.cs` | `43cf4894dbf4d6573addf17d307bca5a49df3177c850408b159a9d16eb5a5576` |
| runtime | `src/libraries/System.Linq/tests/ToHashSetTests.cs` | `tests/System.Linq.Tests/ToHashSetTests.cs` | `15c658ce5be861c7413fb742958b9c76074993876b480376b93e543fbc801101` |
| runtime | `src/libraries/System.Linq/tests/ToListTests.cs` | `tests/System.Linq.Tests/ToListTests.cs` | `a514192af40b26ba66062cede0794edc9183d89368f76f6ec958d202b6d7bf8f` |
| runtime | `src/libraries/System.Linq/tests/ToLookupTests.DebuggerAttributes.cs` | `tests/System.Linq.Tests/ToLookupTests.DebuggerAttributes.cs` | `dcabd50ae7639788aeea166d3708681413ee0af1ca98c116d9c1e05815434bd0` |
| runtime | `src/libraries/System.Linq/tests/ToLookupTests.cs` | `tests/System.Linq.Tests/ToLookupTests.cs` | `5b92b10b3b2be0c943cc5b0e87d5b94cdc472200398c3aa24a40be3f0184ef7a` |
| runtime | `src/libraries/System.Linq/tests/UnionTests.cs` | `tests/System.Linq.Tests/UnionTests.cs` | `d8ca04022bbe46ab3706fb3e28a0d63f3c5d6f45c46c68dd496a38b73f6485ec` |
| runtime | `src/libraries/System.Linq/tests/WhereTests.cs` | `tests/System.Linq.Tests/WhereTests.cs` | `fb7c66c2c9f88866cce2decfd0b2ed07080ac7360d8f2ac133b7a905f47e7050` |
| runtime | `src/libraries/System.Linq/tests/ZipTests.cs` | `tests/System.Linq.Tests/ZipTests.cs` | `570758e4f3fdaab0b12be900fa909677099e2249ca6b84ef8f15b2819073beaa` |
| runtime | `src/libraries/System.Linq/tests/default.rd.xml` | `tests/System.Linq.Tests/default.rd.xml` | `e9744fa3e6776d11bd40b38793f84b9c57faaf383078cd75ad46670dbea25de5` |
| runtime | `src/libraries/Common/tests/System/Linq/SkipTakeData.cs` | `tests/System.Linq.Tests/Common/tests/System/Linq/SkipTakeData.cs` | `f62bfc400c0206186e94e54a1838112358277aa48a0f80ba02da59cfaacf6e34` |
| runtime | `src/libraries/Common/tests/System/Diagnostics/DebuggerAttributes.cs` | `tests/System.Linq.Tests/Common/tests/System/Diagnostics/DebuggerAttributes.cs` | `94bef0f6b1f73d22cce9f96ee864a9c21a3241b95617a8841ffd7aa36c36c4a6` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/AdminHelpers.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/AdminHelpers.cs` | `4fae1668f3d4d921f95b658a9e5cb9a10af276a034c4a58cee6a70a1a1af9be2` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/AssertExtensions.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/AssertExtensions.cs` | `128fb88ab27861d6f8bf3c18a5ecc1559fb05dd0b688e2b274e69ead1295ce88` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/IO/StreamExtensions.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/IO/StreamExtensions.cs` | `8ceffe57165842df174067744a1919c29c63694ef67be7a26e5ac214b23cc84d` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/IO/PathGenerator.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/IO/PathGenerator.cs` | `eda54962195e5e3c1732120fc3af479f1dfdcd99a84f5e68787902abde2af605` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/RetryHelper.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/RetryHelper.cs` | `a5b45043745e5573a1665612975a19325a74ec88fbab7143e4cc0ee5c64f2fb0` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/BoundedMemory.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/BoundedMemory.cs` | `4b096f1bc7dbe3eb7d40c72dd5ad7c53da27336e13c9347eaae47eaac173e2b8` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Creation.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Creation.cs` | `2e3f4d8b448df027259e1559f28c774bc4302cbc2ad8e7abaea187f3c83b8fe0` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Unix.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Unix.cs` | `a87cf83fc48d77b7d79dac1fa32c41efcfa4c2f01f1ddb289ab710ed70bdd4ce` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Windows.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Windows.cs` | `cc27616b24b885f26ece180a73d407265f2eb617e686fd60d6de399c104351cb` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Default.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/BoundedMemory.Default.cs` | `ae5587d49557e2ef5119e3ff2908ffb237eed47f184515522dfcc55babaef9b4` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Buffers/PoisonPagePlacement.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Buffers/PoisonPagePlacement.cs` | `82cde398eb693b4cf89c75b385d27047e750b98a8ba51d5b19d056ea5ea1e8da` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/Runtime/InteropServices/SafeBufferUtil.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/Runtime/InteropServices/SafeBufferUtil.cs` | `50283aba4937b095b45a75f7ab6c3792123452bf143bdf4a7f57b138d4b253bc` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/IO/FileCleanupTestBase.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/IO/FileCleanupTestBase.cs` | `4a7f8b6b842bf4b4d50c75c80ee421fe8372306b1eb8ad428b42b62a673f107c` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/LineEndingsHelper.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/LineEndingsHelper.cs` | `84d2195665ddf92f4308c25aa12ef32995af402e05b325f76f99b3bcab8eaa88` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/TestEnvironment.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/TestEnvironment.cs` | `3d0b9844cf2a4ec2505fbe3c727fe02aeb172fd770a2d321901898f4b2008001` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/ThreadCultureChange.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/ThreadCultureChange.cs` | `429b2b8d77c96cb514b111e87327f316e499b8dedd7c9b89999cb5e0a0433bd0` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/AssemblyPathHelper.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/AssemblyPathHelper.cs` | `e07f7c2bc4ef3ab554eef4cb567140e22f97ae2db33bc12662e5d91be9c12429` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/PlatformDetection.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/PlatformDetection.cs` | `6d089ed20f4b899392583f3242215f871351710674de4484a1db53a3d35f049c` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/PlatformDetection.Unix.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/PlatformDetection.Unix.cs` | `9616e032e01a372efa83a04b909091cf691eafcb7c66f4d0733319174517ca23` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/PlatformDetection.Windows.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/PlatformDetection.Windows.cs` | `741de00351334e730b5cae2aa8f6a6212752b8ac6b86867bfa017e0c1bb45066` |
| runtime | `src/libraries/Common/tests/TestUtilities/System/WindowsIdentityFixture.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/System/WindowsIdentityFixture.cs` | `7e6095c338981a8b3435538fc75e1b36606de96daf93915400bf395ded69df08` |
| runtime | `src/libraries/Common/src/System/Text/ValueStringBuilder.cs` | `tests/System.Linq.Tests/Common/src/System/Text/ValueStringBuilder.cs` | `737198ad816e8023dfd3cb4309d092dd1ce431a4ce2268cc37d42310f0528056` |
| runtime | `src/libraries/Common/tests/TestUtilities/Interop/Interop.Libraries.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/Interop/Interop.Libraries.cs` | `4dd701d6aebfa61ee3dc4dc51528b8c2ca027632ab8f3392f7e8ebd336a6c3f4` |
| runtime | `src/libraries/Common/tests/TestUtilities/RandomTestCaseOrderer.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/RandomTestCaseOrderer.cs` | `5ebc2bbe60d10cbac4ecc26067b57ed3400589712710c87678c5133f04986c37` |
| runtime | `src/libraries/Common/tests/TestUtilities/RandomTestCollectionOrderer.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/RandomTestCollectionOrderer.cs` | `3677c84afa150b140bb34bc221a08cc2efeaa6283fce18d652c5106529ac75a0` |
| runtime | `src/libraries/Common/tests/TestUtilities/TestEventListener.cs` | `tests/System.Linq.Tests/Common/tests/TestUtilities/TestEventListener.cs` | `7de8c1a03cf86f7a220e9b611b58e2898b85a6309d40346303831d009c17ff8e` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.CreateFile.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.CreateFile.cs` | `cf3516a78313e7c3aaa22c006907d145b417ed603f2a29904187b45117d2859d` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.FileOperations.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.FileOperations.cs` | `579f142435a2082ba444f98148419770735dcf213be402dc0418cf2014ca3aa3` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.GetCurrentProcess.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.GetCurrentProcess.cs` | `8f3a1815bad676d622fdc6fe898aaf828d8640e1bab9fa5dfc3e8ad931f970e9` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.GetFinalPathNameByHandle.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.GetFinalPathNameByHandle.cs` | `be363ba74cf513ed62741dd6cca6d549187a7d874e3d8f6d61fc4b1988b2514c` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.SECURITY_ATTRIBUTES.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.SECURITY_ATTRIBUTES.cs` | `51ae24c74f8d86b752269c71062865be7d58668644a60e3af05d7792e4844cfb` |
| runtime | `src/libraries/Common/src/Interop/Windows/NtDll/Interop.RtlGetVersion.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/NtDll/Interop.RtlGetVersion.cs` | `bcf87b17cdb3252c40a079f39d77f3e1615251cd4137346f9df5c756fcb115d2` |
| runtime | `src/libraries/Common/src/Interop/Windows/Advapi32/Interop.OpenProcessToken.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Advapi32/Interop.OpenProcessToken.cs` | `bf745a3d404b31d8042ea8320382bc67a6b90c34044cf3c959286083b7879db0` |
| runtime | `src/libraries/Common/src/Interop/Windows/Interop.Libraries.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Interop.Libraries.cs` | `fa56296e53e656a7ccbbc18e0334c376cdc393fe42b42d65fc5bcb0cc3a05e94` |
| runtime | `src/libraries/Common/src/Interop/Windows/Kernel32/Interop.CloseHandle.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Kernel32/Interop.CloseHandle.cs` | `d4f6a21f20f482ab322053803024b3b68e741b2c7529c1a9ac2e5e35fd3a6136` |
| runtime | `src/libraries/Common/src/Interop/Windows/Advapi32/Interop.TOKEN_INFORMATION_CLASS.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Advapi32/Interop.TOKEN_INFORMATION_CLASS.cs` | `a3d39b1f0636a20d0a5fb50722ba6009fa3ee7f8d038358bf53b707667a7f433` |
| runtime | `src/libraries/Common/src/Interop/Windows/Advapi32/Interop.GetTokenInformation_void.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Advapi32/Interop.GetTokenInformation_void.cs` | `b23ca37b4a5bde16f9279e145ca842fc676c2dbb6cabde749b829a0506418181` |
| runtime | `src/libraries/Common/src/Interop/Windows/Advapi32/Interop.TOKEN_ELEVATION.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Advapi32/Interop.TOKEN_ELEVATION.cs` | `7e2e9088649a259e89583e700415c37f8c2d59f1a024789bf01e696c02f88428` |
| runtime | `src/libraries/Common/src/Interop/Windows/Interop.BOOL.cs` | `tests/System.Linq.Tests/Common/src/Interop/Windows/Interop.BOOL.cs` | `840a1abae0bebceebaf297d6caee386b1facc0eb9f78014f8573357897f67932` |
| runtime | `src/libraries/Common/src/Microsoft/Win32/SafeHandles/SafeTokenHandle.cs` | `tests/System.Linq.Tests/Common/src/Microsoft/Win32/SafeHandles/SafeTokenHandle.cs` | `27ad30bfa45c8c77b3a3f3498bf7c017fe10ab70ba7d04e2ced166d5dd92ffe9` |
| runtime | `src/libraries/Common/src/System/IO/PathInternal.Windows.cs` | `tests/System.Linq.Tests/Common/src/System/IO/PathInternal.Windows.cs` | `1473848f007e73e49e19a3d3c2d615673a0a3d971528227ff6d1afbb5da26986` |
| runtime | `src/libraries/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.Initialization.cs` | `tests/System.Linq.Tests/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.Initialization.cs` | `b46bfc88d5a36c23eab0e8545c4624a2fec5c61f0df6bb99d4157cd13e455aa0` |
| runtime | `src/libraries/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslAvailable.cs` | `tests/System.Linq.Tests/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslAvailable.cs` | `3ef9d58afe6ed66c46481aa91ec8e0f43b62a4d221bd108393ace19f0251e4b0` |
| runtime | `src/libraries/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslVersion.cs` | `tests/System.Linq.Tests/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslVersion.cs` | `0c0afe20309e9234e37ce27a35ed9cb30d8ff3ac7a7453c2cbc8ee9e6c6d38fa` |
| runtime | `src/libraries/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslGetProtocolSupport.cs` | `tests/System.Linq.Tests/Common/src/Interop/Unix/System.Security.Cryptography.Native/Interop.OpenSslGetProtocolSupport.cs` | `f1fd797c579c0815123d0c7b9dcb751388f94c54b035129e5120e6762f3ff75c` |
| runtime | `src/libraries/Common/src/Interop/Unix/System.Native/Interop.GetEUid.cs` | `tests/System.Linq.Tests/Common/src/Interop/Unix/System.Native/Interop.GetEUid.cs` | `11ba9d127052c779e9c5cbb8b501f4768335b4ff873925cf577be246079f9da6` |
| runtime | `src/libraries/Common/src/Interop/Android/Interop.Libraries.cs` | `tests/System.Linq.Tests/Common/src/Interop/Android/Interop.Libraries.cs` | `02ed81cc0bc4c6e3dc6061ad54a06776a27b590b0c7464fd04ba5368a2641a58` |
| runtime | `src/libraries/Common/src/Interop/Android/System.Security.Cryptography.Native.Android/Interop.Ssl.ProtocolSupport.cs` | `tests/System.Linq.Tests/Common/src/Interop/Android/System.Security.Cryptography.Native.Android/Interop.Ssl.ProtocolSupport.cs` | `b88b80c954c0c677b1e4bd707cfe73fe541302c0e6966f6675307e81472d645d` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/ActiveIssueAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/ActiveIssueAttribute.cs` | `db0db517df466bf0066ff8dc400fd930f2fa704d15c65c8aedd3852de9da0243` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/ConditionalClassAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/ConditionalClassAttribute.cs` | `4f1d554455b32d10d7f62dd83417ceae645813292b933fed9b6680a87761788b` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/ConditionalFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/ConditionalFactAttribute.cs` | `6427ee2dcd74002428a365a444e169138639351a253c22141ba074993c5bf3db` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/ConditionalTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/ConditionalTheoryAttribute.cs` | `a6fb3d594818ec48b55ab6ca3459adf3e050607d93f120ed4a319fe785cc8ea4` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/DotNetOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/DotNetOnlyFactAttribute.cs` | `3c0eb78d2d1c0727d247dad429bf10cef3492dfcc879a2d1e02bb8b4e4f05590` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/DotNetOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/DotNetOnlyTheoryAttribute.cs` | `c11d1850eb6638a9898420ef3eb7578e9ddbfb6061eb6d609a9ad8556534dbd3` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/LinuxOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/LinuxOnlyFactAttribute.cs` | `b51864a1687b4324cd333749663f89e8e741595a0e2a567a13949735ec828d5c` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/LinuxOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/LinuxOnlyTheoryAttribute.cs` | `37c6e79465e7eb09d6e8f808b03648fd86bbe7b536d0f409bb729e296b7ad915` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/MacOSOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/MacOSOnlyFactAttribute.cs` | `28f44c9514da204437515529db4ed438d994b46985526251970f31c82da97699` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/MacOSOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/MacOSOnlyTheoryAttribute.cs` | `994091a97e867095422a35959daa056876a06a5d7a03e98c666155e34fec7ed3` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/OuterLoopAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/OuterLoopAttribute.cs` | `9eccb40dc3cbacf83b93821a7f6430e2d8f6a3d4bbe4c2c46a5a2b2443b0594c` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/ParallelTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/ParallelTheoryAttribute.cs` | `9c94c8822383d9fa2ef2c6166486f34e080d20640cc5e12b4675c3237eef3f2f` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/PlatformSpecificAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/PlatformSpecificAttribute.cs` | `6564d85a7c92b0c5ed466f59d9fc68416b63a5f4e471dc31aeda2b548c570abd` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/SkipOnCIAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/SkipOnCIAttribute.cs` | `b76db20824b92df35f80da45d0c07b2aaac56a763fecc07779fddae919d4359b` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/SkipOnCoreClrAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/SkipOnCoreClrAttribute.cs` | `7c3e1b58f742b77a3af4f99983ab37d47fffb69eae3a3e335639b20a3f9dbb12` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/SkipOnMonoAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/SkipOnMonoAttribute.cs` | `d459d6a2e2b29e25863d643e4c2f1b4d5526efd5cb8f3d42bcbf0f7a9b2a97f8` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/SkipOnPlatformAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/SkipOnPlatformAttribute.cs` | `76c02d76c6dcf0fcc7831cd208f00a71fd753ffed268ee57085b21ae10b71bc8` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/SkipOnTargetFrameworkAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/SkipOnTargetFrameworkAttribute.cs` | `e7d8612ba4025d3ec231ce6f1ad2f3ce0c0bb9d17a2c1988677e38f55f941bf9` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/TestCategoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/TestCategoryAttribute.cs` | `429588c1981ae1c01f3e9ee261c5a73e4c7948cc6dd3fabd63f9ddd7de98a4c1` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/UnixOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/UnixOnlyFactAttribute.cs` | `645b396a9594d7b7ba6ea43a7463096150788b0f6429bc9cd7813919aacbdf4d` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/UnixOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/UnixOnlyTheoryAttribute.cs` | `fb3c9d807e77099bc5f85ef1202d0329ca956fdc8864ae293ebafafe627386ff` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/WindowsFullFrameworkOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/WindowsFullFrameworkOnlyFactAttribute.cs` | `16713a7ac2c208d35af9a3470d52f338f8f929572b82db09a3e15ca0d5d4becc` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/WindowsFullFrameworkOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/WindowsFullFrameworkOnlyTheoryAttribute.cs` | `60b43785abe9363e9298a3131bf00856f838e33ac124eff19e3f99f941b9ab13` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/WindowsOnlyFactAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/WindowsOnlyFactAttribute.cs` | `db4cba24a37b6adcd6ec92745da1e1672905f9ccfc538feff96adcec50bae10f` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Attributes/WindowsOnlyTheoryAttribute.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Attributes/WindowsOnlyTheoryAttribute.cs` | `62a908ce3a40cf77f58e82c7ece220d3e6dc380534866186cabc4fb1bcd1603b` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/ConditionalDiscovererException.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/ConditionalDiscovererException.cs` | `ea8ac4bff6debdda2fd402c40f40fbbf3354166c09fea2b10632a08e1a348a72` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/CoreClrConfigurationDetection.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/CoreClrConfigurationDetection.cs` | `f879910dc0ce67be251a192038554590ed40b736a44c58019d2ca5ced034ac98` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/DesktopTraceListener.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/DesktopTraceListener.cs` | `573fcaffc8c40062723ffdf629c39b16e34860fdeb7c83105741b097e1937e83` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/DiscovererHelpers.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/DiscovererHelpers.cs` | `49efb1a5de9371e1fa38bb9e1c25312965e8eaf81cc48b0a957ca419e4a32792` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ActiveIssueDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ActiveIssueDiscoverer.cs` | `3da686373ed500ed9be287969c3c08c6b267407d53bf6db93279f42cb5236c89` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ConditionalClassDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ConditionalClassDiscoverer.cs` | `ee44023a3a782203bc5b8c6720dec944cccf5818762cc1fa523a32d93f1ee4b6` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ConditionalFactDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ConditionalFactDiscoverer.cs` | `24b850e1e35068d0239bb138bc5433a9884a188dd4b52ca42ca7ca9472a96367` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ConditionalTestDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ConditionalTestDiscoverer.cs` | `588f62ff0d35e2102e5beacc76e3ce4c0dd6591ab82114beb074c947599758e3` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ConditionalTheoryDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ConditionalTheoryDiscoverer.cs` | `4035599e8a26d7b2c1dd31266fadfc8f711bf79be18ccb6014a140916d896415` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/OuterLoopTestsDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/OuterLoopTestsDiscoverer.cs` | `02aeca697f8f26a2777c23dbcc31bb352ea432fe2ecd7db5b6cc243884c3af1c` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/ParallelTheoryDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/ParallelTheoryDiscoverer.cs` | `80838c29e6f150fdc7c36b78afda011415c9741f64436c83dd7cf570ec8a5143` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/PlatformSpecificDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/PlatformSpecificDiscoverer.cs` | `d7493b878511c60244497f3ac1709235024b6d3f75757df2f84b40517605f42b` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/SkipOnCIDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/SkipOnCIDiscoverer.cs` | `dda876ac772b7b0d3a6d2ec565ef11c680cde2f15b6e9a06e01571a2026ed74b` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/SkipOnCoreClrDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/SkipOnCoreClrDiscoverer.cs` | `f98d31b7808746a0a1a5b908a3d4cf947f114e28c18dd9c6f3febabbe529148e` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/SkipOnMonoDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/SkipOnMonoDiscoverer.cs` | `6ed647f3f74fe0f2b50cf38141af0b891728f5401de3aa9e381a9b21d82945a9` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/SkipOnPlatformDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/SkipOnPlatformDiscoverer.cs` | `7cf3ec3876a3cffcb906887c52979b0c5f4f52a810f340cf21f51ce2060f04af` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/SkipOnTargetFrameworkDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/SkipOnTargetFrameworkDiscoverer.cs` | `b9535b6b156908d7abed5da871a0561f8d4b60d3d661ea3952a7c473e68d191d` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Discoverers/TestCategoryDiscoverer.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Discoverers/TestCategoryDiscoverer.cs` | `f79fb56ae2f7888ccfc828f342d3c964d5ac446dab9978d9deac2f5486e0a4ec` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/Extensions/TheoryExtensions.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/Extensions/TheoryExtensions.cs` | `e9357dceb3d7175ccdc6486c7de6747f0d4574b36e447e5754a6a8ac34c4aae5` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/RuntimeConfiguration.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/RuntimeConfiguration.cs` | `c4c7997f82d99464a54d46d94bbfcb727906736fa559eb6b1cf865bb74e9d4e7` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/RuntimeTestModes.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/RuntimeTestModes.cs` | `80d1d61de34da911fcf123eccd761eeabc6b1afd1b71ca7b8536086f2c0d86ff` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/SkippedFactTestCase.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/SkippedFactTestCase.cs` | `4cbda23e1025c702045750b41ada3716b61c8f6d7f06fc58587cf1a8b45d341c` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/SkippedTestCase.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/SkippedTestCase.cs` | `cf48464eb3d7913dbd3c544812c3add19386229a53eb53a395c211d0835f00ec` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/SkippedTestMessageBus.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/SkippedTestMessageBus.cs` | `66f493983269d49e9706a689e404b7ca744b1645ad4001afb86f2f58b27e3a5f` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/SkippedTheoryTestCase.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/SkippedTheoryTestCase.cs` | `8ceea3e2355df9b6ed4a09ba53ea4b789f7a9a8e1f911b5f191289326a62ef18` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/StaticReflectionConstants.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/StaticReflectionConstants.cs` | `2590fb4ce206c2f1f759fe303805de0b1e4cd8e606fdf089f39c7ff5d222db3a` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/TargetFrameworkMonikers.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/TargetFrameworkMonikers.cs` | `dab42c17d418da83810b3b88a6ffcbdbf356d1a80efbb62c323d662ce644ac30` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/TestPlatforms.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/TestPlatforms.cs` | `367b6ce879f3e6833d29ce6d141f9930cdfef1dbfed4f146d492144586d7d0b2` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/TestRuntimes.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/TestRuntimes.cs` | `48a1ae50305ab0f7cd5e339e745be059a4b01244b2c9c0e5c853e07367a5d267` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/XunitConstants.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/XunitConstants.cs` | `94fc81450daa744d1bc2b90c77b65989465cda18f7b591abefec3bc95585362a` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/XunitParallelTheoryTestCase.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/XunitParallelTheoryTestCase.cs` | `7b6a63282b9e62779bb0035ba16ab48ceaccb2db64c5923dd3ba75a3b7869789` |
| dotnet/dotnet | `src/arcade/src/Microsoft.DotNet.XUnitExtensions.Shared/XunitParallelTheoryTestCaseRunner.cs` | `tests/Microsoft.DotNet.XUnitExtensions/Shared/XunitParallelTheoryTestCaseRunner.cs` | `dc98d9e059a5f13486261a29775b9aef39ff599e6a928261871e4c87b4e54d4c` |
