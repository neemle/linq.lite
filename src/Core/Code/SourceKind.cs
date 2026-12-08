// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>How a source is read. The BCL itself indexes an array, takes the struct enumerator of a List, and goes through the interface for anything else (3.3).</summary>
public enum SourceKind { Array, List, Sequence }
