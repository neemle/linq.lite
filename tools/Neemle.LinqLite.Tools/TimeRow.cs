namespace Neemle.LinqLite.Tools;

internal sealed record TimeRow(string Name, double Off, int Rounds, TimeFigure On, TimeFigure Control)
{
    public static TimeRow Of(TimeSamples samples)
    {
        return new TimeRow(
            samples.Name,
            TimeFigure.Median(samples.Off),
            samples.Off.Count,
            TimeFigure.Of(samples.Off, samples.On),
            TimeFigure.Of(samples.Off, samples.Control));
    }
}
