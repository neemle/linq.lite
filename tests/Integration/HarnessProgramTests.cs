using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class HarnessProgramTests
{
    [Fact]
    public void ThrowingProgramReportsTheExceptionTypeAndMessageAndKeepsStdoutWrittenBefore()
    {
        const string source = """
            using System;

            Console.WriteLine("before");
            Console.Write("partial");
            throw new InvalidOperationException("boom");
            """;

        var result = Harness.Run(source);

        Assert.Empty(result.Diagnostics);
        Assert.Equal("before" + Environment.NewLine + "partial", result.Output);
        Assert.Equal(new ProgramFailure("System.InvalidOperationException", "boom"), result.Failure);
        Assert.Equal(string.Empty, result.Error);
    }

    [Fact]
    public void ProgramWritingToStderrReportsItSeparatelyFromStdout()
    {
        const string source = """
            using System;

            Console.WriteLine("out");
            Console.Error.WriteLine("err");
            """;

        var result = Harness.Run(source);

        Assert.Equal("out" + Environment.NewLine, result.Output);
        Assert.Equal("err" + Environment.NewLine, result.Error);
        Assert.Null(result.Failure);
    }

    [Fact]
    public void ThrowingProgramKeepsStderrToo()
    {
        const string source = """
            using System;

            Console.Error.Write("late");
            throw new ArgumentException("bad");
            """;

        var result = Harness.Run(source);

        Assert.Equal("late", result.Error);
        Assert.Equal(new ProgramFailure("System.ArgumentException", "bad"), result.Failure);
    }

    [Fact]
    public void AsyncProgramThatThrowsAfterAnAwaitReportsTheOriginalException()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;

            Console.WriteLine("start");
            await Task.Yield();
            throw new FormatException("late");
            """;

        var result = Harness.Run(source);

        Assert.Equal("start" + Environment.NewLine, result.Output);
        Assert.Equal(new ProgramFailure("System.FormatException", "late"), result.Failure);
    }

    [Fact]
    public void ProgramWhoseOutputIsDiscardedStillRunsAndKeepsItsErrorAndFailure()
    {
        const string source = """
            using System;

            Console.WriteLine("before");
            Console.Error.Write("late");
            throw new InvalidOperationException("boom");
            """;

        var result = Harness.ReportDiscardingOutput(source).Result;

        Assert.Empty(result.Diagnostics);
        Assert.Equal(string.Empty, result.Output);
        Assert.Equal("late", result.Error);
        Assert.Equal(new ProgramFailure("System.InvalidOperationException", "boom"), result.Failure);
    }

    [Fact]
    public void AConsoleWriterReadWhileAProgramRanStaysWritableAfterTheRun()
    {
        const string source = """
            using System;

            AppDomain.CurrentDomain.SetData("harness-out", Console.Out);
            AppDomain.CurrentDomain.SetData("harness-error", Console.Error);
            """;

        Assert.Empty(Harness.Run(source).Diagnostics);

        var output = Assert.IsAssignableFrom<TextWriter>(AppDomain.CurrentDomain.GetData("harness-out"));
        var error = Assert.IsAssignableFrom<TextWriter>(AppDomain.CurrentDomain.GetData("harness-error"));
        output.Write("late");
        error.Write("late");
    }

    [Fact]
    public void ProgramThatCompilesWithErrorsReportsNoFailureAndNoOutput()
    {
        var result = Harness.Run("int x = \"text\";");

        Assert.NotEmpty(result.Diagnostics);
        Assert.Equal(string.Empty, result.Output);
        Assert.Null(result.Failure);
    }
}
