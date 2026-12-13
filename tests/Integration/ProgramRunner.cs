// Runs a compiled program in a collectible load context and captures its console and its failure.
using System.Reflection;
using System.Runtime.Loader;

namespace LinqLite.Integration;

public sealed record ProgramFailure(string Type, string Message);

public sealed record ProgramRun(string Output, string Error, ProgramFailure? Failure);

internal static class ProgramRunner
{
    private static readonly object ConsoleGate = new();

    private static readonly List<AssemblyLoadContext> Kept = [];

    [ThreadStatic]
    internal static bool KeepContexts;

    public static ProgramRun Run(MemoryStream image)
    {
        image.Position = 0;
        var context = new AssemblyLoadContext("harness", isCollectible: true);
        try
        {
            var entry = context.LoadFromStream(image).EntryPoint ?? throw new InvalidOperationException("The program has no entry point.");
            return Invoke(entry);
        }
        finally
        {
            if (KeepContexts)
            {
                Kept.Add(context);
            }
            else
            {
                context.Unload();
            }
        }
    }

    private static ProgramRun Invoke(MethodInfo entry)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        ProgramFailure? failure = null;
        lock (ConsoleGate)
        {
            var previousOut = Console.Out;
            var previousError = Console.Error;
            Console.SetOut(output);
            Console.SetError(error);
            try
            {
                entry.Invoke(null, entry.GetParameters().Length == 0 ? null : [Array.Empty<string>()]);
            }
            catch (TargetInvocationException thrown) when (thrown.InnerException is not null)
            {
                failure = new ProgramFailure(thrown.InnerException.GetType().FullName ?? thrown.InnerException.GetType().Name, thrown.InnerException.Message);
            }
            finally
            {
                Console.SetOut(previousOut);
                Console.SetError(previousError);
            }
        }

        return new ProgramRun(output.ToString(), error.ToString(), failure);
    }
}
