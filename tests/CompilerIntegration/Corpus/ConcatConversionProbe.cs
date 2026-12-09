#nullable enable
using System;

internal sealed class ConcatConversionProbe
{
    public static implicit operator int(ConcatConversionProbe value)
    {
        FamilyLog.Log.Add("convert");
        throw new InvalidOperationException("convert");
    }
}
