using System.Reflection.Metadata;

namespace Neemle.LinqLite.Tools;

internal readonly record struct SigType(string Name, bool IsReference, EntityHandle Definition);
