using System.Collections;

internal static class Program
{
    private static int Main(string[] args)
    {
        // The element type is only known at run time: the compiler cannot prepare List<T> for it ahead of time.
        var elementType = args.Length == 0 ? typeof(int) : typeof(string);
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
        Console.WriteLine(list.Count);
        return 0;
    }
}
