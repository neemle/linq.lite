using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Generator;

namespace LinqLite.Integration.Tests;

internal static partial class PlanCorpus
{
    public static readonly Location OneLocation = new(1, "one-location", "Program.cs(1,1)");

    public static IReadOnlyList<ChainPlan> Rows() =>
    [
        .. Enum.GetValues<TerminalKind>().SelectMany(terminal => new[] { RootKind.Array, RootKind.List }
            .SelectMany(root => EmitterPlans.Chains.SelectMany(chain => new[]
            {
                EmitterPlans.Build(chain, terminal),
                EmitterPlans.Generic(chain, terminal),
            }.Select(plan => plan with { Root = root }))))
            .Where(plan => Emitter.Check(plan).Accepted),
    ];

    public static IReadOnlyList<ChainPlan> Programs() =>
    [
        .. ShapeSharingPrograms.Shared.Select(row => row.Statements)
            .Concat(ShapeSharingPrograms.Apart.Select(row => row.Statements))
            .Select(ShapeSharingPrograms.Source)
            .Append(DocumentCorpus.Source)
            .SelectMany(Of)
            .Distinct(),
    ];

    public static IReadOnlyList<ChainPlan> Of(string source) => OfFiles([source]);

    public static IReadOnlyList<ChainPlan> OfFiles(IReadOnlyList<string> sources) =>
    [
        .. Harness.Rerun(sources, sources).Values(TrackingNames.Plans).OfType<ChainPlan>().Distinct(),
    ];

    public static ChainPlan AtOneLocation(ChainPlan plan) => plan with
    {
        Stages = [.. plan.Stages.Select(stage => stage with { Location = OneLocation })],
        Terminal = plan.Terminal with { Location = OneLocation },
    };

    public static ChainPlan Renamed(ChainPlan plan, IReadOnlyDictionary<string, string> names) => plan with
    {
        ElementType = Rename(plan.ElementType, names),
        Stages = [.. plan.Stages.Select(stage => stage with
        {
            ArgumentType = Rename(stage.ArgumentType, names),
            ResultElementType = Rename(stage.ResultElementType, names),
            Consumed = stage.Consumed is { } consumed ? Rename(consumed, names) : null,
        })],
        Terminal = plan.Terminal with
        {
            ResultType = Rename(plan.Terminal.ResultType, names),
            Arguments =
            [
                .. plan.Terminal.Arguments.Select(
                    argument => argument with { TypeText = Rename(argument.TypeText, names) }),
            ],
        },
        TypeParameters =
        [
            .. plan.TypeParameters.Select(
                parameter => parameter with { Name = Rename(parameter.Name, names) }),
        ],
    };

    private static string Rename(string text, IReadOnlyDictionary<string, string> names) =>
        Word().Replace(text, match => names.GetValueOrDefault(match.Value, match.Value));

    [GeneratedRegex("[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Word();
}
