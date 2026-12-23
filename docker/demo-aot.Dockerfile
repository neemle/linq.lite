# Static musl NativeAOT publish of one console project (default samples/Demo); the app stage is one binary on scratch,
# the info stage its facts; context is the repository root. The SDK image of each channel is pinned by exact tag and
# manifest-list digest (docs/pins.md); a channel needs its stage and aliases here.
ARG CHANNEL
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-alpine3.24-aot@sha256:e4be83b20d621e67254c8f1f196565b9e1a00d4a5c40f5134261c9026d7f2901 AS sdk-10.0
FROM mcr.microsoft.com/dotnet/sdk:11.0.101-alpine3.24-aot@sha256:1de1c702b0960cb44c0272137d2b8856ca1aff207f1b345be1f06d9cd38e650d AS sdk-11.0
FROM sdk-10.0 AS sdk-10.0.x
FROM sdk-11.0 AS sdk-11.0.x
FROM sdk-${CHANNEL} AS toolchain
RUN apk add --no-cache zlib-static openssl-libs-static openssl-dev
FROM toolchain AS build
ARG LINQLITE_VERSION
ARG LINQLITE_ENABLED=true
ARG OPTIMIZATION=Size
ARG MSBUILD_EXTRA=""
ARG PROJECT=samples/Demo
ARG BIN=Demo
WORKDIR /src
COPY Directory.Build.props Directory.Build.targets Directory.Packages.props global.json ./
COPY artifacts artifacts
COPY samples/Demo samples/Demo
COPY tests/Oracle tests/Oracle
RUN set -eu; \
    case "$(uname -m)" in aarch64) rid=linux-musl-arm64;; x86_64) rid=linux-musl-x64;; *) echo "unsupported $(uname -m)" >&2; exit 1;; esac; \
    mkdir -p /out; \
    dotnet publish "$PROJECT" -c Release -r "$rid" -warnaserror --nologo -o /out/bin -p:LinqLitePackageVersion="$LINQLITE_VERSION" \
      -p:LinqLiteEnabled="$LINQLITE_ENABLED" -p:PublishAot=true -p:StaticExecutable=true -p:InvariantGlobalization=true \
      ${OPTIMIZATION:+-p:OptimizationPreference=$OPTIMIZATION} -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath=/out/gen \
      ${MSBUILD_EXTRA} > /out/publish.log 2>&1 || { cat /out/publish.log; exit 1; }; \
    ! grep -Eq 'CS8032|AD0001' /out/publish.log || { echo "generator did not load" >&2; exit 1; }; \
    n=$(find /out/gen -name '*.cs' | wc -l); \
    if [ "$LINQLITE_ENABLED" = true ]; then [ "$n" -gt 0 ]; else [ "$n" -eq 0 ]; fi; \
    if readelf -lW /out/bin/$BIN | grep -q INTERP; then echo "binary has a PT_INTERP header" >&2; exit 1; fi; \
    if readelf -dW /out/bin/$BIN | grep -q NEEDED; then echo "binary has DT_NEEDED entries" >&2; exit 1; fi; \
    interp=$(readelf -lW /out/bin/$BIN | grep -c INTERP || true); needed=$(readelf -dW /out/bin/$BIN | grep -c NEEDED || true); \
    il=$(grep -Ec 'IL[23][0-9]{3}' /out/publish.log || true); \
    printf 'sdk=%s rid=%s generated=%s bytes=%s PT_INTERP=%s DT_NEEDED=%s IL2xxx_IL3xxx_warnings=%s\n' "$(dotnet --version)" "$rid" "$n" "$(stat -c %s /out/bin/$BIN)" "$interp" "$needed" "$il" | tee /out/info.txt; \
    [ "$il" -eq 0 ] || { grep -E 'IL[23][0-9]{3}' /out/publish.log >&2; echo "publish log has $il lines with IL2xxx or IL3xxx" >&2; exit 1; }

FROM scratch AS app
ARG BIN=Demo
COPY --from=build /out/bin/$BIN /app
ENTRYPOINT ["/app"]

FROM scratch AS info
COPY --from=build /out/info.txt /info.txt

FROM scratch AS gen
COPY --from=build /out/gen /
