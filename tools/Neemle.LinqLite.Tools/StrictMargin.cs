namespace Neemle.LinqLite.Tools;

// The noise margin of the instruction rule, per call: the larger of a count and a part of System.Linq's figure.
internal sealed record StrictMargin(double Instructions, double Relative);
