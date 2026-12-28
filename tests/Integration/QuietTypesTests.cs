using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// The classification is read from the symbol of a field of each type; a type it calls quiet may be compared unseen.
public sealed class QuietTypesTests
{
    private const string Declarations = """
        #nullable enable
        using System;
        using System.Collections.Generic;

        enum OfByte : byte { None }
        enum OfSByte : sbyte { None }
        enum OfShort : short { None }
        enum OfUShort : ushort { None }
        enum OfInt { None }
        enum OfUInt : uint { None }
        enum OfLong : long { None }
        enum OfULong : ulong { None }
        struct Plain { public int Value; }
        record struct Pair(int Value);
        record Named(int Value);
        class Thing { }
        interface IThing { }

        """;

    private static readonly (string Type, QuietWidth Width)[] QuietRows =
    [
        ("bool", QuietWidth.Bits8),
        ("byte", QuietWidth.Bits8),
        ("sbyte", QuietWidth.Bits8),
        ("OfByte", QuietWidth.Bits8),
        ("OfSByte", QuietWidth.Bits8),
        ("char", QuietWidth.Bits16),
        ("short", QuietWidth.Bits16),
        ("ushort", QuietWidth.Bits16),
        ("OfShort", QuietWidth.Bits16),
        ("OfUShort", QuietWidth.Bits16),
        ("int", QuietWidth.Bits32),
        ("uint", QuietWidth.Bits32),
        ("OfInt", QuietWidth.Bits32),
        ("OfUInt", QuietWidth.Bits32),
        ("long", QuietWidth.Bits64),
        ("ulong", QuietWidth.Bits64),
        ("nint", QuietWidth.Bits64),
        ("nuint", QuietWidth.Bits64),
        ("DateTime", QuietWidth.Bits64),
        ("TimeSpan", QuietWidth.Bits64),
        ("OfLong", QuietWidth.Bits64),
        ("OfULong", QuietWidth.Bits64),
        ("float", QuietWidth.Wide),
        ("double", QuietWidth.Wide),
        ("decimal", QuietWidth.Wide),
        ("string", QuietWidth.Wide),
        ("string?", QuietWidth.Wide),
        ("Guid", QuietWidth.Wide),
        ("Int128", QuietWidth.Wide),
        ("UInt128", QuietWidth.Wide),
        ("DateTimeOffset", QuietWidth.Wide),
        ("DateOnly", QuietWidth.Wide),
        ("TimeOnly", QuietWidth.Wide),
        ("Half", QuietWidth.Wide),
        ("int?", QuietWidth.Wide),
        ("TimeSpan?", QuietWidth.Wide),
        ("OfByte?", QuietWidth.Wide),
        ("ValueTuple<int>", QuietWidth.Wide),
        ("(int, string)", QuietWidth.Wide),
        ("(int Id, (long, Guid) Key)", QuietWidth.Wide),
        ("(int, string)?", QuietWidth.Wide),
        ("(int, int, int, int, int, int, int)", QuietWidth.Wide),
    ];

    private static readonly string[] ObservableRows =
    [
        "object", "dynamic", "Thing", "Named", "IThing", "Plain", "Pair", "Plain?", "int[]", "string[]",
        "List<int>", "IEnumerable<int>", "Uri", "Version", "Tuple<int, int>", "KeyValuePair<int, int>",
        "System.Numerics.BigInteger", "Index", "ValueTuple", "ValueTuple<Plain>", "(int, Plain)", "(int, object)",
        "(int, int[])", "(int, (string, Thing))", "(int, int, int, int, int, int, int, int)",
    ];

    public static TheoryData<string, QuietWidth> Quiet()
    {
        var rows = new TheoryData<string, QuietWidth>();
        foreach (var (type, width) in QuietRows)
        {
            rows.Add(type, width);
        }

        return rows;
    }

    public static TheoryData<string> Observable() => [.. ObservableRows];

    [Theory]
    [MemberData(nameof(Quiet))]
    public void ATypeWhoseEqualityNobodyCanObserveIsQuietAndHasItsWidth(string type, QuietWidth width)
    {
        var (symbol, compilation) = FieldType(type);

        Assert.True(QuietTypes.IsQuiet(symbol, compilation));
        Assert.Equal(width, QuietTypes.Width(symbol, compilation));
    }

    [Theory]
    [MemberData(nameof(Observable))]
    public void ATypeWhoseEqualityTheCallerCanObserveIsNotQuiet(string type)
    {
        var (symbol, compilation) = FieldType(type);

        Assert.False(QuietTypes.IsQuiet(symbol, compilation));
        Assert.Equal(QuietWidth.Wide, QuietTypes.Width(symbol, compilation));
    }

