using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class StepSummary
{
    public static void Publish(string text)
    {
        Publish(text, ToolContext.Process);
    }

    public static void Publish(string text, ToolContext context)
    {
        context.Output.Write(text);
        var file = context.Variable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(file))
        {
            File.AppendAllText(file, text);
        }
    }
}
