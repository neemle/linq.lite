using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

// The predicate fact of 3.6 on small compilations: the shapes it accepts, as trees, and the negative control, the lambdas that must have no fact because a call, an increment, an assignment, a division, checked arithmetic, a user-defined
// operator, a conversion or a ref capture could make a vector loop visible to the caller.
internal static class PredicateTests
{
    internal static PredicateFact Read(string predicate)
    {
        var compilation = Compilations.Predicate(predicate);
        return PredicateFacts.Read(compilation.First<LambdaExpressionSyntax>(), compilation.Model);
    }

    private static IntPredicate Accepted(string predicate)
    {
        var fact = Read(predicate);
        Harness.Require(fact is IntPredicate, predicate + " has no fact: " + (fact as NotApplied)?.Reason);
        return (IntPredicate)fact;
    }

    internal static void Shapes()
    {
        var greater = Accepted("x => x > 3");
        Harness.Require(greater.Body is BoolCompare { Op: CompareOp.Greater, Left: IntElement, Right: IntConstant { Value: 3 } } && greater.Captures.IsEmpty, "x => x > 3: " + greater);
        var captured = Accepted("x => x * 2 + cap > limit & (x & 1) == 0");
        Harness.Require(captured.Captures.SequenceEqual(["cap", "limit"]), "captures: " + string.Join(",", captured.Captures));
        Harness.Require(captured.Body is BoolBinary { Op: BoolOp.And, Left: BoolCompare { Op: CompareOp.Greater, Left: IntBinary { Op: IntBinaryOp.Add, Left: IntBinary { Op: IntBinaryOp.Multiply }, Right: IntCapture { Index: 0 } }, Right: IntCapture { Index: 1 } }, Right: BoolCompare { Op: CompareOp.Equal, Left: IntBinary { Op: IntBinaryOp.And }, Right: IntConstant { Value: 0 } } }, "shape: " + captured.Body);
        var again = Accepted("x => x > cap & x < cap + limit");
        Harness.Require(again.Captures.SequenceEqual(["cap", "limit"]), "a capture read twice is listed once: " + string.Join(",", again.Captures));
    }

    internal static void Forms()
    {
        Harness.Require(Accepted("(x) => x != 0").Body is BoolCompare { Op: CompareOp.NotEqual }, "a parenthesized lambda with an implicit parameter");
        Harness.Require(Accepted("x => int.MaxValue > x").Body is BoolCompare { Left: IntConstant { Value: int.MaxValue } }, "a constant expression that is not a literal is folded");
        Harness.Require(Accepted("x => x + (2 * 3) > 4").Body is BoolCompare { Left: IntBinary { Right: IntConstant { Value: 6 } } }, "a folded constant in the middle of an expression");
        Harness.Require(Accepted("x => (x << 31) != 0 & (x >> 0) != 1").Body is BoolBinary { Left: BoolCompare { Left: IntShift { Op: ShiftOp.ShiftLeft, Count: 31 } }, Right: BoolCompare { Left: IntShift { Op: ShiftOp.ShiftRight, Count: 0 } } }, "shifts by literal counts 0 and 31");
        Harness.Require(Accepted("x => !(x < 0) | -x == ~x").Body is BoolBinary { Op: BoolOp.Or, Left: BoolNot { Operand: BoolCompare { Op: CompareOp.Less } }, Right: BoolCompare { Left: IntUnary { Op: IntUnaryOp.Negate }, Right: IntUnary { Op: IntUnaryOp.Complement } } }, "not, negate and complement");
        Harness.Require(Accepted("x => (x > 1 ? x : -x) < 5").Body is BoolCompare { Left: IntSelect { Condition: BoolCompare, WhenTrue: IntElement, WhenFalse: IntUnary } }, "a conditional with int results");
        Harness.Require(Accepted("x => x > 0 & x < 9 | x == 100").Body is BoolBinary { Op: BoolOp.Or, Left: BoolBinary { Op: BoolOp.And } }, "bitwise & and | on bools are And and Or");
        Harness.Require(Accepted("x => (x ^ cap) == int.MinValue").Body is BoolCompare { Left: IntBinary { Op: IntBinaryOp.Xor } }, "xor with a capture");
    }

