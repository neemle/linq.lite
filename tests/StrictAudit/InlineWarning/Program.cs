// R9: a lambda that calls an obsolete member under a warning suppression, and one inside an obsolete member. Moved into the generated helper they would warn there (CS0618), and this project treats
// warnings as errors: the lambdas must keep their delegates (the report says so) and the project must build through the real targets.
int[] values = { 5, 3, 9, 1 };
#pragma warning disable CS0618
Console.WriteLine(values.Count(x => Legacy.Accept(x)));
Console.WriteLine(Old.Count(values));
#pragma warning restore CS0618

internal static class Legacy
{
    [Obsolete("use the new predicate")] internal static bool Accept(int value) => value > 2;
}

internal static class Old
{
    [Obsolete("old")] internal static int Count(int[] values) => values.Count(x => Legacy.Accept(x));
}
