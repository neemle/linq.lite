namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamBuilds(UpstreamBuildResult Off, UpstreamBuildResult? On, UpstreamSites? Sites)
{
    public string? Problem
    {
        get
        {
            if (!Off.Built)
            {
                return "not built with the generator off";
            }

            return On is { Built: false } ? "DEFECT: the generator breaks the build" : null;
        }
    }
}
