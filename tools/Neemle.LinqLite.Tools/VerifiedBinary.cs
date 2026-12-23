namespace Neemle.LinqLite.Tools;

internal sealed record VerifiedBinary(string Kind, string Mode, string Path, long Bytes)
{
    public string Label => $"{Mode}-{(Kind == DemoArtifacts.Aot ? "aot" : "jit")}";
}
