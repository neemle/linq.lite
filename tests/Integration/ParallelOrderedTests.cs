using System.Runtime.CompilerServices;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ParallelOrderedTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    [Fact]
    public void TheResultsFollowTheInputOrderAlthoughTheFirstScenarioFinishesLast()
    {
        var names = InstrManifests.RealNames().Take(40).ToList();
        using var others = new CountdownEvent(3);
        var finished = new List<int>();

        var results = ParallelOrdered.Map(names, 4, (name, index) =>
        {
            if (index == 0)
            {
                Assert.True(others.Wait(Patience));
            }

            lock (finished)
            {
                finished.Add(index);
            }

            if (index is >= 1 and <= 3)
            {
                others.Signal();
            }

            return Label(name);
        });

        Assert.True(names.Select(Label).SequenceEqual(results));
        Assert.All([1, 2, 3], i => Assert.True(finished.IndexOf(i) < finished.IndexOf(0)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(0)]
    public void NoMoreThanTheBoundRunAtOnceAndTheBoundIsReached(int bound)
    {
        var degree = bound == 0 ? InstrJobs.From(null) : bound;
        var names = InstrManifests.RealNames();
        using var meeting = new CountdownEvent(degree);
        var running = 0;
        var peak = 0;

        ParallelOrdered.Map(names, degree, (_, index) =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            if (index < degree)
            {
                meeting.Signal();
                Assert.True(meeting.Wait(Patience));
            }

            Thread.Sleep(1);
            Interlocked.Decrement(ref running);
            return index;
        });

        Assert.Equal(degree, peak);
    }

    [Fact]
    public void TheEarliestFailureIsRaisedAndNoFurtherScenarioIsStarted()
    {
        var names = InstrManifests.RealNames();
        var started = 0;

        var error = Assert.Throws<ToolFailure>(() => ParallelOrdered.Map(names, 4, (_, index) =>
        {
            Interlocked.Increment(ref started);
            Thread.Sleep(2);
            return index is 3 or 7 ? throw new ToolFailure($"scenario {index} failed") : index;
        }));

        Assert.Equal("scenario 3 failed", error.Message);
        Assert.True(started < names.Count);
    }

    [Fact]
    public void TheEarliestScenarioInOrderIsReportedEvenWhenALaterOneFailedFirstInTime()
    {
        var names = InstrManifests.RealNames();
        using var laterFailed = new ManualResetEventSlim();

        var error = Assert.Throws<ToolFailure>(() => ParallelOrdered.Map(names, 4, (_, index) =>
        {
            if (index == 3)
            {
                Assert.True(laterFailed.Wait(Patience));
                Thread.Sleep(100);
                throw new ToolFailure($"scenario {index} failed");
            }

            if (index == 7)
            {
                laterFailed.Set();
                throw new ToolFailure($"scenario {index} failed");
            }

            return index;
        }));

        Assert.Equal("scenario 3 failed", error.Message);
    }

    [Fact]
    public void AFailureOfAnyOtherKindIsNotSwallowed()
    {
        var names = InstrManifests.RealNames().Take(10).ToList();

        Assert.Throws<InvalidOperationException>(() => ParallelOrdered.Map<string, int>(
            names,
            4,
            (_, index) => index == 5 ? throw new InvalidOperationException("boom") : index));
    }

    [Fact]
    public void AFailureKeepsTheStackOfTheWorkThatRaisedIt()
    {
        var error = Assert.Throws<ToolFailure>(() => ParallelOrdered.Map<string, int>(["a"], 1, (_, _) => Failing()));

        Assert.Contains(nameof(Failing), error.StackTrace, StringComparison.Ordinal);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Failing() => throw new ToolFailure("failed");

    [Fact]
    public void LessThanOneWorkerIsRefused()
    {
        Assert.Throws<ToolFailure>(() => ParallelOrdered.Map(["a"], 0, (name, _) => name));
    }

    [Fact]
    public void RealChildProcessesStartedFromManyWorkersEachReturnTheirOwnCompleteOutput()
    {
        var names = InstrManifests.RealNames().Take(12).ToList();
        var alone = ProcessRunner.Capture("dotnet", ["--list-runtimes"]);

        var results = ParallelOrdered.Map(names, 4, (_, _) => ProcessRunner.Capture("dotnet", ["--list-runtimes"]));

        Assert.Equal(0, alone.ExitCode);
        Assert.NotEmpty(alone.Output);
        Assert.All(results, r => Assert.Equal(alone, r));
    }

    private static string Label(string name)
    {
        return $"{name}:{Fnv1a64.Bucket(name, 4)}";
    }

    private static void InterlockedMax(ref int target, int value)
    {
        var seen = Volatile.Read(ref target);
        while (value > seen)
        {
            var before = Interlocked.CompareExchange(ref target, value, seen);
            seen = before == seen ? value : before;
        }
    }
}
