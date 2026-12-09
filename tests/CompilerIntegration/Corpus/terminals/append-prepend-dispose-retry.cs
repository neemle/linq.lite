// Provenance: LINQ-100, FULL, round 1.
// An Append of a sequence whose disposal throws, over LongCount: two disposals, and the second exception surfaces.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    // The source of the review test is below as received, but for the class being partial, `Main` renamed and
    // `ThrowOnDispose` internal instead of private (accepted by the review: the generated helper cannot name a private
    // type, so the query would stay on System.Linq). This entry runs it in the Baseline and in the Soft build and fails
    // the run when its assertion does not hold.
    [CorpusEntry] static void AppendPrependDisposeRetry()
    {
        var failed = AppendDisposeRetryCase();
        Value("append-prepend-dispose-retry", failed);
        if (failed != 0) throw new InvalidOperationException("the disposal retry assertion failed");
    }

    private static int AppendDisposeRetryCase()
    {
        var source = new ThrowOnDispose();
        try
        {
            _ = source.Append(9).LongCount();
            Console.Error.WriteLine("Expected a disposal exception");
            return 1;
        }
        catch (InvalidOperationException ex)
        {
            if (source.DisposeCalls == 2 && ex.Message == "dispose 2")
                return 0;

            Console.Error.WriteLine(
                $"Expected dispose 2 after two calls; got {ex.Message}, " +
                $"{source.DisposeCalls} call(s)");
            return 1;
        }
    }

    internal sealed class ThrowOnDispose : IEnumerable<int>
    {
        public int DisposeCalls;

        public IEnumerator<int> GetEnumerator() => new Enumerator(this);
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Enumerator(ThrowOnDispose owner) : IEnumerator<int>
        {
            public int Current => throw new InvalidOperationException();
            object IEnumerator.Current => Current;
            public bool MoveNext() => false;
            public void Reset() => throw new NotSupportedException();

            public void Dispose()
            {
                owner.DisposeCalls++;
                throw new InvalidOperationException($"dispose {owner.DisposeCalls}");
            }
        }
    }
}
