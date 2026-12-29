// Runs a compiled program in its own load context and captures its console and its failure.
using System.Reflection;
using System.Runtime.Loader;

namespace LinqLite.Integration;

internal static class ProgramRunner
{
    private static readonly object ConsoleGate = new();

    public static bool Collectible { get; set; } = true;

    // The output of the whole oracle program does not fit one string on a CI runner, so a caller that reads none of
    // it drops it as it is written.
    public static ProgramRun Run(MemoryStream image, bool keepOutput = true)
    {
        image.Position = 0;
        var context = new AssemblyLoadContext("harness", isCollectible: Collectible);
        try
        {
            var entry = context.LoadFromStream(image).EntryPoint
                ?? throw new InvalidOperationException("The program has no entry point.");
            return Invoke(entry, keepOutput ? new StringWriter() : null);
        }
        finally
        {
            if (Collectible)
            {
                context.Unload();
            }
        }
    }

    private static ProgramRun Invoke(MethodInfo entry, StringWriter? output)
    {
        // Neither writer is closed: a test on another thread may have read it from Console and still write to it.
        var error = new StringWriter();
        ProgramFailure? failure = null;
        lock (ConsoleGate)
        {
            var previousOut = Console.Out;
            var previousError = Console.Error;
            Console.SetOut(output ?? TextWriter.Null);
            Console.SetError(error);
            try
            {
                entry.Invoke(null, entry.GetParameters().Length == 0 ? null : [Array.Empty<string>()]);
            }
            catch (TargetInvocationException thrown) when (thrown.InnerException is not null)
            {
                failure = new ProgramFailure(thrown.InnerException.GetType().FullName
                    ?? thrown.InnerException.GetType().Name, thrown.InnerException.Message);
            }
            finally
            {
                Console.SetOut(previousOut);
                Console.SetError(previousError);
            }
        }

        return new ProgramRun(output?.ToString() ?? string.Empty, error.ToString(), failure);
    }
}
