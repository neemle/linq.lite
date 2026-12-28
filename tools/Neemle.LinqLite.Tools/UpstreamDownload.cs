using System;
using System.IO;
using System.Linq;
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
        Refuse(branches);
        foreach (var branch in branches)
        {
            var target = Path.Join(directory, LocalName(branch));
            Directory.CreateDirectory(target);
            foreach (var file in files ?? Files)
            {
                var url = $"{baseUrl}/{branch}/{Folder}/{file}";
                File.WriteAllBytes(Path.Join(target, file), Download(url));
            }
        }
    }

    // Both names go into the address and into a path under the target, so neither may lead out or share a folder.
    private void Refuse(string[] branches)
    {
        var refused = (files ?? Files).FirstOrDefault(file => !IsSourceName(file))
            ?? branches.FirstOrDefault(branch => !IsBranchName(branch))
            ?? branches.Distinct().GroupBy(LocalName, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(shared => shared.Count() > 1)?.Last();
        if (refused is not null)
        {
            throw new InvalidDataException($"not a plain name, nothing is fetched: {refused}");
        }
    }

    private static bool IsSourceName(string file) =>
        file.EndsWith(".cs", StringComparison.Ordinal) && IsPlain(file) && file.AsSpan().IndexOfAny('/', ':') < 0;

    private static bool IsBranchName(string branch) =>
        IsPlain(branch) && !branch.Split('/').Any(part => part is "" or "." or "..");

    // A backslash is a separator on Windows; the other three change what an address means.
    private static bool IsPlain(string name) => name.AsSpan().IndexOfAny("\\?#%") < 0;

    private static string LocalName(string branch) => branch.Replace('/', '_');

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
