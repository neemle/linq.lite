using System;
using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A function pointer as the compiler spells it: delegate* unmanaged[Cdecl]<ref readonly int, void>.
internal sealed partial class TypeText
{
    private const string FunctionPointer = "delegate*";

    private static readonly string[] Modifiers = ["ref readonly ", "ref ", "in ", "out "];

    private bool Follows(string text) =>
        _text.AsSpan(Math.Min(_position, _text.Length)).StartsWith(text, StringComparison.Ordinal);

    private CsType ReadFunctionPointer()
    {
        _position += FunctionPointer.Length;
        var convention = AtName(SkippedTo()) ? ReadConvention() : FunctionPointerConvention.Default;
        var conventions = convention == FunctionPointerConvention.Unmanaged ? ReadConventions() : [];
        var parameters = new List<CsFunctionPointerParameter>();
        var deepest = 0;
        Expect('<');
        do
        {
            var modifier = ReadModifier();
            parameters.Add(new CsFunctionPointerParameter(ReadType(), modifier));
            deepest = Math.Max(deepest, _height);
        }
        while (Accept(','));
        Expect('>');
        _height = deepest;
        return new CsType(string.Empty)
        {
            Form = TypeForm.FunctionPointer,
            CallingConvention = convention,
            UnmanagedConventions = new Values<string>(conventions),
            FunctionParameters = new Values<CsFunctionPointerParameter>(parameters),
        };
    }

    private FunctionPointerConvention ReadConvention()
    {
        var word = ReadIdentifier();
        _failed |= word is not ("managed" or "unmanaged");
        return word == "unmanaged" ? FunctionPointerConvention.Unmanaged : FunctionPointerConvention.Managed;
    }

    private List<string> ReadConventions()
    {
        var conventions = new List<string>();
        if (!Accept('['))
        {
            return conventions;
        }

        do
        {
            _failed |= !AtName(SkippedTo());
            conventions.Add(ReadIdentifier());
        }
        while (Accept(','));
        Expect(']');
        return conventions;
    }

    private string? ReadModifier()
    {
        SkipSpaces();
        var modifier = Array.Find(Modifiers, Follows);
        _position += modifier?.Length ?? 0;
        return modifier?.TrimEnd();
    }

    private int SkippedTo()
    {
        SkipSpaces();
        return _position;
    }
}
