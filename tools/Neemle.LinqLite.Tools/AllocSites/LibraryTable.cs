using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class LibraryTable
{
    private static readonly LibraryMember[] Types =
    [
        new("System.Linq.Enumerable", CalleeClass.Allocating, "creates iterators, buffers and result collections"),
        new("System.String", CalleeClass.Allocating, "creates strings"),
        new("System.Text.StringBuilder", CalleeClass.Allocating, "creates buffers and strings"),
        new(
            "System.Runtime.CompilerServices.DefaultInterpolatedStringHandler",
            CalleeClass.Allocating,
            "rents buffers and creates strings"),
    ];

    private static readonly LibraryMember Text = new("ToString", CalleeClass.Allocating, "creates a string");

    private static readonly LibraryMember[] Single =
    [
        new(
            "<PrivateImplementationDetails>::InlineArrayAsSpan",
            CalleeClass.DoesNotAllocate,
            "a span over an inline array the caller already holds"),
        new(
            "System.ArgumentNullException::ThrowIfNull",
            CalleeClass.DoesNotAllocate,
            "creates an object only when it throws"),
        new(
            "System.AppContext::TryGetSwitch",
            CalleeClass.DoesNotAllocate,
            "looks a switch up and parses a string that already exists"),
        new("System.Array::Clear", CalleeClass.DoesNotAllocate, "writes into an existing array"),
        new(
            "System.Collections.Generic.ICollection`1::get_Count",
            CalleeClass.DoesNotAllocate,
            "the count of the list the chain was given, which System.Linq asks too; a subclass is caller code"),
        new(
            "System.Collections.Generic.IList`1::get_Item",
            CalleeClass.DoesNotAllocate,
            "an element of the list the chain was given, which System.Linq asks too; a subclass is caller code"),
        new("System.Object::GetType", CalleeClass.DoesNotAllocate, "returns the Type object the runtime keeps"),
        new("System.String::IndexOf", CalleeClass.DoesNotAllocate, "returns a position in an existing string"),
        new("System.String::get_Chars", CalleeClass.DoesNotAllocate, "returns a character"),
        new("System.String::get_Length", CalleeClass.DoesNotAllocate, "returns a field"),
        new("System.Type::op_Equality", CalleeClass.DoesNotAllocate, "compares two existing Type objects"),
        new(
            "System.Runtime.InteropServices.RuntimeInformation::get_FrameworkDescription",
            CalleeClass.Allocating,
            "creates the description string on the first call"),
        new("System.Array::Empty", CalleeClass.DoesNotAllocate, "returns the cached empty array of the element type"),
        new("System.Array::get_MaxLength", CalleeClass.DoesNotAllocate, "returns a constant"),
        new("System.Buffers.ArrayPool`1::get_Shared", CalleeClass.DoesNotAllocate, "returns the static shared pool"),
        new(
            "System.Collections.Generic.EqualityComparer`1::get_Default",
            CalleeClass.DoesNotAllocate,
            "returns the cached default comparer"),
        new(
            "System.Collections.Generic.List`1+Enumerator::Dispose",
            CalleeClass.DoesNotAllocate,
            "a method of a struct that releases nothing"),
        new(
            "System.Collections.Generic.List`1+Enumerator::MoveNext",
            CalleeClass.DoesNotAllocate,
            "advances a struct, creates only when it throws"),
        new(
            "System.Collections.Generic.List`1+Enumerator::get_Current",
            CalleeClass.DoesNotAllocate,
            "returns the current element"),
        new("System.Collections.Generic.List`1::GetEnumerator", CalleeClass.DoesNotAllocate, "returns a struct"),
        new("System.Collections.Generic.List`1::get_Count", CalleeClass.DoesNotAllocate, "returns a field"),
        new(
            "System.Collections.Generic.List`1::get_Item",
            CalleeClass.DoesNotAllocate,
            "returns an element, creates only when it throws"),
        new("System.Environment::get_CurrentManagedThreadId", CalleeClass.DoesNotAllocate, "returns a number"),
        new(
            "System.Exception::get_Message",
            CalleeClass.DoesNotAllocate,
            "returns the stored message of the exception the library threw"),
        new(
            "System.IDisposable::Dispose",
            CalleeClass.DoesNotAllocate,
            "releases what the object holds and creates nothing by its contract"),
        new("System.Math::Max", CalleeClass.DoesNotAllocate, "returns a number"),
        new("System.Math::Min", CalleeClass.DoesNotAllocate, "returns a number"),
        new("System.Object::.ctor", CalleeClass.DoesNotAllocate, "the empty base constructor"),
        new("System.ReadOnlySpan`1::Slice", CalleeClass.DoesNotAllocate, "returns a struct over the same memory"),
        new("System.ReadOnlySpan`1::get_Item", CalleeClass.DoesNotAllocate, "returns a reference into existing memory"),
        new("System.ReadOnlySpan`1::get_Length", CalleeClass.DoesNotAllocate, "returns a field"),
        new("System.ReadOnlySpan`1::op_Implicit", CalleeClass.DoesNotAllocate, "returns a struct over the same memory"),
        new(
            "System.Reflection.MemberInfo::get_IsCollectible",
            CalleeClass.DoesNotAllocate,
            "returns a flag of the runtime type"),
        new(
            "System.Runtime.CompilerServices.RuntimeFeature::get_IsDynamicCodeSupported",
            CalleeClass.DoesNotAllocate,
            "returns a flag"),
        new(
            "System.Runtime.CompilerServices.RuntimeHelpers::IsReferenceOrContainsReferences",
            CalleeClass.DoesNotAllocate,
            "returns a flag"),
        new("System.Runtime.CompilerServices.Unsafe::Add", CalleeClass.DoesNotAllocate, "moves a reference"),
        new("System.Runtime.CompilerServices.Unsafe::As", CalleeClass.DoesNotAllocate, "reinterprets a reference"),
        new(
            "System.Runtime.InteropServices.CollectionsMarshal::AsSpan",
            CalleeClass.DoesNotAllocate,
            "a span over the array the list holds"),
        new(
            "System.Runtime.InteropServices.MemoryMarshal::CreateSpan",
            CalleeClass.DoesNotAllocate,
            "a span over existing memory"),
        new(
            "System.Runtime.InteropServices.MemoryMarshal::GetArrayDataReference",
            CalleeClass.DoesNotAllocate,
            "a reference into an existing array"),
        new("System.Span`1::CopyTo", CalleeClass.DoesNotAllocate, "copies into existing memory"),
        new("System.Span`1::Slice", CalleeClass.DoesNotAllocate, "returns a struct over the same memory"),
        new("System.Span`1::get_Item", CalleeClass.DoesNotAllocate, "returns a reference into existing memory"),
        new("System.Span`1::get_Length", CalleeClass.DoesNotAllocate, "returns a field"),
        new("System.Span`1::op_Implicit", CalleeClass.DoesNotAllocate, "returns a struct over the same memory"),
        new(
            "System.Threading.Interlocked::Exchange",
            CalleeClass.DoesNotAllocate,
            "swaps a reference in an existing location"),
        new("System.Threading.Volatile::Read", CalleeClass.DoesNotAllocate, "reads an existing location"),
        new("System.Threading.Volatile::Write", CalleeClass.DoesNotAllocate, "writes an existing location"),
        new(
            "System.Type::GetTypeFromHandle",
            CalleeClass.DoesNotAllocate,
            "returns the Type object the runtime keeps, one per type"),
        new(
            "System.Buffers.ArrayPool`1::Rent",
            CalleeClass.Allocating,
            "creates an array when the pool holds none that fits"),
        new(
            "System.Buffers.ArrayPool`1::Return",
            CalleeClass.Allocating,
            "the pool may create the storage that keeps the array"),
        new(
            "System.Collections.Generic.EqualityComparer`1::Equals",
            CalleeClass.Allocating,
            "boxes a value type that has no IEquatable"),
        new("System.GC::AllocateArray", CalleeClass.Allocating, "creates an array"),
        new("System.GC::AllocateUninitializedArray", CalleeClass.Allocating, "creates an array"),
        new(
            "System.Runtime.InteropServices.CollectionsMarshal::SetCount",
            CalleeClass.Allocating,
            "grows the array of the list when too small"),
    ];

    private static readonly Dictionary<string, LibraryMember> Members = Single.ToDictionary(entry => entry.Member);

    // A named member is judged before its type, so that a member of an allocating type can be named as harmless.
    public static LibraryMember? Classify(string type, string member)
    {
        if (Members.GetValueOrDefault(type + "::" + member) is { } named)
        {
            return named;
        }

        if (Types.FirstOrDefault(entry => entry.Member == type) is { } whole)
        {
            return whole;
        }

        return member == Text.Member ? Text : null;
    }
}
