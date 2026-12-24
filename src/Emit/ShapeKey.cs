using System.Text;

namespace LinqLite.Emit;

internal static class ShapeKey
{
    public static string Of(ChainPlan plan)
    {
        var key = new StringBuilder();
        Line(key, plan.Root.ToString());
        Line(key, Canonical(plan.ElementType));
        if (plan.Collection is { } collection)
        {
            Line(key, Canonical(collection.Key(plan.ElementType)));
        }

        if (plan.Opening is { } opening)
        {
            Line(key, string.Join("|", opening.Method, Canonical(opening.Cell), opening.Filters, opening.Converts,
                opening.Reinterpretable));
        }

        Line(key, plan.TypeParameters.Length.ToString());
        foreach (var parameter in plan.TypeParameters)
        {
            Line(key, parameter.Name);
        }

        Line(key, plan.Stages.Length.ToString());
        foreach (var stage in plan.Stages)
        {
            Line(key, stage.Operator.ToString());
            Line(key, Canonical(stage.ArgumentType));
            Line(key, Canonical(stage.ResultElementType));
            Line(key, stage.OperandShape.ToString());
        }

        Line(key, plan.Terminal.Kind.ToString());
        Line(key, Canonical(plan.Terminal.ResultType));
        Line(key, plan.Terminal.Arguments.Length.ToString());
        foreach (var argument in plan.Terminal.Arguments)
        {
            Line(key, argument.Name);
            Line(key, Canonical(argument.TypeText));
        }

        return key.ToString();
    }

    private static string Canonical(string type)
    {
        var text = new StringBuilder(type.Length);
        var spaced = false;
        foreach (var letter in type)
        {
            if (letter == ' ')
            {
                spaced = true;
                continue;
            }

            if (spaced && text.Length > 0 && TypeText.IsNamePart(text[^1]) && TypeText.IsNamePart(letter))
            {
                text.Append(' ');
            }

            spaced = false;
            text.Append(letter);
        }

        return text.ToString();
    }

    private static void Line(StringBuilder key, string value) => key.Append(value).Append('\n');
}
