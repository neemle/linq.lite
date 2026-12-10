# Static musl NativeAOT publish of samples/Demo; the app stage is one binary on scratch, the info stage its facts; context is the repository root.
ARG CHANNEL
FROM mcr.microsoft.com/dotnet/sdk:${CHANNEL}-alpine AS build
ARG LINQLITE_VERSION
ARG LINQLITE_ENABLED=true
ARG OPTIMIZATION=Size
ARG MSBUILD_EXTRA=""
RUN apk add --no-cache build-base clang zlib-dev zlib-static openssl-libs-static openssl-dev
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY artifacts artifacts
COPY samples/Demo samples/Demo
RUN set -eu; \
    case "$(uname -m)" in aarch64) rid=linux-musl-arm64;; x86_64) rid=linux-musl-x64;; *) echo "unsupported $(uname -m)" >&2; exit 1;; esac; \
    mkdir -p /out; \
    dotnet publish samples/Demo -c Release -r "$rid" -warnaserror --nologo -o /out/bin -p:LinqLitePackageVersion="$LINQLITE_VERSION" \
      -p:LinqLiteEnabled="$LINQLITE_ENABLED" -p:PublishAot=true -p:StaticExecutable=true -p:InvariantGlobalization=true \
      ${OPTIMIZATION:+-p:OptimizationPreference=$OPTIMIZATION} -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath=/out/gen \
      ${MSBUILD_EXTRA} > /out/publish.log 2>&1 || { cat /out/publish.log; exit 1; }; \
    ! grep -Eq 'CS8032|AD0001' /out/publish.log || { echo "generator did not load" >&2; exit 1; }; \
    n=$(find /out/gen -name '*.cs' | wc -l); \
    if [ "$LINQLITE_ENABLED" = true ]; then [ "$n" -gt 0 ]; else [ "$n" -eq 0 ]; fi; \
    if readelf -lW /out/bin/Demo | grep -q INTERP; then echo "binary has a PT_INTERP header" >&2; exit 1; fi; \
    if readelf -dW /out/bin/Demo | grep -q NEEDED; then echo "binary has DT_NEEDED entries" >&2; exit 1; fi; \
    interp=$(readelf -lW /out/bin/Demo | grep -c INTERP || true); needed=$(readelf -dW /out/bin/Demo | grep -c NEEDED || true); \
    il=$(grep -Ec 'IL[23][0-9]{3}' /out/publish.log || true); \
    printf 'sdk=%s rid=%s generated=%s bytes=%s PT_INTERP=%s DT_NEEDED=%s IL2xxx_IL3xxx_warnings=%s\n' "$(dotnet --version)" "$rid" "$n" "$(stat -c %s /out/bin/Demo)" "$interp" "$needed" "$il" | tee /out/info.txt

FROM scratch AS app
COPY --from=build /out/bin/Demo /Demo
ENTRYPOINT ["/Demo"]

FROM scratch AS info
COPY --from=build /out/info.txt /info.txt