    // && and || are a fact when both operands are, and mean the same as & and | for them: the operands have no effect and cannot throw.
    internal static void ShortCircuitOperators()
    {
        Harness.Require(Accepted("x => x > 1 && x < 5").Body is BoolBinary { Op: BoolOp.And, Left: BoolCompare { Op: CompareOp.Greater }, Right: BoolCompare { Op: CompareOp.Less } }, "&& of two comparisons");
        Harness.Require(Accepted("x => x < 1 || x > 5").Body is BoolBinary { Op: BoolOp.Or, Left: BoolCompare { Op: CompareOp.Less }, Right: BoolCompare { Op: CompareOp.Greater } }, "|| of two comparisons");
        Harness.Require(Accepted("x => x > 0 && x < cap || x == limit").Body is BoolBinary { Op: BoolOp.Or, Left: BoolBinary { Op: BoolOp.And } }, "&& binds tighter than ||");
        Harness.Require(Accepted("x => !(x > 1 && x < 5) || (x & 1) == 0").Body is BoolBinary { Op: BoolOp.Or, Left: BoolNot { Operand: BoolBinary { Op: BoolOp.And } } }, "! of a && and a || with a bit test");
    }

    // The impure-operand rows: an operand that is a call, an increment, an assignment, a division or a conversion has no node, so the predicate has no fact whichever side it is on and however the operands are joined. The short circuit
    // of such a predicate is observable (the right operand runs only when the left does not decide), so it must stay the BCL's loop.
    internal static void ImpureOperandsOfShortCircuitHaveNoFact()
    {
        NotApplied("x => x > 1 && Calls(x) > 1", "call");
        NotApplied("x => Calls(x) > 1 && x > 1", "call");
        NotApplied("x => x < 1 || Calls(x) > 1", "call");
        NotApplied("x => Calls(x) > 1 || x < 1", "call");
        NotApplied("x => x > 1 && x++ < 5", "increment");
        NotApplied("x => x < 1 || --x > 5", "increment");
        NotApplied("x => x > 1 && (cap = x) < 5", "assignment");
        NotApplied("x => x > 1 && x / 2 < 5", "division");
        NotApplied("x => x > 1 || x % 2 == 0", "division");
        NotApplied("x => x > 1 && (long)x < 5", "conversion");
        NotApplied("x => x > 1 && x < 5 && Calls(x) > 1", "call");
        NotApplied("x => (x > 1 || x < 0) && Calls(x) > 1", "call");
        NotApplied("x => x > 1 & Calls(x) > 1", "call");
        NotApplied("x => x > 1 && new V(x) + new V(1) > 2", "operator");
    }

    private static void NotApplied(string predicate, string reason)
    {
        var fact = Read(predicate);
        Harness.Require(fact is NotApplied, predicate + " has a fact: " + fact);
        Harness.Require(((NotApplied)fact).Reason.Contains(reason, StringComparison.Ordinal), predicate + ": the reason is \"" + ((NotApplied)fact).Reason + "\", not about " + reason);
    }

    // The negative control of 3.6: every one of these must have no fact.
    internal static void ImpureLambdasHaveNoFact()
    {
        NotApplied("x => Calls(x) > 1", "call");
        NotApplied("x => Math.Abs(x) > 1", "call");
        NotApplied("x => x++ > 1", "increment");
        NotApplied("x => --x > 1", "increment");
        NotApplied("x => (cap = x) > 1", "assignment");
        NotApplied("x => (cap += x) > 1", "assignment");
        NotApplied("x => x / 2 > 1", "division");
        NotApplied("x => x % 3 == 0", "division");
        NotApplied("x => checked(x + 1) > 1", "checked");
        NotApplied("x => unchecked(x + 1) > 1", "checked");
        NotApplied("x => new V(x) + new V(1) > 2", "operator");
        NotApplied("x => (long)x > 1L", "conversion");
        NotApplied("x => (int)(long)x > 1", "conversion");
        // The compiler refuses a lambda that captures a ref or in parameter (CS1628), so such a lambda never reaches the front in a compiling program; the front keeps no fact for it all the same.
        Harness.Require(Read("x => x > r") is NotApplied && Read("x => x > n") is NotApplied, "a lambda that reads a ref or in parameter has a fact");
    }

    internal static void OtherShapesHaveNoFact()
    {
        NotApplied("x => { return x > 1; }", "expression body");
        NotApplied("(int x) => x > 1", "implicitly typed");
        NotApplied("async x => x > 1", "async");
        NotApplied("(x, y) => x > y", "one-parameter");
        NotApplied("x => x > wide", "type long");
        NotApplied("x => x << cap != 0", "shift");
        NotApplied("x => x << 32 != 0", "shift");
        NotApplied("x => x << -1 != 0", "shift");
        NotApplied("x => true", "TrueLiteralExpression");
        NotApplied("x => 1 < 2", "does not read its parameter");
        NotApplied("x => x.ToString().Length > 1", "member");
        NotApplied("x => a.Length > x", "member");
        NotApplied("x => x is 3", "IsPatternExpression");
        NotApplied("x => (x > 1) == (x < 5)", "has no place");
        NotApplied("x => x > 1 ^ x < 5", "has no place");
    }
}
