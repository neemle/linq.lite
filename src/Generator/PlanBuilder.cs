using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class PlanBuilder
{
    public static ChainPlan? Build(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        if (model.GetTypeInfo(walk.Root, cancellationToken).Type is not IArrayTypeSymbol { IsSZArray: true } root)
        {
            return null;
        }

        var types = new List<ITypeSymbol> { root.ElementType };
        var stages = ImmutableArray.CreateBuilder<Stage>();
        var element = TypeFormat.Text(root.ElementType);
        for (var index = 0; index < walk.Links.Length - 1; index++)
        {
            var call = LinqCall.Bind(model.GetSymbolInfo(walk.Links[index], cancellationToken).Symbol as IMethodSymbol);
            if (call?.Operator is not { } op || LinkLocation.Of(model, walk.Links[index], cancellationToken) is not { } location)
            {
                return null;
            }

            var input = call.Method.TypeArguments[0];
            var result = op == OperatorKind.Where ? input : call.Method.TypeArguments[1];
            if (TypeFormat.Text(input) != element)
            {
                return null;
            }

            types.Add(call.Method.Parameters[0].Type);
            types.Add(result);
            element = TypeFormat.Text(result);
            stages.Add(new Stage(op, TypeFormat.Text(call.Method.Parameters[0].Type), element, location));
        }

        var terminal = Terminal(model, walk, element, cancellationToken);
        var parameters = TypeParameterReader.Read(types);
        if (terminal is null || parameters is null || !types.All(type => TypeSupport.CanBeNamed(type, model.Compilation)))
        {
            return null;
        }

        var plan = new ChainPlan(RootKind.Array, TypeFormat.Text(root.ElementType), new EquatableArray<Stage>(stages.ToImmutable()), terminal, new EquatableArray<TypeParameter>(parameters.Value));
        return Emitter.Check(plan).Accepted ? plan : null;
    }

    private static Terminal? Terminal(SemanticModel model, ChainWalk walk, string element, CancellationToken cancellationToken)
    {
        var last = walk.Links[^1];
        var call = LinqCall.Bind(model.GetSymbolInfo(last, cancellationToken).Symbol as IMethodSymbol);
        if (call?.Terminal is not { } kind || LinkLocation.Of(model, last, cancellationToken) is not { } location)
        {
            return null;
        }

        var input = call.Method.IsGenericMethod ? TypeFormat.Text(call.Method.TypeArguments[0]) : "int";
        return input == element ? new Terminal(kind, TypeFormat.Text(call.Method.ReturnType), location) : null;
    }
}
