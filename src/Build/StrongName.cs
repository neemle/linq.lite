using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// Whether an image holds a strong-name signature, which a change of its bytes would break.
internal static class StrongName
{
    public static bool IsSigned(byte[] image)
    {
        var headers = new PEHeaders(new MemoryStream(image, false));
        var directory = headers.CorHeader!.StrongNameSignatureDirectory;
        return headers.TryGetDirectoryOffset(directory, out var start)
            && image.Skip(start).Take(directory.Size).Any(value => value != 0);
    }
}
