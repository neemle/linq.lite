// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A support type of the runtime that a program uses. The name is the full name of the type; the program lists the kinds it needs, so no text is scanned.</summary>
public readonly record struct SupportKind(string FullName);
