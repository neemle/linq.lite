using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Core.Ports;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// The Roslyn adapter of the plan port (docs/design-stage-composition.md, 2.3): the syntax and the semantic model of a call chain to a <see cref="PlanSet"/>. It reads the original syntax of the root and nothing the planner computed (10.1), so what it cannot
/// model is a <see cref="PlanOutOfScope"/> with the reason in the front's own words, never a guess: the old planner keeps such a site.
/// A terminal in the middle of the chain (`x.ToArray().Select(f).Count()`) is a unit of its own with a nested id, inner first, and the unit that uses its result takes it as <see cref="UnitResultArgument"/> (2.6).
/// </summary>
public sealed class PlanReader(SemanticModel model, Func<SiteId, InvocationExpressionSyntax?> locate, ReadOptions? options = null) : IPlanSource
{
    public PlanOutcome Read(SiteId site) => locate(site) is { } root ? Read(root, model, site, options) : new PlanOutOfScope($"there is no site {site}");

    public static PlanOutcome Read(InvocationExpressionSyntax root, SemanticModel model, SiteId site, ReadOptions? options = null)
    {
        var units = ImmutableArray.CreateBuilder<PlanUnit>();
        var reading = new UnitReader(model, options ?? ReadOptions.Default, site, units);
        return reading.Read(root, site) is { } why ? new PlanOutOfScope(why) : new PlanRead(new PlanSet(units.ToImmutable()));
    }

    internal static readonly string[] Terminals =
        ["Any", "All", "Count", "LongCount", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "ToHashSet", "Single", "SingleOrDefault", "Contains", "ToArray", "ToList", "Sum", "Min", "Max", "Average", "Aggregate",
         "ToDictionary", "MinBy", "MaxBy", "ToLookup", "SequenceEqual"];

    internal static bool IsChainCall(SemanticModel model, ExpressionSyntax node, out InvocationExpressionSyntax call, out IMethodSymbol method)
    {
        call = null!; method = null!;
        if (node is not InvocationExpressionSyntax invocation || model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol symbol) return false;
        if (!FrameworkLinqSymbols.IsFrameworkLinq(symbol) || symbol.ContainingType.Name != "Enumerable" || symbol.Name is "Range" or "Repeat" or "Empty") return false;
        (call, method) = (invocation, symbol);
        return true;
    }

    private sealed class UnitReader(SemanticModel model, ReadOptions options, SiteId outerSite, ImmutableArray<PlanUnit>.Builder units)
    {
        private int ordinal;

