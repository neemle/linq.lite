using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis.Text;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed record CorpusSource(
    string Text,
    ImmutableArray<(ChainEntry Entry, CorpusChain Chain, Cell Cell, TextSpan Span)> Methods)
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            public static void Main()
            {
            }
        }


        """;

    public static CorpusSource Of(IReadOnlyList<CorpusChain> chains)
    {
        var text = new StringBuilder(Head);
        var methods = ImmutableArray.CreateBuilder<(ChainEntry, CorpusChain, Cell, TextSpan)>();
        for (var index = 0; index < chains.Count; index++)
        {
            var type = "C" + index;
            text.Append("public static class ").Append(type).Append("\n{\n");
            foreach (var method in chains[index].Methods)
            {
                var start = text.Length;
                text.Append(method.Text).Append('\n');
                var span = TextSpan.FromBounds(start, text.Length);
                methods.Add((new ChainEntry(type, method.Name), chains[index], method.Cell, span));
            }

            text.Append("}\n\n");
        }

        return new CorpusSource(text.ToString(), methods.ToImmutable());
    }
}
