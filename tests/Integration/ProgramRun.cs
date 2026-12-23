namespace LinqLite.Integration;

public sealed record ProgramRun(string Output, string Error, ProgramFailure? Failure);
