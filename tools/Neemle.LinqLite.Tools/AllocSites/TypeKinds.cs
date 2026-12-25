namespace Neemle.LinqLite.Tools;

// A type of the image is read from the image, every other one from the shared framework.
internal sealed class TypeKinds(IlImage image)
{
    public bool IsValueType(string name, int type) => type > 0
        ? image.Types[type].Base is "System.ValueType" or "System.Enum"
        : LibraryTypes.IsValueType(name);

    public bool IsReferenceType(string name, int type) => type > 0
        ? !IsValueType(name, type)
        : name.EndsWith(']') || LibraryTypes.IsReferenceType(name);

    public bool IsDelegate(string name, int type) => type > 0
        ? image.Types[type].Base == "System.MulticastDelegate"
        : LibraryTypes.IsDelegate(name);
}
