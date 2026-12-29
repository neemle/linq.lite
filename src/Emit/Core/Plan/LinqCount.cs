namespace LinqLite.Emit.Core;

// Whether System.Linq knows the number without walking: it sizes by this, whatever the loop itself knows.
internal enum LinqCount
{
    Cheap,
    None,
}
