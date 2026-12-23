using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class NameEscape
{
    public static string Decode(string name)
    {
        var decoded = new StringBuilder(name.Length);
        for (var i = 0; i < name.Length; i++)
        {
            if (name[i] == '\\' && i + 1 < name.Length && name[i + 1] is '\\' or '"')
            {
                i++;
            }

            decoded.Append(name[i]);
        }

        return decoded.ToString();
    }
}
