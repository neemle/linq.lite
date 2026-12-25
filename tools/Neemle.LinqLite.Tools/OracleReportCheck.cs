using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleReportCheck(TextWriter output, TextWriter error)
{
    private const string Refused = "\"message\": \"Refused ";

    // The method of a Range or Repeat call, root or operand: an attribute, no body between, then its name.
    private const string SourceCall =
        @"InterceptsLocation\([^\r\n]*[^{;]*?\b(Range|Repeat|Sourced[0-9]+)(_[0-9]+)?(<[^<>()]*>)?\(";

    public void Run(string report, string[] generator, OracleExpectation expected, string generated)
    {
        var lines = File.ReadAllLines(report);
        var listed = lines.Count(line => line.Contains("\"ruleId\": \"LQL0001\"", StringComparison.Ordinal));
        var refusals = lines.Count(line => line.Contains("\"ruleId\": \"LQL0002\"", StringComparison.Ordinal));
        var links = lines
            .SelectMany(line => Regex.Matches(line, "\"message\": \"Intercepted ([A-Za-z.]*)"))
            .Sum(match => match.Groups[1].Value.Split('.', StringSplitOptions.RemoveEmptyEntries).Length);
        var texts = Directory.Exists(generated)
            ? Directory.EnumerateFiles(generated, "*", SearchOption.AllDirectories)
                .Select(File.ReadAllText).ToList()
            : [];

        // The report names the links of a chain; a call that makes a source has an interceptor of its own.
        var sources = texts.Sum(text => Regex.Count(text, SourceCall));
        if (listed != expected.Intercepted || refusals != expected.Refused
            || links + sources != expected.Interceptors)
        {
            Details(lines);
            throw new ToolFailure(
                $"on: the report lists {listed} intercepted chains with {links} links, {sources} source calls and "
                + $"{refusals} refused, the table expects {expected.Intercepted} with {expected.Interceptors} and "
                + $"{expected.Refused}");
        }

        Chains(generator, lines);
        var calls = texts.Sum(text => Regex.Count(text, @"InterceptsLocation\("));
        if (calls != expected.Interceptors)
        {
            throw new ToolFailure($"on: {calls} interceptors for {expected.Interceptors} expected by the table");
        }

        output.WriteLine(
            $"on: {calls} interceptors, the report lists {listed} chains intercepted and {refusals} refused");
    }

    private void Details(string[] lines)
    {
        var messages = lines.Where(line => line.Contains(Refused, StringComparison.Ordinal))
            .Select(line => line[line.IndexOf(Refused, StringComparison.Ordinal)..])
            .GroupBy(line => line)
            .OrderBy(group => group.Key, StringComparer.Ordinal);
        foreach (var message in messages)
        {
            error.WriteLine($"{message.Count(),7} {message.Key}");
        }
    }

    private void Chains(string[] generator, string[] lines)
    {
        const string Pattern = Refused + @"\[([A-Za-z]*)\] ([A-Za-z.]*)( at link ([A-Za-z]*))?";
        var expected = generator
            .Where(line => line.StartsWith("refused ", StringComparison.Ordinal))
            .Select(line => line["refused ".Length..])
            .Order(StringComparer.Ordinal)
            .ToList();
        var actual = lines
            .SelectMany(line => Regex.Matches(line, Pattern))
            .Select(match => (
                Reason: match.Groups[1].Value,
                Chain: match.Groups[2].Value,
                Link: match.Groups[4].Value.Length == 0 ? "-" : match.Groups[4].Value))
            .GroupBy(key => key)
            .Select(group => $"{group.Key.Reason} {group.Key.Chain} {group.Key.Link} {group.Count()}")
            .Order(StringComparer.Ordinal)
            .ToList();
        if (expected.SequenceEqual(actual))
        {
            return;
        }

        foreach (var line in expected.Except(actual).Select(line => "< " + line)
            .Concat(actual.Except(expected).Select(line => "> " + line)))
        {
            error.WriteLine(line);
        }

        throw new ToolFailure(
            "on: the refused chains of the report differ from the generator expectation (reason, chain, link, count)");
    }
}
