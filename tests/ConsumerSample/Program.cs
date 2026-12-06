int[] numbers = [1, 2, 3, 4, 5];
var list = new List<int> { 2, 4, 6 };
Console.WriteLine(numbers.Any());
Console.WriteLine(numbers.Count());
Console.WriteLine(numbers.Where(x => x > 2).Count());
Console.WriteLine(numbers.Select(x => x * 2).Sum());
Console.WriteLine(numbers.Where(x => x % 2 == 0).Any());
Console.WriteLine(numbers.First());
Console.WriteLine(numbers.Contains(4));
Console.WriteLine(list.Count(x => x > 2));
Console.WriteLine(string.Join(",", numbers.Where(x => x > 2).ToArray()));
Console.WriteLine(numbers.All(x => x > 0));
foreach (var value in from number in numbers where number > 3 select number)
    Console.WriteLine(value);
