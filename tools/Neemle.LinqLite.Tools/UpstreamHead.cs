namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamHead(
    string Branch,
    string Runtime,
    string Arcade,
    string Sdk,
    string Package,
    string Repository);
