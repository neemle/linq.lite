using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Second pass (LINQ-99): a predicate over an int array as vector code. Count, Any, All, First and FirstOrDefault with a predicate (or after one Where) read the array a vector at a time when the predicate is plain int arithmetic and
// comparison over its parameter, literals and captured int values (no calls, no division, no overflow checks): the same answers as the scalar loop, because such a predicate has no effect, cannot throw, and gives the same value for an
// element however many lanes are computed at once (the arithmetic wraps like the scalar arithmetic does). The elements that do not fill a whole vector, and every machine without hardware vectors, run the scalar loop with the same expression.
internal static partial class QueryPlanner
{
    private sealed class VectorExpression
    {
        private readonly SemanticModel model;
        private readonly string parameter;
        internal readonly List<(string Name, ITypeSymbol Type, string Argument)> Captures = new();
        internal readonly Dictionary<string, string> Constants = new();
        internal bool Failed;

        internal VectorExpression(SemanticModel model, string parameter) { this.model = model; this.parameter = parameter; }

        private static bool IsInt(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Int32;
        private static bool IsBool(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Boolean;

        private string Capture(IdentifierNameSyntax identifier, ISymbol symbol)
        {
            var existing = Captures.FindIndex(c => c.Name == identifier.Identifier.ValueText);
            if (existing < 0) { Captures.Add((identifier.Identifier.ValueText, (symbol as ILocalSymbol)?.Type ?? ((IParameterSymbol)symbol).Type, identifier.Identifier.ValueText)); existing = Captures.Count - 1; }
            return "__c" + existing;
        }

        private string Fail() { Failed = true; return "0"; }

        // The expression as scalar C# (vector == false) or as a Vector<int> expression (vector == true): ints are Vector<int>, bools are Vector<int> masks (all bits set or zero).
        internal string Print(ExpressionSyntax e, bool vector)
        {
            if (Failed) return "0";
            var type = model.GetTypeInfo(e).Type;
            if (!(IsInt(type) || IsBool(type))) return Fail();
            if (model.GetConstantValue(e) is { HasValue: true, Value: int constant } && e is not LiteralExpressionSyntax)
                return Literal(constant, vector);
            switch (e)
            {
                case ParenthesizedExpressionSyntax paren: return "(" + Print(paren.Expression, vector) + ")";
                case LiteralExpressionSyntax { Token.Value: int literal }: return Literal(literal, vector);
                case IdentifierNameSyntax identifier:
                    {
                        var symbol = model.GetSymbolInfo(identifier).Symbol;
                        if (symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } } && identifier.Identifier.ValueText == parameter) return vector ? "__v" : "__x";
                        if (!IsInt(type) || symbol is not (ILocalSymbol { IsConst: false, RefKind: RefKind.None } or IParameterSymbol { RefKind: RefKind.None })) return Fail();
                        var name = Capture(identifier, symbol);
                        return vector ? "__b" + name[3..] : name;
                    }
                case PrefixUnaryExpressionSyntax unary:
                    switch (unary.Kind())
                    {
                        case SyntaxKind.UnaryMinusExpression when IsInt(type): return "(-" + Print(unary.Operand, vector) + ")";
                        case SyntaxKind.BitwiseNotExpression when IsInt(type): return "(~" + Print(unary.Operand, vector) + ")";
                        case SyntaxKind.LogicalNotExpression: return vector ? "(~" + Print(unary.Operand, true) + ")" : "(!" + Print(unary.Operand, false) + ")";
                        default: return Fail();
                    }
                case BinaryExpressionSyntax binary:
                    {
                        var left = model.GetTypeInfo(binary.Left).Type;
                        var right = model.GetTypeInfo(binary.Right).Type;
                        if (model.GetSymbolInfo(binary).Symbol is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator }) return Fail();
                        switch (binary.Kind())
                        {
                            case SyntaxKind.AddExpression or SyntaxKind.SubtractExpression or SyntaxKind.MultiplyExpression or SyntaxKind.BitwiseAndExpression or SyntaxKind.BitwiseOrExpression or SyntaxKind.ExclusiveOrExpression when IsInt(type) && IsInt(left) && IsInt(right):
                                return "(" + Print(binary.Left, vector) + " " + binary.OperatorToken.Text + " " + Print(binary.Right, vector) + ")";
                            case SyntaxKind.LeftShiftExpression or SyntaxKind.RightShiftExpression when IsInt(type) && binary.Right is LiteralExpressionSyntax { Token.Value: int count and >= 0 and < 32 }:
                                return vector ? $"global::System.Numerics.Vector.{(binary.Kind() == SyntaxKind.LeftShiftExpression ? "ShiftLeft" : "ShiftRightArithmetic")}({Print(binary.Left, true)}, {count})" : "(" + Print(binary.Left, false) + " " + binary.OperatorToken.Text + " " + count + ")";
                            case SyntaxKind.LessThanExpression or SyntaxKind.GreaterThanExpression or SyntaxKind.LessThanOrEqualExpression or SyntaxKind.GreaterThanOrEqualExpression or SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression when IsInt(left) && IsInt(right):
                                {
                                    var l = Print(binary.Left, vector); var r = Print(binary.Right, vector);
                                    if (!vector) return "(" + l + " " + binary.OperatorToken.Text + " " + r + ")";
                                    return binary.Kind() switch
                                    {
                                        SyntaxKind.LessThanExpression => $"global::System.Numerics.Vector.LessThan({l}, {r})",
                                        SyntaxKind.GreaterThanExpression => $"global::System.Numerics.Vector.GreaterThan({l}, {r})",
                                        SyntaxKind.LessThanOrEqualExpression => $"global::System.Numerics.Vector.LessThanOrEqual({l}, {r})",
                                        SyntaxKind.GreaterThanOrEqualExpression => $"global::System.Numerics.Vector.GreaterThanOrEqual({l}, {r})",
                                        SyntaxKind.EqualsExpression => $"global::System.Numerics.Vector.Equals({l}, {r})",
                                        _ => $"(~global::System.Numerics.Vector.Equals({l}, {r}))",
                                    };
                                }
                            case SyntaxKind.LogicalAndExpression or SyntaxKind.BitwiseAndExpression when IsBool(type):
                                return vector ? "(" + Print(binary.Left, true) + " & " + Print(binary.Right, true) + ")" : "(" + Print(binary.Left, false) + " && " + Print(binary.Right, false) + ")";
                            case SyntaxKind.LogicalOrExpression or SyntaxKind.BitwiseOrExpression when IsBool(type):
                                return vector ? "(" + Print(binary.Left, true) + " | " + Print(binary.Right, true) + ")" : "(" + Print(binary.Left, false) + " || " + Print(binary.Right, false) + ")";
                            default: return Fail();
                        }
                    }
                case ConditionalExpressionSyntax conditional when IsInt(type):
                    return vector ? $"global::System.Numerics.Vector.ConditionalSelect({Print(conditional.Condition, true)}, {Print(conditional.WhenTrue, true)}, {Print(conditional.WhenFalse, true)})"
                        : $"({Print(conditional.Condition, false)} ? {Print(conditional.WhenTrue, false)} : {Print(conditional.WhenFalse, false)})";
                default: return Fail();
            }
        }