    [Theory]
    [InlineData("")]
    [InlineData("where T : struct")]
    [InlineData("where T : unmanaged")]
    [InlineData("where T : struct, System.Enum")]
    public void ATypeParameterIsNotQuietWhateverItsConstraint(string constraint)
    {
        var compilation = Compilation("class Holder<T> " + constraint + " { public T Value = default!; }");
        var symbol = Field(compilation);

        Assert.Equal(TypeKind.TypeParameter, symbol.TypeKind);
        Assert.False(QuietTypes.IsQuiet(symbol, compilation));
        Assert.Equal(QuietWidth.Wide, QuietTypes.Width(symbol, compilation));
    }

    [Theory]
    [InlineData("Guid")]
    [InlineData("TimeSpan")]
    [InlineData("DateTimeOffset")]
    [InlineData("Half")]
    public void AStructOfAListedNameThatAnotherAssemblyDeclaresIsNotQuiet(string name)
    {
        var library = Harness.Library("namespace System { public struct " + name + " { } }");
        var compilation = Compilation(string.Empty).AddReferences(library);
        var assembly = Assert.IsAssignableFrom<IAssemblySymbol>(compilation.GetAssemblyOrModuleSymbol(library));
        var symbol = assembly.GetTypeByMetadataName("System." + name);

        Assert.NotNull(symbol);
        Assert.False(QuietTypes.IsQuiet(symbol, compilation));
        Assert.Equal(QuietWidth.Wide, QuietTypes.Width(symbol, compilation));
    }

    [Fact]
    public void AStageIsNotQuietAndIsWideUntilItIsTold()
    {
        var stage = new Stage(OperatorKind.Distinct, ArgumentKind.None, "int", "int", At(0));

        Assert.False(stage.Quiet);
        Assert.Equal(QuietWidth.Wide, stage.Width);
    }

    [Fact]
    public void TwoSitesShareADocumentOnlyWhenTheyAgreeOnBeingQuietAndOnTheWidth()
    {
        var silent = Distinct(0, false, QuietWidth.Wide);
        var again = Distinct(1, false, QuietWidth.Wide);
        var quiet = Distinct(1, true, QuietWidth.Wide);
        var narrow = Distinct(2, true, QuietWidth.Bits32);

        Assert.Single(Documents(silent, again));
        Assert.Equal(2, Documents(silent, quiet).Distinct().Count());
        Assert.Equal(3, Documents(silent, quiet, narrow).Distinct().Count());
        Assert.NotEqual(Distinct(0, false, QuietWidth.Wide), Distinct(0, true, QuietWidth.Wide));
        Assert.NotEqual(Distinct(0, true, QuietWidth.Wide), Distinct(0, true, QuietWidth.Bits32));
    }

    private static IEnumerable<string> Documents(params ChainPlan[] plans) =>
        PlanSources.Group(EquatableArray.From(plans)).Select(document => document.Hint);

    private static ChainPlan Distinct(int site, bool quiet, QuietWidth width) => new(
        RootKind.Array,
        "int",
        [
            new Stage(OperatorKind.Distinct, ArgumentKind.None, "int", "int", At(0))
            {
                SourceName = "source",
                TypeArguments = EquatableArray.From(new[] { "int" }),
                Quiet = quiet,
                Width = width,
            },
        ],
        new Terminal(TerminalKind.Count, "int", At(site + 1), []),
        []);

    private static LinqLite.Emit.Location At(int place) => new(1, "data-" + place, "Program.cs(5," + place + ")");

    private static (ITypeSymbol Symbol, CSharpCompilation Compilation) FieldType(string type)
    {
        var compilation = Compilation("class Holder { public " + type + " Value = default!; }");
        return (Field(compilation), compilation);
    }

    private static ITypeSymbol Field(CSharpCompilation compilation)
    {
        var tree = compilation.SyntaxTrees.Single();
        var declared = tree.GetRoot().DescendantNodes().OfType<FieldDeclarationSyntax>()
            .Single(field => field.Parent is ClassDeclarationSyntax { Identifier.Text: "Holder" })
            .Declaration.Variables.Single();
        var model = compilation.GetSemanticModel(tree);
        var symbol = Assert.IsAssignableFrom<IFieldSymbol>(model.GetDeclaredSymbol(declared));

        Assert.NotEqual(TypeKind.Error, symbol.Type.TypeKind);
        return symbol.Type;
    }

    // The framework the tests run on is the consumer's: its core library declares the listed structs.
    private static CSharpCompilation Compilation(string holder) =>
        (CSharpCompilation)Harness.Compiled([Declarations + holder]).Output;
}
