namespace Neemle.LinqLite.Tools;

// One project built with the step on or off: whether the step ran at each build and what the image holds.
internal sealed record BuildCostRow(
    string Project,
    bool Step,
    bool RanOnClean,
    bool RanOnNoOp,
    bool RanOnEdit,
    long Bytes,
    string Sha256,
    int Methods,
    int Attributes,
    int Records,
    string Times);
