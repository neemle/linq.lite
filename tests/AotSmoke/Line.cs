// One line per row: the kind of its message, the row as written, its answer or exception type, the count of lambda
// calls, the ParamName and, last, the message. aot-smoke compares the lines of the generator-off and the generator-on
// binary; of a literal row it leaves the message out.
using System.Runtime.CompilerServices;

namespace AotSmoke;

internal static class Line
{
    private static int calls;

    // The count of the last row.
    public static int Calls => calls;

    // What every lambda of the program returns through, so that the line shows how often they ran.
    public static T Call<T>(T answer)
    {
        calls++;
        return answer;
    }

    // The generated code takes the message of what this row raises, if it raises, from the runtime.
    public static void Chosen<T>(Func<T> row, [CallerArgumentExpression(nameof(row))] string written = "") =>
        Write("chosen", written, row);

    // The generated code carries the message of what this row raises as a literal text.
    public static void Literal<T>(Func<T> row, [CallerArgumentExpression(nameof(row))] string written = "") =>
        Write("literal", written, row);

    private static void Write<T>(string kind, string written, Func<T> row)
    {
        calls = 0;
        try
        {
            var answer = row();
            Console.WriteLine($"{kind}|{written}|{answer}|{calls}||");
        }
        catch (Exception raised)
        {
            var parameter = (raised as ArgumentException)?.ParamName;
            var message = raised.Message.ReplaceLineEndings(" ");
            Console.WriteLine($"{kind}|{written}|{raised.GetType().FullName}|{calls}|{parameter}|{message}");
        }
    }
}
