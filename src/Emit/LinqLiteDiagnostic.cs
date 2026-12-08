namespace Neemle.LinqLite.Emit;

public enum LinqLiteDiagnosticKind { Declined, OutOfScope }

/// <summary>Why the emitter wrote nothing for a program: the shape is outside what it emits, not an error of the caller.</summary>
public sealed record LinqLiteDiagnostic(LinqLiteDiagnosticKind Kind, string Message);
