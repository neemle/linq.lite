// Provenance: LINQ-353, FULL, round 2.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class HandedAggregateDisposalTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    public void EmptyAggregateThrowsBeforeEnumeratorDisposal(
        string configuration)
    {
        TestContext.Current.CancellationToken.ThrowIfCancellationRequested();

        const string program = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            int[] empty = [];
            List<int> other = new TrackedList();

            try
            {
                Console.WriteLine(
                    empty.Concat(other).Aggregate((a, b) => a + b));
            }
            catch (InvalidOperationException) when (Observe())
            {
                Console.WriteLine("caught");
            }

            static bool Observe()
            {
                Console.WriteLine("filter " + Cursor.Disposed);
                return true;
            }

            sealed class TrackedList : List<int>, IEnumerable<int>
            {
                IEnumerator<int> IEnumerable<int>.GetEnumerator()
                    => new Cursor();
            }

            sealed class Cursor : IEnumerator<int>
            {
                public static bool Disposed;

                public int Current => throw new InvalidOperationException();
                object IEnumerator.Current => Current;

                public bool MoveNext() => false;
                public void Reset() => throw new NotSupportedException();

                public void Dispose()
                {
                    Disposed = true;
                    Console.WriteLine("disposed");
                }
            }
            """;

        var result = OffAndOn.Run(program, configuration);
        Assert.NotEmpty(result.GeneratedFiles);
    }
}
