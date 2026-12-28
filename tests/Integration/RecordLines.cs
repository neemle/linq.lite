// The records of a run, kept in a file: as strings they take more memory than a CI runner has.
using System.Buffers;
using System.Collections;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace LinqLite.Integration.Tests;

internal sealed class RecordLines : IReadOnlyList<string>, IDisposable
{
    // A character that UTF-8 cannot hold stops the run, it is not replaced.
    private static readonly UTF8Encoding Exact = new(false, true);

    private readonly SafeFileHandle file = File.OpenHandle(Path.Join(Path.GetTempPath(), Path.GetRandomFileName()),
        FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, FileOptions.DeleteOnClose);

    // Where each record starts, and at the end where the next one will.
    private readonly List<long> starts = [0];

    public int Count => starts.Count - 1;

    public string this[int index]
    {
        get
        {
            var length = checked((int)(starts[index + 1] - starts[index]));
            var bytes = ArrayPool<byte>.Shared.Rent(length);
            try
            {
                var read = 0;
                while (read < length)
                {
                    var step = RandomAccess.Read(file, bytes.AsSpan(read, length - read), starts[index] + read);
                    read += step > 0 ? step : throw new EndOfStreamException("The record file ends early.");
                }

                return Exact.GetString(bytes, 0, length);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(bytes);
            }
        }
    }

    // What string.Split by the line end without empty entries gives, one record at a time.
    public void Add(string output)
    {
        foreach (var range in output.AsSpan().Split(Environment.NewLine.AsSpan()))
        {
            var line = output.AsSpan()[range];
            if (!line.IsEmpty)
            {
                Append(line);
            }
        }
    }

    public IEnumerator<string> GetEnumerator()
    {
        for (var index = 0; index < Count; index++)
        {
            yield return this[index];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Dispose() => file.Dispose();

    private void Append(ReadOnlySpan<char> line)
    {
        var bytes = ArrayPool<byte>.Shared.Rent(Exact.GetMaxByteCount(line.Length));
        var length = Exact.GetBytes(line, bytes);
        RandomAccess.Write(file, bytes.AsSpan(0, length), starts[^1]);
        starts.Add(starts[^1] + length);
        ArrayPool<byte>.Shared.Return(bytes);
    }
}
