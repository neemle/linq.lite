using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed record SdkStage(string Host, string Repository, string Tag, string? Digest, string Channel)
{
    private static readonly Regex LineForm = new(
        @"^FROM (?<host>[^/\s]+)/(?<repository>[^:@\s]+):(?<tag>[^@\s]+)"
        + @"(?:@(?<digest>sha256:[0-9a-f]{64}))? AS sdk-(?<channel>\d+\.\d+)$",
        RegexOptions.CultureInvariant);

    private static readonly Regex TagForm = new(
        @"^(?<channel>\d+\.\d+)\.(?<patch>\d+)-(?<os>[a-z]+)(?<release>\d+\.\d+)(?:-(?<variant>[a-z0-9-]+))?$",
        RegexOptions.CultureInvariant);

    public Version SdkVersion => Version.Parse($"{Channel}.{TagParts(Tag).Groups["patch"].Value}");

    public string Release => TagParts(Tag).Groups["release"].Value;

    public string Floating
    {
        get
        {
            var parts = TagParts(Tag);
            var variant = parts.Groups["variant"].Success ? "-" + parts.Groups["variant"].Value : string.Empty;
            return $"{parts.Groups["channel"].Value}-{parts.Groups["os"].Value}{variant}";
        }
    }

    public static SdkStage? Parse(string line)
    {
        var match = LineForm.Match(line);
        if (!match.Success)
        {
            return null;
        }

        var digest = match.Groups["digest"].Success ? match.Groups["digest"].Value : null;
        var stage = new SdkStage(
            match.Groups["host"].Value,
            match.Groups["repository"].Value,
            match.Groups["tag"].Value,
            digest,
            match.Groups["channel"].Value);
        return TagParts(stage.Tag).Groups["channel"].Value == stage.Channel
            ? stage
            : throw new FormatException($"stage sdk-{stage.Channel} names the tag {stage.Tag} of another channel");
    }

    public string Render()
    {
        var pin = Digest is null ? string.Empty : "@" + Digest;
        return $"FROM {Host}/{Repository}:{Tag}{pin} AS sdk-{Channel}";
    }

    public IEnumerable<string> Siblings(IEnumerable<string> tags)
    {
        var own = TagParts(Tag);
        return tags
            .Select(tag => (Tag: tag, Match: TagForm.Match(tag)))
            .Where(t => t.Match.Success && SameLine(own, t.Match))
            .OrderByDescending(t => int.Parse(t.Match.Groups["patch"].Value, CultureInfo.InvariantCulture))
            .ThenByDescending(t => Version.Parse(t.Match.Groups["release"].Value))
            .Select(t => t.Tag);
    }

    private static bool SameLine(Match own, Match other)
    {
        return own.Groups["channel"].Value == other.Groups["channel"].Value
            && own.Groups["os"].Value == other.Groups["os"].Value
            && own.Groups["variant"].Value == other.Groups["variant"].Value;
    }

    private static Match TagParts(string tag)
    {
        var match = TagForm.Match(tag);
        return match.Success
            ? match
            : throw new FormatException($"the tag {tag} is not <channel>.<patch>-<os><release>[-<variant>]");
    }
}
