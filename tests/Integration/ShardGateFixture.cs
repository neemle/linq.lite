using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class ShardGateFixture
{
    public const string Channel = "10.0.x";

    private static readonly Lazy<IReadOnlyList<ShardManifest>> Allocation = new(() => Build("Allocation", 2, 3));

    private static readonly Lazy<IReadOnlyList<TestCase>> Slice = new(Third);

    private static readonly Lazy<IReadOnlyList<ShardManifest>> Integration = new(() => Build("Integration", 4, 1));

    public static IReadOnlyList<string> Projects { get; } = ["Allocation", "Integration"];

    public static IReadOnlyList<TestCase> AllocationListing => Slice.Value;

    public static List<ShardManifest> Allocations => [.. Allocation.Value];

    public static List<ShardManifest> Integrations => [.. Integration.Value];

    public static List<ShardManifest> Both()
    {
        return [.. Allocation.Value, .. Integration.Value];
    }

    public static ShardIdentity Identity(string project, string channel = Channel)
    {
        return new ShardIdentity(project, channel);
    }

    private static IReadOnlyList<TestCase> Third()
    {
        return OwnListing.Cases.Take(OwnListing.Cases.Count / 3).ToList();
    }

    private static IReadOnlyList<ShardManifest> Build(string project, int count, int share)
    {
        var listing = share == 1 ? OwnListing.Cases : Slice.Value;
        return ShardManifests.Complete(listing, count, Identity(project));
    }
}
