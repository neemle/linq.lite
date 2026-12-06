# AOT and reflection status

The shipped projects are Linq.Lite, Linq.Lite.Contracts,
Linq.Lite.Providers.InMemory.Plans and Linq.Lite.Providers.InMemory. Their
builds and ConsumerSample can opt into the SDK trim, single-file and AOT
analyzers and treat warnings as errors by passing
`-p:LinqLiteAotAnalyzers=true` to the build. They are disabled by default for
offline builds. The non-generic `IQueryProvider.CreateQuery`
throws `NotSupportedException` after checking for null: constructing an unknown
generic query at runtime would require reflection or runtime code generation.
Use `CreateQuery<TElement>` when the element type is known. The separate tree
fallback delegates to LINQ to Objects; its NativeAOT behavior is not established
by the metadata gate, which does not inspect framework implementation code.

## Interim substitute

The integration verifier reads assembly metadata without loading or executing
assemblies and checks member references in the four shipped assemblies and
rewritten source text. It builds a temporary `typeof(string).GetMethod` mutant
and requires the metadata scan to detect it. This is a targeted denylist and
text scan of banned APIs, not the full trim and AOT analysis performed by the
IL2xxx and IL3xxx analyzers. It cannot prove AC-15 or detect every indirect or
obfuscated reflection path. It does not scan arbitrary consumer code or
third-party providers.

Allowed metadata references in `System.Reflection` are constructors of these
SDK-generated assembly identity annotations, which do not discover members:

- `AssemblyCompanyAttribute`: assembly company identity.
- `AssemblyConfigurationAttribute`: build configuration identity.
- `AssemblyFileVersionAttribute`: file version identity.
- `AssemblyInformationalVersionAttribute`: informational version identity.
- `AssemblyProductAttribute`: product identity.
- `AssemblyTitleAttribute`: title identity.
- `AssemblyVersionAttribute`: assembly version identity.
- `AssemblyMetadataAttribute`: build-supplied identity metadata.

The source scan also ignores a `using System.Reflection;` namespace import and
those exact assembly annotations, because imports and annotations do not invoke
reflection. `typeof(T)` and `IQueryable.ElementType` expose type tokens;
`Type.IsAssignableFrom` validates the generic query expression's type and does
not discover or invoke members. These are allowed. The compiler host and tests
are build tools, not shipped runtime assemblies.

**AC-15 remains owed.** The analyzer-as-error step is owed until LINQ-16
provides the `Microsoft.NET.ILLink.Tasks` package. Then enable it with
`-p:LinqLiteAotAnalyzers=true`; analyzer cleanliness and the analyzer
warning-as-error negative control have not been demonstrated. A real NativeAOT
publish has also not been run: it additionally needs the ILCompiler runtime
pack and a native toolchain including clang and zlib, which the pinned SDK
image does not contain.
