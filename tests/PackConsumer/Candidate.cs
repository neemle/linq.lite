// The one nupkg every case consumes: in a feed of its own, restored into a package folder that starts empty.
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;
using LinqLite.Integration.Tests;
using LinqLite.PackConsumer.Tests;
using Xunit;

[assembly: AssemblyFixture(typeof(Candidate))]

namespace LinqLite.PackConsumer.Tests;

public sealed class Candidate : IDisposable
{
    // A nupkg file, or a folder that holds one; unset, the run packs src/Package once itself.
    public const string Variable = "LINQLITE_CANDIDATE";

    private const string Recorded = ".sha256";

    private readonly string directory = Directory.CreateTempSubdirectory("linqlite-candidate-").FullName;

    public Candidate()
        : this(Environment.GetEnvironmentVariable(Variable))
    {
    }

    internal Candidate(string? path)
    {
        try
        {
            if (string.IsNullOrEmpty(path))
            {
                using var packed = new PackedPackage();
                Take(packed.FileName);
            }
            else
            {
                Take(Chosen(Path.GetFullPath(path)));
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public string FileName { get; private set; } = string.Empty;

    public string Id { get; private set; } = string.Empty;

    public string Version { get; private set; } = string.Empty;

    public string Sha256 { get; private set; } = string.Empty;

    // The dll names the package carries for the compiler; none of them may reach a consumer's output.
    public IReadOnlyList<string> BuildAssemblies { get; private set; } = [];

    public string Feed => Path.Join(directory, "feed");

    public string Packages => Path.Join(directory, "packages");

    public string RestoredFile => Path.Join(Packages, Id.ToLowerInvariant(), Version.ToLowerInvariant(),
        (Id + "." + Version + ".nupkg").ToLowerInvariant());

    public static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    // The path comes from the environment, so only the repository and the temporary folder are read. Each check is an
    // if over the variable that is read after it, the form that code scanning recognises.
    private static string Chosen(string full)
    {
        if (!Allowed(full))
        {
            throw Refused(full);
        }

        var source = Directory.Exists(full) ? Directory.EnumerateFiles(full, "*.nupkg").Single() : full;
        if (!Allowed(source))
        {
            throw Refused(source);
        }

        var record = source + Recorded;
        if (!Allowed(record))
        {
            throw Refused(record);
        }

        return source;
    }

    private static bool Allowed(string full)
    {
        var real = Real(full);
        return new[] { RepoRoot.Find(), Path.GetTempPath() }.Any(root => Inside(Real(root), real));
    }

    private static InvalidOperationException Refused(string full) =>
        new(Variable + " must name a path in the repository or the temporary folder, not " + full);

    private static bool Inside(string root, string full)
    {
        var relative = Path.GetRelativePath(root, full);
        return !Path.IsPathRooted(relative) && relative.Split(Path.DirectorySeparatorChar)[0] != "..";
    }

    private static string Real(string path)
    {
        var real = Path.GetPathRoot(path)!;
        var rest = new Stack<string>(Parts(path).Reverse());
        var links = 0;
        while (rest.TryPop(out var part))
        {
            var next = part == ".." ? Path.GetDirectoryName(real) ?? real : Path.Join(real, part);
            var target = new FileInfo(next).LinkTarget;
            if (target is null)
            {
                real = next;
                continue;
            }

            if (++links > 40)
            {
                throw new InvalidOperationException(Variable + " leads through too many links: " + path);
            }

            real = Path.IsPathRooted(target) ? Path.GetPathRoot(target)! : real;
            foreach (var step in Parts(target).Reverse())
            {
                rest.Push(step);
            }
        }

        return real;
    }

    private static IEnumerable<string> Parts(string path) =>
        path[Path.GetPathRoot(path)!.Length..]
            .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part != ".");

    private void Take(string source)
    {
        Directory.CreateDirectory(Feed);
        FileName = Path.Join(Feed, Path.GetFileName(source));
        File.Copy(source, FileName);
        Sha256 = Hash(FileName);
        CheckRecordedHash(source + Recorded);
        Read();
        Console.WriteLine("candidate: id " + Id + ", version " + Version + ", SHA-256 " + Sha256 + ", file " + source);
    }

    private void CheckRecordedHash(string record)
    {
        if (!File.Exists(record))
        {
            return;
        }

        var recorded = File.ReadAllText(record).Split(' ')[0].Trim();
        if (!string.Equals(recorded, Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                record + " records " + recorded + " but the candidate beside it has " + Sha256);
        }
    }

    private void Read()
    {
        using var archive = ZipFile.OpenRead(FileName);
        using var nuspec = archive.Entries
            .Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)
                && !entry.FullName.Contains('/'))
            .Open();
        var metadata = XDocument.Load(nuspec).Root!.Elements().Single(element => element.Name.LocalName == "metadata");
        Id = metadata.Elements().Single(element => element.Name.LocalName == "id").Value;
        Version = metadata.Elements().Single(element => element.Name.LocalName == "version").Value;
        BuildAssemblies = archive.Entries
            .Where(entry => (entry.FullName.StartsWith("analyzers/", StringComparison.Ordinal)
                    || entry.FullName.StartsWith("tasks/", StringComparison.Ordinal))
                && entry.Name.EndsWith(".dll", StringComparison.Ordinal))
            .Select(entry => entry.Name)
            .ToList();
    }
}
