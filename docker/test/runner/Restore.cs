using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace LinqRunner;

// The package restore path (LINQ-16). Stage containers stay `--network none`: the packages a stage needs are the ones the committed packages.lock.json files list, and the runner (a host process, never project
// code) puts exactly those .nupkg files into a per-run directory that the stage mounts read-only at /feed. The lockfile is read here as DATA: nothing in this file runs MSBuild or NuGet over repository files.
//   1. Plan: every packages.lock.json of the working tree is read, each entry checked against strict patterns (id, version, content hash); the entries of Project type are skipped.
//   2. Fetch: only the .nupkg files of that set, from one constant https host, no redirects, size and time bounds, into a directory that holds no repository file; any non-conforming answer fails closed.
//   3. Licence: the nuspec of every fetched package must carry an SPDX expression that only names licences compatible with the project's MIT licence.
// The integrity check proper is NuGet's own: the stage restores in locked mode against /feed, and NuGet compares the content hash of each package with the lockfile (NU1403). The SHA-512 of the .nupkg file is
// NOT that hash, so the runner does not claim to verify it.
internal static class Restore
{
    // The one feed host. The self-check passes a loopback address to Fetch; the runner itself has no option, variable or file that changes it.
    internal const string FeedBase = "https://api.nuget.org/v3-flatcontainer/";

    internal const int MaxLockFileBytes = 1 << 20;
    internal const int MaxPackages = 256;
    internal const long MaxPackageBytes = 128L << 20;
    internal const long MaxTotalBytes = 512L << 20;
    internal const int MaxNuspecBytes = 1 << 20;
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(120);

    // The licences that are compatible with the project's MIT licence and accepted without a decision of the user (MIT, Apache-2.0, BSD-style). A change of this set is a reviewed code change.
    internal static readonly string[] AcceptedLicences = ["MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause"];

    internal sealed record Package(string Id, string Version, string ContentHash)
    {
        // The flat directory feed names a package <id>.<version>.nupkg (the id as the lockfile spells it, the normalized version).
        internal string FileName => $"{Id}.{Version.ToLowerInvariant()}.nupkg";
        internal string Url(string baseUrl) => $"{baseUrl}{Id.ToLowerInvariant()}/{Version.ToLowerInvariant()}/{Id.ToLowerInvariant()}.{Version.ToLowerInvariant()}.nupkg";
    }

