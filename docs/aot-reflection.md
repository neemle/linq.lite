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

The `measure` slice adds three files to each of those projects, one per
analyzer family: a call of a member that requires unreferenced code (trim,
IL2026), dynamic code (AOT, IL3050) or assembly files (single-file, IL3002). It
then runs the stage tool for `lint` and for `production`, the command those
containers run. For every project and every family the output must hold the
error code, and on a line of that code the project's own planted file: so a
family disabled anywhere (in a stage, in the build properties or in one
project) turns the control red, and the message names the family, the project
and the stage.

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
  very bytes the stage built; every other assembly in it must be a controlled
  one inside `lib/net10.0/` (its packed bytes are scanned), except
  `Neemle.LinqLite.Core`, `.Roslyn` and `.Emit` under `analyzers/dotnet/cs`,
  which run inside the compiler and the rewrite tool. The package may depend
  only on `Neemle.CSharpComposer`, whose assembly is NOT scanned;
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
`lib/net9.0` or removed must each be refused; one assembly that uses each of
the member families must be reported with exactly those references; and each
name of the source pattern has a planted line (`fixtures` slice).

This targeted denylist and source scan cannot detect every indirect or
obfuscated reflection path, framework implementation behavior, arbitrary
consumer code or third-party providers. The compiler host and tests are build
tools. The NativeAOT proof and its platform limits are recorded in
[aot-publish.md](aot-publish.md).
