// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Finished C# text, what the Roslyn front produces for an inlined lambda.</summary>
public sealed record TextFragment(string Text) : CodeFragment;
