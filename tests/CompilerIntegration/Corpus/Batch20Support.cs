#nullable enable
using System.Collections.Generic;

internal static partial class Program
{
    // Logs the tag and the value, then returns the value: lets a lambda trace itself without changing what it computes.
    static int T(string tag, int value) { FamilyLog.Log.Add(tag + value); return value; }
}
