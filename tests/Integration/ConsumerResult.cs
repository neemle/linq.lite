namespace LinqLite.Integration.Tests;

internal sealed record ConsumerResult(int ExitCode, string BuildLog, string Output,
    IReadOnlyList<string> GeneratedFiles, string ErrorLog);
