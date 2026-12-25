using System.Collections;
using System.Globalization;

namespace LinqLite.Integration.Tests;

// What a run shows: its value or its exception, then every step the user's code saw, in order.
internal static class PlanAnswer
{
    public static string Of(PlanWorld world, Func<object?> query)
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

    private static string Shown(object? value) => value switch
    {
        null => "null",
        string text => "'" + text,
        Array array => Named(array) + "[" + array.Length + "]" + (Shared(array) ? " shared " : " own ")
            + Items(array),
        IEnumerable items => Named(value) + " room " + Room(value) + ": " + Items(items),
        IFormattable number => Named(value) + " " + number.ToString(null, CultureInfo.InvariantCulture),
        _ => Named(value) + " " + value,
    };

    private static string Named(object value)
    {
        var type = value.GetType();
        return type.Name + string.Concat(type.GetGenericArguments().Select(argument => " " + argument.Name))
            + (type.IsArray ? " of " + type.GetElementType() : string.Empty);
    }

    private static string Items(IEnumerable items) => string.Join(";", items.Cast<object?>().Select(Shown));

    // Whether an empty answer is the shared empty array is visible to the caller.
    private static bool Shared(Array array) => array.Length == 0 && ReferenceEquals(
        array,
        typeof(Array).GetMethod(nameof(Array.Empty))!.MakeGenericMethod(array.GetType().GetElementType()!)
            .Invoke(null, null));

    // The room a list, a set or a dictionary was made with.
    private static object? Room(object value)
    {
        var type = value.GetType();
        return type.GetMethod("EnsureCapacity", [typeof(int)])?.Invoke(value, [0])
            ?? type.GetProperty("Capacity")?.GetValue(value);
    }
}
