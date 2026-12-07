# LINQ-97 NativeAOT demo (replaces the LINQ-24 apt-based toolchain image). One multi-stage recipe; docker/test/runner/Aot.cs builds its targets with the runner command
# `aot-demo` / `bench` (the only runner code that may run `docker build`). The build stages have the network (base-image pull, NuGet restore of the ILCompiler packs, which is the
# AOT toolchain of the build stage); every stage the demo runs from (`lib`, `baseline`) is FROM scratch with ONE file and no network.
#
# Base: the Microsoft Alpine (musl) NativeAOT SDK image of the SDK pinned in global.json (clang, build-base, zlib-dev preinstalled). Its digest is the multi-architecture index digest.
#   targets: lib       the demo rewritten by Linq.Lite, one static native file, FROM scratch
#            baseline  the same source through plain System.Linq, one static native file, FROM scratch
#            negative  an AOT-unsafe program that MUST fail to publish (IL3050): the proof's own control
#            instr     measurement only (never shipped): both binaries with their debug files plus valgrind and binutils for instruction counts
ARG RID=linux-musl-x64

FROM mcr.microsoft.com/dotnet/sdk:10.0.100-alpine3.22-aot@sha256:cef9de08b4c93f6c6ae0aca4e5297432827ec2c6c36d4610a40b27161dbcb026 AS toolchain
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
WORKDIR /src
COPY global.json Directory.Build.props ./

# The rewrite host is a build tool: built normally (JIT), then reused by the AOT publish of the demo.
FROM toolchain AS host
COPY build build
COPY src/Linq.Lite.Build src/Linq.Lite.Build
RUN dotnet build src/Linq.Lite.Build/Linq.Lite.Build.csproj -c Release -p:NuGetAudit=false

FROM host AS publish-lib
ARG RID
COPY samples/LinqLiteDemo samples/LinqLiteDemo
RUN dotnet publish samples/LinqLiteDemo/LinqLiteDemo.csproj -c Release -r ${RID} -p:PublishAot=true -p:StaticExecutable=true -p:LinqLiteUseExistingHost=true -p:TreatWarningsAsErrors=true -o /out
# The build report of the rewrite (every site, its status and reason): the benchmark report shows which workloads were compiled and which stay on the BCL.
RUN cp "$(find samples/LinqLiteDemo/obj -name report.json | head -n 1)" /out/report.json

FROM toolchain AS publish-baseline
ARG RID
COPY samples/LinqLiteDemo samples/LinqLiteDemo
COPY samples/LinqLiteDemoBaseline samples/LinqLiteDemoBaseline
RUN dotnet publish samples/LinqLiteDemoBaseline/LinqLiteDemoBaseline.csproj -c Release -r ${RID} -p:PublishAot=true -p:StaticExecutable=true -p:TreatWarningsAsErrors=true -o /out

FROM toolchain AS negative
ARG RID
COPY samples/AotNegative samples/AotNegative
RUN dotnet publish samples/AotNegative/AotNegative.csproj -c Release -r ${RID} -p:PublishAot=true -p:StaticExecutable=true -p:TreatWarningsAsErrors=true -o /out

FROM toolchain AS instr
# valgrind is a measurement tool of this stage only (never shipped). The package is pinned by exact version: the Alpine 3.22 index is the only source (it cannot be pinned by digest), so a moved index fails this
# build loudly instead of changing the measurement silently; the version is the one the callgrind numbers of docs/benchmarks.md were taken with.
RUN apk add --no-cache valgrind=3.25.1-r1
COPY --from=publish-lib /out/LinqLiteDemo /measure/lib
COPY --from=publish-lib /out/LinqLiteDemo.dbg /measure/lib.dbg
COPY --from=publish-lib /out/report.json /measure/report.json
COPY --from=publish-baseline /out/LinqLiteDemoBaseline /measure/baseline
COPY --from=publish-baseline /out/LinqLiteDemoBaseline.dbg /measure/baseline.dbg

FROM scratch AS baseline
COPY --from=publish-baseline /out/LinqLiteDemoBaseline /linq-lite-demo
USER 65532:65532
ENTRYPOINT ["/linq-lite-demo"]

FROM scratch AS lib
COPY --from=publish-lib /out/LinqLiteDemo /linq-lite-demo
USER 65532:65532
ENTRYPOINT ["/linq-lite-demo"]
