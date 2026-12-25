using Strict;

// usage: Strict --list | --bytes <length>... | <shape> <length> <calls> <warmup>
var shapes = Catalog.All();
if (args is ["--list"])
{
    foreach (var shape in shapes)
    {
        Console.WriteLine($"{shape.Name} {shape.MinLength}");
    }

    return 0;
}

if (args is ["--bytes", .. var lengths])
{
    foreach (var length in lengths.Select(int.Parse))
    {
        var data = Data.Of(length);
        foreach (var shape in shapes.Where(shape => shape.MinLength <= length))
        {
            Bytes(shape, data, length);
        }
    }

    return 0;
}

if (args.Length != 4)
{
    Console.Error.WriteLine("usage: Strict --list | --bytes <length>... | <shape> <length> <calls> <warmup>");
    return 2;
}

var asked = shapes.Single(shape => shape.Name == args[0]);
var source = Data.Of(int.Parse(args[1]));
var calls = int.Parse(args[2]) + int.Parse(args[3]);
long sink = 0;
for (var i = 0; i < calls; i++)
{
    sink += asked.Run(source);
}

Console.WriteLine($"{asked.Name} {args[1]} {sink}");
return 0;

// The worst of 1000 single calls after a warm-up, so that a buffer rented on the first call does not count.
static void Bytes(Shape shape, Data data, int length)
{
    long result = 0, worst = 0;
    for (var i = 0; i < 200; i++)
    {
        result = shape.Run(data);
    }

    for (var i = 0; i < 1000; i++)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var next = shape.Run(data);
        worst = Math.Max(worst, GC.GetAllocatedBytesForCurrentThread() - before);
        result = next == result ? next : long.MinValue;
    }

    Console.WriteLine($"{shape.Name} {length} {worst} {result}");
}
