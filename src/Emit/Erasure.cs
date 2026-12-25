using System.Linq;

namespace LinqLite.Emit;

// The result of the last link may have no name: the carrier holds its lambda over object, and only the methods
// of that link and of the terminal take it as a type parameter, so every object they make is of that type (LINQ-382).
internal static class Erasure
{
    private const string Held = "object";

    public static string Erased(string text, string name) => text.Replace(name, Held);

    public static ChainPlan Of(ChainPlan plan, string name)
    {
        string Text(string type) => Erased(type, name);
        var stages = plan.Stages.Select(stage => stage with
        {
            ArgumentType = Text(stage.ArgumentType),
            ResultElementType = Text(stage.ResultElementType),
            Consumed = stage.Consumed is { } consumed ? Text(consumed) : null,
            TypeArguments = [.. stage.TypeArguments.Select(Text)],
            Rest = [.. stage.Rest.Select(argument => argument with { Type = Text(argument.Type) })],
        });
        var terminal = plan.Terminal;
        return plan with
        {
            Unwritten = null,
            Stages = [.. stages],
            Terminal = terminal with
            {
                ResultType = Text(terminal.ResultType),
                SourceElement = terminal.SourceElement is { } source ? Text(source) : null,
            },
        };
    }
}