        /// <summary>Reads the chain that ends in <paramref name="root"/> as the unit <paramref name="site"/>: its nested units first, then itself. Returns the reason when the chain cannot be modelled.</summary>
        internal string? Read(InvocationExpressionSyntax root, SiteId site)
        {
            var spine = new List<(InvocationExpressionSyntax Call, IMethodSymbol Method)>();
            if (Walk(root, spine, out var cursor) is { } walked) return walked;
            spine.Reverse();
            if (spine.Count == 0 || spine[^1].Call != root) return "the site is not a call of framework LINQ";
            var terminal = spine[^1];
            if (!PlanReader.Terminals.Contains(terminal.Method.Name)) return $"{terminal.Method.Name} is not a terminal of the chain";
            // What has no plan record is refused by name before anything is read, so a nested unit is never made for a chain that cannot be modelled.
            if (terminal.Method.Name is not ("Count" or "LongCount" or "Any" or "All" or "Single" or "SingleOrDefault" or "MinBy" or "MaxBy" or "Aggregate" or "Sum" or "Average" or "Min" or "Max" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "Contains" or "ToArray" or "ToList" or "ToHashSet" or "ToDictionary" or "SequenceEqual")) return terminal.Method.Name == "ToLookup" ? "ToLookup: it returns the BCL's Lookup, which needs the Runtime Lookup and Grouping of design 10.3b (lane B, B4 and B5); the old planner keeps it" : $"the terminal {terminal.Method.Name} has no plan record yet";
            if (Unmodelled(spine) is { } unmodelled) return $"the operator {unmodelled.Name} has no plan record yet";
            if (spine.Any(s => s.Method.TypeArguments.Length == 0 && !(s.Call == terminal.Call && IsNumericTerminal(s.Method)))) return $"{spine.First(s => s.Method.TypeArguments.Length == 0 && !(s.Call == terminal.Call && IsNumericTerminal(s.Method))).Method.Name} is not generic in its source";
            if (UnorderedNames(spine) is { } unordered) return unordered;
            if (IsStaged(spine) && HasEffectfulDelegate(spine))
                return "a delegate argument that runs code would be evaluated where the helper is called";
            var types = new TypeCatalog();
            var slots = new LambdaSlots(model, types, options.InlineLambdas);
            var arguments = new List<CallArgument>();

            var (source, sourceArgument, failure) = ReadSource(cursor, spine[0].Method, site, types);
            if (failure != null) return failure;
            arguments.Add(sourceArgument!);

            var operators = ImmutableArray.CreateBuilder<Operator>();
            foreach (var (call, method) in spine.Take(spine.Count - 1))
            {
                if (ReadStage(call, method, slots, types, arguments) is not { } read) return Why;
                operators.Add(read);
            }
            var terminalRead = ReadTerminal(terminal.Call, terminal.Method, slots, types, arguments);
            if (terminalRead == null) return Why;
            foreach (var step in spine) if (!Usable(step.Method, types)) return $"a type of {step.Method.Name} cannot be named from the helper";
            if (types.Refusal is { } refusal) return refusal;
            var typeParameters = types.TypeParameters();
            if (types.Refusal is { } late) return late;
            var captures = slots.Captures();
            arguments.AddRange(captures.Select(c => (CallArgument)new TextArgument(c.Argument)));
            arguments.AddRange(slots.DelegateArguments().Select(d => (CallArgument)new TextArgument(d)));
            var context = new PlanContext(site, IsChecked(root));
            var plan = new QueryPlan(context, source!, operators.ToImmutable(), terminalRead, typeParameters, captures)
            {
                Staged = IsStaged(spine),
            };
            if (plan.Staged && ConcatLimit.StagedOperands(plan) >= ConcatLimit.MostStaged)
                return ConcatLimit.StagedReason;
            units.Add(new PlanUnit(site, plan, [.. Packed(plan, arguments)]));
            return null;
        }

        private static List<CallArgument> Packed(QueryPlan plan, List<CallArgument> arguments)
        {
            var parts = 1 + plan.Operators.Length;
            if (!PackedRun.Applies(plan) || arguments.Take(parts).Any(a => a is not TextArgument)) return arguments;
            var texts = arguments.Take(parts).Select(a => ((TextArgument)a).Text);
            var array = $"new {PackedRun.ArrayType(plan.Source.Element.Display)} {{ {string.Join(", ", texts)} }}";
            return [new TextArgument(array), .. arguments.Skip(parts)];
        }

        private string? Walk(
            InvocationExpressionSyntax root, List<(InvocationExpressionSyntax Call, IMethodSymbol Method)> spine,
            out ExpressionSyntax cursor)
        {
            cursor = root;
            var concats = 0;
            while (true)
            {
                cursor = Unparenthesized(cursor);
                if (!IsChainCall(model, cursor, out var call, out var method) || AtBoundary(root, call, method))
                    return null;
                spine.Add((call, method));
                if (method.Name == "Concat" && ++concats >= ConcatLimit.Most) return ConcatLimit.Reason;
                if (CallReceiver.Of(call, method) is not { } received) return "a call of the chain has no receiver";
                cursor = received;
            }
        }

        private bool AtBoundary(
            InvocationExpressionSyntax root, InvocationExpressionSyntax call, IMethodSymbol method) =>
            call != root
            && (options.OverriddenText?.Invoke(call) != null || PlanReader.Terminals.Contains(method.Name));

        private string Why = "";

        private bool Usable(IMethodSymbol method, TypeCatalog types) =>
            TypeAdmission.Usable(method.ReturnType) && method.TypeArguments.All(TypeAdmission.Usable) && (method.ReducedFrom ?? method).Parameters.All(p => TypeAdmission.Usable(p.Type));

        private bool IsChecked(SyntaxNode node)
        {
            foreach (var ancestor in node.Ancestors())
            {
                if (ancestor is CheckedExpressionSyntax expression) return expression.IsKind(SyntaxKind.CheckedExpression);
                if (ancestor is CheckedStatementSyntax statement) return statement.IsKind(SyntaxKind.CheckedStatement);
            }
            return model.Compilation.Options is CSharpCompilationOptions { CheckOverflow: true };
        }

        private static ExpressionSyntax Unparenthesized(ExpressionSyntax expression)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            return expression;
        }

