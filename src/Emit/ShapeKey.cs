using System.Text;

namespace LinqLite.Emit;

internal static class ShapeKey
{
    public static string Of(ChainPlan plan)
    {
        var key = new StringBuilder();
        Line(key, plan.ThroughSequence ? "Sequence" : plan.Root.ToString());
        Line(key, Canonical(plan.ElementType));
        if (plan.Collection is { } collection)
        {
            Line(key, Canonical(collection.Key(plan.ElementType)));
        }

        if (plan.Opening is { } opening)
        {
            Line(key, string.Join("|", opening.Method, Canonical(opening.Cell), opening.Filters, opening.Converts,
                opening.Shared));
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
            if (stage.OperandRoot is { } operand && RootTraits.Generated(operand))
            {
                Line(key, operand.ToString());
            }

            Reads(key, stage.Consumed);
            Later(key, stage);
            Line(key, stage.OperandShape.ToString());
            Body(key, stage.Inline);
        }

        Line(key, plan.Terminal.Kind.ToString());
        Line(key, Canonical(plan.Terminal.ResultType));
        Line(key, plan.Terminal.Arguments.Length.ToString());
        foreach (var argument in plan.Terminal.Arguments)
        {
            Line(key, argument.Name);
            Line(key, Canonical(argument.TypeText));
        }

        Reads(key, TerminalForms.SpellsSource(plan.Terminal.Kind) ? null : plan.Terminal.SourceElement);
        return key.ToString();
    }

    private static void Later(StringBuilder key, Stage stage)
    {
        if (stage.Origin is { } origin)
        {
            Line(key, "from " + origin);
        }

        if (!OperatorTraits.Later(stage.Operator))
        {
            return;
        }

        Line(key, stage.ParamName + "|" + stage.SourceName + "|" + stage.OperandRoot + "|" + stage.Quiet
            + "|" + stage.Width + "|" + stage.SortKey + "|" + stage.SignedKey);
        if (stage.OverArray)
        {
            Line(key, "over array");
        }

        foreach (var type in stage.TypeArguments)
        {
            Line(key, Canonical(type));
        }

        foreach (var argument in stage.Rest)
        {
            Line(key, argument.Kind + "|" + argument.ParamName + "|" + Canonical(argument.Type));
        }
    }

    // Sites with different bodies take different methods. The body is kept as written: a string literal has spaces.
    private static void Body(StringBuilder key, InlinedLambda? lambda)
    {
        if (lambda is not null)
        {
            Line(key, "inline " + lambda.Body);
        }
    }

    private static void Reads(StringBuilder key, string? consumed)
    {
        if (consumed is not null)
        {
            Line(key, "reads " + Canonical(consumed));
        }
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
