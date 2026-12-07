namespace Linq.Lite;

/// <summary>Build-time optimization policy; the build integration selects it.</summary>
public enum LinqLiteMode { Soft, Strict }

/// <summary>Declares the intended compile-time mode for a scope. Host support is required to enforce it.</summary>
[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
public sealed class LinqLiteModeAttribute(LinqLiteMode mode) : Attribute
{
    public LinqLiteMode Mode { get; } = mode;
}

/// <summary>Requests that a scope remain unoptimized. Host support is required to enforce it.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
public sealed class LinqLiteIgnoreAttribute : Attribute;

/// <summary>Diagnostic identifiers specified by FR-051.</summary>
public static class LinqLiteDiagnostics
{
    public const string UnsupportedOperator = "LL1001", SemanticEquivalence = "LL1002", InfrastructureAllocation = "LL1003", ProviderCapability = "LL1004", UnresolvableSource = "LL1005", UnknownOwnership = "LL1006", DynamicComposition = "LL1007", DeferredLifetime = "LL1008", SemanticValidation = "LL1009", IdentityEscape = "LL1010", ResourceLimit = "LL1011", AotIncompatibility = "LL1012", InvalidExtension = "LL1013", BuildFailure = "LL9001", IncompleteAudit = "LL9002", UnsupportedSdk = "LL9003";
}
