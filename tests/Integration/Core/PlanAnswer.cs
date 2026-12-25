namespace LinqLite.Integration.Tests;

// What a run shows: its value or its exception, then every step the user's code saw, in order.
internal static class PlanAnswer
{
    public static string Of(PlanWorld world, Func<object> query)
    {
        string answer;
        try
        {
            answer = Shown(query());
        }
        catch (ArgumentNullException error)
        {
            answer = "ArgumentNullException " + error.ParamName;
        }
        catch (Exception error)
        {
            answer = error.GetType().Name + " " + error.Message;
        }

        return answer + " after " + string.Join(", ", world.Log);
    }

    private static string Shown(object value) => value switch
    {
        int[] array => Shown(array),
        string[] array => Shown(array),
        _ => value.GetType().Name + " " + value,
    };

    // Whether an empty answer is the shared empty array is visible to the caller.
    private static string Shown<T>(T[] array) =>
        typeof(T).Name + "[" + array.Length + "]" + (ReferenceEquals(array, Array.Empty<T>()) ? " shared " : " own ")
        + string.Join(";", array);
}
