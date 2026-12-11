using Xunit;

namespace LinqLite.Integration.Tests;

internal static class GenericCases
{
    private const string Refused = "Refused [GenericPlanNotEmitted] ";

    public static readonly GenericCase[] All =
    [
        new(
            "where-count",
            root => "public static int Keep<T>(" + root("T") + " a, Func<T, bool> p) => a.Where(p).Count();",
            "G.Keep(VALUE, x => x > 1)",
            GenericCase.Emitted,
            2),
        new(
            "where-where-count",
            root => "public static int Both<T>(" + root("T") + " a, Func<T, bool> p, Func<T, bool> q)\n"
                + "        => a.Where(p).Where(q).Count();",
            "G.Both(VALUE, x => x > 1, x => x < 4)",
            GenericCase.Emitted,
            3),
        new(
            "constrained-where-count",
            root => "public static int Big<T>(" + root("T") + " a, Func<T, bool> p) where T : struct, IComparable<T>\n"
                + "        => a.Where(p).Count();",
            "G.Big(VALUE, x => x > 1)",
            GenericCase.Emitted,
            2),
        new(
            "select-count",
            root => "public static int Map<T>(" + root("T") + " a, Func<T, T> f) => a.Select(f).Count();",
            "G.Map(VALUE, x => x + 1)",
            Refused + "Select.Count at link Select",
            0),
        new(
            "where-select-count",
            root => "public static int Mixed<T>(" + root("T") + " a, Func<T, bool> p, Func<T, T> f)\n"
                + "        => a.Where(p).Select(f).Count();",
            "G.Mixed(VALUE, x => x > 1, x => x + 1)",
            Refused + "Where.Select.Count at link Select",
            0),
        new(
            "select-sum",
            root => "public static int Total<T>(" + root("T") + " a, Func<T, int> f) => a.Select(f).Sum();",
            "G.Total(VALUE, x => x * 3)",
            Refused + "Select.Sum at link Select",
            0),
        new(
            "where-tolist",
            root => "public static string Listed<T>(" + root("T") + " a, Func<T, bool> p)\n"
                + "        => string.Join(\",\", a.Where(p).ToList());",
            "G.Listed(VALUE, x => x > 1)",
            Refused + "Where.ToList",
            0),
        new(
            "second-type-parameter",
            root => "public static int Two<T, U>(" + root("T") + " a, Func<T, bool> p) where T : IEquatable<U>\n"
                + "        => a.Where(p).Count();",
            "G.Two<int, int>(VALUE, x => x > 1)",
            Refused + "Where.Count",
            0),
        new(
            "pair-element",
            root => "public static int Pairs<T, U>(" + root("KeyValuePair<T, U>")
                + " a, Func<KeyValuePair<T, U>, bool> p)\n        => a.Where(p).Count();",
            "G.Pairs(PAIRS, kv => kv.Key > 1)",
            Refused + "Where.Count",
            0),
    ];

    public static TheoryData<string, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var item in All)
            {
                data.Add(item.Name, false);
                data.Add(item.Name, true);
            }

            return data;
        }
    }
}
