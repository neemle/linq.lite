using System.Globalization;

// No argument: the names. --paths: which code each row runs. <row> <warm calls>: stack gap, depth and answer.
if (args.Length == 0)
{
    foreach (var row in Rows.All) Console.WriteLine(row.Name);
    return 0;
}

if (args[0] == "--paths")
{
    foreach (var row in Rows.All) Console.WriteLine($"{row.Name} {(Meter.Generated(row) ? "generated" : "linq")}");
    return 0;
}

var asked = Rows.All.Single(row => row.Name == args[0]);
var (gap, depth, answer) = Meter.Measure(asked, int.Parse(args[1], CultureInfo.InvariantCulture));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{asked.Name} {gap} {depth} {answer}"));
return 0;
