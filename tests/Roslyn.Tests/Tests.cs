// The checks of Roslyn.Tests: the front on small compilations (docs/design-stage-composition.md, 3.6 and 11.2). No check uses the reflection calls the ReflectionGate bans.
internal static class Tests
{
    private static int Main(string[] args) => Harness.Run(args, "Roslyn.Tests",
    [
        ("predicate facts: the shapes that have a fact, as trees, and the captures in first-use order", PredicateTests.Shapes),
        ("predicate facts: parenthesized lambdas, folded constants, shifts, not, conditionals, bitwise operators on bools", PredicateTests.Forms),
        ("predicate facts: && and || are a fact when both operands are", PredicateTests.ShortCircuitOperators),
        ("negative control: a call, an increment, an assignment, a division, checked, a user operator, a conversion and a ref capture have no fact", PredicateTests.ImpureLambdasHaveNoFact),
        ("negative control: an impure operand on either side of && and || leaves the predicate without a fact", PredicateTests.ImpureOperandsOfShortCircuitHaveNoFact),
        ("negative control: a block body, a typed or async lambda, a long, a shift by a variable, a constant predicate and the other shapes have no fact", PredicateTests.OtherShapesHaveNoFact),
        ("source classifier: the list taxonomy of static types", SourceTests.Taxonomy),
        ("source classifier: non-generic collections", SourceTests.NonGenericCollections),
        ("source classifier: the OfType gate of the Cast dispatch", SourceTests.OfTypeGate),
        ("operand policy: pure operands", OperandTests.PureOperands),
        ("operand policy: impure operands", OperandTests.ImpureOperands),
        ("operand policy: lazy operands", OperandTests.LazyOperands),
        ("lambda inliner: lambdas that pass become local functions", InlinerTests.Inlined),
        ("lambda inliner: lambdas that must keep the delegate keep it", InlinerTests.DelegatesKept),
        ("plan reader: the plan of a chain, with its slots, facts and call arguments", PlanTests.Shapes),
        ("plan reader: Concat operands by class, and operands that cannot be evaluated early are refused",
            PlanTests.Concats),
        ("plan reader: later expressions of a chain that move across a Concat call must not throw or convert",
            PlanTests.ConcatMoves),
        ("plan reader: every terminal of the registry", PlanTests.Terminals),
        ("plan reader: the source class of each static type", PlanTests.Sources),
        ("negative control: operators, terminals and arguments that have no plan record are out of scope with their name", PlanTests.NotModelled),
        ("lambda slots: inlined with shared captures, kept as delegates, and the order of the call arguments", PlanTests.Slots),
        ("nested sites: a terminal inside the chain is a unit of its own, inner first, with a nested id", PlanTests.Nested),
        ("type parameters: constraints repeated, anonymous types as synthetic parameters, types that cannot be named refused", PlanTests.TypeParameters),
        ("the context is checked by the project option or an enclosing region", PlanTests.Checked),
        ("the dry run reports the BCL class chain, the status and the reason of every unit", PlanTests.DryRunChain),
    ]);
}
