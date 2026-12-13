// Runs a compiled program in its own load context and captures its console and its failure; the context is
// unloaded after the run unless Collectible is switched off.
using System.Reflection;
using System.Runtime.Loader;

namespace LinqLite.Integration;

public sealed record ProgramFailure(string Type, string Message);

public sealed record ProgramRun(string Output, string Error, ProgramFailure? Failure);

internal static class ProgramRunner
{
    private static readonly object ConsoleGate = new();

    public static bool Collectible { get; set; } = true;

    public static ProgramRun Run(MemoryStream image)
    {
        image.Position = 0;
        var context = new AssemblyLoadContext("harness", isCollectible: Collectible);
        try
        {
            var entry = context.LoadFromStream(image).EntryPoint ?? throw new InvalidOperationException("The program has no entry point.");
            return Invoke(entry);
        }
        finally
        {
            if (Collectible)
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
