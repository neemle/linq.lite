// Not an upstream file. Stand-in for the SR class that the dotnet/runtime build generates from
// Resources/Strings.resx (arcade resource generator), which is not available in this repository.

using System.Resources;

namespace System
{
    internal static class SR
    {
        private static readonly ResourceManager s_resourceManager = new ResourceManager("System.Linq.Resources.Strings", typeof(SR).Assembly);

        private static string GetResourceString(string name) => s_resourceManager.GetString(name) ?? name;

        internal static string EmptyEnumerable => GetResourceString(nameof(EmptyEnumerable));
        internal static string MoreThanOneElement => GetResourceString(nameof(MoreThanOneElement));
        internal static string MoreThanOneMatch => GetResourceString(nameof(MoreThanOneMatch));
        internal static string NoElements => GetResourceString(nameof(NoElements));
        internal static string NoMatch => GetResourceString(nameof(NoMatch));
    }
}
