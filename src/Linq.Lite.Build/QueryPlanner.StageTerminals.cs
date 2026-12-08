using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Where.SpeedOpt.cs (ArrayWhereIterator, ListWhereIterator), Select.SpeedOpt.cs (ArraySelectIterator, ListSelectIterator), AppendPrepend.SpeedOpt.cs, DefaultIfEmpty.SpeedOpt.cs,
// Concat.SpeedOpt.cs and Iterator.SpeedOpt.cs, with First.cs, Last.cs, ElementAt.cs, Contains.cs and AnyAll.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// A Where or a Select over an array or a List<T>, then Append and Prepend, DefaultIfEmpty or one Concat with an array or List operand, directly before Last, Contains, Any or ElementAt. These are answered by the iterators asking each
// other (TryGetFirst, TryGetLast, TryGetElementAt, Contains, GetCount(onlyIfCheap: true)), so the calls of the lambdas are not those of a forward loop: a Where scans from the end for Last, a Select calls its selector once for
// First, Last and ElementAt and not at all for a cheap count, AppendPrepend answers Last and the first of an appended item without asking the source, Contains tests the items before the source. The iterator in front is a set
// of local functions (first, last, element at, contains, cheap count) and every stage is written in terms of them, exactly as the BCL's overrides are.
internal static partial class QueryPlanner
{
    private static bool TryRewriteStageTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = terminalStep.Method.Name;
        if (steps.Count < 3 || terminal is not ("Last" or "LastOrDefault" or "Contains" or "Any" or "ElementAt" or "ElementAtOrDefault" or "Count") || terminal == "Count" && (steps[1].Method.Name != "Concat" || steps[0].Method.Name != "Select" || terminalStep.Args.Count != 0)) return false;
        if (!(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) || !PlainType(sourceType)) return false;
        var up = steps[0].Method.Name;
        if (up is not ("Where" or "Select") || steps[0].Args.Count != 1 || steps[0].Args[0].NameColon != null || steps[0].Parameters.Length != 1 || steps[0].Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) return false;
        var kStart = 1;
        var kEnd = kStart;
        var kind = steps[kStart].Method.Name;
        if (kind is "Append" or "Prepend") { while (kEnd < steps.Count - 1 && steps[kEnd].Method.Name is "Append" or "Prepend") kEnd++; }
        else if (kind is "DefaultIfEmpty" or "Concat") kEnd = kStart + 1;
        else return false;
        if (kEnd != steps.Count - 1) return false;
        for (var i = kStart; i < kEnd; i++) if (steps[i].Args.Count > 1 || steps[i].Args.Any(a => a.NameColon != null) || steps[i].Parameters.Length != steps[i].Args.Count) return false;
        if (kind is "Append" or "Prepend" or "Concat" && steps.Skip(kStart).Take(kEnd - kStart).Any(s => s.Args.Count != 1)) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        if (up == "Where" && terminal is "Any" or "ElementAt" or "ElementAtOrDefault" or "Count") return false; // Where: Any and ElementAt are the forward scans of the loop
        if (!PlainType(steps[0].Input) || !PlainType(steps[0].Output)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var sourceElement = TypeName(steps[0].Input);
        var element = TypeName(steps[0].Output);
        var isList = !(sourceType is IArrayTypeSymbol);
        ITypeSymbol? operandType = null;
        if (kind == "Concat")
        {
            operandType = model.GetTypeInfo(steps[kStart].Args[0].Expression).Type;
            ITypeSymbol? ElementOf(ITypeSymbol type)
            {
                if (type is IArrayTypeSymbol array) return array.ElementType;
                for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
                    if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return current.TypeArguments[0];
                return null;
            }
            if (operandType == null || !(operandType is IArrayTypeSymbol { Rank: 1 } || IsListType(operandType)) || !PlainType(operandType) || !SymbolEqualityComparer.Default.Equals(ElementOf(operandType), steps[0].Output)) return false;
        }
        var inliner = new LambdaInliner(model, TypeName);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        var checks = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        var captureParameters = new List<string>();
        var captureArguments = new List<string>();
        var inlinedCaptures = 0;
        {
            var argument = steps[0].Args[0].Expression;
            var parameter = steps[0].Parameters[0];
            CountLambdaArgument();
            if (InlineLambdas && argument is LambdaExpressionSyntax lambda && parameter.Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } && inliner.TryInline(lambda, invoke, "__arg0_0") != null)
            {
                CountLambdaInlined();
                for (; inlinedCaptures < inliner.CapturedParameters.Count; inlinedCaptures++) { captureParameters.Add(inliner.CapturedParameters[inlinedCaptures].Parameter); captureArguments.Add(inliner.CapturedParameters[inlinedCaptures].Argument); }
            }
            else
            {
                if (argument is not LambdaExpressionSyntax && !DelegateOperand(argument, model)) return false;
                checks.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg0_0, \"{parameter.Name}\");");
                parameters.Add($"{TypeName(parameter.Type)} __arg0_0");
                arguments.Add(argument.ToString());
            }
        }
        for (var i = kStart; i < kEnd; i++)
            if (steps[i].Args.Count == 1) { parameters.Add($"{TypeName(steps[i].Parameters[0].Type)} __arg{i}_0"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        if (kind == "Concat") parameters[parameters.FindIndex(p => p.EndsWith($" __arg{kStart}_0", StringComparison.Ordinal))] = $"{TypeName(operandType!)} __arg{kStart}_0";
        parameters.AddRange(captureParameters);
        arguments.AddRange(captureArguments);
        var eq = $"global::System.Collections.Generic.EqualityComparer<{element}>.Default";
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var noElements = "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");";
        var lastNotFound = terminal == "Last" ? noElements : "return default!;";
        var count = isList ? "__source.Count" : "__source.Length";
        // The iterator in front, as the local functions its overrides are.
        var funcs = new StringBuilder();
        if (up == "Where")
        {
            funcs.AppendLine($"bool __UpFirst(out {element} __v) {{ foreach (var __e in __source) {{ if (__arg0_0(__e)) {{ __v = __e; return true; }} }} __v = default!; return false; }}");
            funcs.AppendLine($"bool __UpLast(out {element} __v) {{ int __n = {count}; for (int __i = __n - 1; __i >= 0; __i--) {{ if (__arg0_0(__source[__i])) {{ __v = __source[__i]; return true; }} }} __v = default!; return false; }}");
            funcs.AppendLine($"bool __UpAt(int __index, out {element} __v) {{ if (__index >= 0) {{ foreach (var __e in __source) {{ if (__arg0_0(__e)) {{ if (__index == 0) {{ __v = __e; return true; }} __index--; }} }} }} __v = default!; return false; }}");
            funcs.AppendLine($"bool __UpContains({element} __x) {{ foreach (var __e in __source) {{ if (__arg0_0(__e) && {eq}.Equals(__e, __x)) return true; }} return false; }}");
            funcs.AppendLine("int __UpCheap() => -1;");
        }
        else
        {
            funcs.AppendLine($"bool __UpFirst(out {element} __v) {{ if ({count} != 0) {{ __v = __arg0_0(__source[0]); return true; }} __v = default!; return false; }}");
            funcs.AppendLine($"bool __UpLast(out {element} __v) {{ int __n = {count}; if (__n != 0) {{ __v = __arg0_0(__source[__n - 1]); return true; }} __v = default!; return false; }}");
            funcs.AppendLine($"bool __UpAt(int __index, out {element} __v) {{ if ((uint)__index < (uint){count}) {{ __v = __arg0_0(__source[__index]); return true; }} __v = default!; return false; }}");
            funcs.AppendLine(isList
                ? $"bool __UpContains({element} __x) {{ int __n = __source.Count; for (int __i = 0; __i < __n; __i++) {{ if ({eq}.Equals(__arg0_0(__source[__i]), __x)) return true; }} return false; }}"
                : $"bool __UpContains({element} __x) {{ foreach (var __e in __source) {{ if ({eq}.Equals(__arg0_0(__e), __x)) return true; }} return false; }}");
            funcs.AppendLine($"int __UpCheap() => {count};");
        }
        // The elements of the iterator in front as its MoveNext gives them.
        string UpWalk(Func<string, string> visit) => up == "Where"
            ? $"foreach (var __w in __source) {{ if (__arg0_0(__w)) {{ {visit("__w")} }} }}\n"
            : $"foreach (var __w in __source) {{ var __sv = __arg0_0(__w); {visit("__sv")} }}\n";
        var body = new StringBuilder(checks.ToString());
        string returnType = terminal switch { "Any" or "Contains" => "bool", "Count" => "int", _ => element };
        var prepends = Enumerable.Range(kStart, kEnd - kStart).Where(i => steps[i].Method.Name == "Prepend").Reverse().ToList();
        var appends = Enumerable.Range(kStart, kEnd - kStart).Where(i => steps[i].Method.Name == "Append").ToList();
        string Item(int i) => $"__arg{i}_0";
        string Walk(Func<string, string> visit)
        {
            var text = new StringBuilder();
            foreach (var p in prepends) text.Append(visit(Item(p))).Append('\n');
            text.Append(UpWalk(visit));
            foreach (var a in appends) text.Append(visit(Item(a))).Append('\n');
            return text.ToString();
        }
        var run = kEnd - kStart;
        var one = run == 1;
        var appending1 = one && appends.Count == 1;
        var x = "__arg";
        switch (kind)
        {
            case "Append" or "Prepend":
                switch (terminal)
                {
                    case "Last" or "LastOrDefault":
                        if (appending1) body.Append($"return {Item(appends[0])};");
                        else if (one) body.Append($"if (__UpLast(out var __v)) return __v; return {Item(prepends[0])};");
                        else body.Append($"{element} __r = default!;\n").Append(Walk(item => $"__r = {item};")).Append("return __r;");
                        break;
                    case "Contains":
                        foreach (var i in appends.AsEnumerable().Reverse().Concat(prepends)) body.Append($"if ({eq}.Equals({Item(i)}, {x})) return true;\n");
                        body.Append($"return __UpContains({x});");
                        break;
                    case "Any":
                        body.Append("if (__UpCheap() >= 0) return true;\n");
                        if (appending1) body.Append("__UpFirst(out _); return true;");
                        else if (prepends.Count > 0) body.Append("return true;");
                        else body.Append(Walk(item => "return true;")).Append("return true;");
                        break;
                    default: // ElementAt
                        if (one && !appending1) body.Append($"if ({x} == 0) return {Item(prepends[0])}; if (__UpAt(unchecked({x} - 1), out var __v)) return __v; {notFound}");
                        else
                        {
                            if (appending1) body.Append($"if ({x} == 0) {{ if (__UpFirst(out var __f)) return __f; return {Item(appends[0])}; }}\n");
                            body.Append($"if ({x} >= 0) {{ int __i = {x};\n").Append(Walk(item => $"if (__i == 0) return {item}; __i--;")).Append($"}}\n{notFound}");
                        }
                        break;
                }
                break;
            case "DefaultIfEmpty":
                var d = steps[kStart].Args.Count == 1 ? $"__arg{kStart}_0" : "default!";
                switch (terminal)
                {
                    case "Last" or "LastOrDefault": body.Append($"if (__UpLast(out var __v)) return __v; return {d};"); break;
                    case "Contains":
                        body.Append($"int __c = __UpCheap(); if (__c >= 0) return __c > 0 ? __UpContains({x}) : {eq}.Equals({x}, {d});\nbool __any = false;\n")
                            .Append(UpWalk(item => $"__any = true; if ({eq}.Equals({item}, {x})) return true;")).Append($"if (!__any) return {eq}.Equals({x}, {d}); return false;");
                        break;
                    case "Any": body.Append("if (__UpCheap() >= 0) return true; __UpFirst(out _); return true;"); break;
                    default: body.Append($"if (__UpAt({x}, out var __v)) return __v; if ({x} == 0) return {d}; {notFound}"); break;
                }
                break;
            default: // Concat with an array or List operand
                var o = $"__arg{kStart}_0";
                var ol = $"global::System.Collections.Generic.IList<{element}> __ol = {o};";
                var oc = $"global::System.Collections.Generic.ICollection<{element}> __oc = {o};";
                body.AppendLine($"global::System.ArgumentNullException.ThrowIfNull({o}, \"second\");");
                switch (terminal)
                {
                    case "Count": body.Append($"{ol}\nreturn checked(__UpCheap() + __ol.Count);"); break;
                    case "Last" or "LastOrDefault": body.Append($"{ol}\nint __n = __ol.Count; if (__n > 0) return __ol[__n - 1]; if (__UpLast(out var __v)) return __v; {lastNotFound}"); break;
                    case "Contains": body.Append($"{oc}\nif (__UpContains({x})) return true; return __oc.Contains({x});"); break;
                    case "Any": body.Append($"{ol}\nint __c = __UpCheap(); if (__c >= 0) return checked(__c + __ol.Count) != 0; if (__UpFirst(out _)) return true; return __ol.Count > 0;"); break;
                    default:
                        body.Append($"{ol}\nif ({x} >= 0) {{ int __i = {x}; int __c = __UpCheap();\nif (__c >= 0) {{ if (__i < __c) {{ if (__UpAt(__i, out var __v)) return __v; }} __i -= __c; }}\nelse {{\n")
                            .Append(UpWalk(item => $"if (__i == 0) return {item}; __i--;")).Append($"}}\nint __n = __ol.Count; if (__i < __n) return __ol[__i]; }}\n{notFound}");
                        break;
                }
                break;
        }
        // Only the local functions the answer uses (an unused local function is a warning).
        var used = new StringBuilder();
        foreach (var function in funcs.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var name = function.Substring(function.IndexOf("__Up", StringComparison.Ordinal), function.IndexOf('(', function.IndexOf("__Up", StringComparison.Ordinal)) - function.IndexOf("__Up", StringComparison.Ordinal));
            if (body.ToString().Contains(name + "(")) used.AppendLine(function.TrimEnd('\r'));
        }
        body.Insert(checks.Length, used.ToString());
        var declarations = string.Join(", ", parameters);
        helper = inliner.InsertInto($"internal static {returnType} Query{id}({declarations})\n{{\n{body}\n}}", id);
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"{terminal} after {kind} over a {up}: answered by the iterators asking each other, as the BCL's overrides do";
        return true;
    }
}
