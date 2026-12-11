using System.Diagnostics.CodeAnalysis;

static class Scratch
{
    [RequiresUnreferencedCode("scratch")]
    public static void Reach() { }

    public static void Call() => Reach();
}
