using Neemle.LinqLite;

internal static class StageValuesTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void KeepsEachValueAtItsIndex()
    {
        var state = StageValues.Create().Put<int>(2, 7).Put<string?>(0, null).Put<int[]>(3, [1, 2]).Put<long>(1, 9L);
        Require(state.Get<int>(2) == 7 && state.Get<string?>(0) == null, "a value was not kept at its index");
        Require(state.Get<int[]>(3).Length == 2 && state.Get<long>(1) == 9L, "a value was not kept at its index");
    }

    internal static void KeepsAnEmptyArrayAsNothingAndReadsItBack()
    {
        var state = StageValues.Create().PutArray<int>(0, []).PutArray(1, new[] { 5 }).PutArray<int>(2, [])
            .Put<long>(3, 4L).PutArray<int>(4, []);
        Require(state.GetArray<int>(0).Length == 0, "an empty array was not read as empty");
        Require(state.GetArray<int>(1)[0] == 5 && state.GetArray<int>(2).Length == 0, "a kept array was not read back");
        Require(state.Get<long>(3) == 4L && state.GetArray<int>(4).Length == 0, "the values after the empty ones moved");
        Require(StageValues.Create().PutArray<int>(0, null).GetArray<int>(0) == null, "a null array was read as empty");
    }

    internal static void KeepsEveryValueOfALongRun()
    {
        var state = StageValues.Create();
        for (var index = 0; index < 400; index++) state = state.PutArray(index, new[] { index });
        for (var index = 0; index < 400; index++)
            Require(state.GetArray<int>(index)[0] == index, "the value at " + index + " was not the one put there");
    }

    internal static void NamesTheParameterOfANullValue()
    {
        var state = StageValues.Create().Put<string?>(0, "x").PutArray<int>(1, null).PutArray<int>(2, []);
        state.NotNull(0, "first");
        state.NotNull(2, "third");
        try { state.NotNull(1, "second"); }
        catch (ArgumentNullException exception)
        {
            Require(exception.ParamName == "second", "the exception names " + exception.ParamName);
            return;
        }
        Require(false, "a null value was accepted");
    }
}
