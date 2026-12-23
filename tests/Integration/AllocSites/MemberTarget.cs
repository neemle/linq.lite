namespace LinqLite.Integration;

public sealed record MemberTarget(string Type, string Member, int TypeId, int Method, SigType Value)
{
    public string Text => Type + "::" + Member;
}
