// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Returns the first kept item; when there is none, the default or the exception the terminal throws.</summary>
public sealed record ConsumeFirst(bool OrDefault, ThrowKind Missing = ThrowKind.NoElements) : Consumer;
