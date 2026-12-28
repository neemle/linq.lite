// The differential of every case: the same files with the generator off and as written, each in a folder of its own.
using Xunit;

namespace LinqLite.PackConsumer.Tests;

internal static class OffAndOn
{
    public const string Off = "-p:LinqLiteEnabled=false";

    public static ConsumerRun App(Candidate candidate, string program, string properties = "") =>
        Run(candidate, consumer => consumer.WriteApp(program, properties), Consumer.App);

    // Compares what the app prints; returns what the project `observed` of the second build got generated.
    public static ConsumerRun Run(Candidate candidate, Action<Consumer> write, string observed)
    {
        var off = Once(candidate, write, observed, Off);
        var written = Once(candidate, write, observed);

        Assert.Equal(0, off.Generated);
        Assert.NotEmpty(off.Output);
        Assert.Equal(off.Output, written.Output);
        return written;
    }

    public static ConsumerRun Once(
        Candidate candidate,
        Action<Consumer> write,
        string observed,
        params string[] options)
    {
        using var consumer = new Consumer(candidate);
        write(consumer);
        consumer.Build(Consumer.App, options);
        return new ConsumerRun(consumer.Run(Consumer.App), consumer.Generated(observed));
    }
}
