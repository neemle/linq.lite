using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ChannelCheck
{
    public static IEnumerable<string> Missing(IEnumerable<SdkStage> stages, IEnumerable<string> channels)
    {
        var staged = stages.Select(s => s.Channel).ToHashSet();
        return channels
            .Where(channel => !staged.Contains(channel))
            .Select(channel => $"channel {channel} is in the CI matrix and the Dockerfile has no stage sdk-{channel}; "
                + "add its stage, aliases and lock files");
    }
}