    private static readonly Regex IdPattern = new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,99}\z", RegexOptions.Compiled);
    private static readonly Regex VersionPattern = new(@"^[0-9]{1,9}(\.[0-9]{1,9}){1,3}(-[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?(\+[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?\z", RegexOptions.Compiled);
    // A SHA-512 value in base64: 64 bytes are 86 characters and "==".
    private static readonly Regex HashPattern = new(@"^[A-Za-z0-9+/]{86}==\z", RegexOptions.Compiled);

    // The lockfiles of a working tree, as relative paths with '/': the same tree the stage copies (no bin or obj directory anywhere, no .git, .claude or artifacts at the root). A link is not followed
    // and is reported (a lockfile that is a link is refused).
    internal static List<string> Discover(string root)
    {
        var found = new List<string>();
        void Walk(DirectoryInfo directory, string relative)
        {
            foreach (var entry in directory.EnumerateFileSystemInfos())
            {
                if (entry.Name is "bin" or "obj") continue;
                if (relative.Length == 0 && entry.Name is ".git" or ".claude" or "artifacts") continue;
                var path = relative.Length == 0 ? entry.Name : relative + "/" + entry.Name;
                if (entry.Name == "packages.lock.json") { found.Add(path); continue; }
                if (entry is DirectoryInfo child && child.LinkTarget == null) Walk(child, path);
            }
        }
        Walk(new DirectoryInfo(root), string.Empty);
        found.Sort(StringComparer.Ordinal);
        return found;
    }

    // The packages of one lockfile text, or the reasons it is refused. An entry of type Project is skipped; any other type than Direct, Transitive and CentralTransitive is refused.
    internal static (List<Package> Packages, List<string> Errors) Read(string path, byte[] bytes)
    {
        var packages = new List<Package>();
        var errors = new List<string>();
        path = Plain(path);
        if (bytes.Length > MaxLockFileBytes) return (packages, [$"{path}: larger than {MaxLockFileBytes} bytes"]);
        try
        {
            using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
            var rootElement = json.RootElement;
            if (rootElement.ValueKind != JsonValueKind.Object || !rootElement.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number is not (1 or 2))
                return (packages, [$"{path}: not a lock file of version 1 or 2"]);
            if (!rootElement.TryGetProperty("dependencies", out var targets) || targets.ValueKind != JsonValueKind.Object) return (packages, [$"{path}: no dependencies object"]);
            foreach (var target in targets.EnumerateObject())
            {
                if (target.Value.ValueKind != JsonValueKind.Object) { errors.Add($"{path}: target {Clip(target.Name)} is not an object"); continue; }
                foreach (var entry in target.Value.EnumerateObject())
                {
                    var id = entry.Name;
                    if (entry.Value.ValueKind != JsonValueKind.Object || !entry.Value.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String) { errors.Add($"{path}: entry {Clip(id)} has no type"); continue; }
                    var kind = type.GetString();
                    if (kind == "Project") continue;
                    if (kind is not ("Direct" or "Transitive" or "CentralTransitive")) { errors.Add($"{path}: entry {Clip(id)} has the unknown type {Clip(kind ?? string.Empty)}"); continue; }
                    if (!IdPattern.IsMatch(id)) { errors.Add($"{path}: package id {Clip(id)} does not match the id pattern"); continue; }
                    var resolved = entry.Value.TryGetProperty("resolved", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString()! : string.Empty;
                    if (!VersionPattern.IsMatch(resolved)) { errors.Add($"{path}: {id}: resolved version {Clip(resolved)} does not match the version pattern"); continue; }
                    var hash = entry.Value.TryGetProperty("contentHash", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString()! : string.Empty;
                    if (!HashPattern.IsMatch(hash)) { errors.Add($"{path}: {id} {resolved}: contentHash is missing or not a SHA-512 value in base64"); continue; }
                    packages.Add(new Package(id, resolved, hash));
                }
            }
        }
        catch (JsonException) { return (packages, [$"{path}: not valid JSON (or nested deeper than 16 levels)"]); }
        return (packages, errors);
    }

    // The set of packages of all lockfiles of the tree, without duplicates. The same id and version with two different hashes is refused (one of the lockfiles was not written by NuGet).
    internal static (List<Package> Packages, List<string> Errors) Plan(string root)
    {
        var all = new Dictionary<string, Package>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        foreach (var found in Discover(root))
        {
            var full = Path.Combine(root, found);
            var path = Plain(found);
            var info = new FileInfo(full);
            if (info.LinkTarget != null) { errors.Add($"{path}: is a link"); continue; }
            if (info.Length > MaxLockFileBytes) { errors.Add($"{path}: larger than {MaxLockFileBytes} bytes"); continue; }
            var (packages, problems) = Read(path, File.ReadAllBytes(full));
            errors.AddRange(problems);
            foreach (var package in packages)
            {
                var key = package.Id + " " + package.Version;
                if (all.TryGetValue(key, out var existing) && existing.ContentHash != package.ContentHash) errors.Add($"{path}: {package.Id} {package.Version} has a content hash that differs from another lock file");
                else all[key] = package;
            }
        }
        if (all.Count > MaxPackages) errors.Add($"the lock files list {all.Count} packages (limit {MaxPackages})");
        return (all.Values.OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Version, StringComparer.OrdinalIgnoreCase).ToList(), errors);
    }

    // The result of the fetch: Message is the one `runner:` line that says why it failed; Unreachable separates "the host could not be reached" from "the host answered with something we refuse".
    internal sealed record FetchResult(bool Ok, string Message, bool Unreachable = false);

    // Downloads the .nupkg of every package from baseUrl into directory, which must exist and be empty. No redirect is followed, a status other than 200 is fatal, a package larger than the bound or a total larger than
    // its bound is fatal, and a request that takes longer than the timeout is fatal. Nothing but the .nupkg files is written.
    internal static FetchResult Fetch(IReadOnlyList<Package> packages, string baseUrl, string directory, TimeSpan? timeout = null, long? maxPackageBytes = null, long? maxTotalBytes = null)
    {
        var perPackage = maxPackageBytes ?? MaxPackageBytes;
        var total = maxTotalBytes ?? MaxTotalBytes;
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        using var client = new HttpClient(handler) { Timeout = timeout ?? RequestTimeout };
        long written = 0;
        foreach (var package in packages)
        {
            var target = Path.Combine(directory, package.FileName);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, package.Url(baseUrl));
                using var response = client.Send(request, HttpCompletionOption.ResponseHeadersRead);
                if ((int)response.StatusCode is >= 300 and < 400) return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: the feed answered with a redirect ({(int)response.StatusCode}), which is refused");
                if (response.StatusCode != HttpStatusCode.OK) return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: the feed answered {(int)response.StatusCode}");
                if (response.Content.Headers.ContentLength is { } declared && (declared > perPackage || written + declared > total)) return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: larger than the bound");
                using var source = response.Content.ReadAsStream();
                using var file = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
                var buffer = new byte[81920];
                long size = 0;
                int read;
                while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    size += read;
                    if (size > perPackage || written + size > total) return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: larger than the bound");
                    file.Write(buffer, 0, read);
                }
                if (size == 0) return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: empty answer");
                written += size;
            }
            catch (HttpRequestException e) { return new FetchResult(false, $"runner: package feed unreachable: {package.Id} {package.Version}: {e.GetType().Name}", Unreachable: true); }
            catch (TaskCanceledException) { return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: no answer within {(timeout ?? RequestTimeout).TotalSeconds:0} seconds"); }
            catch (IOException e) { return new FetchResult(false, $"runner: package fetch failed: {package.Id} {package.Version}: {e.GetType().Name}"); }
        }
        return new FetchResult(true, $"{packages.Count} packages, {written} bytes");
    }

    // ---- licence ---------------------------------------------------------------------------------------------------------------------------

    // The SPDX expression of the nuspec inside a .nupkg, or the reason there is none that can be trusted (a licence file, a licenseUrl alone, no licence element, a nuspec that is missing or too large).
    internal static (string? Expression, string? Error) LicenceOf(string nupkgPath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(nupkgPath);
            var entries = archive.Entries.Where(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase) && !e.FullName.Contains('/')).ToList();
            if (entries.Count != 1) return (null, "no single .nuspec at the root of the package");
            if (entries[0].Length > MaxNuspecBytes) return (null, "the .nuspec is larger than the bound");
            using var stream = entries[0].Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxNuspecBytes });
            var document = XDocument.Load(reader);
            var license = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "license" && e.Parent?.Name.LocalName == "metadata");
            if (license == null) return (null, "no license element (a licenseUrl alone is not accepted)");
            if (!string.Equals((string?)license.Attribute("type"), "expression", StringComparison.Ordinal)) return (null, $"the license element is of type {Clip((string?)license.Attribute("type") ?? "none")}, not an SPDX expression");
            return (license.Value.Trim(), null);
        }
        catch (Exception e) when (e is InvalidDataException or XmlException or IOException) { return (null, "the package is not a readable zip with a readable .nuspec"); }
    }

    // SPDX expression, accepted when every licence it requires is in the accepted set: OR is satisfied by any operand, AND needs all operands. WITH, a trailing '+', an unknown identifier and a malformed expression are refused.
    internal static bool Accepts(string expression, out string reason)
    {
        var why = string.Empty;
        var broken = false;
        var tokens = Regex.Matches(expression, @"\(|\)|[A-Za-z0-9.+-]+|\S").Select(m => m.Value).ToList();
        var position = 0;
        bool Or()
        {
            var value = And();
            while (position < tokens.Count && tokens[position].Equals("OR", StringComparison.OrdinalIgnoreCase)) { position++; var next = And(); value |= next; }
            return value;
        }
        bool And()
        {
            var value = Term();
            while (position < tokens.Count && tokens[position].Equals("AND", StringComparison.OrdinalIgnoreCase)) { position++; var next = Term(); value &= next; }
            return value;
        }
        bool Term()
        {
            if (position >= tokens.Count) { why = "the expression ends early"; broken = true; return false; }
            var token = tokens[position++];
            if (token == "(")
            {
                var inner = Or();
                if (position < tokens.Count && tokens[position] == ")") position++; else { broken = true; if (why.Length == 0) why = "a parenthesis is not closed"; }
                return inner;
            }
            if (token.Equals("WITH", StringComparison.OrdinalIgnoreCase)) { broken = true; if (why.Length == 0) why = "WITH is not accepted"; return false; }
            if (token.EndsWith('+')) { if (why.Length == 0) why = $"{token} is not accepted"; return false; }
            if (token is ")" || token.Equals("AND", StringComparison.OrdinalIgnoreCase) || token.Equals("OR", StringComparison.OrdinalIgnoreCase) || !Regex.IsMatch(token, "^[A-Za-z0-9.-]+$")) { broken = true; if (why.Length == 0) why = $"the expression is malformed at {Clip(token)}"; return false; }
            if (AcceptedLicences.Contains(token, StringComparer.OrdinalIgnoreCase)) return true;
            if (why.Length == 0) why = $"{token} is not an accepted licence";
            return false;
        }
        var accepted = Or();
        if (position != tokens.Count) { if (why.Length == 0) why = $"the expression is malformed at {Clip(tokens[position])}"; reason = why; return false; }
        if (broken) { reason = why; return false; }
        reason = accepted ? string.Empty : why;
        return accepted;
    }

    // Every fetched package against the accepted set: one line per refusal, naming the id and version (a policy change is a decision of the user and a reviewed change of AcceptedLicences).
    internal static List<string> CheckLicences(IReadOnlyList<Package> packages, string directory)
    {
        var problems = new List<string>();
        foreach (var package in packages)
        {
            var (expression, error) = LicenceOf(Path.Combine(directory, package.FileName));
            if (expression == null) problems.Add($"runner: licence refused: {package.Id} {package.Version}: {error}");
            else if (!Accepts(expression, out var reason)) problems.Add($"runner: licence refused: {package.Id} {package.Version}: {Clip(expression)}: {reason}; a licence outside MIT, Apache-2.0 and BSD is a decision of the user");
        }
        return problems;
    }

    internal static string Plain(string value) =>
        string.Concat(value.Where(c => !char.IsControl(c) && c is not ('\u2028' or '\u2029')));

    private static string Clip(string value)
    {
        var plain = Plain(value);
        return plain.Length <= 64 ? plain : plain[..64] + "...";
    }
}
