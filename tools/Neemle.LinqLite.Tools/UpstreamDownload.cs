using System;
using System.IO;
using System.Net.Http;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamDownload(HttpClient http, string baseUrl, TimeSpan pause, string[]? files = null)
{
    private const string Folder = "src/libraries/System.Linq/src/System/Linq";

    private static readonly string[] Files =
    [
        "Where.cs", "Where.SpeedOpt.cs", "Where.SizeOpt.cs", "Select.cs", "Select.SpeedOpt.cs",
        "Select.SizeOpt.cs", "Iterator.cs", "Iterator.SpeedOpt.cs", "AppendPrepend.cs", "AppendPrepend.SpeedOpt.cs",
        "Concat.cs", "Concat.SpeedOpt.cs",
    ];

    public void Fetch(string[] branches, string directory)
    {
        foreach (var branch in branches)
        {
            var target = Path.Join(directory, branch.Replace('/', '_'));
            Directory.CreateDirectory(target);
            foreach (var file in files ?? Files)
            {
                var url = $"{baseUrl}/{branch}/{Folder}/{file}";
                File.WriteAllBytes(Path.Join(target, file), Download(url));
            }
        }
    }

    private byte[] Download(string url)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return http.GetByteArrayAsync(url).GetAwaiter().GetResult();
            }
            catch (Exception failure) when (IsFetchFailure(failure))
            {
                if (attempt == 2)
                {
                    throw new HttpRequestException($"cannot fetch {url}: {failure.Message}", failure);
                }

                Thread.Sleep(pause);
            }
        }
    }

    private static bool IsFetchFailure(Exception failure)
    {
        return failure is HttpRequestException or OperationCanceledException or InvalidOperationException
            or UriFormatException;
    }
}
