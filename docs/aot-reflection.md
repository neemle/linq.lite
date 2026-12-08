# AOT and reflection status

The controlled runtime assemblies are `Linq.Lite`, `Linq.Lite.Contracts`,
`Linq.Lite.Providers.InMemory.Plans`, and `Linq.Lite.Providers.InMemory`.
Their builds and ConsumerSample enable the SDK trim, single-file and AOT
analyzers with warnings as errors using `-p:LinqLiteAotAnalyzers=true`.
The typed in-memory plan takes a struct context and parameters and executes
without constructing an expression tree.

The separate `Linq.Lite.Providers.InMemory.Tree` assembly is a JIT-only
`IQueryable` compatibility path. Its public types carry
`RequiresUnreferencedCode` and `RequiresDynamicCode`: the implementation uses
Expression and Queryable and delegates execution to LINQ to Objects, which is
not a NativeAOT-safe general expression interpreter. Consumers using that path
must reference the Tree project. Its non-generic `CreateQuery` validates null
and otherwise throws `NotSupportedException`; use the generic overload when the
element type is known. `Type.IsAssignableFrom` validates its expression type,
without discovering members.

The integration verifier reads assembly metadata without loading assemblies,
checks member references in the four controlled assemblies and rewritten source
text (the consumer files the host rewrote and `LinqLiteGenerated.rewritten.cs`, the
source of every helper it generated; `GetType` and `Type.GetTypeHandle` are banned there,
so a helper never asks an object for its type), and asserts that none of those assemblies references the Tree assembly. It
lists Tree as excluded for the reason above and separately scans it for banned
reflection member-discovery references. On 2026-12-06 the controlled scan
reported zero banned references, as did the excluded Tree scan; a temporary
`typeof(string).GetMethod` mutant was detected. The verifier allows only the
SDK-generated `System.Reflection` assembly identity attribute constructors;
they do not discover members. Type tokens are also allowed.

This targeted denylist and source scan cannot detect every indirect or
obfuscated reflection path, framework implementation behavior, arbitrary
consumer code or third-party providers. The compiler host and tests are build
tools. The NativeAOT proof and its platform limits are recorded in
[aot-publish.md](aot-publish.md).