        // The arguments of a call that are not the receiver: all of them for an extension call written with the dot, all but the first for a call of the static method.
        private static IEnumerable<ArgumentSyntax> ArgumentsOf(InvocationExpressionSyntax call, IMethodSymbol method) => method.ReducedFrom != null ? call.ArgumentList.Arguments : call.ArgumentList.Arguments.Skip(1);

        private static IReadOnlyList<IParameterSymbol> ParametersOf(IMethodSymbol method) => method.ReducedFrom != null ? method.Parameters : [.. method.Parameters.Skip(1)];

        // The source of the chain: a nested terminal (a unit of its own), an expression already rewritten by the old planner, or the expression as it is written. Its class comes from its static type.
        private (Source? Source, CallArgument? Argument, string? Failure) ReadSource(ExpressionSyntax node, IMethodSymbol first, SiteId site, TypeCatalog types)
        {
            if (node is InvocationExpressionSyntax generator && model.GetSymbolInfo(generator).Symbol is IMethodSymbol { Name: "Range" or "Repeat" or "Empty" } generating && FrameworkLinqSymbols.IsFrameworkLinq(generating))
                return (null, null, $"the source is Enumerable.{generating.Name}, which has no plan record yet");
            CallArgument argument;
            if (options.OverriddenText?.Invoke(node) is { } overridden) argument = new TextArgument(overridden);
            else if (IsChainCall(model, node, out var inner, out _) && PlanReader.Terminals.Contains(((IMethodSymbol)model.GetSymbolInfo(inner).Symbol!).Name))
            {
                var innerSite = SiteId.Nested(outerSite, ++ordinal);
                if (Read(inner, innerSite) is { } why) return (null, null, "a terminal inside the chain: " + why);
                argument = new UnitResultArgument(innerSite);
            }
            else argument = new TextArgument(node.ToString());
            if (model.GetTypeInfo(node).Type is not { } type || !TypeAdmission.Usable(type)) return (null, null, "the type of the source cannot be named from the helper");
            if (ElementOf(type) is not { } element || !SymbolEqualityComparer.Default.Equals(element, ElementTypeOfCall(first))) return (null, null, $"the element type of the source ({ElementOf(type)?.ToDisplayString()}) is not the type argument of the first call ({ElementTypeOfCall(first).ToDisplayString()})");
            return (ClassOf(type, types.Element(element), types), argument, null);
        }

        // The element type a call reads from its source: the first type argument of a generic call, the T of the `IEnumerable<T>` of Sum, Average, Min and Max over a numeric type (they are not generic).
        private static ITypeSymbol ElementTypeOfCall(IMethodSymbol method) =>
            method.TypeArguments.Length > 0 ? method.TypeArguments[0] : ((INamedTypeSymbol)(method.ReducedFrom ?? method).Parameters[0].Type).TypeArguments[0];

        private static bool IsNumber(ITypeSymbol? type) => type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal;

        // int, long, float, double or decimal, or one of them as a nullable (`int?`).
        private static bool IsNumeric(ITypeSymbol? type) => IsNumber(type) || IsNullableNumber(type);

