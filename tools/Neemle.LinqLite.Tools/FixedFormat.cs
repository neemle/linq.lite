using System;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal static class FixedFormat
{
    public static string Format(double value, int digits)
    {
        var pattern = "F" + digits.ToString(CultureInfo.InvariantCulture);
        if (!IsTie(value, digits))
        {
            return value.ToString(pattern, CultureInfo.InvariantCulture);
        }

        var even = Math.Round((decimal)value, digits, MidpointRounding.ToEven);
        return even.ToString(pattern, CultureInfo.InvariantCulture);
    }

    private static bool IsTie(double value, int digits)
    {
        var scaled = value * (1 << (digits + 1));
        return scaled == Math.Floor(scaled) && Math.Abs(scaled % 2) == 1;
    }
}