        private string Literal(int value, bool vector)
        {
            var text = value == int.MinValue ? "int.MinValue" : value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!vector) return value < 0 ? "(" + text + ")" : text;
            if (!Constants.TryGetValue(text, out var name)) { name = "__k" + Constants.Count; Constants[text] = name; }
            return name;
        }
    }

    // A one-parameter lambda with an expression body.
    private static bool PredicateLambda(ExpressionSyntax? expression, out string parameter, out ExpressionSyntax body)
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

    private static bool TryVectorPredicate(IReadOnlyList<Step> steps, string terminal, ITypeSymbol sourceType, ExpressionSyntax cursor, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (longCount || sourceType is not IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Int32 } || terminal is not ("Count" or "Any" or "All" or "First" or "FirstOrDefault")) return false;
        if (model.Compilation.Options is CSharpCompilationOptions { CheckOverflow: true }) return false;
        // A checked or unchecked region changes what the arithmetic of the lambda does (the lambda keeps it when it moves into a helper); the vector code is the default arithmetic only.
        if (cursor.Ancestors().Any(a => a is CheckedExpressionSyntax or CheckedStatementSyntax)) return false;
        // Either the terminal carries the predicate, or one Where in front of it does (Where(p).Count(), Where(p).Any(), Where(p).First()).
        var last = steps[^1];
        ExpressionSyntax? predicate;
        if (steps.Count == 1 && last.Args.Count == 1 && last.Args[0].NameColon == null && last.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) predicate = last.Args[0].Expression;
        else if (steps.Count == 2 && steps[0].Method.Name == "Where" && steps[0].Args.Count == 1 && steps[0].Args[0].NameColon == null && steps[0].Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } && last.Args.Count == 0 && terminal is not "All") predicate = steps[0].Args[0].Expression;
        else return false;
        if (terminal == "FirstOrDefault" && last.Args.Count != (steps.Count == 1 ? 1 : 0)) return false;
        if (!PredicateLambda(predicate, out var parameter, out var body)) return false;
        var expression = new VectorExpression(model, parameter);
        var mask = expression.Print(body, true);
        var scalar = expression.Print(body, false);
        if (expression.Failed || model.GetTypeInfo(body).Type?.SpecialType != SpecialType.System_Boolean) return false;
        // At least one comparison must decide the predicate (a bare boolean constant is not a loop worth vectorizing).
        if (!body.DescendantNodesAndSelf().Any(n => n is IdentifierNameSyntax identifier && identifier.Identifier.ValueText == parameter)) return false;

        var parameters = new List<string> { "int[] __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var c = 0; c < expression.Captures.Count; c++)
        {
            parameters.Add($"int __c{c}");
            arguments.Add(expression.Captures[c].Argument);
        }
        var broadcasts = new StringBuilder();
        foreach (var (text, name) in expression.Constants) broadcasts.Append($"var {name} = new global::System.Numerics.Vector<int>({text}); ");
        for (var c = 0; c < expression.Captures.Count; c++) broadcasts.Append($"var __b{c} = new global::System.Numerics.Vector<int>(__c{c}); ");
        var loadVector = "var __v = global::System.Numerics.Vector.LoadUnsafe(ref global::System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(__source), (nuint)__i);";
        var returnType = terminal switch { "Count" => "int", "Any" or "All" => "bool", _ => "int" };
        var text2 = new StringBuilder();
        text2.Append($"internal static {returnType} Query{id}({string.Join(", ", parameters)}) {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); int __n = __source.Length; int __i = 0; ");
        var noElement = "throw new global::System.InvalidOperationException(\"Sequence contains no " + (steps.Count == 1 ? "matching element" : "elements") + "\");";
        switch (terminal)
        {
            case "Count":
                text2.Append("int __count = 0; if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; var __acc = global::System.Numerics.Vector<int>.Zero; for (; __i <= __n - __w; __i += __w) {{ {loadVector} __acc -= {mask}; }} __count = global::System.Numerics.Vector.Sum(__acc); }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) __count++; }} return __count; }}");
                break;
            case "Any":
                text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.Zero)) return true; }} }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) return true; }} return false; }}");
                break;
            case "All":
                text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.AllBitsSet)) break; }} }} ");
                text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if (!{scalar}) return false; }} return true; }}");
                break;
            default:
                {
                    // First, FirstOrDefault: the vector loop only finds the block that holds the first match; the scalar loop then walks that block and finds the element itself.
                    var missing = terminal == "First" ? noElement : "return default;";
                    text2.Append("if (global::System.Numerics.Vector.IsHardwareAccelerated && __n >= global::System.Numerics.Vector<int>.Count) { ");
                    text2.Append(broadcasts).Append($"int __w = global::System.Numerics.Vector<int>.Count; for (; __i <= __n - __w; __i += __w) {{ {loadVector} if (!global::System.Numerics.Vector.EqualsAll({mask}, global::System.Numerics.Vector<int>.Zero)) break; }} }} ");
                    text2.Append($"for (; __i < __n; __i++) {{ int __x = __source[__i]; if ({scalar}) return __x; }} {missing} }}");
                    break;
                }
        }
        helper = text2.ToString();
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"{terminal} with an int predicate over an int array as vector code (a vector at a time, the scalar loop for the rest)";
        return true;
    }
}
