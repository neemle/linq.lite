// Provenance: LINQ-378, FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DuplicateConsumerBuildTests
{
    [Fact]
    public void IdenticalFilesRemainExecutable()
    {
        const string twin = """
            file sealed class Worker : IWorker
            {
                public int Run() =>
                    new[] { 1, 2, 3 }.Where(x => x > 1).Sum();
            }
            """;

        var result = OffAndOn.Run(new Dictionary<string, string>
        {
            ["Program.cs"] = """
                foreach (var type in typeof(IWorker).Assembly.GetTypes())
                {
                    if (type.IsClass && typeof(IWorker).IsAssignableFrom(type))
                    {
                        var worker = (IWorker)Activator.CreateInstance(type)!;
                        Console.WriteLine(worker.Run());
                    }
                }

                public interface IWorker
                {
                    int Run();
                }
                """,
            ["First.cs"] = twin,
            ["Second.cs"] = twin
        });

        Assert.Equal(
            new[] { "5", "5" },
            result.Output.Split(
                Environment.NewLine,
                StringSplitOptions.RemoveEmptyEntries));
    }
}
