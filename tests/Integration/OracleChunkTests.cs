using System.Text;
using LinqLite.Oracle;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleChunkTests
{
    private const string Marker = "private static string C";

    [Fact]
    public void ThePiecesOfTheProgramAreTheTextOfTheOneStringLayout()
    {
        // The first shapes of every family, so that every writer of a chain method is in the selection.
        IReadOnlyList<ChainSpec> chains =
        [
            .. OracleSet.Default.Chains().GroupBy(chain => chain.Family)
                .SelectMany(family => family.GroupBy(chain => chain.Shape.Key).Take(3).SelectMany(shape => shape)),
        ];
        var expected = OneString(chains);

        var pieces = ProgramWriter.Chunks(chains).ToList();

        Assert.Equal(expected, string.Concat(pieces));
        Assert.All(pieces, piece => Assert.EndsWith("\n", piece, StringComparison.Ordinal));
        Assert.Equal(expected.Split(Marker), OracleText.Split(pieces, Marker));
    }

    [Fact]
    public void TheFileOfTheCommandLineHoldsTheBytesOfTheOneStringLayoutAndReadsBackAsItsText()
    {
        var shard = new ShardSpec(1, 97);
        var expected = OneString([.. OracleSet.Default.Chains().Where(chain => shard.Owns(chain.Shape.Key))]);
        var directory = Directory.CreateTempSubdirectory("oracle-chunks-").FullName;
        try
        {
            var path = Path.Join(directory, "OracleProgram.cs");
            using var printed = new StringWriter();

            Assert.Equal(0, Cli.Run([path, "--shard", "1/97"], printed));

            Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(path));
            var blocks = OracleText.Read(path, 1 << 16).ToList();
            Assert.True(blocks.Count > 1, "the file is read in more than one block");
            Assert.All(blocks, block => Assert.EndsWith("\n", block, StringComparison.Ordinal));
            Assert.Equal(expected, string.Concat(blocks));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    // The program as the writer put it together while it was one string.
    private static string OneString(IReadOnlyList<ChainSpec> chains)
    {
        var groups = ChainGroups.From(chains).GroupBy(group => group.Class).ToList();
        var text = new StringBuilder(
            "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nnamespace "
                + "Oracle;\n\n");
        text.Append(ProgramWriter.EntryClass(groups.Select(group => ProgramWriter.ClassName(group.Key)))).Append('\n');
        text.Append(Support.Source).Append('\n');
        foreach (var group in groups)
        {
            text.Append('\n').Append(StateClass(group.Key, group.ToList()));
        }

        return text.ToString();
    }

    private static string StateClass(string group, IReadOnlyList<ChainGroup> chains)
    {
        var text = new StringBuilder("internal static class ").Append(ProgramWriter.ClassName(group));
        text.Append("\n{\n    public static string[] Run() =>\n    [\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append("        ").Append(ProgramWriter.RunEntry(ProgramWriter.MethodName(i), chains[i]))
                .Append(",\n");
        }

        text.Append("    ];\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append('\n').Append(ProgramWriter.Methods(ProgramWriter.MethodName(i), chains[i]));
        }

        // A chain over a spelled kind of source leaves the members that kind declares at the end of its class.
        return text.Append(chains[0].First.Shape.Kind?.Members).Append("}\n").ToString();
    }
}
