using Neemle.LinqLite.Core.Code;

// An interpreter of Program (docs/design-stage-composition.md, 11.2): it lives in the test project so that Core stays free of it. It runs the statements as the language defines them: typed edges, the guard checked before an element is asked for, the
// enumerator taken only when the loop starts and disposed when it leaves, arithmetic checked where the program says so. Values are int, bool, int[] and sequences; a slot is called through the delegate the test passes.
internal sealed class Interpreter(Program program, object?[] arguments, Func<SlotId, object?[], object?> slots)
{
    private enum Flow { Normal, Continue, Break, Done, Returned }

    private readonly Dictionary<int, object?> locals = [];
    private Flow flow;
    private LevelId? target;
    private object? returned;

    public object? Run()
    {
        foreach (var check in program.Checks) Exec(check);
        var lastDone = LastDone(program.Body);
        for (var index = 0; index < program.Body.Length; index++)
        {
            Exec(program.Body[index]);
            if (flow == Flow.Returned) return returned;
            if (flow == Flow.Done) { flow = Flow.Normal; index = Math.Max(index, lastDone); }
        }
        throw new InvalidOperationException("the program ended without a return");
    }

    private static int LastDone(IEnumerable<Stmt> body)
    {
        var last = -1;
        var index = 0;
        foreach (var statement in body) { if (HoldsDone(statement)) last = index; index++; }
        return last;
    }

    private static bool HoldsDone(Stmt statement) => statement switch
    {
        Edge edge => edge.Kind == EdgeKind.Done,
        If branch => branch.Then.Concat(branch.Else).Any(HoldsDone),
        EnumerateLoop loop => loop.Body.Any(HoldsDone),
        WhileLoop loop => loop.Body.Any(HoldsDone),
        TryFinally guarded => guarded.Body.Any(HoldsDone),
        _ => false,
    };

    private void ExecAll(IEnumerable<Stmt> statements)
    {
        foreach (var statement in statements)
        {
            Exec(statement);
            if (flow != Flow.Normal) return;
        }
    }

    private void Exec(Stmt statement)
    {
        switch (statement)
        {
            case Declare declare: locals[declare.Local.Id] = declare.Initializer == null ? Default(declare.Local.Type) : Eval(declare.Initializer); break;
            case Assign assign: locals[assign.Target.Id] = Eval(assign.Value); break;
            case If branch: ExecAll(Eval(branch.Condition) is true ? branch.Then : branch.Else); break;
            case Return result: returned = result.Value == null ? null : Eval(result.Value); flow = Flow.Returned; break;
            case Throw thrown: throw Thrown(thrown);
            case NullCheck check: if (Eval(check.Value) == null) throw new ArgumentNullException(check.ParameterName); break;
            case Edge edge: Jump(edge); break;
            case EnumerateLoop loop: Loop(loop); break;
            case WriteAt write: Write(write); break;
            case WhileLoop loop: While(loop); break;
            case TryFinally guarded: Guarded(guarded); break;
            case ListAdd add: ((List<int>)locals[add.List.Id]!).Add((int)Eval(add.Value)!); break;
            case BuilderAdd add: ((List<int>)locals[add.Builder.Id]!).Add((int)Eval(add.Value)!); break;
            case BuilderDispose dispose: locals[dispose.Builder.Id] = null; break;
            default: throw new InvalidOperationException("the interpreter has no case for " + statement.ToString());
        }
    }

    private void Jump(Edge edge)
    {
        flow = edge.Kind switch { EdgeKind.Next => Flow.Continue, EdgeKind.Stop => Flow.Break, _ => Flow.Done };
        target = edge.Level;
    }

    private void Loop(EnumerateLoop loop)
    {
        var source = Eval(loop.Source);
        if (loop.Guard != null && Eval(loop.Guard) is not true) return;
        if (loop.Kind == SourceKind.Array)
        {
            var array = (Array)source!;
            for (var index = 0; index < array.Length && Open(loop); index++)
                if (!Iteration(loop, array.GetValue(index)!)) return;
            return;
        }
        var enumerator = ((System.Collections.IEnumerable)source!).GetEnumerator();
        try
        {
            while (Open(loop) && enumerator.MoveNext())
                if (!Iteration(loop, enumerator.Current)) return;
        }
        finally { (enumerator as IDisposable)?.Dispose(); }
    }

    private void While(WhileLoop loop)
    {
        while (Eval(loop.Condition) is true)
        {
            ExecAll(loop.Body);
            var mine = target == null || target == loop.Level;
            if (flow == Flow.Continue && mine) { flow = Flow.Normal; continue; }
            if (flow == Flow.Break && mine) { flow = Flow.Normal; return; }
            if (flow != Flow.Normal) return;
        }
    }

