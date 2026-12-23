namespace LinqLite.Integration;

public interface ITypeFacts
{
    bool IsValueType(string name);

    bool IsDelegate(string name);

    bool IsException(string name);
}
