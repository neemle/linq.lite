using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// One side of the start-up stage: the template its program repeats and the generator mode it is built with.
internal sealed record StartupArm(string Name, string Template, string Mode)
{
    public static readonly StartupArm Off = new("off", "Chains", "off");

    public static readonly StartupArm On = new("on", "Chains", "on");

    public static readonly StartupArm Statics = new("statics", "Statics", "off");

    public static readonly IReadOnlyList<StartupArm> All = [Off, On, Statics];

    public static readonly IReadOnlyList<int> Counts = [1, 10, 100];

    public string Program(int sites)
    {
        return StartupSources.Folder(Template, sites);
    }
}
