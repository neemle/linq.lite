// R2: the receiver type exists only in generator output, so the host's compilation cannot bind this LINQ call; the emitted assembly still holds it.
var box = new Gen.Box();
var big = box.Items.Where(x => x > 1).ToArray();
Console.WriteLine(big.Length);
