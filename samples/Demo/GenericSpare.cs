static class GenericSpare
{
    public static Scenario First(int[] a, Func<int, int> f, string[] args)
    {
        var site = new FirstSite(a, f);
        return Warmed(site.For(SparePick<SpareType<string, string>>.Of), site, args);
    }

    public static Scenario Last(int[] a, Func<int, int> f, string[] args)
    {
        var site = new LastSite(a, f);
        return Warmed(site.For(SparePick<SpareType<Tuple<int, int>, Tuple<int, int>>>.Of), site, args);
    }

    private static Scenario Warmed(Scenario scenario, ISpareWarm site, string[] args)
    {
        var ready = false;
        var value = scenario.Value!;

        void Warm()
        {
            SpareWarm.Run(site);
            ready = true;
        }

        long Guarded()
        {
            if (!ready) Warm();
            return value();
        }

        if (args is ["--repeat", var name, _] && name == scenario.Name) Warm();
        return scenario with { Value = Guarded };
    }

    private static long Present<U>(U element) => element is null ? 0 : 1;

    private sealed class FirstSite(int[] a, Func<int, int> f) : ISpareWarm
    {
        public Scenario For<U>(Func<int, U> g) =>
            new("generic-spare-first-of-256", Gate.Zero, () => Present(a.Select(f).Select(g).ElementAtOrDefault(0)));

        public void Run<U>(Func<int, U> g) => For(g).Value!();
    }

    private sealed class LastSite(int[] a, Func<int, int> f) : ISpareWarm
    {
        public Scenario For<U>(Func<int, U> g) =>
            new("generic-spare-last-of-256", Gate.NoMore, () => Present(a.Select(f).Select(g).ElementAtOrDefault(0)));

        public void Run<U>(Func<int, U> g) => For(g).Value!();
    }
}
