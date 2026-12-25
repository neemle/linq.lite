# Neemle.LinqLite

A build-time source generator that runs System.Linq chains without allocations. The package has no runtime library: there is no lib folder. The generator, its Emit assembly and Neemle.CSharpComposer.dll are in analyzers/dotnet/cs, and buildTransitive/Neemle.LinqLite.targets adds the generated namespace Neemle.LinqLite.Generated to InterceptorsNamespaces.

Properties, readable by the compiler: LinqLiteEnabled (default true) turns the generator on, LinqLiteEmbedded (default false) is set by a host that embeds the emitter, so that this package stands down.

Requirement: the generator targets net10.0 because Composer does (the RS1041 analyzer rule is suppressed for this reason). It therefore loads only in compiler hosts of .NET 10 or later, that is SDK 10 and later. Older SDKs and compilers hosted on .NET Framework cannot load it. This is intended by the goal of .NET 10 and later; no netstandard2.0 build exists.

## Query syntax

A query of one from, where clauses and a select is planned like its method form. The compiler offers no way to intercept a clause, so a step of the package (tasks/netstandard2.0, run after CoreCompile and before the copy, trimming, ReadyToRun and NativeAOT) gives each clause call of the compiled assembly the token of its generated method. Only those four-byte operands change, and in a signed assembly its signature and PE checksum.

LinqLiteQueryRewrite is true by default where the step can work: the generator is on, the build writes a portable or embedded PDB, a fully strong-name signed assembly has a readable key file (the step signs it again; a key container stands the step down), the build is deterministic (with Deterministic=false the compiler may store identical small methods as one body), and the build is not a design-time build. The .NET runtime does not verify strong-name signatures; the step keeps the signature valid for tools that do. Set LinqLiteQueryRewrite to false to switch the step and the query code off. LinqLiteQueryRewriteStrict=true turns a chain the step leaves on System.Linq into the error LQL0101; without it such a chain is a low-importance message and runs on System.Linq.

## The System.Linq your application runs

The package turns the speed-optimised System.Linq on by default, also under NativeAOT, where .NET uses the size-optimised one by itself. It does so through the MSBuild property UseSizeOptimizedLinq, which the package sets to false only when you set no value. The setting is application-wide: all System.Linq use in the application is affected, also with LinqLiteEnabled=false, and a NativeAOT or trimmed binary grows.

To keep the size-optimised System.Linq, set UseSizeOptimizedLinq to true. The generated code reads the same switch at run time and has a second form for that System.Linq, also under NativeAOT. A chain without a second form runs on System.Linq.

Two limits:

- The default reaches only a project that receives the package's build assets. A library that references the package privately (PrivateAssets=all, the default of `dotnet add package` for a development dependency) does not pass it on to the application that hosts the library. That application keeps its own setting, and the library's chains follow it at run time.
- AppContext.SetSwitch for System.Linq.Enumerable.IsSizeOptimized is supported only before the first use of LINQ.

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE in this package. The package bundles Neemle.CSharpComposer.dll under the MIT licence; its notice is the file THIRD-PARTY-NOTICES.txt in this package.
