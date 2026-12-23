namespace LinqLite.Emit;

internal readonly record struct UnitParameter(string Name, int Value)
{
    public override string ToString() => Name + "=" + Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
