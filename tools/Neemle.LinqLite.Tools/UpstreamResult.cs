namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamResult(UpstreamHead Head, UpstreamBuilds Builds, UpstreamComparison? Tests);
