// One pack of src/Package per test process, shared by every class that reads the nupkg.
using Xunit;

namespace LinqLite.Integration.Tests;

[CollectionDefinition(nameof(PackedPackageCollection))]
public sealed class PackedPackageCollection : ICollectionFixture<PackedPackage>;
