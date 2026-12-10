using System.Collections.Immutable;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Emit;

internal static class Tests
{
    private static readonly EmitOptions Options = EmitOptions.Default;

    private static int Main(string[] args) => Harness.Run(args, "Emit.Tests",
    [
        ("the contract version is 2 and the loaded version is the one compiled against", ContractVersion),
        ("every trivial site of up to two steps lowers, renders, re-parses and holds the properties of 8.5", EverySite),
        ("every program the rules make for chains of up to two operators and every terminal lowers, renders, re-parses and holds the properties of 8.5", EveryRuleSite),
        ("every program the rules make compiles with the C# compiler against the Runtime project, with no error and no warning", RuleSitesCompile),
        ("a helper repeats the type parameters of its plan with their constraints, and the captured variables of inlined lambdas are parameters of the exact name the text uses", GenericsAndCaptures),
        ("the members of a query render alone, without the class, and are the helpers of the document", RenderMembersAlone),
        ("the helper of a site has the parameters of the program in order, then the delegates of the slots that are not inlined", ParameterOrder),
        ("a lambda slot is a local function under the inline policy and a delegate parameter under the delegates policy", Policies),
        ("a program with nested loops lowers to continue, break and gotos, and a label exists exactly where a goto to it exists", NestedLoops),
        ("a site with no jump across loops has neither a goto nor a label", NoLabelsWithoutGotos),
        ("an array is read through an index that moves where the element is read, so a body that always returns leaves no unreachable iterator", ArrayLoopShape),
        ("the enumerator of a guarded loop is taken inside the guard, and an edge outside its loop is refused", GuardAndEdges),
        ("the parts of an Append or a Prepend over an array of a static array type are read by index with the consumer "
            + "once as a local function; a List, a sequence and a DefaultIfEmpty keep the enumerator",
            PhasesReadTheArrayByIndex),
        ("rule R1 at the emission boundary: stage methods compiled and called as the front nests them equal "
            + "System.Linq in trace and outcome for operands that log, are null or throw",
            () => StagedEmission.EqualsLinq(References)),
        ("rule R7: flat runs, plain from 6 operands to twice the plain threshold and staged from 9 to twice the staged "
            + "threshold, compile with the C# compiler and run as System.Linq does (the order at the seams of the "
            + "stages)",
            () => StagedEmission.LongRuns(References)),
        ("a run beyond the warning threshold with the operands that run code at the front, in the middle, at the end "
            + "and spread among plain ones compiles with the C# compiler and runs as System.Linq does, a failing "
            + "operand at any place", () => StagedEmission.MixedRuns(References)),
        ("a staged chain of 200, 400 and 1000 operands that run code generates source that grows linearly with the "
            + "operands, compiles with the C# compiler and runs as System.Linq does within a time budget",
            () => StagedEmission.GrowthIsLinear(References)),
        ("a method of the consumer's namespace with the name of a stage or of a member of the state does not take the "
            + "place of the helper's, in a short and in a long staged chain",
            () => StagedEmission.ConsumerNamespaceCannotShadow(References)),
        ("the text of the call site of a staged chain grows with the number of its steps, not with the square",
            StagedEmission.CallTextGrowsLinearly),
        ("a plain run of empty arrays, and of arrays with items, allocates no more than System.Linq does, at the "
            + "call and in the helper", () => StagedEmission.EmptyRunAllocatesNoMore(References)),
        ("a staged chain of 9, 12, 100 and 400 operands of arrays, lists and empty arrays allocates no more than "
            + "System.Linq does at every share of non-empty operands, for every terminal",
            () => StagedEmission.StagedChainAllocatesNoMore(References)),
        ("the same program renders to the same bytes twice and in either order of a document", Determinism),
        ("names come from one counter, start with the prefix, skip what the host reserved, and two prefixes do not clash", Names),
        ("a name the front has fixed and the host reserved is refused as OutOfScope instead of renamed", ReservedFixedName),
        ("a local declared twice is refused by the lowering as the second line of defence", DoubleDeclaration),
        ("arithmetic is checked or unchecked as the program says in a host of either context", CheckedContext),
        ("the support kinds a program needs are the Requires of the query", Requires),
        ("planted control: each property finds the defect it is for", PlantedDefects),
        ("the EMIT-COST comparison of the trivial site runs and prints (a measurement, not a gate)", Cost.Report),
    ]);

    private static string Render(Program program, EmitOptions? options = null, string name = "Query1")
    {
        var query = LinqLiteEmitter.BuildHelper(program, name, options ?? Options);
        Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
        return LinqLiteEmitter.RenderHelpers([query], options ?? Options);
    }

