namespace Neemle.LinqLite.Tools;

internal sealed record ProcessResult(int ExitCode, string Output, string Errors);
