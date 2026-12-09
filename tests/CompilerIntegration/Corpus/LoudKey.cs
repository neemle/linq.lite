#nullable enable
using System;

internal sealed class LoudKey(bool throws)
{
    public override int GetHashCode()
    {
        FamilyLog.Log.Add("hash");
        if (throws) throw new InvalidOperationException("hash");
        return 1;
    }

    public override bool Equals(object? other) => ReferenceEquals(this, other);
}
