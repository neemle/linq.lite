// A trimmed self-contained publish without NativeAOT; demo-aot covers NativeAOT only.
using System.Runtime.InteropServices;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class TrimmedConsumerTests(Candidate candidate)
{
    [Theory]
    [InlineData("false")]
    [InlineData("true")]
    public void ATrimmedSelfContainedPublishPrintsWhatItPrintsWithTheGeneratorOff(string compact)
    {
        var linq = "-p:UseSizeOptimizedLinq=" + compact;
        var off = Publish(OffAndOn.Off, linq);
        var on = Publish(linq);

        Assert.Equal(0, off.Generated);
        Assert.NotEqual(0, on.Generated);
        Assert.NotEmpty(off.Output);
        Assert.Equal(off.Output, on.Output);
    }

    private ConsumerRun Publish(params string[] options)
    {
        using var consumer = new Consumer(candidate);
        consumer.WriteApp(ListChainPrograms.Every(5));
        var output = Path.Join(consumer.Root, "published");
        consumer.Compile("publish", Consumer.App,
        [
            "-r", RuntimeInformation.RuntimeIdentifier, "--self-contained", "-o", output,
            "-p:PublishTrimmed=true", "-p:TrimmerSingleWarn=false", "-p:UseSharedCompilation=false", .. options,
        ]);
        consumer.AssertNoBuildAssembly(output);
        return new ConsumerRun(RunPublished(output), consumer.Generated(Consumer.App));
    }

    private static string RunPublished(string output)
    {
        var program = Path.Join(output, OperatingSystem.IsWindows() ? "App.exe" : "App");
        var start = new System.Diagnostics.ProcessStartInfo(program) { WorkingDirectory = output };
        var result = ChildProcess.Run(start, TimeSpan.FromMinutes(1));

        Assert.True(result.ExitCode == 0, result.Text);
        return result.Output;
    }
}
