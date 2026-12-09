using System.Collections;

// A sequence that is not a list and records what is asked of it: the enumerator taken, each MoveNext (with the element it delivered), the disposal. System.Linq and the interpreter run over the same kind of source, so their traces are comparable.
// With `failing` every disposal throws and says how many there have been, so that who disposes again after a disposal
// that threw is seen in the trace and in the exception.
internal sealed class TracedSource(int[] items, List<string> trace, bool failing = false) : IEnumerable<int>
{
    public int Disposals { get; private set; }

    public IEnumerator<int> GetEnumerator()
    {
        trace.Add("GetEnumerator");
        return new Cursor(this, items, trace, failing);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Cursor(TracedSource owner, int[] items, List<string> trace, bool failing) : IEnumerator<int>
    {
        private int index = -1;

        public int Current => items[index];

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            index++;
            var has = index < items.Length;
            trace.Add(has ? $"MoveNext={items[index]}" : "MoveNext=end");
            return has;
        }

        public void Reset() => index = -1;

        public void Dispose()
        {
            trace.Add("Dispose");
            owner.Disposals++;
            if (failing) throw new InvalidOperationException($"dispose {owner.Disposals}");
        }
    }
}
