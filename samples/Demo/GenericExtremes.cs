static class GenericExtremes
{
    public static Scenario MinS<T>(T[] a, Func<T, int> d0) =>
        new("generic-min-s", Gate.Zero, () => a.Select(d0).Min());

    public static Scenario MinSS<T>(T[] a, Func<T, int> d0, Func<int, int> d1) =>
        new("generic-min-ss", Gate.Zero, () => a.Select(d0).Select(d1).Min());

    public static Scenario MinSW<T>(T[] a, Func<T, int> d0, Func<int, bool> d1) =>
        new("generic-min-sw", Gate.Zero, () => a.Select(d0).Where(d1).Min());

    public static Scenario MinSSS<T>(T[] a, Func<T, int> d0, Func<int, int> d1, Func<int, int> d2) =>
        new("generic-min-sss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Min());

    public static Scenario MinSSW<T>(T[] a, Func<T, int> d0, Func<int, int> d1, Func<int, bool> d2) =>
        new("generic-min-ssw", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Min());

    public static Scenario MinSWS<T>(T[] a, Func<T, int> d0, Func<int, bool> d1, Func<int, int> d2) =>
        new("generic-min-sws", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Min());

    public static Scenario MinSWW<T>(T[] a, Func<T, int> d0, Func<int, bool> d1, Func<int, bool> d2) =>
        new("generic-min-sww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Min());

    public static Scenario MinSSSS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-min-ssss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Select(d3).Min());

    public static Scenario MinSSSW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-sssw", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Where(d3).Min());

    public static Scenario MinSSWS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-min-ssws", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Select(d3).Min());

    public static Scenario MinSSWW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-ssww", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Where(d3).Min());

    public static Scenario MinSWSS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-min-swss", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Select(d3).Min());

    public static Scenario MinSWSW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-swsw", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Where(d3).Min());

    public static Scenario MinSWWS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-min-swws", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Select(d3).Min());

    public static Scenario MinSWWW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-swww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Where(d3).Min());

    public static Scenario MinWS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1) =>
        new("generic-min-ws", Gate.Zero, () => a.Where(d0).Select(d1).Min());

    public static Scenario MinWSS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2) =>
        new("generic-min-wss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Min());

    public static Scenario MinWSW<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, bool> d2) =>
        new("generic-min-wsw", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Min());

    public static Scenario MinWSSS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2, Func<int, int> d3) =>
        new("generic-min-wsss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Select(d3).Min());

    public static Scenario MinWSSW<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-wssw", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Where(d3).Min());

    public static Scenario MinWSWS<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-min-wsws", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Select(d3).Min());

    public static Scenario MinWSWW<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-min-wsww", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Where(d3).Min());

    public static Scenario ListMinS<T>(List<T> a, Func<T, int> d0) =>
        new("generic-list-min-s", Gate.Zero, () => a.Select(d0).Min());

    public static Scenario ListMinSS<T>(List<T> a, Func<T, int> d0, Func<int, int> d1) =>
        new("generic-list-min-ss", Gate.Zero, () => a.Select(d0).Select(d1).Min());

    public static Scenario ListMinSW<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1) =>
        new("generic-list-min-sw", Gate.Zero, () => a.Select(d0).Where(d1).Min());

    public static Scenario ListMinSSS<T>(List<T> a, Func<T, int> d0, Func<int, int> d1, Func<int, int> d2) =>
        new("generic-list-min-sss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Min());

    public static Scenario ListMinSSW<T>(List<T> a, Func<T, int> d0, Func<int, int> d1, Func<int, bool> d2) =>
        new("generic-list-min-ssw", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Min());

    public static Scenario ListMinSWS<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1, Func<int, int> d2) =>
        new("generic-list-min-sws", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Min());

    public static Scenario ListMinSWW<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1, Func<int, bool> d2) =>
        new("generic-list-min-sww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Min());

    public static Scenario ListMinSSSS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-ssss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Select(d3).Min());

    public static Scenario ListMinSSSW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-sssw", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Where(d3).Min());

    public static Scenario ListMinSSWS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-ssws", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Select(d3).Min());

    public static Scenario ListMinSSWW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-ssww", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Where(d3).Min());

    public static Scenario ListMinSWSS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-swss", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Select(d3).Min());

    public static Scenario ListMinSWSW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-swsw", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Where(d3).Min());

    public static Scenario ListMinSWWS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-swws", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Select(d3).Min());

    public static Scenario ListMinSWWW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-swww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Where(d3).Min());

    public static Scenario ListMinWS<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1) =>
        new("generic-list-min-ws", Gate.Zero, () => a.Where(d0).Select(d1).Min());

    public static Scenario ListMinWSS<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2) =>
        new("generic-list-min-wss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Min());

    public static Scenario ListMinWSW<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1, Func<int, bool> d2) =>
        new("generic-list-min-wsw", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Min());

    public static Scenario ListMinWSSS<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-wsss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Select(d3).Min());

    public static Scenario ListMinWSSW<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-wssw", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Where(d3).Min());

    public static Scenario ListMinWSWS<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-min-wsws", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Select(d3).Min());

    public static Scenario ListMinWSWW<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-min-wsww", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Where(d3).Min());

    public static Scenario MaxS<T>(T[] a, Func<T, int> d0) =>
        new("generic-max-s", Gate.Zero, () => a.Select(d0).Max());

    public static Scenario MaxSS<T>(T[] a, Func<T, int> d0, Func<int, int> d1) =>
        new("generic-max-ss", Gate.Zero, () => a.Select(d0).Select(d1).Max());

    public static Scenario MaxSW<T>(T[] a, Func<T, int> d0, Func<int, bool> d1) =>
        new("generic-max-sw", Gate.Zero, () => a.Select(d0).Where(d1).Max());

    public static Scenario MaxSSS<T>(T[] a, Func<T, int> d0, Func<int, int> d1, Func<int, int> d2) =>
        new("generic-max-sss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Max());

    public static Scenario MaxSSW<T>(T[] a, Func<T, int> d0, Func<int, int> d1, Func<int, bool> d2) =>
        new("generic-max-ssw", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Max());

    public static Scenario MaxSWS<T>(T[] a, Func<T, int> d0, Func<int, bool> d1, Func<int, int> d2) =>
        new("generic-max-sws", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Max());

    public static Scenario MaxSWW<T>(T[] a, Func<T, int> d0, Func<int, bool> d1, Func<int, bool> d2) =>
        new("generic-max-sww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Max());

    public static Scenario MaxSSSS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-max-ssss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Select(d3).Max());

    public static Scenario MaxSSSW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-sssw", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Where(d3).Max());

    public static Scenario MaxSSWS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-max-ssws", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Select(d3).Max());

    public static Scenario MaxSSWW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-ssww", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Where(d3).Max());

    public static Scenario MaxSWSS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-max-swss", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Select(d3).Max());

    public static Scenario MaxSWSW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-swsw", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Where(d3).Max());

    public static Scenario MaxSWWS<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-max-swws", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Select(d3).Max());

    public static Scenario MaxSWWW<T>(
        T[] a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-swww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Where(d3).Max());

    public static Scenario MaxWS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1) =>
        new("generic-max-ws", Gate.Zero, () => a.Where(d0).Select(d1).Max());

    public static Scenario MaxWSS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2) =>
        new("generic-max-wss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Max());

    public static Scenario MaxWSW<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, bool> d2) =>
        new("generic-max-wsw", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Max());

    public static Scenario MaxWSSS<T>(T[] a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2, Func<int, int> d3) =>
        new("generic-max-wsss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Select(d3).Max());

    public static Scenario MaxWSSW<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-wssw", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Where(d3).Max());

    public static Scenario MaxWSWS<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-max-wsws", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Select(d3).Max());

    public static Scenario MaxWSWW<T>(
        T[] a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-max-wsww", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Where(d3).Max());

    public static Scenario ListMaxS<T>(List<T> a, Func<T, int> d0) =>
        new("generic-list-max-s", Gate.Zero, () => a.Select(d0).Max());

    public static Scenario ListMaxSS<T>(List<T> a, Func<T, int> d0, Func<int, int> d1) =>
        new("generic-list-max-ss", Gate.Zero, () => a.Select(d0).Select(d1).Max());

    public static Scenario ListMaxSW<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1) =>
        new("generic-list-max-sw", Gate.Zero, () => a.Select(d0).Where(d1).Max());

    public static Scenario ListMaxSSS<T>(List<T> a, Func<T, int> d0, Func<int, int> d1, Func<int, int> d2) =>
        new("generic-list-max-sss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Max());

    public static Scenario ListMaxSSW<T>(List<T> a, Func<T, int> d0, Func<int, int> d1, Func<int, bool> d2) =>
        new("generic-list-max-ssw", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Max());

    public static Scenario ListMaxSWS<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1, Func<int, int> d2) =>
        new("generic-list-max-sws", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Max());

    public static Scenario ListMaxSWW<T>(List<T> a, Func<T, int> d0, Func<int, bool> d1, Func<int, bool> d2) =>
        new("generic-list-max-sww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Max());

    public static Scenario ListMaxSSSS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-ssss", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Select(d3).Max());

    public static Scenario ListMaxSSSW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-sssw", Gate.Zero, () => a.Select(d0).Select(d1).Select(d2).Where(d3).Max());

    public static Scenario ListMaxSSWS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-ssws", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Select(d3).Max());

    public static Scenario ListMaxSSWW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-ssww", Gate.Zero, () => a.Select(d0).Select(d1).Where(d2).Where(d3).Max());

    public static Scenario ListMaxSWSS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-swss", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Select(d3).Max());

    public static Scenario ListMaxSWSW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-swsw", Gate.Zero, () => a.Select(d0).Where(d1).Select(d2).Where(d3).Max());

    public static Scenario ListMaxSWWS<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-swws", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Select(d3).Max());

    public static Scenario ListMaxSWWW<T>(
        List<T> a,
        Func<T,
        int> d0,
        Func<int,
        bool> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-swww", Gate.Zero, () => a.Select(d0).Where(d1).Where(d2).Where(d3).Max());

    public static Scenario ListMaxWS<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1) =>
        new("generic-list-max-ws", Gate.Zero, () => a.Where(d0).Select(d1).Max());

    public static Scenario ListMaxWSS<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1, Func<int, int> d2) =>
        new("generic-list-max-wss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Max());

    public static Scenario ListMaxWSW<T>(List<T> a, Func<T, bool> d0, Func<T, int> d1, Func<int, bool> d2) =>
        new("generic-list-max-wsw", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Max());

    public static Scenario ListMaxWSSS<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-wsss", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Select(d3).Max());

    public static Scenario ListMaxWSSW<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        int> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-wssw", Gate.Zero, () => a.Where(d0).Select(d1).Select(d2).Where(d3).Max());

    public static Scenario ListMaxWSWS<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        int> d3) =>
        new("generic-list-max-wsws", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Select(d3).Max());

    public static Scenario ListMaxWSWW<T>(
        List<T> a,
        Func<T,
        bool> d0,
        Func<T,
        int> d1,
        Func<int,
        bool> d2,
        Func<int,
        bool> d3) =>
        new("generic-list-max-wsww", Gate.Zero, () => a.Where(d0).Select(d1).Where(d2).Where(d3).Max());
}
