#nullable enable
using System.Collections.Generic;

internal static class LoudAdd
{
    public static void Add(this List<int> list, string text)
    {
        FamilyLog.Log.Add("add");
        list.Add(text.Length);
    }
}
