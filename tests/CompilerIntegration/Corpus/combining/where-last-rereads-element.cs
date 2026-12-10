#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void WhereLastRereadsElement()
    {
        Outcome("where-last", () =>
        {
            int[] data = [1, 2, 3];
            return Show(data.Where(x => { data[2] = 99; return true; }).Last());
        });
        Outcome("where-select-last", () =>
        {
            int[] data = [1, 2, 3];
            return Show(data.Where(x => { data[2] = 99; return true; }).Select(x => x + 1).Last());
        });
        Outcome("where-prepend-last", () =>
        {
            int[] data = [1, 2, 3];
            return Show(data.Where(x => { data[2] = 99; return true; }).Prepend(0).Last());
        });
        Outcome("where-prepend-lastordefault", () =>
        {
            int[] data = [1, 2, 3];
            return Show(data.Where(x => { data[2] = 77; return x < 3; }).Prepend(0).LastOrDefault());
        });
        Outcome("list-where-prepend-last", () =>
        {
            List<int> data = [1, 2, 3];
            return Show(data.Where(x => { data[2] = 99; return true; }).Prepend(0).Last());
        });
    }
}
