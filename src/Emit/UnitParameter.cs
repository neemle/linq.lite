using System;
using System.Globalization;
using System.Linq;

namespace LinqLite.Emit;

internal readonly record struct UnitParameter(string Name, int Value)
{
    // A name is printed between '=' and ',' in the state name, so it holds neither.
    public string Name { get; init; } = Name.Length > 0 && Name.All(char.IsAsciiLetterOrDigit)
        ? Name
        : throw new ArgumentException("A parameter name is letters and digits.", nameof(Name));

    public override string ToString() => Name + "=" + Value.ToString(CultureInfo.InvariantCulture);
}
