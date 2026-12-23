using System;
using System.IO;
using System.Security.Cryptography;

namespace Neemle.LinqLite.Tools;

internal static class ArtifactDigest
{
    public static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public static ArtifactFile Describe(string root, string relative)
    {
        var path = Path.Join(root, relative);
        return new ArtifactFile(relative, new FileInfo(path).Length, Sha256(path));
    }
}