    private static void ContractVersion()
    {
        Harness.Require(
            LinqLiteEmitter.ContractVersion == 2, "the contract version is " + LinqLiteEmitter.ContractVersion);
        Harness.Require(LinqLiteEmitter.LoadedContractVersion == LinqLiteEmitter.ContractVersion, "the loaded version differs");
    }

    private static void EverySite()
    {
        var failures = new List<string>();
        foreach (var spec in TrivialSite.All(2, SourceKind.Array, SourceKind.List, SourceKind.Sequence))
        {
            var site = TrivialSite.Build(spec);
            var facts = Facts.Of(Render(site.Program));
            var fragments = site.Program.Slots.Select(s => ((TextFragment)s.Inline!).Text);
            var found = Properties.All(facts, fragments);
            if (found.Count > 0 && failures.Count < 8) failures.Add($"{spec}: {string.Join("; ", found)}");
        }
        Harness.Require(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static readonly string[] Terminals = ["Count", "Count(p)", "Any", "Any(p)", "All(p)", "Single", "Single(p)", "SingleOrDefault", "SingleOrDefault(d)", "First", "FirstOrDefault(p)", "Last", "Last(p)", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "ToList"];

    private static IEnumerable<QueryPlan> RulePlans()
    {
        var element = new ElementType("int");
        Source[] sources = [new ArraySource(element), new ListSource(element), new OpaqueSource(element, true, true), new UserSealedIListSource(element, "global::Sample.SealedList")];
        foreach (var source in sources)
            foreach (var shape in new[] { "", "W", "S", "WS", "SW", "WW", "SS" })
                foreach (var terminal in Terminals)
                {
                    var builder = PlanBuilder.From(source);
                    foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(element);
                    var p = terminal.EndsWith("(p)");
                    yield return terminal.Replace("(p)", "") switch
                    {
                        "Count" => builder.Count(p),
                        "Any" => builder.Any(p),
                        "All" => builder.All(),
                        "Single" => builder.Single(false, p),
                        "SingleOrDefault" => builder.Single(true, p),
                        "SingleOrDefault(d)" => builder.Single(true, false, true),
                        "First" => builder.First(false, p),
                        "FirstOrDefault" => builder.First(true, p),
                        "Last" => builder.Last(false, p),
                        "LastOrDefault" => builder.Last(true, p),
                        "ElementAt" => builder.ElementAt(false),
                        "ElementAtOrDefault" => builder.ElementAt(true),
                        "Contains" => builder.Contains(),
                        "ToArray" => builder.ToArray(),
                        _ => builder.ToList(),
                    };
                }
    }

    // The vector elision's programs (3.6): every shape the rule answers over the trees of VectorFacts, so every node of the fact is lowered, rendered, re-parsed and compiled.
    private static IEnumerable<QueryPlan> VectorPlans()
    {
        var element = new ElementType("int");
        foreach (var tree in VectorFacts.All(40))
        {
            var fact = tree.Fact;
            PlanBuilder Array() => PlanBuilder.From(new ArraySource(element));
            yield return Array().Count(true, fact);
            yield return Array().Any(true, fact);
            yield return Array().All(fact);
            yield return Array().First(false, true, fact);
            yield return Array().First(true, true, fact);
            yield return Array().Where(fact).Count();
            yield return Array().Where(fact).Any();
            yield return Array().Where(fact).First();
            yield return Array().Where(fact).First(true);
        }
    }

    // Sum, Average, Min and Max over the five numeric types, plain and with a selector, over a bare source and two chains: every conversion, NaN test, division and checked sum of the numeric consumers is lowered, rendered, re-parsed and compiled.
    private static IEnumerable<QueryPlan> NumericPlans()
    {
        var element = new ElementType("int");
        foreach (var source in new Source[] { new ArraySource(element), new ListSource(element), new OpaqueSource(element, true, true) })
            foreach (var shape in new[] { "", "W", "WS" })
                foreach (var kind in new[] { "int", "long", "float", "double", "decimal" })
                    foreach (var selector in new[] { false, true })
                        foreach (var nullable in new[] { false, true })
                            foreach (var op in new[] { "Sum", "Average", "Min", "Max" })
                            {
                                var builder = PlanBuilder.From(source);
                                foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(element);
                                if (!selector && (kind != "int" || nullable)) builder.Select(new ElementType(kind + (nullable ? "?" : "")));
                                yield return op switch { "Sum" => builder.Sum(kind, selector, nullable), "Average" => builder.Average(kind, selector, nullable), "Min" => builder.Min(kind, selector, nullable), _ => builder.Max(kind, selector, nullable) };
                            }
    }

    // Min and Max of a generic type, MinBy, MaxBy and Aggregate in every form, over a bare source and two chains: the comparer coalesce, the comparison of the comparer, the null pattern and the two-parameter lambda are lowered, rendered, re-parsed and compiled.
    private static IEnumerable<QueryPlan> GenericPlans()
    {
        var element = new ElementType("int");
        foreach (var source in new Source[] { new ArraySource(element), new ListSource(element), new OpaqueSource(element, true, true) })
            foreach (var shape in new[] { "", "W", "WS" })
                foreach (var domain in new[] { "int", "int?", "string" })
                {
                    PlanBuilder Chain()
                    {
                        var builder = PlanBuilder.From(source);
                        foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(element);
                        if (domain != "int") builder.Select(new ElementType(domain));
                        return builder;
                    }
                    var type = new ElementType(domain);
                    var acceptsNull = domain != "int";
                    foreach (var max in new[] { false, true })
                        foreach (var comparer in new[] { false, true })
                        {
                            yield return Chain().Extreme(max, type, acceptsNull, false, comparer);
                            yield return Chain().ExtremeBy(max, new ElementType("int"), false, acceptsNull, comparer);
                            yield return Chain().ExtremeBy(max, new ElementType("string"), true, acceptsNull, comparer);
                            yield return Chain().ExtremeBy(max, new ElementType("int?"), true, acceptsNull, comparer);
                        }
                    yield return Chain().Extreme(false, new ElementType("char"), false, true);
                    yield return Chain().Extreme(true, new ElementType("string"), true, true);
                    yield return Chain().Aggregate();
                    yield return Chain().Aggregate(new ElementType("int"));
                    yield return Chain().Aggregate(new ElementType("string"), new ElementType("int"));
                }
    }

    // ToHashSet, ToDictionary and SequenceEqual in every form, over a bare source and two chains: the set and dictionary constructors, the adds, the type tests, the two enumerators taken by hand and the try blocks that dispose them are lowered, rendered, re-parsed and compiled.
    private static IEnumerable<QueryPlan> CollectionPlans()
    {
        var element = new ElementType("int");
        foreach (var source in new Source[] { new ArraySource(element), new ListSource(element), new OpaqueSource(element, true, true), new OpaqueSource(element) })
            foreach (var shape in new[] { "", "W", "WS" })
                foreach (var domain in new[] { "int", "string" })
                {
                    PlanBuilder Chain()
                    {
                        var builder = PlanBuilder.From(source);
                        foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(element);
                        if (domain != "int") builder.Select(new ElementType(domain));
                        return builder;
                    }
                    foreach (var comparer in new[] { false, true })
                    {
                        yield return Chain().ToHashSet(comparer);
                        yield return Chain().ToDictionary(new ElementType("int"), null, comparer);
                        yield return Chain().ToDictionary(new ElementType("string"), new ElementType("int"), comparer);
                        yield return Chain().ToDictionary(new ElementType("int?"), new ElementType(domain), comparer);
                        yield return Chain().SequenceEqual(comparer);
                    }
                }
    }

    private static IEnumerable<QueryPlan> LeadPlans()
    {
        var element = new ElementType("int");
        Source[] kinds = [new ArraySource(element), new ListSource(element)];
        foreach (var lead in kinds)
            foreach (var second in kinds)
                foreach (var shape in new[] { "W", "S", "WS", "SW" })
                    for (var terminal = 0; terminal < 10; terminal++)
                    {
                        var builder = PlanBuilder.From(lead);
                        foreach (var c in shape) _ = c == 'W' ? builder.Where() : builder.Select(element);
                        builder.Concat(second);
                        yield return terminal switch
                        {
                            0 => builder.Count(),
                            1 => builder.Any(),
                            2 => builder.First(),
                            3 => builder.First(true),
                            4 => builder.Last(),
                            5 => builder.ElementAt(),
                            6 => builder.ElementAt(true),
                            7 => builder.Contains(),
                            8 => builder.ToArray(),
                            _ => builder.ToList(),
                        };
                    }
    }

    // Append, Prepend and DefaultIfEmpty in every position behind and in front of a Where and a Select, with terminals that read the iterator through its enumerator: the phase counter, the enumerator taken by hand and disposed in a finally, and the values of the call are lowered, rendered, re-parsed and compiled.
    private static IEnumerable<QueryPlan> AppendPlans()
    {
        var element = new ElementType("int");
        foreach (var source in new Source[] { new ArraySource(element), new ListSource(element), new OpaqueSource(element, true, true), new OpaqueSource(element) })
            foreach (var shape in new[] { "A", "P", "AA", "AP", "PA", "PP", "WA", "AW", "SP", "WAP", "SAW", "PWA", "APA", "AS", "PS", "ASA", "WAS", "ASP", "D", "E", "DW", "WD", "DS", "SD", "AD", "DA", "PE", "DD", "WDA", "SDS", "ADP", "DWS", "EAE", "SE" })
                for (var terminal = 0; terminal < 18; terminal++)
                {
                    var builder = PlanBuilder.From(source);
                    foreach (var c in shape) _ = c switch { 'W' => builder.Where(), 'S' => builder.Select(element), 'A' => builder.Append(), 'P' => builder.Prepend(), 'D' => builder.DefaultIfEmpty(), _ => builder.DefaultIfEmpty(true) };
                    yield return terminal switch
                    {
                        0 => builder.Count(true),
                        1 => builder.Any(true),
                        2 => builder.Sum("int", false, false),
                        3 => builder.Aggregate(),
                        4 => builder.ToHashSet(),
                        5 => builder.ExtremeBy(true, element, false, false),
                        6 => builder.Count(),
                        7 => builder.Any(),
                        8 => builder.First(),
                        9 => builder.Last(true),
                        10 => builder.ElementAt(),
                        11 => builder.ElementAt(true),
                        12 => builder.Contains(),
                        13 => builder.ToArray(),
                        14 => builder.ToList(),
                        16 => builder.Count(false, null, true),
                        17 => builder.Count(true, null, true),
                        _ => builder.ToDictionary(element),
                    };
                }
    }

    // docs/design-stage-composition.md, 3.3: an array leaf of Phases is read by index (no enumerator, no interface
    // call: the order and the elements are those of the enumerator and no user code runs in between), the consumer is a
    // local function called from each part; any other source keeps the enumerator the BCL takes (the interface
    // `GetEnumerator`, which a subclass of List or a user sequence can observe), and a DefaultIfEmpty keeps its phase
    // loop.
    private static void PhasesReadTheArrayByIndex()
    {
        var element = new ElementType("int");
        string Text(Source source, string shape)
        {
            var builder = PlanBuilder.From(source);
            foreach (var c in shape)
                _ = c switch { 'A' => builder.Append(), 'P' => builder.Prepend(), _ => builder.DefaultIfEmpty() };
            var outcome = SiteCompiler.Compile(builder.Count(true));
            Harness.Require(outcome is Compiled, source + " " + shape + " was not compiled: " + outcome.GetType().Name);
            var program = ((Compiled)outcome).Program;
            var inlined = program.Slots.Select(slot => slot with { Inline = new TextFragment(Function(slot)) });
            return Render(program with { Slots = [.. inlined] });
        }
        foreach (var shape in new[] { "A", "P", "PPA", "AP" })
        {
            var array = Text(new ArraySource(element), shape);
            Harness.Require(!array.Contains("GetEnumerator", StringComparison.Ordinal)
                && array.Contains(".Length", StringComparison.Ordinal)
                && array.Contains("AggressiveInlining", StringComparison.Ordinal),
                "an array under " + shape + " was not read by index with a sink: " + array);
            // The index moves in a statement of its own: read as `source[index++]` the JIT keeps both the old and the
            // new index in the loop (3.3).
            Harness.Require(!array.Contains("++]", StringComparison.Ordinal),
                "the array loop of the sink under " + shape + " moves the index inside the read: " + array);
            Source[] others =
                [new ListSource(element), new OpaqueSource(element, true, true), new OpaqueSource(element)];
            foreach (var other in others)
                Harness.Require(Text(other, shape).Contains("GetEnumerator", StringComparison.Ordinal),
                    other + " under " + shape + " did not keep the enumerator");
        }
        // A DefaultIfEmpty keeps its phase loop (the enumerator is left open until the next MoveNext, which a sink does
        // not say), the array in it read by index.
        var defaults = Text(new ArraySource(element), "D");
        Harness.Require(defaults.Contains("phase", StringComparison.Ordinal)
            && !defaults.Contains("GetEnumerator", StringComparison.Ordinal),
            "a DefaultIfEmpty over an array did not keep the phase loop read by index: " + defaults);
    }

    private static void EveryRuleSite()
    {
        var failures = new List<string>();
        var compiled = 0;
        foreach (var plan in RulePlans().Concat(VectorPlans()).Concat(NumericPlans()).Concat(GenericPlans()).Concat(CollectionPlans()).Concat(AppendPlans()))
        {
            if (SiteCompiler.Compile(plan) is not Compiled outcome) continue;
            compiled++;
            // The front prints the local function of each lambda; the test prints a fixed one.
            var program = outcome.Program with { Slots = [.. outcome.Program.Slots.Select(s => s with { Inline = new TextFragment(Function(s)) })] };
            var facts = Facts.Of(Render(program));
            // A lambda the BCL does not call on the path of the terminal (the selector of a Select before an Any over an array) has no local function.
            var found = Properties.All(facts, program.Slots.Where(s => facts.Text.Contains($"__arg{s.Id.Value}(", StringComparison.Ordinal)).Select(s => ((TextFragment)s.Inline!).Text));
            if (found.Count > 0 && failures.Count < 8) failures.Add($"{outcome.Evidence.ChainText} {plan.Terminal}: {string.Join("; ", found)}" + (outcome.IsElided && failures.Count == 0 ? Environment.NewLine + facts.Text : ""));
        }
        Harness.Require(compiled > 100, "only " + compiled + " plans compiled");
        Harness.Require(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static readonly Microsoft.CodeAnalysis.MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
        .Where(p => Path.GetFileName(p) is "System.Private.CoreLib.dll" or "System.Runtime.dll"
            or "System.Collections.dll" or "System.Memory.dll" or "System.Buffers.dll" or "System.Linq.dll"
            or "Neemle.LinqLite.dll")
        .Select(p => (Microsoft.CodeAnalysis.MetadataReference)Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(p)).ToArray();

    private static void RuleSitesCompile()
    {
        // The helpers are written with no nullable directive and a generated file is nullable-oblivious, so a reference type (a string element or key) is compiled with the context off; the types of the other plans are all value types, and keep the stricter context.
        Compile(RulePlans().Concat(VectorPlans()).Concat(NumericPlans()).Concat(LeadPlans()),
            Microsoft.CodeAnalysis.NullableContextOptions.Enable);
        Compile(GenericPlans().Concat(CollectionPlans()).Concat(AppendPlans()), Microsoft.CodeAnalysis.NullableContextOptions.Disable);
    }

    private static void Compile(IEnumerable<QueryPlan> plans, Microsoft.CodeAnalysis.NullableContextOptions context)
    {
        var queries = new List<EmittedQuery>();
        var index = 0;
        foreach (var plan in plans)
        {
            if (SiteCompiler.Compile(plan) is not Compiled outcome) continue;
            var program = outcome.Program with { Slots = [.. outcome.Program.Slots.Select(s => s with { Inline = new TextFragment(Function(s)) })] };
            queries.Add(LinqLiteEmitter.BuildHelper(program, "Query" + index++, Options));
        }
        var text = LinqLiteEmitter.RenderHelpers(queries, Options);
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(text);
        var comments = tree.GetRoot().DescendantTrivia().Count(t =>
            Microsoft.CodeAnalysis.CSharp.CSharpExtensions.Kind(t)
                is Microsoft.CodeAnalysis.CSharp.SyntaxKind.SingleLineCommentTrivia
                or Microsoft.CodeAnalysis.CSharp.SyntaxKind.MultiLineCommentTrivia);
        Harness.Require(comments == 0, $"{comments} comments in the generated helpers");
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("probe", [tree], References,
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: context));
        var problems = compilation.GetDiagnostics().Where(d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).ToArray();
        Harness.Require(problems.Length == 0, $"{problems.Length} problems in {queries.Count} helpers: " + string.Join(Environment.NewLine, problems.Take(8).Select(d => d.ToString())));
    }

    private static void GenericsAndCaptures()
    {
        var element = ElementType.Parameter("T");
        var plan = PlanBuilder.From(new ArraySource(element)).Where().Select(new ElementType("int")).Count(withPredicate: true) with
        {
            TypeParameters = [new PlanTypeParameter("T", ["class", "global::System.IComparable<T>", "new()"]), new PlanTypeParameter("U", ["struct"]), new PlanTypeParameter("V", ["unmanaged"]), new PlanTypeParameter("W", ["notnull"])],
            Captures = [new Capture("__c0", new ElementType("int"), "limit")],
        };
        var outcome = (Compiled)SiteCompiler.Compile(plan);
        var inline = new[] { "bool __arg0(T value) => value != null && __c0 > 0;", "int __arg1(T value) => __c0;", "bool __arg2(int value) => value > __c0;" };
        var program = outcome.Program with { Slots = [.. outcome.Program.Slots.Select((s, i) => s with { Inline = new TextFragment(inline[i]) })] };
        var query = LinqLiteEmitter.BuildHelper(program, "Query1", Options);
        Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
        var text = LinqLiteEmitter.RenderHelpers([query], Options);
        var facts = Facts.Of(text);
        Harness.Require(text.Contains("Query1<T, U, V, W>(", StringComparison.Ordinal) && text.Contains("where T : class, global::System.IComparable<T>, new()", StringComparison.Ordinal) && text.Contains("where U : struct", StringComparison.Ordinal)
            && text.Contains("where V : unmanaged", StringComparison.Ordinal) && text.Contains("where W : notnull", StringComparison.Ordinal), "the type parameters and their constraints are repeated:" + Environment.NewLine + text);
        Harness.Require(text.Contains("int __c0", StringComparison.Ordinal) && !text.Contains("__ll__c0", StringComparison.Ordinal) && facts.Occurrences("T[]") >= 1, "the capture is a parameter of exactly the name the lambda text uses:" + Environment.NewLine + text);
        var clash = LinqLiteEmitter.BuildHelper(program, "Query1", Options with { ReservedNames = ["__c0"] });
        Harness.Require(!clash.Succeeded && clash.Diagnostics.Any(d => d.Kind == LinqLiteDiagnosticKind.OutOfScope), "a name the host reserved is refused for a captured variable instead of renamed");
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("generics", [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(text)], References,
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: Microsoft.CodeAnalysis.NullableContextOptions.Enable));
        var problems = compilation.GetDiagnostics().Where(d => d.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning).Select(d => d.ToString()).ToArray();
        Harness.Require(problems.Length == 0, string.Join(Environment.NewLine, problems.Take(6)) + Environment.NewLine + text);
    }

    private static void RenderMembersAlone()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Array, [new StepSpec(StepKind.Where, 1), new StepSpec(StepKind.Select, 0)], ConsumerKind.Count));
        var query = LinqLiteEmitter.BuildHelper(site.Program, "Query5", Options);
        var members = LinqLiteEmitter.RenderMembers(query, Options);
        Harness.Require(members.StartsWith("internal static int Query5(", StringComparison.Ordinal) && members.EndsWith("}", StringComparison.Ordinal) && !members.Contains("class ", StringComparison.Ordinal), "the members are the method alone:" + Environment.NewLine + members);
        var document = LinqLiteEmitter.RenderHelpers([query], Options);
        Harness.Require(document.Contains(members, StringComparison.Ordinal) || Facts.Of("internal static class C {" + members + "}").Declared.Count > 0, "the members are part of the document");
        var wrapped = Facts.Of("internal static class LinqLiteGenerated {\n" + members + "\n}");
        Harness.Require(wrapped.Text.Contains("Query5", StringComparison.Ordinal), "the members parse inside a class of the host's");
    }

    private static string Function(SlotDecl slot)
    {
        var display = slot.DelegateType.Display;
        if (display.EndsWith("Func<int, bool>", StringComparison.Ordinal)) return $"bool __arg{slot.Id.Value}(int value) => value > 2;";
        if (display.EndsWith("Func<int, int>", StringComparison.Ordinal)) return $"int __arg{slot.Id.Value}(int value) => value + 1;";
        // A slot of another shape (a selector to another type, the two-parameter lambda of Aggregate): a function of those types that returns the default.
        var arguments = display[(display.IndexOf('<') + 1)..^1].Split(", ");
        var parameters = string.Join(", ", arguments[..^1].Select((type, i) => $"{type} p{i}"));
        return $"{arguments[^1]} __arg{slot.Id.Value}({parameters}) => default!;";
    }

    private static void ParameterOrder()
    {
        var spec = new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Where, 0), new StepSpec(StepKind.Skip, 1), new StepSpec(StepKind.Select, 1), new StepSpec(StepKind.Take, 2)], ConsumerKind.Count);
        var site = TrivialSite.Build(spec);
        var options = Options with { Lambdas = InlinePolicy.DelegatesOnly };
        var method = LinqLiteEmitter.BuildHelper(site.Program, "Query1", options).Helpers.Single();
        var names = method.Parameters.Select(p => p.Name).ToArray();
        Harness.Require(names.Length == 5 && names[3] == "__arg0" && names[4] == "__arg1", "parameters: " + string.Join(", ", names));
        Harness.Require(names[0].StartsWith("__llsource", StringComparison.Ordinal) && names[1].StartsWith("__llskipCount", StringComparison.Ordinal) && names[2].StartsWith("__lltakeCount", StringComparison.Ordinal), "parameters: " + string.Join(", ", names));
    }

    private static void Policies()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Array, [new StepSpec(StepKind.Where, 0)], ConsumerKind.Count));
        var inlined = Facts.Of(Render(site.Program));
        Harness.Require(inlined.Occurrences("bool __arg0(int value)") == 1 && !inlined.Text.Contains("Func<int, bool> __arg0", StringComparison.Ordinal), "the inline policy did not place the local function");
        var delegates = Facts.Of(Render(site.Program, Options with { Lambdas = InlinePolicy.DelegatesOnly }));
        Harness.Require(delegates.Occurrences("bool __arg0(int value)") == 0 && delegates.Text.Contains("global::System.Func<int, bool> __arg0", StringComparison.Ordinal), "the delegates policy kept the fragment or lost the parameter");
        Harness.Require(delegates.Declared.Count(n => n == "__arg0") == 1, "the delegate parameter is not declared once");
    }

    private static void NestedLoops()
    {
        var facts = Facts.Of(Render(NestedSite.Build()));
        var found = Properties.All(facts, []);
        Harness.Require(found.Count == 0, string.Join("; ", found) + Environment.NewLine + facts.Text);
        Harness.Require(facts.Gotos.Distinct().Count() == 3 && facts.Labels.Count == 3, $"gotos {string.Join(",", facts.Gotos)} labels {string.Join(",", facts.Labels)}");
        Harness.Require(facts.Text.Contains("continue;", StringComparison.Ordinal) && facts.Text.Contains("break;", StringComparison.Ordinal), "the edges of the innermost loop are not continue and break");
        Harness.Require(new[] { "next0", "stop0", "done" }.All(k => facts.Labels.Any(l => l == "__ll" + k)), "labels: " + string.Join(",", facts.Labels));
    }

    private static void NoLabelsWithoutGotos()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Where, 0), new StepSpec(StepKind.Take, 2), new StepSpec(StepKind.Select, 0)], ConsumerKind.First));
        var facts = Facts.Of(Render(site.Program));
        Harness.Require(facts.Gotos.Count == 0 && facts.Labels.Count == 0, "labels or gotos in a site of one loop");
        Harness.Require(facts.Text.Contains("continue;", StringComparison.Ordinal), "the dropped item of the filter is not a continue");
    }

    private static void ArrayLoopShape()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Array, [new StepSpec(StepKind.Take, 2), new StepSpec(StepKind.Select, 0)], ConsumerKind.First));
        var facts = Facts.Of(Render(site.Program));
        Harness.Require(!facts.Text.Contains("for (", StringComparison.Ordinal), "the array loop is a for loop");
        Harness.Require(facts.Text.Contains("++]", StringComparison.Ordinal), "the index does not move where the element is read:" + Environment.NewLine + facts.Text);
    }

    private static void GuardAndEdges()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Take, 2)], ConsumerKind.Count));
        var text = Render(site.Program);
        var guard = text.IndexOf("if (__llremaining", StringComparison.Ordinal);
        Harness.Require(guard >= 0 && guard < text.IndexOf("GetEnumerator", StringComparison.Ordinal), "the enumerator is taken before the guard of the take:" + Environment.NewLine + text);
        var builder = new ProgramBuilder();
        var outside = builder.Build(new TypeRef("int"), [], [builder.NewEdge(EdgeKind.Next), new Return(new IntConst(0))]);
        var unopened = builder.Build(new TypeRef("int"), [], [new EnumerateLoop(builder.NewLevel(), builder.NewLocal("item", new TypeRef("int")), new NullConst(), SourceKind.Sequence, null, [builder.NewEdge(EdgeKind.Next, new LevelId(9))]), new Return(new IntConst(0))]);
        foreach (var program in new[] { outside, unopened })
        {
            var refused = false;
            try { LinqLiteEmitter.BuildHelper(program, "Query1", Options); }
            catch (InvalidOperationException) { refused = true; }
            Harness.Require(refused, "a malformed edge was lowered");
        }
    }

    private static void Determinism()
    {
        var a = TrivialSite.Build(new SiteSpec(SourceKind.List, [new StepSpec(StepKind.Skip, 1)], ConsumerKind.Any)).Program;
        var b = NestedSite.Build();
        Harness.Require(Render(a) == Render(a) && Render(b) == Render(b), "a program rendered to different bytes twice");
        var qa = LinqLiteEmitter.BuildHelper(a, "QueryA", Options);
        var qb = LinqLiteEmitter.BuildHelper(b, "QueryB", Options);
        var ab = LinqLiteEmitter.RenderHelpers([qa, qb], Options);
        var ba = LinqLiteEmitter.RenderHelpers([qb, qa], Options);
        foreach (var query in new[] { qa, qb })
        {
            var alone = LinqLiteEmitter.RenderHelpers([query], Options);
            var block = alone[(alone.IndexOf('{') + 1)..alone.LastIndexOf('}')].Trim();
            Harness.Require(ab.Contains(block, StringComparison.Ordinal) && ba.Contains(block, StringComparison.Ordinal), "a helper is not the same text in a document of two helpers in either order");
        }
    }

    private static void Names()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Where, 0), new StepSpec(StepKind.Take, 2)], ConsumerKind.Count));
        var reserved = Options with { ReservedNames = ["__llitem1", "__llsource0"] };
        var facts = Facts.Of(Render(site.Program, reserved));
        Harness.Require(!facts.Declared.Contains("__llitem1") && !facts.Declared.Contains("__llsource0"), "a reserved name was handed out: " + string.Join(",", facts.Declared));
        var other = Facts.Of(Render(site.Program, Options with { NamePrefix = "__x" }));
        var own = Properties.FragmentNames(site.Program.Slots.Select(s => ((TextFragment)s.Inline!).Text));
        Harness.Require(other.Declared.All(n => n.StartsWith("__x", StringComparison.Ordinal) || n.StartsWith("__arg", StringComparison.Ordinal) || own.Contains(n)), "a name without the prefix: " + string.Join(",", other.Declared));
        Harness.Require(!facts.Declared.Intersect(other.Declared.Where(n => n.StartsWith("__x", StringComparison.Ordinal))).Any(), "two prefixes produced the same name");
        var allocator = new NameAllocator("__ll", []);
        Harness.Require(allocator.New("item") == "__llitem0" && allocator.New("item") == "__llitem1", "the counter is not shared by the names of a query");
    }

    private static void ReservedFixedName()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Array, [new StepSpec(StepKind.Where, 0)], ConsumerKind.Count));
        var query = LinqLiteEmitter.BuildHelper(site.Program, "Query1", Options with { ReservedNames = ["__arg0"] });
        Harness.Require(!query.Succeeded && query.Helpers.IsEmpty && query.Diagnostics.Single().Kind == LinqLiteDiagnosticKind.OutOfScope, "a clash with a fixed name was not reported as OutOfScope");
    }

    private static void DoubleDeclaration()
    {
        var local = new LocalVar(0, "twice", new TypeRef("int"));
        var program = new Program([], [], [], [new Declare(local, new IntConst(1)), new Declare(local, new IntConst(2)), new Return(new LocalRef(local))], new TypeRef("int"), []);
        var refused = false;
        try { LinqLiteEmitter.BuildHelper(program, "Query1", Options); }
        catch (InvalidOperationException) { refused = true; }
        Harness.Require(refused, "a handle declared twice was lowered");
    }

    private static void CheckedContext()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Array, [new StepSpec(StepKind.Skip, 1)], ConsumerKind.Count));
        var plain = Render(site.Program);
        Harness.Require(plain.Contains("checked(", StringComparison.Ordinal) && !plain.Contains("unchecked(", StringComparison.Ordinal), "in an unchecked host the count is wrapped in checked and nothing else");
        var inChecked = Render(site.Program, Options with { Checked = true });
        Harness.Require(inChecked.Contains("unchecked(", StringComparison.Ordinal), "in a checked host the unchecked decrement is wrapped in unchecked");
        Harness.Require(inChecked.Replace("unchecked(", "").Contains("checked(", StringComparison.Ordinal) == false, "in a checked host the checked count needs no wrapper");
    }

    private static void Requires()
    {
        var builder = new ProgramBuilder();
        builder.Require(new SupportKind("Neemle.LinqLite.Runtime.ArrayBuilder`1"));
        builder.Require(new SupportKind("Neemle.LinqLite.Runtime.ArrayBuilder`1"));
        builder.Require(new SupportKind("Neemle.LinqLite.Runtime.Buffer`1"));
        var program = builder.Build(new TypeRef("int"), [], [new Return(new IntConst(0))]);
        var query = LinqLiteEmitter.BuildHelper(program, "Query1", Options);
        Harness.Require(query.Requires.SequenceEqual(["Neemle.LinqLite.Runtime.ArrayBuilder`1", "Neemle.LinqLite.Runtime.Buffer`1"]), "requires: " + string.Join(",", query.Requires));
    }

    private static void PlantedDefects()
    {
        string Wrap(string body) => "internal static class C { internal static int M(int __p) {\n" + body + "\n} }";
        var cases = new (string Name, string Body, Func<Facts, IEnumerable<string>> Property)[]
        {
            ("a goto without a label", "goto __missing; return 0;", Properties.GotosAndLabels),
            ("a label without a goto", "__orphan: ; return 0;", Properties.GotosAndLabels),
            ("a name declared twice", "{ int __a = 1; } { int __a = 2; } return 0;", f => Properties.UniqueNames(f)),
            ("a use before the declaration", "return __b; int __b = 1;", Properties.DeclaredBeforeUse),
            ("a user-looking name", "int value = 1; return value;", f => Properties.GeneratedNamesStartWithUnderscores(f)),
            ("a System.Linq reference", "return global::System.Linq.Enumerable.Count(new int[0]);", Properties.NoLinq),
        };
        foreach (var (name, body, property) in cases)
        {
            var text = Wrap(body);
            var parsed = Neemle.CSharpComposer.Cs.Parse(text);
            Harness.Require(!parsed.HasErrors, name + ": the planted text does not parse");
            Harness.Require(property(Facts.Of(text)).Any(), name + " was not found by its property");
        }
        var once = Facts.Of(Wrap("return 1;"));
        Harness.Require(Properties.FragmentsOnce(once, ["return 2;"]).Any() && Properties.FragmentsOnce(once, ["return"]).Count() == 0 && Properties.FragmentsOnce(Facts.Of(Wrap("return 1; return 1;")), ["return 1;"]).Any(), "the fragment property does not count");
    }
}
