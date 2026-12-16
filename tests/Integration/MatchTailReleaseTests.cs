using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchTailReleaseTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;

        foreach (var fail in new[] { int.MaxValue, 2, 3, 4 })
        {
            var seen = 0;
            Func<string, bool> accepts = x =>
                ++seen < fail ? x.Length > @LENGTH@ : throw new InvalidOperationException("boom");
            try { Console.WriteLine(P.Run(@SOURCE@, x => x + "!", x => x.Length > 0, accepts) ?? "null"); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + e.Message); }
            Console.Error.WriteLine(P.Probe());
        }

        static class P
        {
            public static string? Run<T>(@ROOT@ a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q)
                => (object?)a.Select(f).Where(p).@CALL@ as string;

            public static string Probe()
            {
                const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var carriers = 0;
                var kept = new List<string>();
                foreach (var open in typeof(P).Assembly.GetTypes())
                {
                    if (!open.IsGenericTypeDefinition || !open.Name.Contains("Carrier")) continue;
                    var arguments = new Type[open.GetGenericArguments().Length];
                    Array.Fill(arguments, typeof(string));
                    var type = open.MakeGenericType(arguments);
                    var stripe = "s_free" + (Environment.CurrentManagedThreadId & 7);
                    var slot = type.GetField(stripe, statics)!.GetValue(null);
                    if (slot is null) continue;
                    carriers++;
                    foreach (var field in type.GetFields(fields))
                    {
                        var initial = field.FieldType.IsValueType ? Activator.CreateInstance(field.FieldType) : null;
                        if (field.Name != "_spare" && !Equals(field.GetValue(slot), initial)) kept.Add(field.Name);
                    }
                }

                return carriers + " " + string.Join(",", kept);
            }
        }
        """;

    public static TheoryData<bool, string, int> Cases
    {
        get
        {
            var data = new TheoryData<bool, string, int>();
            foreach (var overList in new[] { false, true })
            {
                foreach (var method in new[] { "First", "FirstOrDefault", "Last", "LastOrDefault" })
                {
                    data.Add(overList, method + "(q)", 1);
                }

                foreach (var method in new[] { "Single", "SingleOrDefault" })
                {
                    data.Add(overList, method + "(q)", 1);
                    data.Add(overList, method + "(q)", 3);
                    data.Add(overList, method + "(q)", 9);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheFreeCarrierHoldsItsDefaultStateAfterSuccessAndAfterAThrow(bool overList, string call, int length)
    {
        var source = Program
            .Replace("@ROOT@", overList ? "List<T>" : "T[]", StringComparison.Ordinal)
            .Replace("@SOURCE@", Source(overList), StringComparison.Ordinal)
            .Replace("@CALL@", call, StringComparison.Ordinal)
            .Replace(
                "@LENGTH@",
                length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                StringComparison.Ordinal);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(classic.Output, generated.Output);
        var probes = generated.Error.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, probes.Length);
        Assert.All(probes, probe => Assert.Matches("^[1-9][0-9]* $", probe));
    }

    private static string Source(bool overList) =>
        overList ? "new List<string> { \"a\", \"bbb\", \"cc\" }" : "new[] { \"a\", \"bbb\", \"cc\" }";
}
