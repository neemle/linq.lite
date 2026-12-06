using LinqRunner;

// One binary, three personalities decided by its own file name: the runner (default), the self-check's docker stub (when started as `docker`),
// and nothing else. There is no override variable and no test hook for the docker client path: the runner resolves `docker` through PATH only.
internal static class Program
{
    private static int Main(string[] args)
    {
        var name = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? string.Empty);
        return name == "docker" ? DockerStub.Run(args) : Cli.Run(args);
    }
}
