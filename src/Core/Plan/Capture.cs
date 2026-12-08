// The query plan of docs/design-stage-composition.md, 3.1 and 2.4.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>
/// A variable of the enclosing method that an inlined lambda reads: the helper takes its value as a parameter of that exact <see cref="Name"/> (the text of the local function names it), and the call site passes <see cref="Argument"/>, the variable as the
/// consumer wrote it. Captures follow the value parameters and come before the delegates.
/// </summary>
public sealed record Capture(string Name, ElementType Type, string Argument);
