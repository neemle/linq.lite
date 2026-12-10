# Linq.Lite

Support the author: https://buymeacoffee.com/ratushnyi

Linq.Lite is a code generator that is being designed; see the board item LINQ-184.
It targets .NET 10 (LTS) and later (11 and newer): no version, not even a minor one, is pinned.
The classic .NET reference sources are not kept in this repository. They are read from dotnet/runtime, under src/libraries/System.Linq, on the branch of the release being supported (release/10.0 and main for the latest).
To run the CI lint and style checks before every commit, enable the hook once with `git config core.hooksPath .githooks`.
A working build of the earlier verbatim System.Linq copy, with its test glue, is in the git history at commit e5beb95.

Throwaway proof line for LINQ-182 required-checks check (do not merge).
