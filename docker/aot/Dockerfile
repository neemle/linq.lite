FROM mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev && rm -rf /var/lib/apt/lists/*
RUN mkdir /seed /opt/aot-feed && \
    printf '%s\n' '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><PublishAot>true</PublishAot><IsAotCompatible>true</IsAotCompatible><EnableSingleFileAnalyzer>true</EnableSingleFileAnalyzer></PropertyGroup></Project>' > /seed/seed.csproj && \
    printf '%s\n' 'System.Console.WriteLine("seed");' > /seed/Program.cs && \
    case "$(uname -m)" in aarch64) rid=linux-arm64 ;; x86_64) rid=linux-x64 ;; *) exit 1 ;; esac && \
    dotnet publish /seed/seed.csproj -c Release -r "$rid" -p:PublishAot=true -p:NuGetAudit=false && \
    find /root/.nuget/packages -name '*.nupkg' -exec cp '{}' /opt/aot-feed/ \;
