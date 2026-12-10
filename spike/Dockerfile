# SPIKE (LINQ-198, throwaway, never for main): static musl NativeAOT of the spike consumer, off (no rendered file) and on (rendered file).
# The SDK image is taken by CHANNEL tag only (never a full version):  docker build --build-arg CHANNEL=10 | 11 ...
# The channel also names the target framework (net10.0 / net11.0); the substitution is done on the copy inside the image,
# the project file in the repository and the rendered interceptor file are untouched.
# Build context: the spike/ directory.
ARG CHANNEL=10
FROM mcr.microsoft.com/dotnet/sdk:${CHANNEL}.0-alpine AS build
ARG CHANNEL
# extra MSBuild switches for experiments, e.g. "-p:UseSizeOptimizedLinq=false"
ARG MSBUILD_EXTRA=""
# static-link prerequisites for StaticExecutable on musl (NativeAOT docs): toolchain, zlib static, openssl static; "file" is for the evidence
RUN apk add --no-cache build-base clang zlib-dev zlib-static openssl-libs-static openssl-dev file
WORKDIR /src
COPY nuget.config ./
COPY target ./target
COPY probe ./probe
RUN sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net${CHANNEL}.0</TargetFramework>|" target/target.csproj probe/probe.csproj && grep TargetFramework target/target.csproj probe/probe.csproj
# rid by the architecture of the build container (native, no emulation)
RUN set -eu; \
    case "$(uname -m)" in aarch64) RID=linux-musl-arm64;; x86_64) RID=linux-musl-x64;; *) echo "unsupported arch $(uname -m)"; exit 1;; esac; \
    echo "$RID" > /rid; mkdir -p /out; \
    { echo "channel=${CHANNEL} rid=$RID uname=$(uname -m)"; dotnet --version; } | tee /out/env.txt; \
    for mode in off on; do \
      if [ "$mode" = on ]; then INT="-p:Intercept=true"; else INT=""; fi; \
      set +e; \
      dotnet publish target -c Release -r "$RID" --nologo -o "/out/$mode" \
        -p:PublishAot=true -p:StaticExecutable=true \
        -p:InvariantGlobalization=true -p:OptimizationPreference=Size $INT $MSBUILD_EXTRA \
        > "/out/publish-$mode.log" 2>&1; \
      echo "publish $mode exit=$?" | tee -a /out/env.txt; \
      set -e; \
      tail -n 5 "/out/publish-$mode.log"; \
    done; \
    set +e; \
    dotnet publish probe -c Release -r "$(cat /rid)" --nologo -o /out/probe \
      -p:PublishAot=true -p:StaticExecutable=true -p:InvariantGlobalization=true -p:OptimizationPreference=Size $MSBUILD_EXTRA \
      > /out/publish-probe.log 2>&1; \
    echo "publish probe exit=$?" | tee -a /out/env.txt; \
    set -e; \
    for mode in off on; do \
      { echo "== $mode"; file "/out/$mode/target"; ls -l "/out/$mode/target"; \
        (ldd "/out/$mode/target" 2>&1 || true); \
        echo "PT_INTERP lines: $(readelf -lW /out/$mode/target | grep -c INTERP || true)"; \
        echo "DT_NEEDED lines: $(readelf -dW /out/$mode/target | grep -c NEEDED || true)"; } | tee -a /out/evidence.txt; \
    done; \
    { for mode in off on; do echo "== $mode warnings"; grep -E 'warning (IL|CS|NETSDK)' "/out/publish-$mode.log" | sort -u || true; done; } >> /out/evidence.txt

# JIT (not AOT) build of the same program with the same SDK, run with `docker run`: acceptance criterion 2
FROM mcr.microsoft.com/dotnet/sdk:${CHANNEL}.0-alpine AS jit
ARG CHANNEL
WORKDIR /src
COPY nuget.config ./
COPY target ./target
RUN sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net${CHANNEL}.0</TargetFramework>|" target/target.csproj && grep TargetFramework target/target.csproj
RUN set -e; dotnet build target -c Release --nologo -o /jit/off; dotnet build target -c Release --nologo -o /jit/on -p:Intercept=true
CMD ["sh", "-c", "dotnet --version; dotnet /jit/off/target.dll; dotnet /jit/on/target.dll"]

# The runnable images: FROM scratch, the one binary
FROM scratch AS off
COPY --from=build /out/off/target /target
ENTRYPOINT ["/target"]

FROM scratch AS on
COPY --from=build /out/on/target /target
ENTRYPOINT ["/target"]

FROM scratch AS probe
COPY --from=build /out/probe/probe /probe
ENTRYPOINT ["/probe"]

# `docker build --target evidence --output type=local,dest=DIR .` exports logs and evidence
FROM scratch AS evidence
COPY --from=build /out/*.txt /out/*.log /
