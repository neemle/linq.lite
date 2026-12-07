#:property PublishAot=false
#:property NuGetAudit=false
using System.Net.Sockets;

// In-container probes for the self-check (delivered next to RunnerTools.cs). Each prints PROBE-OK or fails with a reason on stderr.
if (args.Length != 1) return 2;
switch (args[0])
{
    case "privileges":
        {
            var status = File.ReadAllLines("/proc/self/status");
            var effective = status.First(l => l.StartsWith("CapEff:", StringComparison.Ordinal)).Split(':')[1].Trim();
            var noNewPrivs = status.First(l => l.StartsWith("NoNewPrivs:", StringComparison.Ordinal)).Split(':')[1].Trim();
            if (effective.Trim('0').Length != 0 || noNewPrivs != "1") { Console.Error.WriteLine($"CapEff={effective} NoNewPrivs={noNewPrivs}"); return 1; }
            break;
        }
    case "interpreters":
        {
            var path = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries);
            bool Has(string name) => path.Any(d => File.Exists(Path.Combine(d, name)));
            if (!Has("sh") || Has("python") || Has("python3")) { Console.Error.WriteLine("image must have a shell and no Python"); return 1; }
            break;
        }
    case "isolation":
        {
            if (Environment.GetEnvironmentVariable("FAKE_SECRET") != null) { Console.Error.WriteLine("host environment variable reached the container"); return 1; }
            if (File.Exists("/var/run/docker.sock") || Directory.Exists("/var/run/docker.sock")) { Console.Error.WriteLine("engine socket present"); return 1; }
            try { File.WriteAllText("/source/.linq12-probe", "x"); Console.Error.WriteLine("source is writable"); return 1; } catch (Exception) { }
            try
            {
                using var client = new TcpClient();
                var connect = client.ConnectAsync("1.1.1.1", 80);
                if (connect.Wait(TimeSpan.FromSeconds(3)) && client.Connected) { Console.Error.WriteLine("network reachable"); return 1; }
            }
            catch (Exception) { }
            break;
        }
    default: return 2;
}
Console.WriteLine("PROBE-OK");
return 0;
