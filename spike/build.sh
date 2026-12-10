#!/bin/sh
# SPIKE (LINQ-185): regenerate the interceptor file with the Composer tool, then build the consumer off and on.
# usage: spike/build.sh <output dir>   (creates <output dir>/tool, <output dir>/off, <output dir>/on)
set -e
here="$(cd "$(dirname "$0")" && pwd)"
out="$1"
dotnet build "$here/tool" -c Release -o "$out/tool" --nologo -v q
dotnet "$out/tool/ComposerTool.dll" "$here/target/Program.cs" "$here/target/Generated/Interceptors.cs"
dotnet build "$here/target" -c Release --no-incremental --nologo -o "$out/off"
dotnet build "$here/target" -c Release --no-incremental --nologo -p:Intercept=true -o "$out/on"
