# AOT and reflection status

The controlled runtime assemblies are `Linq.Lite`, `Linq.Lite.Contracts`,
`Linq.Lite.Providers.InMemory.Plans`, `Linq.Lite.Providers.InMemory` (a project
with no source of its own: it only references the plans) and `Neemle.LinqLite`
(`src/Runtime`, the one assembly the NuGet package puts under `lib/`).
The typed in-memory plan takes a struct context and parameters and executes
without constructing an expression tree.

## Analyzers

The controlled projects and ConsumerSample build with the SDK trim, single-file
and AOT analyzers as errors. This is the default (`LinqLiteAotAnalyzers` in
`Directory.Build.props`), so the stages `lint` and `production` enforce it with
no extra argument. The analyzers are the package `Microsoft.NET.ILLink.Tasks`;
each of those projects has a `packages.lock.json` that pins its content hash,
and the stages restore it offline from the runner's feed. NuGet's `NU1900`
(vulnerability data not reachable) is not an error in these projects; the
findings `NU1901` to `NU1904` are.

The `measure` slice first checks that nothing lowers the diagnostics. For each
of those projects, in Debug (the `lint` build) and Release (the `production`
build), it evaluates the project with MSBuild, so that imported props and
targets count, and requires that `NoWarn` and `WarningsNotAsErrors` name no
`IL2xxx` or `IL3xxx` code and that `TreatWarningsAsErrors` and
`ILLinkTreatWarningsAsErrors` are `true`, and that `CodeAnalysisRuleSet` is
empty: a rule set (a `.ruleset` file and the rule sets it includes) can set the
action of any diagnostic to `None`, and the check does not parse rule sets, so a
controlled project takes none. It also reads every `.editorconfig`
and `.globalconfig` in the project's directory and in every directory above it,
up to the filesystem root (in the stage container: `/work/src/...`, `/work`,
`/`), and every one below the project (not under `bin` or `obj`). The compiler
stops at an `.editorconfig` that says `root = true`; the check does not, so it
may refuse a file that the compiler would not apply, never the reverse. It reads
every file that MSBuild lists for the project in the items
`GlobalAnalyzerConfigFiles` and `EditorConfigFiles` (read with `-getItem`,
wherever the file is: a props file can add one from outside the project tree).
It refuses a line that sets an `IL` diagnostic, the trim, AOT or single-file
category, or all analyzer diagnostics to `none`, `silent` or `suggestion`. The
checks have their own controls: a table of clean and suppressed property sets
and of configuration lines, the real project evaluated with
`-p:NoWarn=IL2067`, which must be reported, the real project evaluated with
two `.globalconfig` files added by item from a temporary directory, of which
exactly the one that lowers `IL2077` must be reported, an `.editorconfig` that
lowers `IL2077` written into the parent of the working copy (the root of the
stage container; the control refuses to run anywhere else) must be reported
for the real project, and the real project
evaluated with `-p:CodeAnalysisRuleSet=` naming a rule set that sets `IL2077`,
a diagnostic that none of the planted files uses, to `None`, which must be
reported.

The slice then adds four files to each of those projects, one per kind of
diagnostic: a call of a member that requires unreferenced code (trim, IL2026),
dynamic code (AOT, IL3050) or assembly files (single-file, IL3002), and a
data-flow case (trim, IL2067: a `Type` parameter that is not annotated passed to
one that requires `PublicMethods`). It
then runs the stage tool for `lint` and for `production`, the command those
containers run. For every project and every kind the output must hold the
error code, and on a line of that code the project's own planted file: so a
diagnostic disabled anywhere (in a stage, in the build properties, in an
editorconfig or in one project) turns the control red, and the message names the
family, the project and the stage.

Limits: the configuration checks see what MSBuild evaluates (the four warning
properties and `CodeAnalysisRuleSet`), the config files above (to the
filesystem root) or below the project and the config files that the items list; they do not see any other way
to lower a diagnostic, and they do not see one that is set while the build runs.
A target that sets a property, names a rule set or adds a config file while the
build runs, a `#pragma` or a `SuppressMessage` in a source file, and a
diagnostic other than the four planted ones that such a target or file lowers,
are not seen by them. The planted violations prove four diagnostics only; the
property check on `CodeAnalysisRuleSet` and the config file check are what cover
the others. A `#pragma warning disable IL...` or an
`[UnconditionalSuppressMessage]` in a source file of a controlled project hides
the analyzer finding it names, and the reflection gate does not see it either
(it has no entry for reflection reached through a framework API such as
`System.Text.Json` serialization); the gate does not read source for
suppressions (stated limit R2). The stage commands themselves are fixed by the
runner (`docker/test/runner`), which this check runs and does not read.