    private void Guarded(TryFinally guarded)
    {
        try { ExecAll(guarded.Body); }
        finally
        {
            var (saved, savedTarget) = (flow, target);
            flow = Flow.Normal;
            ExecAll(guarded.Finally);
            (flow, target) = (saved, savedTarget);
        }
    }

    private bool Open(EnumerateLoop loop) => loop.Guard == null || Eval(loop.Guard) is true;

    /// <summary>Runs the body for one item; false when the loop is left (a stop of this level, a return, or an edge of an outer level).</summary>
    private bool Iteration(EnumerateLoop loop, object item)
    {
        locals[loop.Item.Id] = item;
        ExecAll(loop.Body);
        var mine = target == null || target == loop.Level;
        switch (flow)
        {
            case Flow.Continue when mine: flow = Flow.Normal; return true;
            case Flow.Break when mine: flow = Flow.Normal; return false;
            default: return flow == Flow.Normal;
        }
    }

    private void Write(WriteAt write)
    {
        var array = (int[])Eval(write.Target)!;
        array[(int)Eval(write.Index)!] = (int)Eval(write.Value)!;
    }

    private static Exception Thrown(Throw thrown) => thrown.Kind switch
    {
        ThrowKind.ArgumentNull => new ArgumentNullException(thrown.ParameterName),
        ThrowKind.ArgumentOutOfRange => new ArgumentOutOfRangeException(thrown.ParameterName),
        ThrowKind.NoElements => new InvalidOperationException("Sequence contains no elements"),
        ThrowKind.NoMatch => new InvalidOperationException("Sequence contains no matching element"),
        _ => new InvalidOperationException("Sequence contains more than one element"),
    };

    private static object? Default(TypeRef type) => type.Display == "int" ? 0 : type.Display == "bool" ? false : null;

    private object? Eval(Expr expression) => expression switch
    {
        IntConst number => number.Value,
        BoolConst flag => flag.Value,
        NullConst => null,
        DefaultOf value => Default(value.Type),
        LocalRef local => locals[local.Local.Id],
        ParameterRef parameter => arguments[parameter.Parameter.Id],
        Unary unary => EvalUnary(unary),
        Binary binary => EvalBinary(binary),
        Conditional choice => Eval(choice.Condition) is true ? Eval(choice.WhenTrue) : Eval(choice.WhenFalse),
        CallSlot call => slots(call.Slot, call.Arguments.Select(Eval).ToArray()),
        ReadAt read => ((IList<int>)Eval(read.Source)!)[(int)Eval(read.Index)!],
        ReadCount count => ((ICollection<int>)Eval(count.Source)!).Count,
        SlotRef => new object(),
        NewArray created => new int[(int)Eval(created.Length)!],
        NewList => new List<int>(),
        NewBuilder => new List<int>(),
        BuilderToArray done => ((List<int>)locals[done.Builder.Id]!).ToArray(),
        BuilderToList done => new List<int>((List<int>)locals[done.Builder.Id]!),
        EmptyArrayOf => System.Array.Empty<int>(),
        ListAsSpan span => ((List<int>)Eval(span.List)!).ToArray(),
        EqDefault same => Eval(same.Left)!.Equals(Eval(same.Right)),
        _ => throw new InvalidOperationException("the interpreter has no case for " + expression.ToString()),
    };

    private object EvalUnary(Unary unary) => unary.Op == UnaryOp.Not ? Eval(unary.Operand) is not true : -(int)Eval(unary.Operand)!;

    private object EvalBinary(Binary binary)
    {
        if (binary.Op == BinaryOp.And) return Eval(binary.Left) is true && Eval(binary.Right) is true;
        if (binary.Op == BinaryOp.Or) return Eval(binary.Left) is true || Eval(binary.Right) is true;
        var left = (int)Eval(binary.Left)!;
        var right = (int)Eval(binary.Right)!;
        return binary.Op switch
        {
            BinaryOp.Add => binary.Checked ? checked(left + right) : unchecked(left + right),
            BinaryOp.Subtract => binary.Checked ? checked(left - right) : unchecked(left - right),
            BinaryOp.Multiply => binary.Checked ? checked(left * right) : unchecked(left * right),
            BinaryOp.Less => left < right,
            BinaryOp.LessOrEqual => left <= right,
            BinaryOp.Greater => left > right,
            BinaryOp.GreaterOrEqual => left >= right,
            BinaryOp.Equal => left == right,
            BinaryOp.UnsignedLess => (uint)left < (uint)right,
            _ => left != right,
        };
    }
}
