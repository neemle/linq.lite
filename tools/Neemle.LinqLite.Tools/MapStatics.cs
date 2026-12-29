using System;
using System.Globalization;
using System.IO;
using System.Xml;

namespace Neemle.LinqLite.Tools;

// The blocks of statics an ILC map file names, and how many of them are a slot gate's: NativeAOT brings no Wide one.
internal static class MapStatics
{
    public static string Line(TextReader map)
    {
        var all = 0;
        var wide = 0;
        var far = 0;
        using var reader = new XmlTextReader(map) { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || !reader.Name.Contains("Statics", StringComparison.Ordinal))
            {
                continue;
            }

            var name = reader.GetAttribute("Name") ?? string.Empty;
            all++;
            wide += name.Contains("Wide", StringComparison.Ordinal) ? 1 : 0;
            far += name.Contains("Far", StringComparison.Ordinal) ? 1 : 0;
        }

        return string.Create(CultureInfo.InvariantCulture, $"map statics: all={all} Wide={wide} Far={far}");
    }
}
