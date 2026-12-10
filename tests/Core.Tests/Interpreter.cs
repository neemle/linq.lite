using Neemle.LinqLite.Core.Code;

// An interpreter of Program (docs/design-stage-composition.md, 11.2): it lives in the test project so that Core stays free of it. It runs the statements as the language defines them: typed edges, the guard checked before an element is asked for, the
// enumerator taken only when the loop starts and disposed when it leaves, arithmetic checked where the program says so. Values are int, bool, int[] and sequences; a slot is called through the delegate the test passes. A vector is an int[] of
// <paramref name="width"/> lanes (a width of 1 is a machine without hardware vectors), a mask is a vector whose lanes are -1 or 0, and a load past the end of the array is an error here where the helper's unsafe load would read whatever lies there.
internal sealed class Interpreter(Program program, object?[] arguments, Func<SlotId, object?[], object?> slots, int width = 8)
{
    /// <summary>The start index of every vector load, in order: the coverage of the array by the vector loop.</summary>
    public List<int> VectorLoads { get; } = [];

    private enum Flow { Normal, Continue, Break, Done, Returned }

    private readonly Dictionary<int, object?> locals = [];
    private Flow flow;
    private LevelId? target;
    private object? returned;
    private readonly Dictionary<int, SinkFunction> sinks = [];
    private bool sunk;

    public void Check(int from, int to)
    {
        for (var index = from; index < to; index++) Exec(program.Checks[index]);
    }

