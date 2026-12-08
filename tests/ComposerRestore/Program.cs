using Neemle.CSharpComposer;

// Positive control of the restore path (LINQ-16): the package was restored from the runner's feed in locked mode and its code is usable here. Composer parses a unit and renders it again.
var rendered = Cs.Parse("class C { int Compute() { return 1; } }").Root.Render();
if (!rendered.Contains("Compute", StringComparison.Ordinal)) return 1;
Console.WriteLine(rendered);
return 0;
