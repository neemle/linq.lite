// The checks of Roslyn.Tests: the front on small compilations (docs/design-stage-composition.md, 3.6 and 11.2). No check uses the reflection calls the ReflectionGate bans.
internal static class Tests
{
    private static int Main(string[] args) => Harness.Run(args, "Roslyn.Tests",
    [
        ("predicate facts: the shapes that have a fact, as trees, and the captures in first-use order", PredicateTests.Shapes),
        ("predicate facts: parenthesized lambdas, folded constants, shifts, not, conditionals, bitwise operators on bools", PredicateTests.Forms),
        ("negative control: a call, an increment, an assignment, a division, checked, a user operator, a conversion and a ref capture have no fact", PredicateTests.ImpureLambdasHaveNoFact),
        ("negative control: a block body, a typed or async lambda, a long, a shift by a variable, a constant predicate and the other shapes have no fact", PredicateTests.OtherShapesHaveNoFact),
        ("source classifier: the list taxonomy of static types", SourceTests.Taxonomy),
        ("source classifier: non-generic collections", SourceTests.NonGenericCollections),
        ("source classifier: the OfType gate of the Cast dispatch", SourceTests.OfTypeGate),
        ("operand policy: pure operands", OperandTests.PureOperands),
        ("operand policy: impure operands", OperandTests.ImpureOperands),
        ("operand policy: lazy operands", OperandTests.LazyOperands),
        ("lambda inliner: lambdas that pass become local functions", InlinerTests.Inlined),
        ("lambda inliner: lambdas that must keep the delegate keep it", InlinerTests.DelegatesKept),
    ]);
}
