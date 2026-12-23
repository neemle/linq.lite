namespace LinqLite.Integration.Tests;

internal sealed class DemoPackWork : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("demo-pack-").FullName;

    public DemoPackWork Aot()
    {
        foreach (var mode in new[] { "off", "on" })
        {
            Put(Path.Join(Root, mode, "Demo"), $"native {mode}");
            Put(Path.Join(Root, mode, "output.txt"), "not packed");
        }

        return this;
    }

    public DemoPackWork Jit()
    {
        foreach (var mode in new[] { "off", "on" })
        {
            Put(Path.Join(Root, mode, "bin", "Demo.dll"), $"managed {mode}");
            Put(Path.Join(Root, mode, "bin", "Demo.runtimeconfig.json"), "{}");
            Put(Path.Join(Root, mode, "bin", "sub", "Helper.dll"), "helper");
            Put(Path.Join(Root, mode, "report.sarif"), "not packed");
            Put(Path.Join(Root, mode, "build.log"), "not packed");
        }

        return this;
    }

    public string Info(string mode)
    {
        var generated = mode == "on" ? 9 : 0;
        return $"sdk=10.0.405 rid=linux-musl-x64 generated={generated} bytes=4 PT_INTERP=0 DT_NEEDED=0 "
            + "IL2xxx_IL3xxx_warnings=0";
    }

    public string WriteLog(int offLines)
    {
        var path = Path.Join(Root, "demo-aot.log");
        var lines = Enumerable.Range(0, offLines).Select(_ => $"10.0 off: {Info("off")}");
        File.WriteAllLines(path, [.. lines, $"10.0 on: {Info("on")}", "noise line"]);
        return path;
    }

    public void Dispose()
    {
        Directory.Delete(Root, true);
    }

    private static void Put(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
