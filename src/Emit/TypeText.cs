using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed class TypeText
{
    private readonly string _text;
    private int _position;

    private TypeText(string text)
    {
        _text = text;
    }

    public static CsType Parse(string text)
    {
        var parser = new TypeText(text);
        var type = parser.ReadType();
        parser.SkipSpaces();
        return parser._position == text.Length ? type : throw parser.Fail();
    }

    private CsType ReadType()
    {
        var type = Peek() == '(' ? ReadTuple() : ReadNamed();
        while (true)
        {
            SkipSpaces();
            if (Accept('?'))
            {
                type = Cs.Nullable(type);
            }
            else if (Accept('['))
            {
                var rank = 1;
                while (Accept(','))
                {
                    rank++;
                }

                Expect(']');
                type = Cs.Array(type, rank);
            }
            else
            {
                return type;
            }
        }
    }

    private CsType ReadTuple()
    {
        Expect('(');
        var elements = new List<TupleElement>();
        do
        {
            var type = ReadType();
            SkipSpaces();
            elements.Add(new TupleElement(type, IsNameStart(Peek()) ? ReadIdentifier() : null));
        }
        while (Accept(','));
        Expect(')');
        return Cs.Tuple([.. elements]);
    }

    private CsType ReadNamed()
    {
        SkipSpaces();
        var name = ReadQualifiedName();
        SkipSpaces();
        if (!Accept('<'))
        {
            return Cs.Type(name);
        }

        var arguments = new List<CsType>();
        do
        {
            arguments.Add(ReadType());
        }
        while (Accept(','));
        Expect('>');
        return Cs.Generic(name, [.. arguments]);
    }

    private string ReadQualifiedName()
    {
        var start = _position;
        while (_position < _text.Length && (IsNamePart(_text[_position]) || _text[_position] is '.' or ':'))
        {
            _position++;
        }

        return _position > start ? _text[start.._position] : throw Fail();
    }

    private string ReadIdentifier()
    {
        var start = _position;
        while (_position < _text.Length && IsNamePart(_text[_position]))
        {
            _position++;
        }

        return _text[start.._position];
    }

    private static bool IsNameStart(char c) => char.IsLetter(c) || c == '_';

    private static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || c == '_';

    private char Peek()
    {
        SkipSpaces();
        return _position < _text.Length ? _text[_position] : '\0';
    }

    private void SkipSpaces()
    {
        while (_position < _text.Length && _text[_position] == ' ')
        {
            _position++;
        }
    }

    private bool Accept(char c)
    {
        if (Peek() != c)
        {
            return false;
        }

        _position++;
        return true;
    }

    private void Expect(char c)
    {
        if (!Accept(c))
        {
            throw Fail();
        }
    }

    private ArgumentException Fail() => new("The type text '" + _text + "' is not understood at position " + _position + ".");
}
