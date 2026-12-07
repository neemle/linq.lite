# NativeAOT proof

The operator explicitly bootstraps the toolchain with network access, outside the runner stages. The Dockerfile has no repository `COPY`: Docker receives an empty build context via stdin. It starts with the SDK digest pinned in `docker/test/runner/Pin.cs` (the Dockerfile repeats the digest), installs clang and zlib development headers, and publishes a tiny NativeAOT/analyzer seed for the image architecture. Its NuGet cache and a local feed of the downloaded packages are baked into the image. The subsequent proof uses `--network none`, a read-only source mount and a checked tar copy to `/work`; it restores only from that baked feed. It publishes with warnings as errors, compares the native consumer's output to the normal baseline, checks `ldd`, runs ProviderContracts, and injects an AOT-unsafe call into a temporary copy as a negative control.

```text
artifacts/runner/linq-runner aot-bootstrap
artifacts/runner/linq-runner aot-proof
```

(The former shell launchers were replaced by these C# runner commands, LINQ-12 v5; the runner binary is built by the bootstrap in `docker/test/README.md`. The port of the proof script is `docker/test/runner/tools/AotProof.cs`; it was re-run after the port on 2026-12-07 with `artifacts/runner/linq-runner aot-proof` against image `sha256:f28de40940e1...`: exit 0, consumer and ProviderContracts published native and ran, negative control failed with IL3050 as required.)

Bootstrap writes the immutable image ID to `docker/aot/obj/image-id`; this is machine-local, untracked state and must not be committed. The proof uses that exact ID with `--pull never`. Bootstrap is the network exception authorized on 2026-12-06, in the same class as the LINQ-16 lock-update; no checkout recipe has network access during the proof. Apt packages are unpinned; their changing versions and transitive dependencies are an accepted reproducibility residual tracked by LINQ-20. The image ID fixes the actual image for subsequent runs, but rebuilding it later may resolve different apt packages.

Toolchain intake: the SDK comes from Microsoft Container Registry, pinned by digest in the Dockerfile. Ubuntu's apt repositories provide clang (LLVM, Apache-2.0 with LLVM exceptions) and zlib1g-dev (zlib license); Microsoft.NET.ILLink.Tasks and Microsoft.DotNet.ILCompiler plus its RID-specific runtime pack come from NuGet.org (MIT, as far as known). These are build tools needed for native code generation and trimming, not newly shipped library dependencies. Microsoft documents clang and zlib development packages as Linux prerequisites: https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/. The image build runs package installation scripts in an isolated Docker build; apt versions and the full transitive tree are not locked. The canonical LINQ-24 Speck and Architecture Decision still require their authorized intake and exception amendments; this document is evidence for that update, not a replacement for them.

## Observed on 2026-12-06

- `BUILDX_CONFIG=/tmp/linq-aot-buildx ./docker/aot/bootstrap.sh`: exit 0. Image ID `sha256:f28de40940e17563b053ee15afe178834dfdb84f3230c6a5a1e4e5d5b3bf2173`. An initial direct bootstrap exited 1 because the sandbox denied Buildx writes under `~/.docker/buildx/activity`; using `BUILDX_CONFIG` resolved it. An initial restore-only seed omitted the NativeAOT runtime pack and the corresponding proof exited 1 with NU1101; the current seed publishes and includes the pack.
- `./docker/aot/run.sh`: consumer publish exit 0 on Ubuntu 24.04 `linux-arm64` with `PublishAot`, `LinqLiteAotAnalyzers`, and `TreatWarningsAsErrors` true, and no IL2xxx, IL3xxx, or NETSDK warnings. The .NET SDK was 10.0.100, host/runtime 10.0.0, clang `Ubuntu clang version 18.1.3 (1ubuntu1)`; apt `clang` was `1:18.0-59~exp2`, `zlib1g-dev` was `1:1.3.dfsg-3.1ubuntu2.3`. NuGet resolved `Microsoft.DotNet.ILCompiler`, `runtime.linux-arm64.Microsoft.DotNet.ILCompiler`, `Microsoft.NET.ILLink.Tasks` and `Microsoft.NETCore.App.Runtime.NativeAOT.linux-arm64` version 10.0.0. The native executable was 1,320,648 bytes, exited 0, matched the baseline byte-for-byte, and `ldd` listed libc, libm and the loader, with no libcoreclr. Output:

```text
True
5
3
30
True
1
True
2
3,4,5
True
4
5
```

- After splitting the tree compatibility path into a JIT-only assembly, `sh docker/aot/run.sh` exited 0; both ConsumerSample and ProviderContracts published with exit 0 and ran natively. Both `ldd` outputs listed libc, libm and the loader, with no libcoreclr. ProviderContracts ran natively and printed:

```text
PASS equivalence
PASS allocation
PASS 2 checks
```

The allocation check covers direct and constrained generic struct plan calls after warm-up; parameter boundary values and default context are exercised by equivalence. The JIT-only ProviderContracts.Tree retains the tree allocation controls, expression reference scans and provider validation. The rewrite host is built normally first because it is a build tool, then the consumer is published with `LinqLiteUseExistingHost=true`.

A prior invocation exited 2 after the script was edited while its shell was reading it; the fresh run above used the finished script.

Neither amd64 nor any other OS was verified. The current LINQ-24 item has no canonical Speck or Architecture Decision, and is not ready for an agent claim; the authorized owner must create those records with the intake and network exception. Full dependency-tree license review and apt integrity pinning remain outstanding.
- The negative-control ProviderContracts publish exited 1 with IL3050 for `AotNegativeControl.cs` (`Type.MakeGenericType`); the mutation exists only in `/work` and is removed afterward.
- An intermediate run that propagated `PublishAot` to the build host failed with IL2026/IL3050 in its JSON serialization; building that non-shipped host normally and reusing it resolved that separate tool-boundary issue.
