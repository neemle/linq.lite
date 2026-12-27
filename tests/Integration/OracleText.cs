using System.Text;

namespace LinqLite.Integration.Tests;

// The text of an oracle program in pieces that end at a line end: no string can hold the program of the whole corpus.
internal static class OracleText
{
    private const int BlockSize = 1 << 22;

    // The file is kept as its bytes, which take half the memory of its characters, and decoded at each reading.
    public static IEnumerable<string> Read(string path, int blockSize = BlockSize) =>
        Decoded(File.Exists(path) ? Blocks(path, blockSize) : []);

    public static IEnumerable<string> Held(IEnumerable<string> pieces) =>
        Decoded(pieces.Select(Encoding.UTF8.GetBytes).ToList());

    private static IEnumerable<string> Decoded(List<byte[]> blocks) =>
        blocks.Select(block => Encoding.UTF8.GetString(block));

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

    private static List<byte[]> Blocks(string path, int blockSize)
    {
        var blocks = new List<byte[]>();
        var buffer = new byte[blockSize];
        var held = 0;
        using var file = File.OpenRead(path);
        int read;
        while ((read = file.ReadAtLeast(buffer.AsSpan(held), buffer.Length - held, false)) > 0)
        {
            held += read;
            var end = Array.LastIndexOf(buffer, (byte)'\n', held - 1) + 1;
            if (end == 0 && held == buffer.Length)
            {
                throw new InvalidDataException("A line is longer than a block of " + path);
            }

            if (end > 0)
            {
                blocks.Add(buffer[..end]);
                buffer.AsSpan(end, held - end).CopyTo(buffer);
                held -= end;
            }
        }

        if (held > 0)
        {
            blocks.Add(buffer[..held]);
        }

        return blocks;
    }
}
