namespace Neemle.LinqLite.Tools;

internal enum GuardOrigin
{
    None,
    Slot,
    InstanceField,
    StaticField,
    GeneratedCall,
    Argument,
}
