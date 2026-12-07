namespace Linq.Lite.Contracts;

/// <summary>Provisional, not final SDK API (17.2): a typed scalar plan.</summary>
public interface ICompiledScalarPlan<TContext, TParameters, TResult>
    where TContext : struct where TParameters : struct
{
    /// <summary>Executes using the supplied context and parameters.</summary>
    TResult Execute(TContext context, in TParameters parameters);
}
