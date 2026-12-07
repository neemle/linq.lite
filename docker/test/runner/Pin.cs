// The single place that pins the stage image (Architecture Decision v5 R4.5). Bump the digest and global.json sdk.version together,
// under a recorded decision, and repeat the bootstrap in docker/test/README.md.
internal static class Pin
{
    internal const string ImageRef = "mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71";

    // The NativeAOT build stage of docker/aot/Dockerfile (LINQ-97): the Alpine (musl) AOT variant of the same SDK, by multi-architecture index digest. Bump it together with ImageRef.
    internal const string AotImageRef = "mcr.microsoft.com/dotnet/sdk:10.0.100-alpine3.22-aot@sha256:cef9de08b4c93f6c6ae0aca4e5297432827ec2c6c36d4610a40b27161dbcb026";
}
