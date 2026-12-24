namespace LinqLite.Integration;

public sealed class TypeKinds(IlImage image, ITypeFacts facts)
{
    public bool IsValueType(string name, int type) => type > 0
        ? image.Types[type].Base is "System.ValueType" or "System.Enum"
        : facts.IsValueType(name);

    public bool IsDelegate(string name, int type) => type > 0
        ? image.Types[type].Base == "System.MulticastDelegate"
        : facts.IsDelegate(name);

    public bool IsException(string name, int type)
    {
        while (type > 0)
        {
            name = image.Types[type].Base;
            type = image.Types.Values.Where(t => t.Name == name).Select(t => t.Id).FirstOrDefault();
        }

        return facts.IsException(name);
    }
}
