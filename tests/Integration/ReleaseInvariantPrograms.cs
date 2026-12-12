using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ReleaseInvariantPrograms
{
    public static string Source(IReadOnlyList<ReleaseShape> shapes)
    {
        var text = new StringBuilder(ReleaseInvariantRuntime.Header);
        for (var index = 0; index < shapes.Count; index++)
        {
            text.AppendLine(shapes[index].Registration(index));
        }

        text.AppendLine().Append(ReleaseInvariantRuntime.Support).Append(ReleaseInvariantRuntime.Checks);
        for (var index = 0; index < shapes.Count; index++)
        {
            text.AppendLine(shapes[index].Declaration(index));
        }

        return text.ToString();
    }
}
