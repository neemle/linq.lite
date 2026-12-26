using System;
using System.Linq;
using System.Security.Cryptography;

namespace LinqLite.Build;

// The private key of a .snk file: a CryptoAPI PRIVATEKEYBLOB, every number little-endian.
internal static class SnkKey
{
    private const byte PrivateKeyBlob = 7;

    private const int Magic = 0x32415352;

    private const int Header = 20;

    public static RSAParameters? Read(byte[] file)
    {
        if (file.Length < Header || file[0] != PrivateKeyBlob || MethodCode.Int32(file, 8) != Magic)
        {
            return null;
        }

        var whole = MethodCode.Int32(file, 12) / 8;
        var half = whole / 2;
        if (whole <= 0 || file.Length < Header + (2 * whole) + (5 * half))
        {
            return null;
        }

        var at = Header;
        byte[] Next(int length)
        {
            var number = file.Skip(at).Take(length).Reverse().ToArray();
            at += length;
            return number;
        }

        var exponent = BitConverter.GetBytes(MethodCode.Int32(file, 16));
        var modulus = Next(whole);
        var (p, q, dp, dq, inverse) = (Next(half), Next(half), Next(half), Next(half), Next(half));
        return new RSAParameters
        {
            Exponent = [.. Enumerable.Reverse(exponent).SkipWhile(part => part == 0)],
            Modulus = modulus,
            P = p,
            Q = q,
            DP = dp,
            DQ = dq,
            InverseQ = inverse,
            D = Next(whole),
        };
    }
}
