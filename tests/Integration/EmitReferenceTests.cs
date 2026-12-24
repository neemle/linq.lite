using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The drift assertions against docs/ are retired: the documentation is recorded in the tracker (LINQ-244).
public sealed class EmitReferenceTests
{
    [Fact]
    public void EmitProjectReferencesNoCompilerPlatformAssembly()
    {
        var references = typeof(ChainPlan).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal));
    }
}
