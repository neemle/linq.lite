using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The forms a chain has under the size-optimised System.Linq and the tests that choose between them.
internal sealed class SizeOptTree
{
    private readonly SizeOptForm? _form;
    private readonly SizeOptTree? _yes;
    private readonly SizeOptTree? _no;

    public SizeOptTree(SizeOptForm form)
    {
        _form = form;
    }

    public SizeOptTree(SizeOptTest test, SizeOptTree yes, SizeOptTree no)
    {
        Test = test;
        _yes = yes;
        _no = no;
    }

    public SizeOptTest? Test { get; }

    public IEnumerable<SizeOptForm> Forms => _form is { } form ? [form] : _yes!.Forms.Concat(_no!.Forms);

    // The Skips whose counts the tests read.
    public IEnumerable<int> Tested =>
        Test is { } test ? [.. test.Idle, .. _yes!.Tested, .. _no!.Tested] : [];

    // Whether a form is chosen by the kind of a result type, or defers selectors from where such a kind says.
    public bool AsksForTypes(ChainPlan plan) => Test is { } test
        ? test.Typed >= 0 || _yes!.AsksForTypes(plan) || _no!.AsksForTypes(plan)
        : _form!.Deferring(plan) is { Undecided.Count: > 0 };

    public bool Matches(SizeOptTree other, Func<SizeOptForm, SizeOptForm, bool> same) =>
        _form is { } form
            ? other._form is { } against && same(form, against)
            : Test == other.Test && _yes!.Matches(other._yes!, same) && _no!.Matches(other._no!, same);

    public IEnumerable<CsStatement> Answered(ChainShape shape, Func<ChainShape, IEnumerable<CsStatement>> answered) =>
        _form is { } form
            ? answered(shape.In(form))
            :
            [
                Cs.If(
                    Test!.Condition(shape),
                    Cs.Body([.. _yes!.Answered(shape, answered)]),
                    Cs.Block([.. _no!.Answered(shape, answered)])),
            ];
}