        private static bool IsNullableNumber(ITypeSymbol? type) => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } && IsNumber(inner);

        // The overloads of Sum, Average, Min and Max over IEnumerable<int>, IEnumerable<long>, ... have no type argument.
        private static bool IsNumericTerminal(IMethodSymbol method) => method.Name is "Sum" or "Average" or "Min" or "Max" && method.Parameters.Length + (method.ReducedFrom != null ? 1 : 0) == 1 && method.Parameters.Length <= 1 && IsNumeric(ElementTypeOfCall(method));

        // The element type of an IEnumerable<T> the type is: an array's, or the one construction of IEnumerable<T> among its interfaces (none or two: null).
        private static ITypeSymbol? ElementOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol { Rank: 1 } array) return array.ElementType;
            var constructions = InterfacesOf(type).Where(i => i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T).Distinct(SymbolEqualityComparer.Default).ToList();
            return constructions.Count == 1 ? ((INamedTypeSymbol)constructions[0]!).TypeArguments[0] : null;
        }

        private static Source ClassOf(ITypeSymbol type, ElementType element, TypeCatalog types)
        {
            if (type is IArrayTypeSymbol) return new ArraySource(element);
            if (SourceClassifier.IsListType(type)) return new ListSource(element);
            if (SourceClassifier.IsUserSealedIList(type)) return new UserSealedIListSource(element, types.Spell(type));
            if (SourceClassifier.IsUserSealedCollection(type)) return new UserSealedCollectionSource(element, types.Spell(type));
            var isList = Implements(type, "System.Collections.Generic.IList<T>");
            return new OpaqueSource(element, isList || Implements(type, "System.Collections.Generic.ICollection<T>"), isList);
        }

        // The interfaces a type is, itself included: for a type parameter the ones of its constraints (Roslyn lists none for it).
        private static IEnumerable<INamedTypeSymbol> InterfacesOf(ITypeSymbol type) => type switch
        {
            ITypeParameterSymbol parameter => parameter.ConstraintTypes.SelectMany(InterfacesOf),
            INamedTypeSymbol named => named.AllInterfaces.Add(named),
            _ => type.AllInterfaces,
        };

        private static bool Implements(ITypeSymbol type, string definition) => InterfacesOf(type).Any(i => i.OriginalDefinition.ToDisplayString() == definition);

        private int appended;

        private static readonly string[] Operators =
            ["Where", "Select", "Append", "Prepend", "DefaultIfEmpty", "Concat"];

        private static IMethodSymbol? Unmodelled(List<(InvocationExpressionSyntax Call, IMethodSymbol Method)> spine) =>
            spine.Take(spine.Count - 1).Select(s => s.Method).FirstOrDefault(m => !Operators.Contains(m.Name));

        private static bool IsSequenceOf(ITypeSymbol type, ITypeSymbol element) =>
            ElementOf(type) is { } item && SymbolEqualityComparer.Default.Equals(item, element);

        private static bool Named([NotNullWhen(true)] ITypeSymbol? type) => type != null && TypeAdmission.Usable(type);

        private Operator? ReadConcat(
            InvocationExpressionSyntax call, IMethodSymbol method, List<ArgumentSyntax> arguments,
            TypeCatalog types, List<CallArgument> callArguments)
        {
            if (arguments is not [{ NameColon: null, RefKindKeyword.RawKind: 0 }])
                return Fail<Operator>("the argument of Concat is not one plain sequence");
            var expression = arguments[0].Expression;
            var type = model.GetTypeInfo(expression).Type;
            if (!Named(type) || !IsSequenceOf(type, method.TypeArguments[0]))
                return Fail<Operator>("the type of the operand of Concat cannot be named from the helper");
            var element = types.Element(method.TypeArguments[0]);
            callArguments.Add(new TextArgument(expression.ToString()));
            var slot = new ValueSlot("operand" + appended++, element, InPlaceFree(expression));
            return new ConcatOp(slot, ClassOf(type, element, types));
        }

        private bool IsStaged(List<(InvocationExpressionSyntax Call, IMethodSymbol Method)> spine) =>
            spine.Skip(1).Any(step => ArgumentsOf(step.Call, step.Method).Any(IsEvaluated));

        private bool IsEvaluated(ArgumentSyntax argument) =>
            argument.Expression is not LambdaExpressionSyntax && !InPlaceFree(argument.Expression);

        private bool HasEffectfulDelegate(List<(InvocationExpressionSyntax Call, IMethodSymbol Method)> spine) =>
            spine.Any(step => ArgumentsOf(step.Call, step.Method).Any(a => a.Expression is not LambdaExpressionSyntax
                && !InPlaceFree(a.Expression)
                && model.GetTypeInfo(a.Expression).ConvertedType is { TypeKind: TypeKind.Delegate }));

        private string? UnorderedNames(List<(InvocationExpressionSyntax Call, IMethodSymbol Method)> spine) =>
            spine.Any(step => step.Call.ArgumentList.Arguments.Any(a => a.NameColon != null)
                && step.Call.ArgumentList.Arguments.Any(IsEvaluated))
                ? "a call names its arguments and evaluates one of them: the source order is not the parameter order"
                : null;

        private bool InPlaceFree(ExpressionSyntax expression)
        {
            expression = Unparenthesized(expression);
            var read = expression is IdentifierNameSyntax
                && model.GetSymbolInfo(expression).Symbol is ILocalSymbol or IParameterSymbol;
            var constant = expression is LiteralExpressionSyntax || model.GetConstantValue(expression).HasValue;
            return (read || constant)
                && model.GetConversion(expression) is { IsImplicit: true, IsUserDefined: false }
                && model.GetTypeInfo(expression).Type is not { TypeKind: TypeKind.Dynamic };
        }

        private Operator? ReadStage(
            InvocationExpressionSyntax call, IMethodSymbol method, LambdaSlots slots, TypeCatalog types,
            List<CallArgument> callArguments)
        {
            var evaluated = ArgumentsOf(call, method).Where(a => a.Expression is not LambdaExpressionSyntax);
            if (evaluated.Any(a => HasDynamic(a.Expression)))
                return Fail<Operator>("an argument holds a dynamic value, which the generated source must not hold");
            return method.Name == "Concat"
                ? ReadConcat(call, method, ArgumentsOf(call, method).ToList(), types, callArguments)
                : ReadOperator(call, method, slots, types, callArguments);
        }

        private bool HasDynamic(ExpressionSyntax expression) => expression.DescendantNodesAndSelf()
            .OfType<ExpressionSyntax>().Any(node => model.GetTypeInfo(node).Type is { TypeKind: TypeKind.Dynamic });

        private Operator? ReadOperator(InvocationExpressionSyntax call, IMethodSymbol method, LambdaSlots slots, TypeCatalog types, List<CallArgument> callArguments)
        {
            if (method.Name is not ("Where" or "Select" or "Append" or "Prepend" or "DefaultIfEmpty")) return Fail<Operator>($"the operator {method.Name} has no plan record yet");
            var arguments = ArgumentsOf(call, method).ToList();
            if (method.Name == "DefaultIfEmpty")
            {
                if (arguments.Count > 1 || arguments.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return Fail<Operator>("the argument of DefaultIfEmpty is not one plain value");
                if (arguments.Count == 0) return new DefaultIfEmptyOp(null);
                callArguments.Add(new TextArgument(arguments[0].Expression.ToString()));
                var element = types.Element(method.TypeArguments[0]);
                var plain = InPlaceFree(arguments[0].Expression);
                return new DefaultIfEmptyOp(new ValueSlot("element" + appended++, element, plain));
            }
            if (method.Name is "Append" or "Prepend")
            {
                if (arguments.Count != 1 || arguments[0].NameColon != null || arguments[0].RefKindKeyword.RawKind != 0) return Fail<Operator>($"the argument of {method.Name} is not one plain value");
                callArguments.Add(new TextArgument(arguments[0].Expression.ToString()));
                var element = types.Element(method.TypeArguments[0]);
                var value = new ValueSlot("element" + appended++, element, InPlaceFree(arguments[0].Expression));
                return method.Name == "Append" ? new AppendOp(value) : new PrependOp(value);
            }
            var parameters = ParametersOf(method);
            if (arguments.Count != 1 || arguments[0].NameColon != null || arguments[0].RefKindKeyword.RawKind != 0 || parameters.Count != 1) return Fail<Operator>($"the arguments of {method.Name} are not the one plain lambda");
            var input = types.Element(method.TypeArguments[0]);
            var isWhere = method.Name == "Where";
            var output = isWhere ? new ElementType("bool") : types.Element(method.TypeArguments[1]);
            var slot = slots.Read(arguments[0], parameters[0], input, output, isWhere, out var failure);
            if (slot == null) return Fail<Operator>($"{method.Name}: {failure}");
            return isWhere ? new WhereOp(slot) : new SelectOp(slot);
        }

        // Sum, Average, Min and Max over a numeric type that is not nullable: the overload over IEnumerable<T> (no argument) or the one with a selector (one lambda whose result is that type).
        private Terminal? ReadNumeric(IMethodSymbol method, List<ArgumentSyntax> written, IReadOnlyList<IParameterSymbol> parameters, ElementType input, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            ITypeSymbol? selected;
            if (written.Count == 0 && parameters.Count == 0) selected = ElementTypeOfCall(method);
            else if (written.Count == 1 && parameters.Count == 1 && parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod: { Parameters.Length: 1 } invoke }) selected = invoke.ReturnType;
            else if (method.Name is "Min" or "Max" && written.Count == 1 && parameters.Count == 1) selected = null;
            else return Fail<Terminal>($"{method.Name}: the overload is not the one over a numeric type or the one with a selector");
            // Min and Max of any other type compare with a comparer (Min.cs, Max.cs).
            if (method.Name is "Min" or "Max" && !IsNumeric(selected)) return ReadGenericExtreme(method, written, parameters, input, slots, types, arguments);
            if (!IsNumeric(selected)) return Fail<Terminal>($"{method.Name}: the type {selected?.ToDisplayString()} is not int, long, float, double or decimal or a nullable of one of them (other types have no rule yet)");
            var nullable = IsNullableNumber(selected);
            var kind = types.Element(nullable ? ((INamedTypeSymbol)selected!).TypeArguments[0] : selected!);
            var shown = types.Element(selected!);
            LambdaSlot? selector = null;
            if (written.Count == 1)
            {
                selector = slots.Read(written[0], parameters[0], input, shown, false, out var failure);
                if (selector == null) return Fail<Terminal>($"{method.Name}: {failure}");
            }
            return method.Name switch
            {
                "Sum" => new SumT(kind.Display, selector, nullable),
                "Average" => new AverageT(kind.Display, selector, nullable),
                "Min" => new MinT(kind.Display, selector, nullable),
                _ => new MaxT(kind.Display, selector, nullable),
            };
        }

        // `default(T) is null`, which the BCL decides at JIT time: a reference type or a nullable value type. A type parameter of the enclosing method is not known (null).
        private static bool? AcceptsNull(ITypeSymbol type) => type switch
        {
            ITypeParameterSymbol => null,
            INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } => true,
            _ => type.IsReferenceType ? true : type.IsValueType ? false : null,
        };

        // Min and Max of a type with no numeric overload: Min<T>(source), Min<T>(source, comparer), Min<TSource, TResult>(source, selector).
        private Terminal? ReadGenericExtreme(IMethodSymbol method, List<ArgumentSyntax> written, IReadOnlyList<IParameterSymbol> parameters, ElementType input, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            var max = method.Name == "Max";
            var selectorForm = written.Count == 1 && parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod: { Parameters.Length: 1 } };
            var compared = selectorForm ? ((INamedTypeSymbol)parameters[0].Type).DelegateInvokeMethod!.ReturnType : ElementTypeOfCall(method);
            if (AcceptsNull(compared) is not { } acceptsNull) return Fail<Terminal>($"{method.Name}: whether {compared.ToDisplayString()} accepts null is not known (a type parameter)");
            var type = types.Element(compared);
            if (selectorForm)
            {
                var selector = slots.Read(written[0], parameters[0], input, type, false, out var failure);
                return selector == null ? Fail<Terminal>($"{method.Name}: {failure}") : new ExtremeT(max, type, acceptsNull, selector);
            }
            ValueSlot? comparer = null;
            if (written.Count == 1)
            {
                arguments.Add(new TextArgument(written[0].Expression.ToString()));
                comparer = new ValueSlot("comparer", new ElementType("global::System.Collections.Generic.IComparer<" + type.Display + ">"));
            }
            return new ExtremeT(max, type, acceptsNull, null, comparer);
        }

        // MinBy(keySelector[, comparer]) and MaxBy.
        private Terminal? ReadExtremeBy(IMethodSymbol method, List<ArgumentSyntax> written, IReadOnlyList<IParameterSymbol> parameters, ElementType input, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            if (written.Count is < 1 or > 2 || parameters.Count != written.Count) return Fail<Terminal>($"{method.Name}: the overload is not one of Min.cs and Max.cs");
            var element = ElementTypeOfCall(method);
            var key = method.TypeArguments[1];
            if (AcceptsNull(key) is not { } keyAcceptsNull || AcceptsNull(element) is not { } elementAcceptsNull) return Fail<Terminal>($"{method.Name}: whether the key or the element type accepts null is not known (a type parameter)");
            var keyType = types.Element(key);
            var selector = slots.Read(written[0], parameters[0], input, keyType, false, out var failure);
            if (selector == null) return Fail<Terminal>($"{method.Name}: {failure}");
            ValueSlot? comparer = null;
            if (written.Count == 2)
            {
                arguments.Add(new TextArgument(written[1].Expression.ToString()));
                comparer = new ValueSlot("comparer", new ElementType("global::System.Collections.Generic.IComparer<" + keyType.Display + ">"));
            }
            return new ExtremeByT(method.Name == "MaxBy", keyType, keyAcceptsNull, elementAcceptsNull, selector, comparer);
        }

        private static bool IsEqualityComparer(ITypeSymbol type) => type is INamedTypeSymbol { OriginalDefinition.Name: "IEqualityComparer", TypeArguments.Length: 1 };

        private static bool IsSelector(ITypeSymbol type) => type is INamedTypeSymbol { DelegateInvokeMethod: { Parameters.Length: 1 } };

        // ToDictionary(keySelector[, comparer]) and ToDictionary(keySelector, elementSelector[, comparer]); the forms over pairs are the Dictionary constructor.
        private Terminal? ReadToDictionary(IMethodSymbol method, List<ArgumentSyntax> written, IReadOnlyList<IParameterSymbol> parameters, ElementType input, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            if (parameters.Count == 0 || !IsSelector(parameters[0].Type) || parameters.Count != written.Count) return Fail<Terminal>("ToDictionary: the forms over pairs are the Dictionary constructor, which has no rule yet (the old planner keeps them)");
            var key = types.Element(method.TypeArguments[1]);
            var keySelector = slots.Read(written[0], parameters[0], input, key, false, out var failure);
            if (keySelector == null) return Fail<Terminal>($"ToDictionary: {failure}");
            var at = 1;
            ElementType? value = null;
            LambdaSlot? elementSelector = null;
            if (written.Count > at && IsSelector(parameters[at].Type))
            {
                value = types.Element(method.TypeArguments[2]);
                elementSelector = slots.Read(written[at], parameters[at], input, value, false, out failure);
                if (elementSelector == null) return Fail<Terminal>($"ToDictionary: {failure}");
                at++;
            }
            ValueSlot? comparer = null;
            if (written.Count > at)
            {
                if (written.Count != at + 1 || !IsEqualityComparer(parameters[at].Type)) return Fail<Terminal>("ToDictionary: the overload is not one of ToCollection.cs");
                arguments.Add(new TextArgument(written[at].Expression.ToString()));
                comparer = new ValueSlot("comparer", new ElementType("global::System.Collections.Generic.IEqualityComparer<" + key.Display + ">"));
            }
            return new ToDictionaryT(key, value ?? input, keySelector, elementSelector, comparer);
        }

        // Aggregate(func), Aggregate(seed, func), Aggregate(seed, func, resultSelector).
        private Terminal? ReadAggregate(IMethodSymbol method, List<ArgumentSyntax> written, IReadOnlyList<IParameterSymbol> parameters, ElementType input, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            if (written.Count is < 1 or > 3 || parameters.Count != written.Count) return Fail<Terminal>("Aggregate: the overload is not one of Aggregate.cs");
            var accumulate = written.Count == 1 ? input : types.Element(method.TypeArguments[1]);
            ValueSlot? seed = null;
            var at = 0;
            if (written.Count > 1)
            {
                arguments.Add(new TextArgument(written[0].Expression.ToString()));
                seed = new ValueSlot("seed", accumulate);
                at = 1;
            }
            var func = slots.Read(written[at], parameters[at], accumulate, input, accumulate, false, out var failure);
            if (func == null) return Fail<Terminal>($"Aggregate: {failure}");
            LambdaSlot? resultSelector = null;
            if (written.Count == 3)
            {
                resultSelector = slots.Read(written[2], parameters[2], accumulate, types.Element(method.TypeArguments[2]), false, out failure);
                if (resultSelector == null) return Fail<Terminal>($"Aggregate: {failure}");
            }
            return new AggregateT(func, seed, resultSelector);
        }

        private T? Fail<T>(string why) where T : class
        {
            Why = why;
            return null;
        }

        private Terminal? ReadTerminal(InvocationExpressionSyntax call, IMethodSymbol method, LambdaSlots slots, TypeCatalog types, List<CallArgument> arguments)
        {
            var written = ArgumentsOf(call, method).ToList();
            var parameters = ParametersOf(method);
            if (written.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0) || written.Count != parameters.Count) return Fail<Terminal>($"the arguments of {method.Name} are not plain");
            var input = types.Element(ElementTypeOfCall(method));
            LambdaSlot? Predicate()
            {
                if (written.Count == 0) return null;
                var slot = slots.Read(written[0], parameters[0], input, new ElementType("bool"), true, out var failure);
                if (slot == null) Why = $"{method.Name}: {failure}";
                return slot;
            }
            switch (method.Name)
            {
                case "Count" or "LongCount" or "Any" or "All" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault":
                    if (written.Count > 1 || written.Count == 1 && parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod: { Parameters.Length: 1 } }) return Fail<Terminal>($"{method.Name}: the overload is not the one of a predicate");
                    var predicate = Predicate();
                    if (written.Count == 1 && predicate == null) return null;
                    if (method.Name == "All") return predicate == null ? Fail<Terminal>("All takes a predicate") : new AllT(predicate);
                    return method.Name switch
                    {
                        "Count" or "LongCount" => new CountT(predicate, method.Name == "LongCount"),
                        "Any" => new AnyT(predicate),
                        "First" or "FirstOrDefault" => new FirstT(method.Name == "FirstOrDefault", predicate),
                        _ => new LastT(method.Name == "LastOrDefault", predicate),
                    };
                case "Single" or "SingleOrDefault":
                    {
                        // Single(), Single(predicate), SingleOrDefault(), SingleOrDefault(defaultValue), SingleOrDefault(predicate), SingleOrDefault(predicate, defaultValue).
                        var isPredicate = written.Count > 0 && parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod: { Parameters.Length: 1 } };
                        var hasDefault = written.Count == 2 || written.Count == 1 && !isPredicate;
                        if (written.Count > 2 || written.Count == 2 && !isPredicate) return Fail<Terminal>($"{method.Name}: the overload is not one of Single.cs");
                        var matched = isPredicate ? Predicate() : null;
                        if (isPredicate && matched == null) return null;
                        ValueSlot? fallback = null;
                        if (hasDefault)
                        {
                            arguments.Add(new TextArgument(written[^1].Expression.ToString()));
                            fallback = new ValueSlot("defaultValue", input);
                        }
                        return new SingleT(method.Name == "SingleOrDefault", matched, fallback);
                    }
                case "ToHashSet":
                    {
                        if (written.Count > 1 || written.Count == 1 && !IsEqualityComparer(parameters[0].Type)) return Fail<Terminal>("ToHashSet: the overload is not one of ToCollection.cs");
                        if (written.Count == 0) return new ToHashSetT();
                        arguments.Add(new TextArgument(written[0].Expression.ToString()));
                        return new ToHashSetT(new ValueSlot("comparer", new ElementType("global::System.Collections.Generic.IEqualityComparer<" + input.Display + ">")));
                    }
                case "ToDictionary":
                    return ReadToDictionary(method, written, parameters, input, slots, types, arguments);
                case "SequenceEqual":
                    {
                        if (written.Count is < 1 or > 2 || parameters.Count != written.Count || written.Count == 2 && !IsEqualityComparer(parameters[1].Type)) return Fail<Terminal>("SequenceEqual: the overload is not one of SequenceEqual.cs");
                        arguments.Add(new TextArgument(written[0].Expression.ToString()));
                        ValueSlot? comparer = null;
                        if (written.Count == 2)
                        {
                            arguments.Add(new TextArgument(written[1].Expression.ToString()));
                            comparer = new ValueSlot("comparer", new ElementType("global::System.Collections.Generic.IEqualityComparer<" + input.Display + ">"));
                        }
                        return new SequenceEqualT(new ValueSlot("second", new ElementType("global::System.Collections.Generic.IEnumerable<" + input.Display + ">")), comparer);
                    }
                case "MinBy" or "MaxBy":
                    return ReadExtremeBy(method, written, parameters, input, slots, types, arguments);
                case "Aggregate":
                    return ReadAggregate(method, written, parameters, input, slots, types, arguments);
                case "Sum" or "Average" or "Min" or "Max":
                    return ReadNumeric(method, written, parameters, input, slots, types, arguments);
                case "ElementAt" or "ElementAtOrDefault":
                    if (written.Count != 1 || parameters[0].Type.SpecialType != SpecialType.System_Int32) return Fail<Terminal>($"{method.Name}: the index is not an int");
                    arguments.Add(new TextArgument(written[0].Expression.ToString()));
                    return new ElementAtT(new ValueSlot("index", new ElementType("int")), method.Name == "ElementAtOrDefault");
                case "Contains":
                    if (written.Count != 1) return Fail<Terminal>("Contains with a comparer is not modelled");
                    arguments.Add(new TextArgument(written[0].Expression.ToString()));
                    return new ContainsT(new ValueSlot("value", input));
                case "ToArray" or "ToList":
                    if (written.Count != 0) return Fail<Terminal>($"{method.Name} takes no argument");
                    return method.Name == "ToArray" ? new ToArrayT() : new ToListT();
                default:
                    return Fail<Terminal>($"the terminal {method.Name} has no plan record yet");
            }
        }
    }
}
