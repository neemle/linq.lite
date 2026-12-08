using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
internal record Item(string Name, int Group, int Value);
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
    static partial void Extra()
    {
        Core();
        BatchC1();
        BatchC2();
        BatchC3();
        Review();
        Families();
        Numeric();
        Dictionaries();
        Batch16();
        Batch17();
        Batch18();
        Batch19();
        BatchB1();
        BatchB2();
        BatchB3();
        BatchB4();
        BatchC4();
        BatchB5();
        BatchC6();
        BatchB7();
        Batch20_array(); Batch20_list(); Batch20_enumerable(); Batch20_where(); Batch20_select(); Batch20_skiptake(); Batch20_append(); Batch20_join(); Batch20_leftjoin(); Batch20_rightjoin(); Batch20_groupjoin(); Batch20_join_list(); Batch20_join_enumerable(); Batch20_join_where(); Batch20_join_select(); Batch20_join_traced(); Batch20_join_empty_outer(); Batch20_join_empty_inner(); Batch20_leftjoin_empty_inner(); Batch20_groupjoin_traced(); Batch20_groupby_groups(); Batch20_groupby_element_groups(); Batch20_groupby_result(); Batch20_groupby_result_noelement(); Batch20_groupby_select(); Batch20_groupby_where_select(); Batch20_groupby_list(); Batch20_groupby_empty_result(); Batch20_groupby_traced_groups(); Batch20_distinct(); Batch20_distinct_list(); Batch20_distinct_where(); Batch20_distinctby(); Batch20_intersect(); Batch20_except(); Batch20_union(); Batch20_intersectby(); Batch20_exceptby(); Batch20_orderby(); Batch20_orderby_desc_thenby(); Batch20_order(); Batch20_orderby_where(); Batch20_concat(); Batch20_zip(); Batch20_defaultifempty(); Batch20_chunk_select(); Batch20Comparers(); Batch23(); Batch24(); Batch26(); Batch28(); Batch29(); BatchA1(); BatchA2(); BatchA3(); BatchA4(); BatchA5();    }
        BatchB6();
        Batch20_array(); Batch20_list(); Batch20_enumerable(); Batch20_where(); Batch20_select(); Batch20_skiptake(); Batch20_append(); Batch20_join(); Batch20_leftjoin(); Batch20_rightjoin(); Batch20_groupjoin(); Batch20_join_list(); Batch20_join_enumerable(); Batch20_join_where(); Batch20_join_select(); Batch20_join_traced(); Batch20_join_empty_outer(); Batch20_join_empty_inner(); Batch20_leftjoin_empty_inner(); Batch20_groupjoin_traced(); Batch20_groupby_groups(); Batch20_groupby_element_groups(); Batch20_groupby_result(); Batch20_groupby_result_noelement(); Batch20_groupby_select(); Batch20_groupby_where_select(); Batch20_groupby_list(); Batch20_groupby_empty_result(); Batch20_groupby_traced_groups(); Batch20_distinct(); Batch20_distinct_list(); Batch20_distinct_where(); Batch20_distinctby(); Batch20_intersect(); Batch20_except(); Batch20_union(); Batch20_intersectby(); Batch20_exceptby(); Batch20_orderby(); Batch20_orderby_desc_thenby(); Batch20_order(); Batch20_orderby_where(); Batch20_concat(); Batch20_zip(); Batch20_defaultifempty(); Batch20_chunk_select(); Batch20Comparers(); Batch23(); Batch24(); Batch26(); Batch28(); Batch29(); BatchA1(); BatchA2(); BatchA3(); BatchA4(); BatchA5(); BatchA6();    }
}
