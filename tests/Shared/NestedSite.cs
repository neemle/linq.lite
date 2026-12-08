using Neemle.LinqLite.Core.Code;

// A program with two nested loops and every jump the language has: the shapes the fold of PR 1b does not produce yet, written by hand so that the interpreter and the label allocator are tested with a goto in place. It counts the cells of the rows:
// a 0 ends the row (Next of the outer level), a negative cell ends the outer loop (Stop of the outer level), a 7 is skipped (Next of the inner loop), an 8 ends the row (Stop of the inner loop), a 99 ends the enumeration (Done); any other cell counts.
public static class NestedSite
{
    public static Program Build()
    {
        var b = new ProgramBuilder();
        var rows = b.AddParameter("rows", new TypeRef("global::System.Collections.Generic.IEnumerable<int[]>"));
        var count = b.NewLocal("count", new TypeRef("int"));
        var row = b.NewLocal("row", new TypeRef("int[]"));
        var cell = b.NewLocal("cell", new TypeRef("int"));
        var outer = b.NewLevel();
        var inner = b.NewLevel();
        Expr C() => new LocalRef(cell);
        Stmt When(BinaryOp op, int value, Stmt edge) => new If(new Binary(op, C(), new IntConst(value)), [edge], []);
        Stmt[] innerBody =
        [
            When(BinaryOp.Equal, 0, b.NewEdge(EdgeKind.Next, outer)),
            When(BinaryOp.Less, 0, b.NewEdge(EdgeKind.Stop, outer)),
            When(BinaryOp.Equal, 7, b.NewEdge(EdgeKind.Next)),
            When(BinaryOp.Equal, 8, b.NewEdge(EdgeKind.Stop)),
            When(BinaryOp.Equal, 99, b.NewEdge(EdgeKind.Done)),
            new Assign(count, new Binary(BinaryOp.Add, new LocalRef(count), new IntConst(1), Checked: true)),
        ];
        var innerLoop = new EnumerateLoop(inner, cell, new LocalRef(row), SourceKind.Array, null, [.. innerBody]);
        var outerLoop = new EnumerateLoop(outer, row, new ParameterRef(rows), SourceKind.Sequence, null, [innerLoop]);
        Stmt[] body = [b.DeclareLocal(count, new IntConst(0)), outerLoop, new Return(new LocalRef(count))];
        return b.Build(new TypeRef("int"), [new NullCheck(new ParameterRef(rows), "rows")], body);
    }

    /// <summary>The same count written as plain C#, the oracle of the interpreter.</summary>
    public static int Reference(IEnumerable<int[]> rows)
    {
        var count = 0;
        foreach (var row in rows)
        {
            foreach (var cell in row)
            {
                if (cell == 0) goto nextRow;
                if (cell < 0) return count;
                if (cell == 7) continue;
                if (cell == 8) break;
                if (cell == 99) return count;
                count++;
            }
        nextRow:;
        }
        return count;
    }
}
