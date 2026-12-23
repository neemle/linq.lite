using Xunit;

namespace LinqLite.Integration.Tests;

public static class ComplexityCases
{
    private const string IsEmittedAsMergedByLinq281 = """
        class PlanSupport
        {
            private static bool IsEmitted(UnitState state, ChainPlan plan) => state.Answer(plan.Terminal.Kind) switch
            {
                TerminalEmission.FusedCount => true,
                TerminalEmission.FusedSum => IsInt(plan.Terminal.ResultType) && IsInt(LastElement(plan)),
                TerminalEmission.FusedToList => true,
                TerminalEmission.FusedCountPredicate => HasPredicate(plan) && IsInt(plan.Terminal.ResultType),
                TerminalEmission.FusedAnyPredicate or TerminalEmission.FusedAllPredicate =>
                    HasPredicate(plan) && IsBool(plan.Terminal.ResultType),
                _ => false,
            };
        }
        """;

    public static TheoryData<string, string> Statements => new()
    {
        { "if (a > 0) { } else { }", "if" },
        { "for (;;) { } foreach (var x in b) { } foreach (var (x, y) in c) { }", "for foreach foreach" },
        { "while (a > 0) { } do { } while (a > 0);", "while do" },
        { "try { } catch (A) { } catch (B e) when (e.Ok) { }", "catch catch when" },
        { "var x = a > 0 ? 1 : 2;", "?:" },
        { "var x = a switch { 1 => 1, 2 => 2, _ => 0 };", "arm arm" },
        { "var x = a switch { 1 => 1, var _ => 0 };", "arm" },
        { "var x = a switch { _ when b => 1, _ => 0 };", "arm when" },
        { "var x = a switch { null => 1, var y => 2 };", "arm arm" },
        { "switch (a) { case 1: case 2: break; case 3: break; default: break; }", "case case case" },
        { "switch (a) { case int i when i > 0: break; case var _: break; }", "case when" },
        { "switch (a) { case null: break; case var _ when b: break; }", "case case when" },
        { "var x = a && b || c;", "&& ||" },
        { "var x = a is 1 or 2 or 3;", "or or" },
        { "var x = a is > 1 and < 5;", "and" },
        { "var x = a ?? b; x ??= c;", "?? ??=" },
        { "var x = a?.b?.c; var y = a?.b.c; var z = a?[0];", "?. ?. ?. ?." },
        { "var x = a is not null; var y = a is int; var z = b & c | d;", "" },
        { "using (a) { } lock (b) { } goto end; end: throw c;", "" },
    };

    public static TheoryData<string, string> Members => new()
    {
        { "class C { bool M() => Any(x => x > 0 && x < 2); }", "C.M: &&" },
        { "class C { void M() { Run(delegate { if (a) { } }); } }", "C.M: if" },
        { "class C { static F f = x => x && x; void M() { } }", "C.M: " },
        { "class C { int P { get; } = a ? 1 : 0; }", "" },
        { "class C { void M() { if (a) { } void L() { var x = a && a; } } }", "C.M: if\nC.M.L: &&" },
        { "class C { void M() { F f = () => { void L() { if (a) { } } if (b) { } }; } }", "C.M: if\nC.M.L: if" },
        { "class C { void M() { void L() { F f = () => a && a; } } }", "C.M: \nC.M.L: &&" },
        { "class C { int P => a ? 1 : 0; int this[int i] => i ?? 0; }", "C.P.get: ?:\nC.this[].get: ??" },
        { "class C { int P { get { return a ?? 0; } set => _ = a && b; } }", "C.P.get: ??\nC.P.set: &&" },
        { "class C { event E V { add { if (a) { } } remove { } } }", "C.V.add: if\nC.V.remove: " },
        { "class C { C() : this(a && b) { } static C() { } ~C() { } }", "C..ctor: &&\nC..ctor: \nC..dtor: " },
        {
            "class C { public static C operator +(C a, C b) => a ?? b; public static implicit operator int(C c) => 0; "
                + "}",
            "C.operator +: ??\nC.operator int: "
        },
        { "abstract class C { abstract void M(); extern void N(); }", "" },
        {
            "if (a) { } static bool F() => a && a; class T { void M() { while (a) { } } }",
            "<top-level statements>.F: &&\nT.M: while\n<top-level statements>: if"
        },
        {
            IsEmittedAsMergedByLinq281,
            "PlanSupport.IsEmitted: arm arm && arm arm && arm or &&"
        },
    };
}
