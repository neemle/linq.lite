# Linq.Lite

Support the author: https://buymeacoffee.com/ratushnyi

Linq.Lite is a code generator that is being designed; see the board item LINQ-184.
It targets .NET 10 (LTS) and later (11 and newer): no target version, not even a minor one, is pinned.
Working on this repository, the pre-commit hook included, needs .NET SDK 10.0.405 or later: a minimum set by global.json, not a pin, chosen to keep out 10.0 toolchains with known vulnerabilities. Using the package needs only .NET SDK 10 or later.
The classic .NET reference sources are not kept in this repository. They are read from dotnet/runtime, under src/libraries/System.Linq, on the branch of the release being supported (release/10.0 and main for the latest).
To run the CI lint and style checks before every commit, enable the hook once with `git config core.hooksPath .githooks`.
A working build of the earlier verbatim System.Linq copy, with its test glue, is in the git history at commit e5beb95.

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE.
