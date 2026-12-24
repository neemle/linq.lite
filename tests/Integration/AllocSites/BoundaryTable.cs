namespace LinqLite.Integration;

public static class BoundaryTable
{
    private static readonly string[] NonAllocating =
    [
        "<PrivateImplementationDetails>::InlineArrayAsSpan",
        "System.ArgumentNullException::ThrowIfNull",
        "System.Array::Clear",
        "System.Array::Empty",
        "System.Array::get_MaxLength",
        "System.Buffers.ArrayPool`1::get_Shared",
        "System.Collections.Generic.EqualityComparer`1::get_Default",
        "System.Collections.Generic.List`1+Enumerator::Dispose",
        "System.Collections.Generic.List`1+Enumerator::MoveNext",
        "System.Collections.Generic.List`1+Enumerator::get_Current",
        "System.Collections.Generic.List`1::GetEnumerator",
        "System.Collections.Generic.List`1::get_Count",
        "System.Collections.Generic.List`1::get_Item",
        "System.Environment::get_CurrentManagedThreadId",
        "System.Exception::get_Message",
        "System.IDisposable::Dispose",
        "System.Math::Max",
        "System.Math::Min",
        "System.Object::.ctor",
        "System.ReadOnlySpan`1::Slice",
        "System.ReadOnlySpan`1::get_Item",
        "System.ReadOnlySpan`1::get_Length",
        "System.ReadOnlySpan`1::op_Implicit",
        "System.Reflection.MemberInfo::get_IsCollectible",
        "System.Runtime.CompilerServices.RuntimeFeature::get_IsDynamicCodeSupported",
        "System.Runtime.CompilerServices.RuntimeHelpers::IsReferenceOrContainsReferences",
        "System.Runtime.CompilerServices.Unsafe::Add",
        "System.Runtime.CompilerServices.Unsafe::As",
        "System.Runtime.InteropServices.CollectionsMarshal::AsSpan",
        "System.Runtime.InteropServices.MemoryMarshal::CreateSpan",
        "System.Runtime.InteropServices.MemoryMarshal::GetArrayDataReference",
        "System.Span`1::CopyTo",
        "System.Span`1::Slice",
        "System.Span`1::get_Item",
        "System.Span`1::get_Length",
        "System.Span`1::op_Implicit",
        "System.Threading.Interlocked::Exchange",
        "System.Threading.Volatile::Read",
        "System.Threading.Volatile::Write",
        "System.Type::GetTypeFromHandle",
    ];

    private static readonly string[] Allocating =
    [
        "System.Buffers.ArrayPool`1::Rent",
        "System.Buffers.ArrayPool`1::Return",
        "System.GC::AllocateArray",
        "System.GC::AllocateUninitializedArray",
        "System.Runtime.InteropServices.CollectionsMarshal::SetCount",
    ];

    private static readonly Dictionary<string, CalleeClass> Members = NonAllocating
        .Select(member => (member, CalleeClass.NonAllocating))
        .Concat(Allocating.Select(member => (member, CalleeClass.Allocating)))
        .ToDictionary();

    public static CalleeClass Classify(string type, string member)
    {
        if (type == "System.Linq.Enumerable")
        {
            return CalleeClass.Allocating;
        }

        if (member == "ToString" || type is "System.String" or "System.Text.StringBuilder"
            or "System.Runtime.CompilerServices.DefaultInterpolatedStringHandler")
        {
            return CalleeClass.StringBuilding;
        }

        return Members.GetValueOrDefault(type + "::" + member, CalleeClass.Unknown);
    }
}
