using System.Reflection.Metadata;

namespace LinqLite.Integration;

public readonly record struct SigType(string Name, bool IsReference, EntityHandle Definition);
