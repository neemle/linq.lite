int[] data = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5];
int[] none = [];
int limit = 4;
var list = data.ToList();

Report("where-select-count", data.Where(x => x > 2).Select(x => x * 2).Count());
Report("where-select-sum", data.Where(x => x > 2).Select(x => x * 2).Sum());
Report("where-where-select-count", data.Where(x => x > 1).Where(x => x < 6).Select(x => x + 1).Count());
Report("select-select-sum", data.Select(x => x + 1).Select(x => x * 3).Sum());
ReportList("where-select-tolist", data.Where(x => x > 2).Select(x => x * 2).ToList());
Report("capture-where-select-sum", data.Where(x => x > limit).Select(x => x - limit).Sum());
Report("empty-where-select-count", none.Where(x => x > 0).Select(x => x).Count());
Report("empty-where-select-sum", none.Where(x => x > 0).Select(x => x).Sum());
ReportList("empty-where-select-tolist", none.Where(x => x > 0).Select(x => x).ToList());
Report("nothing-passes-count", data.Where(x => x > 100).Select(x => x).Count());
Report("refused-select-where-count", data.Select(x => x * 2).Where(x => x > 6).Count());
Report("refused-list-where-select-sum", list.Where(x => x > 2).Select(x => x * 2).Sum());
Report("refused-where-select-sum-long", data.Where(x => x > 2).Select(x => (long)x).Sum());

static void Report(string name, long value) => Console.WriteLine($"{name}: {value}");

static void ReportList(string name, List<int> values) => Console.WriteLine($"{name}: [{string.Join(",", values)}] count {values.Count} capacity {values.Capacity}");
