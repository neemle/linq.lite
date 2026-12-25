using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace LinqLite.Build;

// The key file a source names by [assembly: AssemblyKeyFile], which no property of the project shows.
internal static class KeyFileAttribute
{
    private const int Prolog = 1;

    // Empty when the image has no such attribute or no file of that path lies under one of the folders.
    public static string Find(byte[] image, params string[] folders)
    {
        var named = Named(image);
        return named.Length == 0
            ? string.Empty
            : folders.Select(folder => Path.Combine(folder, named)).FirstOrDefault(File.Exists) ?? string.Empty;
    }

    private static string Named(byte[] image)
    {
        using var file = new PEReader(new MemoryStream(image, false));
        var reader = file.GetMetadataReader();
        foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (IsKeyFile(reader, attribute.Constructor))
            {
                var blob = reader.GetBlobReader(attribute.Value);
                return blob.ReadUInt16() == Prolog ? blob.ReadSerializedString() ?? string.Empty : string.Empty;
            }
        }

        return string.Empty;
    }

    private static bool IsKeyFile(MetadataReader reader, EntityHandle constructor)
    {
        if (constructor.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var parent = reader.GetMemberReference((MemberReferenceHandle)constructor).Parent;
        if (parent.Kind != HandleKind.TypeReference)
        {
            return false;
        }

        var type = reader.GetTypeReference((TypeReferenceHandle)parent);
        return reader.GetString(type.Name) == "AssemblyKeyFileAttribute"
            && reader.GetString(type.Namespace) == "System.Reflection";
    }
}
