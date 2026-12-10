namespace LinqRunner;

internal sealed class CleanupGate(Action<string> remove)
{
    private readonly object gate = new();
    private string? armed;

    internal void Arm(string directory)
    {
        lock (gate) armed = directory;
    }

    internal void Run()
    {
        lock (gate)
        {
            var directory = armed;
            armed = null;
            if (directory != null) remove(directory);
        }
    }
}
