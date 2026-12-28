using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamPackages(string TestSdk, string AssertId, string Assert)
{
    public const string Engine = "2.9.3";

    public const string Runner = "3.1.5";

    private const string Pins = "Directory.Packages.props";

    private const string TestSdkId = "Microsoft.NET.Test.Sdk";

    public static UpstreamPackages For(UpstreamProfile profile, string root)
    {
        var pins = XDocument.Load(Path.Join(root, Pins)).Descendants();
        var sdk = pins.FirstOrDefault(e => (string?)e.Attribute("Include") == TestSdkId)?.Attribute("Version")?.Value
            ?? throw new ToolFailure($"{Pins} names no version of {TestSdkId}");
        return profile.AssertGeneration == 2
            ? new UpstreamPackages(sdk, "xunit.assert", Engine)
            : new UpstreamPackages(sdk, "xunit.v3.assert", "3.2.2");
    }
}
