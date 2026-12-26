// Chains inside a generic method, run over a value type and over a reference type.
namespace AotSmoke;

internal static class Generics
{
    public static void Run<T>(T[] array, List<T> list)
    {
        T[] none = [];
        Func<T, bool> keep = _ => Line.Call(true);
        Func<T, bool> drop = _ => Line.Call(false);
        Func<T, T> same = x => Line.Call(x);
        Func<T, T, T> first = (kept, _) => Line.Call(kept);

        Line.Chosen(() => string.Join(' ', array.Where(keep).Select(same).ToList()));
        Line.Chosen(() => string.Join(' ', list.Select(same).Where(keep).ToArray()));
        Line.Chosen(() => list.Where(keep).Count());
        Line.Chosen(() => array.Select(same).Aggregate(first));
        Line.Chosen(() => list.Where(drop).FirstOrDefault());
        Line.Literal(() => array.Select(same).First());
        Line.Literal(() => list.Where(drop).Last());
        Line.Literal(() => array.Where(keep).Single());
        Line.Chosen(() => list.Select(same).ElementAt(9));
        Line.Chosen(() => none.Select(same).Aggregate(first));
    }
}
