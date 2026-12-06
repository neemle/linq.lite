using LinqRunner;

// One binary, two personalities decided by its own file name: the runner (default) and the self-check's stand-ins (when started as `docker`,
// or as a host tool the runner must never call). There is no override variable and no test hook for the docker client path: the runner
// resolves `docker` through PATH only, and the self-check puts the stand-in first on PATH.
internal static class Program
{
    private static int Main(string[] args)
    {
        var name = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? string.Empty);
        if (name == "docker") return DockerStub.Run(args);
        return DockerStub.IsForbiddenHostTool(name) ? DockerStub.Forbidden(name, args) : Cli.Run(args);
    }
}
