#:property PublishAot=false
#:property NuGetAudit=false
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// Offline NativeAOT proof (LINQ-24), run in the AOT toolchain image with the source mounted read-only. Port of the former shell proof script:
// every external program is started with an argument list; the restore uses only the baked flat feed because the container has no network.
Console.WriteLine("RUNNER-STAGE-START");
foreach (var line in File.ReadLines("/proc/self/mountinfo"))
{
    var fields = line.Split(' ');
    if (fields.Length >= 6 && (fields[4] == "/source" || fields[4].StartsWith("/source/", StringComparison.Ordinal)) && !fields[5].Split(',').Contains("ro")) { Console.Error.WriteLine("runner: writable mount under /source: " + fields[4]); return 1; }
}
static void CopyTree(string source, string destination)
{
    Directory.CreateDirectory(destination);
    foreach (var entry in new DirectoryInfo(source).EnumerateFileSystemInfos())
    {
        if (entry.Name is "bin" or "obj") continue;
        if (entry.FullName == source.TrimEnd('/') + "/" + entry.Name && entry.Name is ".git" or ".claude" or "artifacts") continue;
        var target = Path.Combine(destination, entry.Name);
        if (entry.LinkTarget is { } link) File.CreateSymbolicLink(target, link);
        else if (entry is DirectoryInfo directory) CopyTree(directory.FullName, target);
        else { File.Copy(entry.FullName, target, true); File.SetUnixFileMode(target, File.GetUnixFileMode(entry.FullName)); }
    }
}
try { CopyTree("/source", "/work"); } catch (Exception) { Console.Error.WriteLine("source archive failed"); return 1; }
var rid = RuntimeInformation.OSArchitecture switch { Architecture.Arm64 => "linux-arm64", Architecture.X64 => "linux-x64", _ => "" };
if (rid == "") { Console.Error.WriteLine("unsupported architecture"); return 1; }
Console.WriteLine("RID: " + rid);

(int Code, string Output) Run(string file, params string[] arguments)
{
    var start = new ProcessStartInfo(file) { UseShellExecute = false, WorkingDirectory = "/work", RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var stderr = process.StandardError.ReadToEndAsync();
    var stdout = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return (process.ExitCode, stdout + stderr.Result);
}
int Show(string file, params string[] arguments) { var (code, output) = Run(file, arguments); Console.Write(output); return code; }
int Fail(string message) { Console.Error.WriteLine(message); return 1; }

Show("dotnet", "--info");
Show("clang", "--version");
Show("dpkg-query", "-W", "clang", "zlib1g-dev");
Console.WriteLine("Cached AOT packages:");
foreach (var file in Directory.EnumerateFiles("/opt/aot-feed").Where(f => f.Contains("ilcompiler", StringComparison.Ordinal) || f.Contains("illink", StringComparison.Ordinal))) Console.WriteLine(file);
if (Show("dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj", "-c", "Release", "--source", "/opt/aot-feed", "-p:NuGetAudit=false") != 0) return 1;
if (Show("dotnet", "build", "tests/ConsumerSampleBaseline/ConsumerSampleBaseline.csproj", "-c", "Release", "--source", "/opt/aot-feed", "-p:NuGetAudit=false") != 0) return 1;
var baseline = Run("dotnet", "tests/ConsumerSampleBaseline/bin/Release/net10.0/ConsumerSampleBaseline.dll");
if (baseline.Code != 0) return Fail("baseline failed");

(int Code, string Log) Publish(string project)
{
    var (code, log) = Run("dotnet", "publish", project, "-c", "Release", "-r", rid, "--source", "/opt/aot-feed", "-p:NuGetAudit=false", "-p:PublishAot=true", "-p:LinqLiteAotAnalyzers=true", "-p:TreatWarningsAsErrors=true", "-p:LinqLiteMode=Soft", "-p:LinqLiteUseExistingHost=true");
    Console.Write(log);
    Console.WriteLine("publish exit: " + code);
    return (code, log);
}
var diagnostic = new Regex(@"(warning|error)\s+(IL[23][0-9]{3}|NETSDK[0-9]+)", RegexOptions.IgnoreCase);
var consumer = Publish("tests/ConsumerSample/ConsumerSample.csproj");
if (consumer.Code != 0 || diagnostic.IsMatch(consumer.Log)) return Fail("AOT/trim/SDK diagnostic found or publish failed");
var binary = $"/work/tests/ConsumerSample/bin/Release/net10.0/{rid}/publish/ConsumerSample";
if (!File.Exists(binary)) return Fail("native binary missing");
var native = Run(binary);
Console.WriteLine("Native output:");
Console.Write(native.Output);
if (native.Code != 0 || native.Output != baseline.Output) return Fail("native output differs from the managed baseline");
Console.WriteLine("Native size (bytes): " + new FileInfo(binary).Length);
var ldd = Run("ldd", binary);
Console.Write(ldd.Output);
if (ldd.Output.Contains("libcoreclr", StringComparison.OrdinalIgnoreCase)) return Fail("managed runtime dependency found");

var providerFailed = false;
var provider = Publish("tests/ProviderContracts/ProviderContracts.csproj");
if (provider.Code != 0 || diagnostic.IsMatch(provider.Log)) providerFailed = true;
else
{
    var providerBinary = $"/work/tests/ProviderContracts/bin/Release/net10.0/{rid}/publish/ProviderContracts";
    if (!File.Exists(providerBinary)) { Console.Error.WriteLine("ProviderContracts native binary missing"); providerFailed = true; }
    else
    {
        Console.WriteLine("ProviderContracts native output:");
        var run = Run(providerBinary);
        Console.Write(run.Output);
        if (run.Code != 0) providerFailed = true;
        var providerLdd = Run("ldd", providerBinary);
        Console.Write(providerLdd.Output);
        if (providerLdd.Output.Contains("libcoreclr", StringComparison.OrdinalIgnoreCase)) { Console.Error.WriteLine("managed runtime dependency found"); providerFailed = true; }
    }
}
// Negative control: the same publish must FAIL with an IL2xxx/IL3xxx error attributed to the planted file.
File.WriteAllText("/work/src/Linq.Lite/AotNegativeControl.cs", "namespace AotNegativeControl; public static class Mutant { public static System.Type Unsafe(System.Type t) => typeof(System.Collections.Generic.List<>).MakeGenericType(t); }\n");
var negative = Publish("tests/ProviderContracts/ProviderContracts.csproj");
if (negative.Code == 0) return Fail("Negative control unexpectedly passed");
if (!Regex.IsMatch(negative.Log, @"AotNegativeControl\.cs.*error IL(2|3)[0-9]{3}")) return Fail("Negative control failed without the expected IL error");
File.Delete("/work/src/Linq.Lite/AotNegativeControl.cs");
if (providerFailed) return Fail("ProviderContracts proof failed");
Console.WriteLine("PASS: offline NativeAOT proof and negative control");
return 0;
