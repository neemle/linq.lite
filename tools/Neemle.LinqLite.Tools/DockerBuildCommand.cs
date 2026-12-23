using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal sealed class DockerBuildCommand(
    Func<IReadOnlyList<string>, int>? docker = null,
    TextWriter? error = null,
    TimeSpan? pause = null) : ICommand
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(10);

    public string Name => "docker-build";

    public int Run(string[] args)
    {
        var split = Array.IndexOf(args, "--");
        if (split < 0)
        {
            throw new ToolFailure("usage: docker-build <build arguments> -- <target arguments>");
        }

        var common = args[..split];
        var build = docker ?? Docker;
        var code = Fetch(build, ["build", .. common, "--target", "fetch", "."]);
        return code != 0 ? code : build(["build", .. common, .. args[(split + 1)..], "."]);
    }

    private static int Docker(IReadOnlyList<string> arguments)
    {
        try
        {
            return ProcessRunner.Inherit("docker", arguments);
        }
        catch (Win32Exception failure)
        {
            throw new ToolFailure($"could not start docker: {failure.Message}");
        }
    }

    private int Fetch(Func<IReadOnlyList<string>, int> build, string[] arguments)
    {
        var code = build(arguments);
        if (code == 0)
        {
            return 0;
        }

        (error ?? Console.Error).WriteLine(
            "docker-build: the fetch step (base image, Alpine packages, NuGet restore) failed with "
            + $"exit code {code}; trying once more");
        Thread.Sleep(pause ?? Pause);
        return build(arguments);
    }
}
