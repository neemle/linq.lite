# NativeAOT demo and proof (LINQ-97; replaces the LINQ-24 apt-based proof image)

Requirement of the user (recorded on LINQ-97): the library result is real NativeAOT; a demo application that uses the library is built on Linux into ONE statically linked native file and shipped in an image built `FROM scratch` that holds only that file (no libc, no runtime, no shell); the AOT toolchain (clang, zlib, the ILCompiler packages) may be used in a build stage as long as everything the application needs is linked into the binary; all of it is built and run in GitHub CI only.

## Design

- Demo: `samples/LinqLiteDemo` (rewritten by the Linq.Lite build host, Soft) and its twin `samples/LinqLiteDemoBaseline` (the same `Program.cs` through plain System.Linq). Workloads over the compiled operator families (including `union-toarray` and rows that read variables of the demo's method) and workloads that stay on the BCL on purpose (marked in their declaration with `// kept on the BCL by design`; the benchmark gate accepts a fallback only where that marker is); `Program.cs` also holds the benchmark mode (`bench`) and an instruction-counting mode (`instr`). The negative control `samples/AotNegative` builds a generic type from a runtime type and must fail to publish.
- Recipe: `docker/aot/Dockerfile`, one multi-stage file, the only Dockerfile of the tree (a recorded exception of the tripwire; the previous apt-based Dockerfile, `aot-bootstrap`, `aot-proof` and the machine-local image record are gone). The build context is the repository root filtered by `docker/aot/Dockerfile.dockerignore` (only `global.json`, `Directory.Build.props`, `build/`, `src/Linq.Lite.Build/`, `samples/`).
- Build stage image (verified to exist, not assumed): `mcr.microsoft.com/dotnet/sdk:10.0.100-alpine3.22-aot@sha256:cef9de08b4c93f6c6ae0aca4e5297432827ec2c6c36d4610a40b27161dbcb026` (the multi-architecture index digest; linux/amd64 `a646fd85...`, linux/arm64 `41e2aebb...`). It is the Alpine (musl) NativeAOT variant of the SDK pinned in `global.json` (10.0.100, `rollForward: disable`); its image history shows `apk add build-base clang zlib-dev`, and `readelf`, `objdump` and `nm` (binutils) are present. The digest is the constant `Pin.AotImageRef` in `docker/test/runner/Pin.cs`, repeated in the Dockerfile; the self-check asserts that the two agree and that the final stages are `FROM scratch`.
- Static linking: a glibc executable cannot be linked fully statically by the NativeAOT toolchain, so the runtime identifier is `linux-musl-x64` (`linux-musl-arm64` on an arm64 docker host) with `-p:PublishAot=true -p:StaticExecutable=true`. The ILCompiler and runtime packs come from nuget.org in the build stage (the network use of the build stage; `NuGetAudit` is off for the demo projects because the advisory feed flags `Microsoft.DotNet.ILCompiler 10.0.0`; the same package was already part of the LINQ-24 intake). The rewrite host is built normally first and reused by the AOT publish (`LinqLiteUseExistingHost`), as before.
- Warnings: the publish runs with `TreatWarningsAsErrors=true`: any IL2xxx/IL3xxx warning in the library's generated code or the demo fails the build (AC-002 "zero library-caused AOT warnings").
- Final stages `lib` and `baseline`: `FROM scratch`, `COPY --from=... /out/<binary> /linq-lite-demo`, `USER 65532:65532`, `ENTRYPOINT ["/linq-lite-demo"]`; no `RUN`, `ADD` or `ENV`. A `instr` stage (valgrind and binutils, both binaries with their debug files and the build report of the library build) exists only for the measurements and is never shipped; its `apk add valgrind=3.25.1-r1` is pinned by exact version, not by digest (the Alpine 3.22 index is mutable and the only source: a moved index fails the build loudly, the report then says the dynamic counts are unavailable).

## What the runner proves (`artifacts/runner/linq-runner aot-demo`, CI job `aot-demo`)

1. Negative control: building target `negative` must fail and the output must name IL3050.
2. Both images build; both run with `--network none --read-only --cap-drop ALL`; the exit codes are 0 and the two outputs are equal and not empty.
3. The binary is copied out (`docker create` / `docker cp`) and parsed as an ELF file in C#: little-endian ELF64, no `PT_INTERP`, no `DT_NEEDED`. The image must have exactly one layer.
4. Image size, binary size, layer count and the ELF verdict are printed in the job log. That the container runs at all from `FROM scratch` is the proof that the file needs nothing else.

## Evidence

Unverified hint, not evidence: one earlier run on an arm64 docker host (Docker Desktop, 2026-12-07), `linux-musl-arm64`, from a checkout of `berserk-run`; the hosted `aot-demo` job (amd64) is the evidence:

```text
AOT-DEMO: negative control failed to publish with IL3050 as required
AOT-DEMO: the library image and the plain image print the same 21 lines
AOT-DEMO: library image 2173146 bytes, binary 1452568 bytes, layers 1, ELF: aarch64: no PT_INTERP, no DT_NEEDED
AOT-DEMO: plain image 2257346 bytes, binary 1518840 bytes, layers 1, ELF: aarch64: no PT_INTERP, no DT_NEEDED
AOT-DEMO: PASS (static native binary, FROM scratch, output equal to the plain build)
```

The amd64 result (`linux-musl-x64`, the hosted runner) is recorded by the CI job `aot-demo`; AC-15 (the NativeAOT proof) is satisfied by that hosted job; the arm64 run above is a hint only. The earlier arm64 glibc proof of ConsumerSample and ProviderContracts (LINQ-24, 2026-12-06) is superseded; the ProviderContracts native run is no longer part of the proof (residual).

The first local benchmark (`artifacts/runner/linq-runner bench`, arm64, 8 logical processors) printed the report described in `docs/benchmarks.md`; it also caught a real finding: `Union(...).ToArray()` over two int arrays allocated 62752 bytes against 62720 for plain LINQ (32 bytes more). The cause (an operand array and enumerators) was fixed in batch 23 (both operands are read by index), and `union-toarray` is a demo workload again.

## Toolchain intake

The base image comes from the Microsoft Container Registry, pinned by digest. clang/LLVM (Apache-2.0 with LLVM exceptions), musl (MIT), zlib (zlib licence), binutils (GPL, build tool only) and valgrind (GPL, measurement stage only) are in the build and measurement stages and are not shipped; the shipped file contains the NativeAOT runtime (MIT), musl's static libc parts and the demo code. NuGet packages of the build stage: `Microsoft.DotNet.ILCompiler`, `runtime.linux-musl-*.Microsoft.DotNet.ILCompiler`, `Microsoft.NET.ILLink.Tasks` (10.0.0 as resolved by the pinned SDK); their hashes are not committed (LINQ-16 restore phase and the committed hash manifest of the earlier decision remain future work, now for a build stage rather than an offline proof).
