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

The `measure` slice adds a file with an IL3050 violation to each of those
projects and runs the stage tool for `lint` and for `production`, the command
those containers run; every planted project must be rejected.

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
`measure` slice it copies the source projects without `bin` and `obj`, builds
each controlled project in Release and makes the package from that copy, and
checks:

- the member references of every controlled assembly, and that none of them
  references the Tree assembly;
- the produced package: every assembly in it must be a controlled one (its
  packed bytes are scanned), except `Neemle.LinqLite.Core`, `.Roslyn` and
  `.Emit` under `analyzers/dotnet/cs`, which run inside the compiler and the
  rewrite tool. The package may depend only on `Neemle.CSharpComposer`, whose
  assembly is NOT scanned;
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

Negative controls, run every time: `Type.GetType` and `Expression.Compile`
planted in Runtime and built with the analyzers off must be reported from both
the build output and the package; a compile-time assembly added under `lib/`
must be refused; one assembly that uses each of the member families must be
reported with exactly those references; and each name of the source pattern has
a planted line (`fixtures` slice).

This targeted denylist and source scan cannot detect every indirect or
obfuscated reflection path, framework implementation behavior, arbitrary
consumer code or third-party providers. The compiler host and tests are build
tools. The NativeAOT proof and its platform limits are recorded in
[aot-publish.md](aot-publish.md).
