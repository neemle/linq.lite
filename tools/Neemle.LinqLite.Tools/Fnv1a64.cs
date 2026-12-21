using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class Fnv1a64
{
    private const ulong OffsetBasis = 0xcbf29ce484222325UL;
    private const ulong Prime = 0x100000001b3UL;

    public static ulong Hash(string text)
    {
        var hash = OffsetBasis;
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            hash ^= value;
            hash *= Prime;
        }

        return hash;
    }

    public static int Bucket(string text, int count)
    {
        return (int)(Hash(text) % (ulong)count);
    }
}