## JIT-only tree path

The separate `Linq.Lite.Providers.InMemory.Tree` assembly is a JIT-only
`IQueryable` compatibility path. Its public types carry
`RequiresUnreferencedCode` and `RequiresDynamicCode`: the implementation uses
Expression and Queryable and delegates execution to LINQ to Objects, which is
not a NativeAOT-safe general expression interpreter. Consumers using that path
must reference the Tree project. Its non-generic `CreateQuery` validates null
and otherwise throws `NotSupportedException`; use the generic overload when the
element type is known. `Type.IsAssignableFrom` validates its expression type,
without discovering members.

## Reflection gate

The verifier reads assembly metadata without loading assemblies. In the
`measure` slice it runs the command of the `production` container (the stage
tool, which builds `Linq.Lite.slnx` in Release) on its own working copy, which
has every file of the build configuration, after removing the Release outputs
of every project. It reads what that stage produced, and makes the package from
the same tree. It checks:

- the member references of every controlled assembly, and that none of them
  references the Tree assembly;
- the produced package: the runtime asset `lib/net10.0/Neemle.LinqLite.dll`
  must be present at that path, hold the assembly `Neemle.LinqLite` and be the
  very bytes the stage built (its hash is taken from the stage's output before
  the package is made, and the package is made with `--no-build`, so nothing
  rebuilds it in between); every other assembly in it must be a controlled
  one inside `lib/net10.0/` (its packed bytes are scanned), except
  `Neemle.LinqLite.Core`, `.Roslyn` and `.Emit` under `analyzers/dotnet/cs`,
  which run inside the compiler and the rewrite tool. The package may depend
  only on `Neemle.CSharpComposer`, whose assembly is NOT scanned. No entry
  name may be non-canonical (a percent-encoded name, a backslash, an empty, `.`
  or `..` segment) or occur twice in the archive, compared without case: a
  package with such a name is refused whole, before any entry is hashed or
  scanned, because the hash and the scan would otherwise cover one entry while
  the consumer's extraction, which decodes names, may take another;
- that every project under `src` is named as controlled or as excluded (Core,
  Roslyn, Emit, the rewrite host, the package project without code, Tree).

It lists Tree as excluded for the reason above and separately scans it for
banned reflection member-discovery references.

Rewritten source text is scanned too (the consumer files the host rewrote and
`LinqLiteGenerated.rewritten.cs`, the source of every helper it generated;
`GetType` and `Type.GetTypeHandle` are banned there, so a helper never asks an
object for its type). The verifier allows only the SDK-generated
`System.Reflection` assembly identity attribute constructors; they do not
discover members. Type tokens are also allowed.

Negative controls, run every time: `Type.GetMethod` (on a type token, which
the analyzers accept) and `Activator.CreateInstance` planted in Runtime and
built by the same `production` stage must be reported from both the build
output and the package; a compile-time assembly added under `lib/` must be
refused; the runtime asset moved to `analyzers/dotnet/cs`, put under
`lib/net9.0` or removed must each be refused; the runtime asset in the stage's output changed after the stage and
before the package is made must be reported as not what the stage built; the
runtime asset path entered twice with different bytes must be refused, and so
must the nuspec entry entered twice, once under an upper-case name, and the
runtime asset entered under a percent-encoded, a backslash, a dot-segment and an
empty-segment name, with exactly one finding for each; a package that repeats
the runtime asset must be refused without its bytes being hashed; one assembly that uses each of
the member families must be reported with exactly those references; and each
name of the source pattern has a planted line (`fixtures` slice).

The package that the gate scans is the one it makes itself, from the output of
the `production` stage with `pack --no-restore --no-build
-p:BuildProjectReferences=false`. A package made another way (for example a pack
that builds the project references and so packs a further assembly) is not what
the gate scanned. No release pack exists yet (LINQ-11): the release process must
apply the same package check to the package it publishes (stated limit R3).

This targeted denylist and source scan cannot detect every indirect or
obfuscated reflection path, framework implementation behavior, arbitrary
consumer code or third-party providers. The compiler host and tests are build
tools. The NativeAOT proof and its platform limits are recorded in
[aot-publish.md](aot-publish.md).
