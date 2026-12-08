// Ported from dotnet/runtime v10.0.0, System.Linq Count.cs, AnyAll.cs and First.cs (a predicate terminal over an array runs the predicate once per element, in order; a pure predicate has the same value for an element however many lanes are computed together);
// MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// The structured predicate fact of docs/design-stage-composition.md, 3.6, read from the syntax and the semantic model of a lambda: the successor of the planner's <c>VectorExpression</c> and <c>PredicateLambda</c>. It accepts only a
/// one-parameter lambda with an expression body, not async, with an implicitly typed parameter; every sub-expression must have type int or bool and every operator must bind to the built-in operator; an int constant expression that is not a
/// literal is folded; an identifier is the element when it is the lambda parameter and a capture when it is a non-const local or parameter of type int without ref, out or in; shifts need a literal count from 0 to 31; and the body must
/// mention the parameter (a predicate that is a constant is not worth a vector loop). Anything else is <see cref="NotApplied"/> with the reason in the front's own words, which is not a decline of the site.
/// </summary>
public static partial class PredicateFacts
{
    public static PredicateFact Read(ExpressionSyntax? predicate, SemanticModel model)
    {
        if (!TryLambda(predicate, out var parameter, out var body)) return new NotApplied("not a one-parameter lambda with an expression body, not async, with an implicitly typed parameter");
        var reader = new Reader(model, parameter);
        var fact = reader.Read(body);
        if (reader.Failure != null) return new NotApplied(reader.Failure);
        if (fact is null) return new NotApplied("the predicate is not a bool expression");
        return reader.MentionsElement ? new IntPredicate(fact, [.. reader.Captures]) : new NotApplied("the predicate does not read its parameter, so it is not worth a vector loop");
    }

    // A one-parameter lambda with an expression body.
    private static bool TryLambda(ExpressionSyntax? expression, out string parameter, out ExpressionSyntax body)
    {
        parameter = ""; body = null!;
        switch (expression)
        {
            case SimpleLambdaExpressionSyntax { ExpressionBody: { } simpleBody, Parameter.Identifier.ValueText: var simpleName, AsyncKeyword.RawKind: 0 }:
                parameter = simpleName; body = simpleBody; return true;
            case ParenthesizedLambdaExpressionSyntax { ExpressionBody: { } parenBody, ParameterList.Parameters: { Count: 1 } parameters, AsyncKeyword.RawKind: 0 } when parameters[0].Type == null:
                parameter = parameters[0].Identifier.ValueText; body = parenBody; return true;
            default: return false;
        }
    }

    private sealed partial class Reader(SemanticModel model, string parameter)
    {
        internal readonly List<string> Captures = [];
        internal string? Failure;
        internal bool MentionsElement;

        internal BoolExpr? Read(ExpressionSyntax body) => model.GetTypeInfo(body).Type?.SpecialType == SpecialType.System_Boolean ? Bool(body) : Fail<BoolExpr>("the body of the lambda is not a bool expression");

        internal T? Fail<T>(string reason) where T : class
        {
            Failure ??= reason;
            return null;
        }

        internal static bool IsInt(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Int32;

        internal static bool IsBool(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Boolean;

        private int CaptureIndex(string name)
        {
            var index = Captures.IndexOf(name);
            if (index >= 0) return index;
            Captures.Add(name);
            return Captures.Count - 1;
        }
    }
}
