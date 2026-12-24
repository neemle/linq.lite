using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static class ShellRules
{
    private const string Hook = "#!/usr/bin/env -S dotnet ";

    public static IEnumerable<string> Steps(string file, string[] lines)
    {
        for (var at = 0; at < lines.Length; at++)
        {
            var key = Regex.Match(lines[at], @"^(\s*(?:-\s+)?)[""']?(run|shell)[""']?\s*:(.*)$");
            var flow = Regex.IsMatch(lines[at], @"^\s*-\s*\{");
            if (flow || (key.Success && !IsStep(lines, at, key)))
            {
                yield return $"line {at + 1} of {file}: a step is one dotnet command, not a shell script";
            }
        }
    }

    public static IEnumerable<string> Images(string file, string[] lines)
    {
        return lines
            .Select((line, at) => (Text: line, Number: at + 1))
            .Where(line => Regex.IsMatch(line.Text, @"^\s*(ONBUILD\s+)?(RUN|SHELL)\b", RegexOptions.IgnoreCase))
            .Where(line => !IsExecCall(line.Text))
            .Select(line => $"line {line.Number} of {file}: a RUN line is the exec form of dotnet or apk add");
    }

    public static IEnumerable<string> Scripts(string root)
    {
        return SourceFiles.List(root)
            .Select(path => Script(path, File.ReadLines(Path.Join(root, path)).FirstOrDefault() ?? ""))
            .OfType<string>();
    }

    private static string? Script(string path, string head)
    {
        if (path.StartsWith(".githooks/", StringComparison.Ordinal))
        {
            return head.StartsWith(Hook, StringComparison.Ordinal)
                ? null
                : $"{path}: a git hook is one dotnet call, its first line starts with {Hook.TrimEnd()}";
        }

        var shell = path.EndsWith(".sh", StringComparison.Ordinal) || Regex.IsMatch(head, @"^#!.*\b(ba|da|k|z)?sh\b");
        return shell ? $"{path}: a shell script; tooling is a command of tools/Neemle.LinqLite.Tools" : null;
    }

    private static bool IsStep(string[] lines, int at, Match key)
    {
        return key.Groups[2].Value == "run"
            && Command(lines, at, key.Groups[1].Length, key.Groups[3].Value.Trim()) is { } command
            && IsOneDotnetCall(command);
    }

    private static string? Command(string[] lines, int at, int column, string value)
    {
        var more = lines.Skip(at + 1)
            .TakeWhile(line => line.Trim().Length == 0 || Indent(line) > column)
            .Reverse()
            .SkipWhile(line => line.Trim().Length == 0)
            .Reverse()
            .ToList();
        var folded = value.StartsWith('>');
        var uneven = folded && more.Select(Indent).Distinct().Count() > 1;
        var broken = uneven || more.Any(line => line.Trim().Length == 0);
        var parts = more.Select(line => line.Trim()).Prepend(folded ? "" : value);
        return broken ? null : string.Join(' ', parts).Trim();
    }

    private static int Indent(string line)
    {
        return line.Length - line.TrimStart().Length;
    }

    private static bool IsOneDotnetCall(string command)
    {
        var plain = Regex.Replace(command, @"\$\{\{.*?\}\}", "");
        return plain.StartsWith("dotnet ", StringComparison.Ordinal) && !Regex.IsMatch(plain, @"[;&|<>`]|\$\(");
    }

    private static bool IsExecCall(string line)
    {
        var exec = Regex.Match(line, @"^RUN\s+(\[.*\])\s*$");
        return exec.Success && Words(exec.Groups[1].Value) is ["dotnet", ..] or ["apk", "add", ..];
    }

    private static string[] Words(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
