using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal sealed record ConcatOperand(Expr Reference, Source Class)
{
    internal bool IsArray => Class is ArraySource;
}
