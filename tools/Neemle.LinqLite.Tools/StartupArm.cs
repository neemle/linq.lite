using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// One side of the start-up stage: the template its program repeats and the generator mode it is built with.
internal sealed record StartupArm(string Name, string Template, string Mode)
{
    public static readonly StartupArm Off = new("off", "Chains", "off");

    public static readonly StartupArm On = new("on", "Chains", "on");

    public static readonly StartupArm Statics = new("statics", "Statics", "off");

    public static readonly StartupArm Single = new("single", "Single", "off");

    public static readonly StartupArm ShapesOff = new("shapes-off", "Shapes", "off");

    public static readonly StartupArm ShapesOn = new("shapes-on", "Shapes", "on");

    public static readonly StartupArm GenericOff = new("generic-off", "Generic", "off");

    public static readonly StartupArm GenericOn = new("generic-on", "Generic", "on");

    public static readonly IReadOnlyList<StartupArm> All =
        [Off, On, Statics, Single, ShapesOff, ShapesOn, GenericOff, GenericOn];

    public static readonly IReadOnlyList<int> Counts = [1, 10, 100];

    public string Program(int sites)
    {
        return StartupSources.Folder(Template, sites);
    }
}
