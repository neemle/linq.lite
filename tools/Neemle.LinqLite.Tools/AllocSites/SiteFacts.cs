namespace Neemle.LinqLite.Tools;

internal sealed record SiteFacts(bool InLoop, bool ThrowOnly, Guard Guard)
{
    public string Text => Guard.Text + " | " + (InLoop ? "in loop" : "not in a loop") + " | "
        + (ThrowOnly ? "throw-only" : "can return");
}
