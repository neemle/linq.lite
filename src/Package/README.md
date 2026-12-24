# Neemle.LinqLite

A build-time source generator that runs System.Linq chains without allocations. The package has no runtime library: there is no lib folder. The generator, its Emit assembly and Neemle.CSharpComposer.dll are in analyzers/dotnet/cs, and buildTransitive/Neemle.LinqLite.targets adds the generated namespace Neemle.LinqLite.Generated to InterceptorsNamespaces.

Properties, readable by the compiler: LinqLiteEnabled (default true) turns the generator on, LinqLiteEmbedded (default false) is set by a host that embeds the emitter, so that this package stands down.

Requirement: the generator targets net10.0 because Composer does (the RS1041 analyzer rule is suppressed for this reason). It therefore loads only in compiler hosts of .NET 10 or later, that is SDK 10 and later. Older SDKs and compilers hosted on .NET Framework cannot load it. This is intended by the goal of .NET 10 and later; no netstandard2.0 build exists.

## Licence

linq.lite is MIT licensed; the licence text is the file LICENSE in this package. The package bundles Neemle.CSharpComposer.dll under the MIT licence; its notice is the file THIRD-PARTY-NOTICES.txt in this package.
