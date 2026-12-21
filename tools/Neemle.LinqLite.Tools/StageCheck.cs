using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed class StageCheck(PinsRegistry registry)
{
    public IEnumerable<string> Problems(SdkStage stage)
    {
        if (stage.Digest is null)
        {
            yield return $"sdk-{stage.Channel}: {stage.Tag} carries no digest";
            yield break;
        }

        if (registry.Digest(stage, stage.Tag) != stage.Digest)
        {
            yield return $"sdk-{stage.Channel}: the tag {stage.Tag} no longer has the digest of the stage";
        }

        if (registry.Digest(stage, stage.Floating) != stage.Digest)
        {
            yield return $"sdk-{stage.Channel}: {stage.Floating} has moved past {stage.Tag}; run pins refresh";
        }
    }
}
