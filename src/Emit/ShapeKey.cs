using System.Text;

namespace LinqLite.Emit;

internal static class ShapeKey
{
    public static string Of(ChainPlan plan)
    {
        var key = new StringBuilder();
        Line(key, plan.Root.ToString());
        Line(key, plan.ElementType);
        Line(key, plan.TypeParameters.Length.ToString());
        foreach (var parameter in plan.TypeParameters)
        {
            Line(key, parameter.Name);
        }

        Line(key, plan.Stages.Length.ToString());
        foreach (var stage in plan.Stages)
        {
            Line(key, stage.Operator.ToString());
            Line(key, stage.ArgumentType);
            Line(key, stage.ResultElementType);
        }

        Line(key, plan.Terminal.Kind.ToString());
        Line(key, plan.Terminal.ResultType);
        Line(key, plan.Terminal.Arguments.Length.ToString());
        foreach (var argument in plan.Terminal.Arguments)
        {
            Line(key, argument.Name);
            Line(key, argument.TypeText);
        }

        return key.ToString();
    }

    private static void Line(StringBuilder key, string value) => key.Append(value).Append('\n');
}
