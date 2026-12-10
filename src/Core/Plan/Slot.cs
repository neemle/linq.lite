// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>A value of the chain that the rules do not look into: a lambda (a call of it prints as `__arg` and the id), or a value the helper takes as a parameter.</summary>
public abstract record Slot;

/// <summary>A lambda argument. <see cref="Input2"/> is the type of the second parameter of a lambda of two (the function of Aggregate); a lambda of one has none. The rules only call it; whether it is a local function of the helper or a delegate parameter is the lowering's business (2.4). <see cref="Fact"/> is what the front knows about a predicate lambda (3.6); <see cref="Inline"/> is the text of its local function, which the front prints (it is opaque to the core), or null when the lambda is passed as a delegate.</summary>
public sealed record LambdaSlot(Code.SlotId Id, ElementType Input, ElementType Output, PredicateFact? Fact = null, Code.CodeFragment? Inline = null, ElementType? Input2 = null) : Slot;

/// <summary>An argument that is a value, evaluated once when the helper is called: the index of ElementAt, the value of Contains.</summary>
public sealed record ValueSlot(string Name, ElementType Type, bool Plain = false) : Slot;
