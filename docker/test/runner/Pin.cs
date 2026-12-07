// The single place that pins the stage image (Architecture Decision v5 R4.5). Bump the digest and global.json sdk.version together,
// under a recorded decision, and repeat the bootstrap in docker/test/README.md.
internal static class Pin
{
    internal const string ImageRef = "mcr.microsoft.com/dotnet/sdk:10.0.100@sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71";
}
