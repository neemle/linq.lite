using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class FloorCheck
{
    public static Version Read(string root)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "global.json")));
        var version = document.RootElement.GetProperty("sdk").GetProperty("version").GetString();
        return Version.Parse(version!);
    }

    public static IEnumerable<string> Problems(IEnumerable<SdkStage> stages, Version floor)
    {
        return stages
            .Where(stage => stage.SdkVersion < floor)
            .Select(stage => $"sdk-{stage.Channel}: the SDK of {stage.Tag} is below the global.json floor {floor}; "
                + "move floor and image in one change");
    }
}
