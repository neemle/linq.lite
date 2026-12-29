using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One loop of a walk in phases: entered only when the test holds; every loop but the last one ends by a break.
internal sealed record ElementPhase(CsExpression? When, Func<string, CsStatement[]> Element);
