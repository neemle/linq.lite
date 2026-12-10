# SPIKE LINQ-198 (throwaway): static musl NativeAOT of the spike consumer; build context is spike/, SDK image by CHANNEL tag
ARG CHANNEL=10
FROM mcr.microsoft.com/dotnet/sdk:${CHANNEL}.0-alpine AS build
ARG CHANNEL
ARG MSBUILD_EXTRA=""
RUN apk add --no-cache build-base clang zlib-dev zlib-static openssl-libs-static openssl-dev file
WORKDIR /src
COPY nuget.config ./
COPY target ./target
COPY probe ./probe
RUN sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net${CHANNEL}.0</TargetFramework>|" target/target.csproj probe/probe.csproj && grep TargetFramework target/target.csproj probe/probe.csproj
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

FROM mcr.microsoft.com/dotnet/sdk:${CHANNEL}.0-alpine AS jit
ARG CHANNEL
WORKDIR /src
COPY nuget.config ./
COPY target ./target
RUN sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net${CHANNEL}.0</TargetFramework>|" target/target.csproj && grep TargetFramework target/target.csproj
RUN set -e; dotnet build target -c Release --nologo -o /jit/off; dotnet build target -c Release --nologo -o /jit/on -p:Intercept=true
CMD ["sh", "-c", "dotnet --version; dotnet /jit/off/target.dll; dotnet /jit/on/target.dll"]

FROM scratch AS off
COPY --from=build /out/off/target /target
ENTRYPOINT ["/target"]

FROM scratch AS on
COPY --from=build /out/on/target /target
ENTRYPOINT ["/target"]

FROM scratch AS probe
COPY --from=build /out/probe/probe /probe
ENTRYPOINT ["/probe"]

FROM scratch AS evidence
COPY --from=build /out/*.txt /out/*.log /
