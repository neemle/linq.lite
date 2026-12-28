ARG CHANNEL
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-alpine3.24-aot@sha256:e4be83b20d621e67254c8f1f196565b9e1a00d4a5c40f5134261c9026d7f2901 AS sdk-10.0
FROM mcr.microsoft.com/dotnet/sdk:11.0.101-alpine3.24-aot@sha256:1de1c702b0960cb44c0272137d2b8856ca1aff207f1b345be1f06d9cd38e650d AS sdk-11.0
FROM sdk-10.0 AS sdk-10.0.x
FROM sdk-11.0 AS sdk-11.0.x
FROM sdk-${CHANNEL} AS toolchain
# The pinned images hold busybox 1.37.0-r31; the floors take the fixed build and fail the image build without it.
RUN ["apk", "add", "--no-cache", "busybox>=1.37.0-r35", "ssl_client>=1.37.0-r35"]
RUN ["apk", "add", "--no-cache", "zlib-static", "openssl-libs-static", "openssl-dev"]
FROM toolchain AS tool
WORKDIR /tool
COPY Directory.Build.props Directory.Build.targets Directory.Packages.props global.json ./
COPY tools/Neemle.LinqLite.Tools tools/Neemle.LinqLite.Tools
RUN ["dotnet", "publish", "tools/Neemle.LinqLite.Tools", "-c", "Release", "-o", "/opt/tool", "--nologo"]
FROM toolchain AS fetch
ARG LINQLITE_VERSION
ARG LINQLITE_ENABLED=true
ARG OPTIMIZATION=Size
ARG MSBUILD_EXTRA=""
ARG PROJECT=samples/Demo
COPY --from=tool /opt/tool /opt/tool
WORKDIR /src
COPY Directory.Build.props Directory.Build.targets Directory.Packages.props global.json ./
COPY artifacts artifacts
COPY samples/Demo samples/Demo
COPY samples/Stack samples/Stack
COPY tests/Oracle tests/Oracle
COPY tests/Startup tests/Startup
COPY tests/Overlap tests/Overlap
COPY tests/AotSmoke tests/AotSmoke
RUN ["dotnet", "/opt/tool/Neemle.LinqLite.Tools.dll", "demo-image", "restore"]

FROM fetch AS build
ARG BIN=Demo
# One heap for the compiler: its server stays beside the native compiler, and an oracle part needs both.
ENV DOTNET_gcServer=0 DOTNET_GCConserveMemory=5
RUN ["dotnet", "/opt/tool/Neemle.LinqLite.Tools.dll", "demo-image", "publish"]

FROM scratch AS app
ARG BIN=Demo
COPY --from=build /out/bin/$BIN /app
ENTRYPOINT ["/app"]

FROM scratch AS info
COPY --from=build /out/info.txt /info.txt

FROM scratch AS gen
COPY --from=build /out/gen /
