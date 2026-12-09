#nullable enable

internal sealed class LoudElement
{
    public static implicit operator int(LoudElement value)
    {
        FamilyLog.Log.Add("element");
        return 1;
    }
}
