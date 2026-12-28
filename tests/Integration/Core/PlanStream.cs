using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// What a sink is handed: the elements the stages push, what the loop can tell ahead and the terminal's arguments.
internal sealed record PlanStream<T>(IEnumerable<T> Items, IReadOnlyList<object?> Given)
{
    public required int Length { get; init; }

    public required Capabilities Capabilities { get; init; }

    public required PlanLaws Laws { get; init; }

    // An empty array was handed on in place of a chain, so no loop runs.
    public bool Handed { get; init; }

    public bool Sized => Capabilities.Count != CountCost.Unknown && Capabilities.Access == AccessKind.Indexed;

    public TArgument At<TArgument>(int at) => (TArgument)Given[at]!;

    // Over a handed-on empty array Min and Max refuse in the words of that runtime System.Linq, so it is asked.
    public InvalidOperationException Refusal(Action overNothing)
    {
        if (Handed)
        {
            overNothing();
        }

        return new InvalidOperationException("Sequence contains no elements");
    }
}