    public object? Run(int fromCheck = 0)
    {
        Check(fromCheck, program.Checks.Length);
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
            case SinkFunction function: sinks[function.Function.Id] = function; break;
            case SinkReturn done: sunk = done.Continue; flow = Flow.Returned; break;
            case Throw thrown: throw Thrown(thrown);
            case NullCheck check: if (Eval(check.Value) == null) throw new ArgumentNullException(check.ParameterName); break;
            case Edge edge: Jump(edge); break;
            case EnumerateLoop loop: Loop(loop); break;
            case WriteAt write: Write(write); break;
            case WhileLoop loop: While(loop); break;
            case TryFinally guarded: Guarded(guarded); break;
            case SetAdd add: ((HashSet<object?>)locals[add.Set.Id]!).Add(Eval(add.Value)); break;
            case DictionaryAdd add: ((Dictionary<object, object?>)locals[add.Dictionary.Id]!).Add(Eval(add.Key)!, Eval(add.Value)); break;
            case SetTrim trim: ((HashSet<object?>)locals[trim.Set.Id]!).TrimExcess(); break;
            case DisposeEnumerator dispose: ((IDisposable)locals[dispose.Enumerator.Id]!).Dispose(); break;
            case ListAdd add: ((List<int>)locals[add.List.Id]!).Add((int)Eval(add.Value)!); break;
            case CopyToArray copy: ((ICollection<int>)Eval(copy.Collection)!).CopyTo((int[])Eval(copy.Array)!, (int)Eval(copy.Index)!); break;
            case ListAddRange range: ((List<int>)locals[range.List.Id]!).AddRange((IEnumerable<int>)Eval(range.Source)!); break;
            case ListSetCount set: System.Runtime.InteropServices.CollectionsMarshal.SetCount((List<int>)locals[set.List.Id]!, (int)Eval(set.Count)!); break;
            case ListWriteAt write: ((List<int>)locals[write.List.Id]!)[(int)Eval(write.Index)!] = (int)Eval(write.Value)!; break;
            case BuilderAdd add: ((List<int>)locals[add.Builder.Id]!).Add((int)Eval(add.Value)!); break;
            case BuilderDispose dispose: locals[dispose.Builder.Id] = null; break;
            default: throw new InvalidOperationException("the interpreter has no case for " + statement.ToString());
        }
    }

    // The function of a consumer: its body runs over the same locals with the item as its parameter, and ends with a
    // SinkReturn; the flow of the caller is not changed by it.
    private bool CallSinkOf(CallSink call)
    {
        var function = sinks[call.Function.Id];
        locals[function.Item.Id] = Eval(call.Item);
        var (savedFlow, savedTarget, savedReturned) = (flow, target, returned);
        flow = Flow.Normal;
        ExecAll(function.Body);
        if (flow != Flow.Returned) throw new InvalidOperationException("the body of a sink ended without a return");
        (flow, target, returned) = (savedFlow, savedTarget, savedReturned);
        return sunk;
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

    private object Created(NewArray created) => created.Element.Display.Contains("IList<", StringComparison.Ordinal)
        ? new IList<int>[(int)Eval(created.Length)!]
        : new int[(int)Eval(created.Length)!];

    private object ReadPart(ReadAt read)
    {
        var source = Eval(read.Source)!;
        var index = (int)Eval(read.Index)!;
        return source switch
        {
            IList<int>[] parts => parts[index],
            List<int> list when StaticType(read.Source).StartsWith("global::System.Collections.Generic.List<", StringComparison.Ordinal) => list[index],
            _ => ((IList<int>)source)[index],
        };
    }

    private void Write(WriteAt write)
    {
        var target = Eval(write.Target)!;
        if (target is IList<int>[] parts) parts[(int)Eval(write.Index)!] = (IList<int>)Eval(write.Value)!;
        else ((int[])target)[(int)Eval(write.Index)!] = (int)Eval(write.Value)!;
    }

    private static Exception Thrown(Throw thrown) => thrown.Kind switch
    {
        ThrowKind.ArgumentNull => new ArgumentNullException(thrown.ParameterName),
        ThrowKind.ArgumentOutOfRange => new ArgumentOutOfRangeException(thrown.ParameterName),
        ThrowKind.NoElements => new InvalidOperationException("Sequence contains no elements"),
        ThrowKind.NoMatch => new InvalidOperationException("Sequence contains no matching element"),
        ThrowKind.MoreThanOneMatch => new InvalidOperationException("Sequence contains more than one matching element"),
        _ => new InvalidOperationException("Sequence contains more than one element"),
    };

    // The static type of an operand: a member read on a List<T> is the concrete Count, on an interface the interface member (a subclass can reimplement it).
    private static string StaticType(Expr expression) => expression switch { ParameterRef parameter => parameter.Parameter.Type.Display, LocalRef local => local.Local.Type.Display, _ => "" };

    private static object? Default(TypeRef type) => type.Display switch
    {
        "int" => 0,
        "bool" => false,
        "long" => 0L,
        "double" => 0.0,
        "float" => 0f,
        "decimal" => 0m,
        "char" => '\0',
        _ => null,
    };

    private static int[] Collected(List<int> items, int extra)
    {
        var result = new int[items.Count + extra];
        items.CopyTo(result);
        return result;
    }

    private object? Eval(Expr expression) => expression switch
    {
        IntConst number => number.Value,
        BoolConst flag => flag.Value,
        NullConst => null,
        DefaultOf value => Default(value.Type),
        DefaultItem item => Default(item.Type),
        LocalRef local => locals[local.Local.Id],
        ParameterRef parameter => arguments[parameter.Parameter.Id],
        Unary unary => EvalUnary(unary),
        Binary binary => EvalBinary(binary),
        ConvertTo conversion => Converted(Eval(conversion.Value), conversion.To.Display),
        HasValue has => Eval(has.Value) != null,
        ValueOrDefault value => Eval(value.Value) ?? Default(value.Type),
        IsNaN nan => Eval(nan.Value) is float single ? float.IsNaN(single) : double.IsNaN((double)Eval(nan.Value)!),
        Conditional choice => Eval(choice.Condition) is true ? Eval(choice.WhenTrue) : Eval(choice.WhenFalse),
        CallSlot call => slots(call.Slot, call.Arguments.Select(Eval).ToArray()),
        ReadAt read => ReadPart(read),
        ReadCount count => Eval(count.Source) switch { HashSet<object?> set => set.Count, List<int> list when StaticType(count.Source).StartsWith("global::System.Collections.Generic.List<", StringComparison.Ordinal) => list.Count, var other => ((ICollection<int>)other!).Count },
        SlotRef => new object(),
        NewArray created => Created(created),
        NewList created => created.Capacity == null ? new List<int>() : new List<int>((int)Eval(created.Capacity)!),
        CallSink call => CallSinkOf(call),
        OneForNone one => Eval(one.Count) switch { 0 => 1, var counted => counted },
        NewListOf listOf => new List<int>((IEnumerable<int>)Eval(listOf.Source)!),
        NewBuilder => new List<int>(),
        BuilderToArray done => Collected((List<int>)locals[done.Builder.Id]!, done.Extra == null ? 0 : (int)Eval(done.Extra)!),
        BuilderToList done => new List<int>((List<int>)locals[done.Builder.Id]!),
        EmptyArrayOf => System.Array.Empty<int>(),
        ListAsSpan span => ((List<int>)Eval(span.List)!).ToArray(),
        ComparerOr { Equality: true } chosen => chosen.Comparer == null ? DefaultBoxedEquality.Instance : Eval(chosen.Comparer) ?? DefaultBoxedEquality.Instance,
        ComparerOr chosen => chosen.Comparer == null ? DefaultBoxedComparer.Instance : Eval(chosen.Comparer) ?? DefaultBoxedComparer.Instance,
        CollectionContains contains => ((ICollection<int>)Eval(contains.Collection)!).Contains((int)Eval(contains.Value)!),
        EqualsBy same => ((IBoxedEquality)Eval(same.Comparer)!).EqualsBoxed(Eval(same.Left), Eval(same.Right)),
        AsType cast => cast.Type.Display switch
        {
            var d when d.Contains("ICollection<", StringComparison.Ordinal) => Eval(cast.Value) as ICollection<int>,
            var d when d.Contains("IList<", StringComparison.Ordinal) => Eval(cast.Value) as IList<int>,
            _ => throw new InvalidOperationException("the interpreter has no cast to " + cast.Type.Display),
        },
        GetEnumeratorOf taken => ((IEnumerable<int>)Eval(taken.Source)!).GetEnumerator(),
        SetCapacity capacity => ((HashSet<object?>)locals[capacity.Set.Id]!).EnsureCapacity(0),
        MoveNextOf next => ((IEnumerator<int>)locals[next.Enumerator.Id]!).MoveNext(),
        CurrentOf current => ((IEnumerator<int>)locals[current.Enumerator.Id]!).Current,
        NewHashSet set => new HashSet<object?>(set.Comparer == null ? null : new BoxedEqualityAdapter((IBoxedEquality)Eval(set.Comparer)!)),
        NewDictionary created => new Dictionary<object, object?>(created.Capacity == null ? 0 : (int)Eval(created.Capacity)!, created.Comparer == null ? null : new BoxedEqualityAdapter((IBoxedEquality)Eval(created.Comparer)!)!),
        CompareBy compare => ((IBoxedComparer)Eval(compare.Comparer)!).CompareBoxed(Eval(compare.Left), Eval(compare.Right)),
        IsNull test => (Eval(test.Value) == null) != test.Negated,
        EqDefault same => Eval(same.Left)!.Equals(Eval(same.Right)),
        _ when IsVector(expression) => EvalVector(expression),
        _ => throw new InvalidOperationException("the interpreter has no case for " + expression.ToString()),
    };

    private static object? Converted(object? value, string to) => to switch
    {
        "int[]" => value == null ? null : value as int[] ?? throw new InvalidCastException(),
        "global::System.Collections.Generic.List<int>" =>
            value == null ? null : value as List<int> ?? throw new InvalidCastException(),
        _ => Convert(value!, to),
    };

    // The values of a program are int, long, float, double and decimal: two of them meet in the wider type, as C# promotes them. Checked arithmetic of a program throws OverflowException where the type is integral or decimal.
    private static object Convert(object value, string to) => to.TrimEnd('?') switch
    {
        "int" => System.Convert.ToInt32(value),
        "long" => System.Convert.ToInt64(value),
        "float" => System.Convert.ToSingle(value),
        "double" => System.Convert.ToDouble(value),
        "decimal" => System.Convert.ToDecimal(value),
        _ => throw new InvalidOperationException("the interpreter converts to no " + to),
    };

    private static object Numeric(Binary binary, object left, object right)
    {
        var wide = left is decimal || right is decimal ? "decimal" : left is double || right is double ? "double" : left is float || right is float ? "float" : "long";
        var l = Convert(left, wide);
        var r = Convert(right, wide);
        return wide switch
        {
            "decimal" => Arithmetic((decimal)l, (decimal)r, binary),
            "double" => Arithmetic((double)l, (double)r, binary),
            "float" => Arithmetic((float)l, (float)r, binary),
            _ => Arithmetic((long)l, (long)r, binary),
        };
    }

    private static object Arithmetic<T>(T l, T r, Binary binary) where T : struct, System.Numerics.INumber<T> => binary.Op switch
    {
        BinaryOp.Add => binary.Checked ? checked(l + r) : unchecked(l + r),
        BinaryOp.Subtract => binary.Checked ? checked(l - r) : unchecked(l - r),
        BinaryOp.Multiply => binary.Checked ? checked(l * r) : unchecked(l * r),
        BinaryOp.Divide => l / r,
        BinaryOp.Less => l < r,
        BinaryOp.LessOrEqual => l <= r,
        BinaryOp.Greater => l > r,
        BinaryOp.GreaterOrEqual => l >= r,
        BinaryOp.Equal => l == r,
        BinaryOp.NotEqual => l != r,
        _ => throw new InvalidOperationException("the interpreter has no case for the operator " + binary.Op),
    };

    private object EvalUnary(Unary unary) => unary.Op switch
    {
        UnaryOp.Not => Eval(unary.Operand) is not true,
        UnaryOp.Negate => unchecked(-(int)Eval(unary.Operand)!),
        _ => ~(int)Eval(unary.Operand)!,
    };

    private object EvalBinary(Binary binary)
    {
        if (binary.Op == BinaryOp.And) return Eval(binary.Left) is true && Eval(binary.Right) is true;
        if (binary.Op == BinaryOp.Or) return Eval(binary.Left) is true || Eval(binary.Right) is true;
        var leftValue = Eval(binary.Left)!;
        var rightValue = Eval(binary.Right)!;
        if (leftValue is not int || rightValue is not int) return Numeric(binary, leftValue, rightValue);
        var left = (int)leftValue;
        var right = (int)rightValue;
        return binary.Op switch
        {
            BinaryOp.Add => binary.Checked ? checked(left + right) : unchecked(left + right),
            BinaryOp.Subtract => binary.Checked ? checked(left - right) : unchecked(left - right),
            BinaryOp.Multiply => binary.Checked ? checked(left * right) : unchecked(left * right),
            BinaryOp.Divide => left / right,
            BinaryOp.Less => left < right,
            BinaryOp.LessOrEqual => left <= right,
            BinaryOp.Greater => left > right,
            BinaryOp.GreaterOrEqual => left >= right,
            BinaryOp.Equal => left == right,
            BinaryOp.UnsignedLess => (uint)left < (uint)right,
            BinaryOp.BitAnd => left & right,
            BinaryOp.BitOr => left | right,
            BinaryOp.BitXor => left ^ right,
            BinaryOp.ShiftLeft => left << right,
            BinaryOp.ShiftRight => left >> right,
            BinaryOp.NotEqual => left != right,
            _ => throw new InvalidOperationException("the interpreter has no case for the operator " + binary.Op),
        };
    }

    private static bool IsVector(Expr expression) => expression is VecLoad or VecBroadcast or VecConstant or VecInfo or VecUnary or VecBinary or VecShift or VecSelect or VecEqualsAll or VecSum;

    private int[] Lanes(Expr expression) => (int[])Eval(expression)!;

    private object EvalVector(Expr expression)
    {
        switch (expression)
        {
            case VecInfo { Kind: VecInfoKind.Width }: return width;
            case VecInfo: return width > 1;
            case VecConstant constant: return Enumerable.Repeat(constant.Kind == VecConstantKind.Zero ? 0 : -1, width).ToArray();
            case VecBroadcast broadcast: return Enumerable.Repeat((int)Eval(broadcast.Value)!, width).ToArray();
            case VecLoad load:
                var array = (int[])Eval(load.Array)!;
                var start = (int)Eval(load.Index)!;
                if (start < 0 || start + width > array.Length) throw new IndexOutOfRangeException($"a vector load of {width} lanes at {start} of an array of {array.Length}");
                VectorLoads.Add(start);
                return array.AsSpan(start, width).ToArray();
            case VecUnary unary:
                return Lanes(unary.Operand).Select(lane => unary.Op == VecUnaryOp.Negate ? unchecked(-lane) : ~lane).ToArray();
            case VecBinary binary:
                return Lanes(binary.Left).Zip(Lanes(binary.Right), (left, right) => Lane(binary.Op, left, right)).ToArray();
            case VecShift shift:
                return Lanes(shift.Operand).Select(lane => shift.Left ? lane << shift.Count : lane >> shift.Count).ToArray();
            case VecSelect select:
                var mask = Lanes(select.Mask);
                var whenTrue = Lanes(select.WhenTrue);
                var whenFalse = Lanes(select.WhenFalse);
                return mask.Select((m, lane) => m & whenTrue[lane] | ~m & whenFalse[lane]).ToArray();
            case VecEqualsAll equal: return Lanes(equal.Left).SequenceEqual(Lanes(equal.Right));
            case VecSum sum: return Lanes(sum.Vector).Aggregate(0, (total, lane) => unchecked(total + lane));
            default: throw new InvalidOperationException("the interpreter has no case for " + expression.ToString());
        }
    }

    private static int Lane(VecBinaryOp op, int left, int right) => op switch
    {
        VecBinaryOp.Add => unchecked(left + right),
        VecBinaryOp.Subtract => unchecked(left - right),
        VecBinaryOp.Multiply => unchecked(left * right),
        VecBinaryOp.And => left & right,
        VecBinaryOp.Or => left | right,
        VecBinaryOp.Xor => left ^ right,
        VecBinaryOp.Less => left < right ? -1 : 0,
        VecBinaryOp.Greater => left > right ? -1 : 0,
        VecBinaryOp.LessOrEqual => left <= right ? -1 : 0,
        VecBinaryOp.GreaterOrEqual => left >= right ? -1 : 0,
        _ => left == right ? -1 : 0,
    };
}
