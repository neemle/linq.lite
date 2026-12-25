namespace LinqLite.Integration.Tests;

// A hand-written stand-in for the method the generator emits for one query clause, with the record it carries.
internal sealed class StandIn
{
    public required string Name { get; init; }

    public required string[] Data { get; init; }

    public required string Returns { get; set; }

    public required string Source { get; init; }

    public required string Argument { get; init; }

    public required string Method { get; init; }

    public int Version { get; set; } = 1;

    public string Generic { get; set; } = string.Empty;

    public bool Instance { get; set; }

    public string Declaration => "[global::Neemle.LinqLite.Generated.Stand.QuerySiteAttribute(" + Version + ", \""
        + string.Join(';', Data) + "\")]\n"
        + (Instance ? "public " : "public static ") + Returns + " " + Name + Generic + "("
        + (Instance ? string.Empty : "this ") + Source + " source, " + Argument + " argument) =>\n"
        + "global::System.Linq.Enumerable." + Method + "(source, argument);";
}
