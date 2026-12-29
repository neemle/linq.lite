// A NativeAOT consumer of the packed Neemle.LinqLite; its output with the generator on must be that with it off.
// The first line says which System.Linq the binary runs: the size-optimised one or not.
namespace AotSmoke;

internal static class Program
{
    public static void Main()
    {
        _ = AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var compact);
        Console.WriteLine($"IsSizeOptimized={compact}");

        int[] array = [1, 2, 3, 4, 5];
        List<int> list = [1, 2, 3, 4, 5];

        Answers.Run(array, list);
        Modes.Run(array, list);
        Raising.Run(array, list);
        Statics.Run(array, list);
        Generics.Run(array, list);
        Generics.Run<string>(["a", "b", "c"], ["a", "b", "c"]);
    }
}
