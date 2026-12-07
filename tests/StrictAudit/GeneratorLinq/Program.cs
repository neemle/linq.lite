// R1: the LINQ call is written by a source generator, so no audited source tree holds it; only the emitted assembly does.
Console.WriteLine(string.Join(",", Gen.Emitted.Make(new[] { 1, 2, 3 })));
