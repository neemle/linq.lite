using LinqLite.Integration;

#pragma warning disable CA1050
internal static class StartupHook
{
    public static void Initialize() => SmallStackBuild.RunIfRequested(Environment.GetCommandLineArgs());
}
