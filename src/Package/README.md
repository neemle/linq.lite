# Neemle.LinqLite

A build-time source generator that runs System.Linq chains without allocations. The package has no runtime library: there is no lib folder. The generator, its Emit assembly and Neemle.CSharpComposer.dll are in analyzers/dotnet/cs, and buildTransitive/Neemle.LinqLite.targets adds the generated namespace Neemle.LinqLite.Generated to InterceptorsNamespaces.

Properties, readable by the compiler: LinqLiteEnabled (default true) turns the generator on, LinqLiteEmbedded (default false) is set by a host that embeds the emitter, so that this package stands down.

Requirement: the generator targets net10.0 because Composer does (the RS1041 analyzer rule is suppressed for this reason). It therefore loads only in compiler hosts of .NET 10 or later, that is SDK 10 and later. Older SDKs and compilers hosted on .NET Framework cannot load it. This is intended by the goal of .NET 10 and later; no netstandard2.0 build exists.

## The System.Linq your application runs

The package turns the speed-optimised System.Linq on by default, also under NativeAOT, where .NET uses the size-optimised one by itself. It does so through the MSBuild property UseSizeOptimizedLinq, which the package sets to false only when you set no value. The setting is application-wide: all System.Linq use in the application is affected, also with LinqLiteEnabled=false, and a NativeAOT or trimmed binary grows.

To keep the size-optimised System.Linq, set UseSizeOptimizedLinq to true. The generated code reads the same switch at run time and has a second form for that System.Linq, also under NativeAOT. A chain without a second form runs on System.Linq.

Two limits:

- The default reaches only a project that receives the package's build assets. A library that references the package privately (PrivateAssets=all, the default of `dotnet add package` for a development dependency) does not pass it on to the application that hosts the library. That application keeps its own setting, and the library's chains follow it at run time.
- AppContext.SetSwitch for System.Linq.Enumerable.IsSizeOptimized is supported only before the first use of LINQ.

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE in this package. The package bundles Neemle.CSharpComposer.dll under the MIT licence; its notice is the file THIRD-PARTY-NOTICES.txt in this package.
