using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration;

// A built program: its image, empty where the build failed, the errors and what the generator reported.
public sealed record EmittedImage(byte[] Image, ImmutableArray<Diagnostic> Errors, ImmutableArray<Diagnostic> Report);
