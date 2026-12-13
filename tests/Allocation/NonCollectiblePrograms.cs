using System.Runtime.CompilerServices;
using LinqLite.Integration;

namespace LinqLite.Integration.Tests;

internal static class NonCollectiblePrograms
{
    [ModuleInitializer]
    internal static void Use() => ProgramRunner.Collectible = false;
}
