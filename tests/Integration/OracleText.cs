using System.Text;
using LinqLite.Oracle;
using Microsoft.Win32.SafeHandles;

namespace LinqLite.Integration.Tests;

// The text of an oracle program in pieces that end at a line end: no string can hold the program of the whole corpus.
internal static class OracleText
{
    private const int BlockSize = 1 << 22;

    // The text stays in its file, a reading holds one block of it; the open handle keeps it past the file's name.
    // A missing file throws, so that a text which was never written does not pass for an empty one.
    public static IEnumerable<string> Read(string path, int blockSize = BlockSize) =>
        Blocks(File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Delete), blockSize);

    public static IEnumerable<string> Held(IEnumerable<string> pieces)
    {
        var path = Path.GetTempFileName();
        Cli.Save(path, pieces);
        var held = Read(path);
        File.Delete(path);
        return held;
    }

    // What string.Split by a marker without a line end gives over the whole text.
    public static IEnumerable<string> Split(IEnumerable<string> text, string marker)
    {
        var part = new StringBuilder();
        foreach (var chunk in text)
        {
            var pieces = chunk.Split(marker);
            part.Append(pieces[0]);
            foreach (var piece in pieces.Skip(1))
            {
                yield return part.ToString();
                part.Clear().Append(piece);
            }
        }

        yield return part.ToString();
    }

    private static IEnumerable<string> Blocks(SafeFileHandle file, int blockSize)
    {
        var buffer = new byte[blockSize];
        var held = 0;
        var at = 0L;
        int read;
        while ((read = Fill(file, buffer.AsSpan(held), at)) > 0)
        {
            at += read;
            held += read;
            var end = Array.LastIndexOf(buffer, (byte)'\n', held - 1) + 1;
            if (end == 0 && held == buffer.Length)
            {
                throw new InvalidDataException("A line is longer than a block of the text");
            }

            if (end > 0)
            {
                yield return Encoding.UTF8.GetString(buffer, 0, end);
                buffer.AsSpan(end, held - end).CopyTo(buffer);
                held -= end;
            }
        }

        if (held > 0)
        {
            yield return Encoding.UTF8.GetString(buffer, 0, held);
        }
    }

    private static int Fill(SafeFileHandle file, Span<byte> into, long at)
    {
        var total = 0;
        int step;
        while (total < into.Length && (step = RandomAccess.Read(file, into[total..], at + total)) > 0)
        {
            total += step;
        }

        return total;
    }
}
