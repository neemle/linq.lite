interface ISpareWarm
{
    void Run<U>(Func<int, U> g);
}
