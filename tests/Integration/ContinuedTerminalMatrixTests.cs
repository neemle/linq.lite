using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalMatrixTests
{
    public static TheoryData<string, bool, bool> Cases => Matrix(ContinuedTerminalPrograms.Terminals);

    public static TheoryData<string, bool, bool> ElementCases => Matrix(ContinuedTerminalPrograms.ElementTerminals);

    [Theory]
    [MemberData(nameof(Cases))]
    public void ContinuedTerminalIsInterceptedAndAnswersAsSystemLinq(string terminal, bool overList, bool generic)
    {
        var (source, chains) = ContinuedTerminalPrograms.Over(terminal, overList, generic);

        ContinuedTerminalRun.Intercepted(source, chains);
    }

    [Theory]
    [MemberData(nameof(ElementCases))]
    public void ContinuationOfAnArrayElementMayBeAnotherChain(string terminal, bool overList, bool generic)
    {
        var (source, chains) = ContinuedTerminalPrograms.OverRows(terminal, overList, generic);

        ContinuedTerminalRun.Intercepted(source, chains);
    }

    private static TheoryData<string, bool, bool> Matrix(string[] terminals)
    {
        var data = new TheoryData<string, bool, bool>();
        foreach (var terminal in terminals)
        {
            foreach (var overList in new[] { false, true })
            {
                data.Add(terminal, overList, false);
                data.Add(terminal, overList, true);
            }
        }

        return data;
    }
}
