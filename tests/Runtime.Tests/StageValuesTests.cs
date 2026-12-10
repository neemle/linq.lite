using Neemle.LinqLite;

internal static class StageValuesTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void KeepsEachValueAtItsIndex()
    {
        var state = StageValues.Create(4).Put<int>(2, 7).Put<string?>(0, null).Put<int[]>(3, [1, 2]).Put<long>(1, 9L);
        Require(state.Get<int>(2) == 7 && state.Get<long>(1) == 9L, "a value type was not kept at its index");
        Require(state.Get<string?>(0) == null && state.Get<int[]>(3).Length == 2, "a reference was not kept at its index");
    }

    internal static void NamesTheParameterOfANullValue()
    {
        var state = StageValues.Create(2).Put<string?>(0, "x").Put<string?>(1, null);
        Require(state.NotNull(0, "first") == state, "a value that is there was refused");
        try { state.NotNull(1, "second"); }
        catch (ArgumentNullException exception)
        {
            Require(exception.ParamName == "second", "the exception names " + exception.ParamName);
            return;
        }
        Require(false, "a null value was accepted");
    }
}
