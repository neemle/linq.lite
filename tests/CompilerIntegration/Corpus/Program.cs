using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
internal record Item(string Name, int Group, int Value);
// Marks the entry method of a case file: a static void method without parameters that prints the rows of the file. The shard fixture (eng/scripts/Verify.cs) calls the entry methods of its files, in the order of the
// file paths; a case file lives in a family folder under Corpus/ and declares at least one. Files directly under Corpus/ and strict-set/ are support and are compiled into every shard.
[AttributeUsage(AttributeTargets.Method)]
internal sealed class CorpusEntryAttribute : Attribute { }
internal static partial class Program
{
    static void Line<T>(string name, IEnumerable<T> values) => Console.WriteLine(name + ":" + string.Join(",", values));
    static void Value(string name, object value) => Console.WriteLine(name + ":" + Convert.ToString(value, CultureInfo.InvariantCulture));
    static void Error(string name, Action action) { try { action(); Console.WriteLine(name + ":none"); } catch (Exception e) { Console.WriteLine(name + ":" + (e switch { ArgumentNullException => nameof(ArgumentNullException), ArgumentException => nameof(ArgumentException), InvalidOperationException => nameof(InvalidOperationException), OverflowException => nameof(OverflowException), InvalidCastException => nameof(InvalidCastException), NullReferenceException => nameof(NullReferenceException), _ => throw new InvalidOperationException("Unexpected exception", e) })); } }
    static IEnumerable<int> Deferred(List<int> source, int min) => source.Where(x => x > min).Select(x => x * 3);
    static IEnumerable<int> EscapeArray(int[] source, int min) => source.Where(x => x > min).Select(x => x * 3 + 1);
    static IEnumerable<int> EscapeList(List<int> source, int min) { return source.Where(x => x > min).Select(x => x * 2); }
    static IEnumerable<int> EscapeNull() => ((int[])null).Where(x => x > 0).Select(x => x);
    static IEnumerable<int> EscapeIndexed(int[] source) => source.Where((x, i) => i > 0).Select((x, i) => x + i);
}
