using System;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace LinqLite.Build;

// The strong-name signature of an image as the compiler makes it: SHA-1 over the headers without their padding and
// the sections without the signature, signed with PKCS#1 v1.5 and stored little-endian.
internal static class StrongName
{
    private const int ChecksumInOptionalHeader = 64;

    private const int SectionHeader = 40;

    // Whether the image holds a signature that a change of its bytes would break; a public-signed one holds zeros.
    public static bool IsSigned(byte[] image)
    {
        var (start, length) = Signature(image, out _);
        return image.Skip(start).Take(length).Any(value => value != 0);
    }

    public static byte[] Hash(byte[] image)
    {
        var (start, length) = Signature(image, out var headers);
        var optional = headers.PEHeaderStartOffset;
        var covered = optional + headers.CoffHeader.SizeOfOptionalHeader
            + (headers.CoffHeader.NumberOfSections * SectionHeader);
        var first = headers.PEHeader!.SizeOfHeaders;
        using var content = new MemoryStream();
        content.Write(image, 0, covered);
        content.Position = optional + ChecksumInOptionalHeader;
        content.Write(new byte[4], 0, 4);
        content.Position = covered;
        content.Write(image, first, start - first);
        content.Write(image, start + length, image.Length - start - length);
        using var sha = SHA1.Create();
        return sha.ComputeHash(content.ToArray());
    }

    // Writes the signature of the patched image, and the PE checksum where the compiler had written one. False, with
    // nothing written, for a key that did not make the compiler's signature: it would change who signed the assembly.
    public static bool Sign(byte[] compiled, byte[] image, RSAParameters key)
    {
        using var rsa = RSA.Create();
        rsa.ImportParameters(key);
        var (at, size) = Signature(compiled, out _);
        var made = compiled.Skip(at).Take(size).Reverse().ToArray();
        if (!rsa.VerifyHash(Hash(compiled), made, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1))
        {
            return false;
        }

        var (start, _) = Signature(image, out var headers);
        var signature = rsa.SignHash(Hash(image), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
        Array.Reverse(signature);
        signature.CopyTo(image, start);
        var checksum = headers.PEHeaderStartOffset + ChecksumInOptionalHeader;
        if (headers.PEHeader!.CheckSum != 0)
        {
            var value = Checksum(image, checksum);
            for (var index = 0; index < 4; index++)
            {
                image[checksum + index] = unchecked((byte)(value >> (8 * index)));
            }
        }

        return true;
    }

    private static (int Start, int Length) Signature(byte[] image, out PEHeaders headers)
    {
        headers = new PEHeaders(new MemoryStream(image, false));
        var directory = headers.CorHeader!.StrongNameSignatureDirectory;
        return headers.TryGetDirectoryOffset(directory, out var offset) ? (offset, directory.Size) : (0, 0);
    }

    private static uint Checksum(byte[] image, int field)
    {
        var sum = 0U;
        for (var at = 0; at < image.Length; at += 2)
        {
            var word = at >= field && at < field + 4 ? 0 : image[at] | (at + 1 < image.Length ? image[at + 1] << 8 : 0);
            sum += (uint)word;
            sum = (sum & 0xFFFF) + (sum >> 16);
        }

        return (sum & 0xFFFF) + (sum >> 16) + (uint)image.Length;
    }
}
