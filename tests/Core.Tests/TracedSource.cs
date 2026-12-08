using System.Collections;

// A sequence that is not a list and records what is asked of it: the enumerator taken, each MoveNext (with the element it delivered), the disposal. System.Linq and the interpreter run over the same kind of source, so their traces are comparable.
internal sealed class TracedSource(int[] items, List<string> trace) : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator()
    {
        trace.Add("GetEnumerator");
        return new Cursor(items, trace);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Cursor(int[] items, List<string> trace) : IEnumerator<int>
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

        public void Dispose() => trace.Add("Dispose");
    }
}
