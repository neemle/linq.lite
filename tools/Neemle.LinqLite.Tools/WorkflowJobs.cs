using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class WorkflowJobs
{
    private readonly Dictionary<string, List<string>> jobs = [];

    private WorkflowJobs()
    {
    }

    public IEnumerable<string> Names => jobs.Keys;

    public static WorkflowJobs Read(IEnumerable<string> lines)
    {
        var read = new WorkflowJobs();
        List<string>? body = null;
        foreach (var line in lines.SkipWhile(line => line != "jobs:").Skip(1))
        {
            var head = Regex.Match(line, @"^  ([a-z][a-z0-9-]*):$");
            if (head.Success)
            {
                body = [];
                read.jobs[head.Groups[1].Value] = body;
            }
            else
            {
                body?.Add(line);
            }
        }

        return read;
    }

    public IReadOnlyList<string> Body(string job)
    {
        return jobs.TryGetValue(job, out var body) ? body : [];
    }

    public IReadOnlyList<string> Needs(string job)
    {
        const string Key = "    needs:";
        var line = Body(job).FirstOrDefault(line => line.StartsWith(Key, StringComparison.Ordinal));
        return line is null
            ? []
            : line[Key.Length..].Split([' ', '[', ']', ','], StringSplitOptions.RemoveEmptyEntries);
    }
}
