# Linq.Lite

Support the author: https://buymeacoffee.com/ratushnyi

Linq.Lite is a build-time source generator, shipped as the package `Neemle.LinqLite`. It rewrites System.Linq chains into direct loops, which need none of System.Linq's iterator objects, and keeps the behaviour of System.Linq.

It is not released yet. See [CHANGELOG.md](CHANGELOG.md).

What it rewrites, what stays on System.Linq, the requirements, how to install it and how to switch it off are described in the [package README](src/Package/README.md).

## Working on this repository

- You need .NET SDK 10.0.405 or later, also for the pre-commit hook. This is a minimum set by global.json, not a pin, chosen to keep out 10.0 toolchains with known vulnerabilities.
- The project targets .NET 10 (LTS) and later (11 and newer): no target version, not even a minor one, is pinned.
- To run the CI lint and style checks before every commit, enable the hook once with `git config core.hooksPath .githooks`.
- The classic .NET reference sources are not kept here. They are read from dotnet/runtime, under src/libraries/System.Linq, on the branch of the release being supported (release/10.0 and main for the latest).
- A working build of the earlier verbatim System.Linq copy, with its test glue, is in the git history at commit e5beb95.

## Security

See [SECURITY.md](SECURITY.md).

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE.
