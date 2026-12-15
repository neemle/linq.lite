using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReviewedNameTests
{
    [Fact]
    public void ClosedExperimentalElementIsRefused()
    {
        const string source = """
            using System;
            using System.Diagnostics.CodeAnalysis;
            using System.Linq;

            #pragma warning disable DEMO001
            Console.WriteLine(new[] { new Preview() }
                .Where(x => true).Single());
            #pragma warning restore DEMO001

            [Experimental("DEMO001")]
            class Preview { }
            """;

        var result = Parity.Untouched(source);

        Assert.Null(result.Failure);
        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));
        Assert.Equal(ReportDescriptors.RefusedId, refused.Id);
        Assert.Equal("TypeNotNameable", refused.Reason);
    }

    [Fact]
    public void ConsumerExceptionNameDoesNotBreakInterception()
    {
        const string source = """
            using System;
            using System.Linq;

            Console.WriteLine(new[] { 1 }.Where(x => true).Single());

            class NotSupportedException : Exception
            {
                public NotSupportedException(string message) : base(message) { }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
    }
}
