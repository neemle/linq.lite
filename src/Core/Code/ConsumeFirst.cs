// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The first item; when there is none, the default (OrDefault) or the exception of the BCL.</summary>
public sealed record ConsumeFirst(bool OrDefault) : Consumer;
