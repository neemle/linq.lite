using System.Reflection.Metadata;

namespace LinqLite.Build;

// One QuerySite record: the generated method that carries it and the clause whose call it takes.
internal sealed class SiteRecord(MethodDefinitionHandle standIn, string[] fields)
{
    public const int Fields = 8;

    public MethodDefinitionHandle StandIn { get; } = standIn;

    public string Chain { get; } = fields[0];

    public int Link { get; } = Number(fields[1]);

    public int Links { get; } = Number(fields[2]);

    public string Method { get; } = fields[3];

    public string Algorithm { get; } = fields[4];

    public string Checksum { get; } = fields[5];

    public int Line { get; } = Number(fields[6]);

    public int Column { get; } = Number(fields[7]);

    public bool Readable => Chain.Length > 0 && Method.Length > 0 && Link >= 0 && Link < Links && Line > 0
        && Column > 0;

    private static int Number(string text) => int.TryParse(text, out var value) ? value : -1;
}
