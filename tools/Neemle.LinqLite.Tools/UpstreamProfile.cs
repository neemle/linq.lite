using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// AssertGeneration is the xunit.assert the branch compiles against; the engine is xunit 2.9.3 on every branch.
internal sealed partial record UpstreamProfile(string Branch, int AssertGeneration, bool MustBuild)
{
    public static UpstreamProfile? For(string branch)
    {
        return branch switch
        {
            "main" => new UpstreamProfile(branch, 3, false),
            "release/10.0" => new UpstreamProfile(branch, 2, true),
            _ when Release().IsMatch(branch) => new UpstreamProfile(branch, 3, true),
            _ => null,
        };
    }

    [GeneratedRegex(@"\Arelease/[1-9][0-9]\.0\z")]
    private static partial Regex Release();
}
