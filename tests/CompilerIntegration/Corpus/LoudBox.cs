#nullable enable

internal sealed class LoudBox
{
    public static explicit operator int[](LoudBox value)
    {
        FamilyLog.Log.Add("convert");
        return [7];
    }
}
