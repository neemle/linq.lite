namespace LinqLite.Integration.Tests;

internal static class AllocSitePrograms
{
    public const string Space = "Samples";

    public const string Cases = "Cases";

    public const string Source = """
        using System;
        using System.Buffers;
        using System.Collections;
        using System.Collections.Generic;
        using System.Threading;

        namespace Samples
        {
            public sealed class Holder
            {
                public Holder? Spare;

                public object? Kept;
            }

            public sealed class Sequence : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator() => null!;

                IEnumerator IEnumerable.GetEnumerator() => null!;
            }

            public struct Pair
            {
                public Pair(int left) => Left = left;

                public int Left;
            }

            public abstract class Maker
            {
                public abstract object Make();
            }

            public sealed class HolderMaker : Maker
            {
                public override object Make() => new Holder();
            }

            public interface IMaker<T>
            {
                object Make(T value);
            }

            public sealed class BoxMaker<U> : IMaker<U>
            {
                public object Make(U value) => value!;
            }

            public static class Cases
            {
                private static Holder? s_free;
                private static object? s_seen;
                private static int s_count;
                private static Holder? s_cache;
                private static Sequence? s_sequence;

                public static object TakesSequence() => Interlocked.Exchange(ref s_sequence, null) ?? new Sequence();

                public static object MakesSequence() => new Sequence();

                public static object Boxes(int value) => value;

                public static object BoxesTypeParameter<T>(T value) => value!;

                public static object KeepsReference(string value) => value;

                public static int[] MakesArray(int length) => new int[length];

                public static object MakesExternalObject() => new object();

                public static object MakesOwnObject() => new Holder();

                public static Pair MakesStruct(int left) => new Pair(left);

                public static string MakesLiteral() => "literal";

                public static Func<int> Captures(int value) => () => value;

                public static Func<int> CachesLambda() => () => 1;

                public static string Concatenates(string left, string right) => left + right;

                public static string CallsThroughTypeParameter<T>(T value) => value!.ToString()!;

                public static int InvokesDelegate(Func<int> read) => read();

                public static int[] Rents() => ArrayPool<int>.Shared.Rent(4);

                public static int CallsUnclassified(int value) => Math.Abs(value);

                public static void AllocatesInLoop(int count)
                {
                    for (var index = 0; index < count; index++)
                    {
                        s_seen = new Holder();
                    }
                }

                public static object AllocatesAfterLoop(int count)
                {
                    var sum = 0;
                    for (var index = 0; index < count; index++)
                    {
                        sum += index;
                    }

                    return new Holder();
                }

                public static void CallsAllocatingHelperInLoop(int count)
                {
                    for (var index = 0; index < count; index++)
                    {
                        s_seen = MakesOwnObject();
                    }
                }

                public static Holder TakesFromSlot() => Interlocked.Exchange(ref s_free, null) ?? new Holder();

                public static Holder FillsStaticCache() => s_cache ??= new Holder();

                public static Holder FillsSpare(Holder below)
                {
                    var next = below.Spare;
                    if (next == null)
                    {
                        next = new Holder();
                        below.Spare = next;
                    }

                    return next;
                }

                public static void FillsOrMakes(Holder below, bool make)
                {
                    if (below.Spare == null)
                    {
                        s_seen = MakesOwnObject();
                    }

                    if (make)
                    {
                        s_seen = MakesOwnObject();
                    }
                }

                public static Exception ThrowsOrReturns(bool fail)
                {
                    if (fail)
                    {
                        throw BuildsException();
                    }

                    return BuildsException();
                }

                public static Holder FillsUnlessOfType(Holder below)
                {
                    var next = below.Kept as Holder;
                    if (next == null)
                    {
                        next = new Holder();
                        below.Kept = next;
                    }

                    return next;
                }

                public static Holder FillsEitherSource(Holder below, bool cached)
                {
                    var next = cached ? s_cache : below.Spare;
                    if (next == null)
                    {
                        next = new Holder();
                    }

                    return next;
                }

                public static Holder FillsWhenForced(Holder below, bool force)
                {
                    var next = below.Spare;
                    if (force || next == null)
                    {
                        next = new Holder();
                    }

                    return next;
                }

                public static Holder FillsFromOneOfTwo(Holder below, bool cached)
                {
                    var next = below.Spare;
                    if (cached)
                    {
                        next = s_cache;
                    }

                    if (next == null)
                    {
                        next = new Holder();
                    }

                    return next;
                }

                public static Holder FillsUnlessAssigned(bool cached)
                {
                    Holder? next = null;
                    if (cached)
                    {
                        next = s_cache;
                    }

                    if (next == null)
                    {
                        next = new Holder();
                    }

                    return next;
                }

                public static int Recovers(int value)
                {
                    try
                    {
                        Rejects(value);
                    }
                    catch (ArgumentException)
                    {
                        return -1;
                    }

                    return value;
                }

                public static int CleansUp(int value)
                {
                    try
                    {
                        Rejects(value);
                    }
                    finally
                    {
                        s_cache = null;
                    }

                    return value;
                }

                public static int Adds(int left, int right) => left + right;

                public static Holder? AllocatesOnAnswer(Func<int, bool> accepts) => accepts(1) ? new Holder() : null;

                public static Holder? AllocatesOnFlag(bool make) => make ? new Holder() : null;

                public static Holder? AllocatesForMissingArgument(Holder? given) => given ?? new Holder();

                public static int Rejects(int value)
                {
                    if (value < 0)
                    {
                        throw new ArgumentException("negative");
                    }

                    return value;
                }

                public static Exception BuildsException() => new InvalidOperationException();

                public static void AllocatesBeforeFailing() => Fail(new Holder());

                public static void AllocatesInHandler()
                {
                    try
                    {
                        s_count++;
                    }
                    catch (InvalidOperationException)
                    {
                        s_seen = new Holder();
                    }
                }

                public static object CallsVirtual(Maker maker) => maker.Make();

                public static object CallsGenericInterface(IMaker<int> maker) => maker.Make(1);

                private static void Fail(Holder holder) => throw new InvalidOperationException(nameof(holder));
            }
        }

        public static class Program
        {
            public static void Main()
            {
            }
        }
        """;
}
