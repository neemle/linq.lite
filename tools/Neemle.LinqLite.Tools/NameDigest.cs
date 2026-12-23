using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class NameDigest
{
    private const int Bytes = 32;

    private static readonly BigInteger Modulus = BigInteger.One << (Bytes * 8);

    public static string Of(IEnumerable<string> names)
    {
        var total = BigInteger.Zero;
        foreach (var name in names)
        {
            total += Number(SHA256.HashData(Encoding.UTF8.GetBytes(name)));
        }

        return Hex(total);
    }

    public static string Sum(IEnumerable<string> digests)
    {
        var total = BigInteger.Zero;
        foreach (var digest in digests)
        {
            total += Number(Convert.FromHexString(digest));
        }

        return Hex(total);
    }

    public static bool IsValid(string? digest)
    {
        return digest is { Length: Bytes * 2 } && Array.TrueForAll(digest.ToCharArray(), char.IsAsciiHexDigit);
    }

    private static BigInteger Number(byte[] bytes)
    {
        return new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
    }

    private static string Hex(BigInteger total)
    {
        var bytes = (total % Modulus).ToByteArray(isUnsigned: true, isBigEndian: true);
        return Convert.ToHexString(bytes).PadLeft(Bytes * 2, '0');
    }
}
