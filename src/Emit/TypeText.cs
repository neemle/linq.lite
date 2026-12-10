using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed class TypeText
{
    private readonly string _text;
    private int _position;
    private bool _failed;

    private TypeText(string text)
    {
        _text = text;
    }

    public static CsType Parse(string text) =>
        TryParse(text) ?? throw new ArgumentException("The type text '" + text + "' is not understood.");

    public static bool IsUnderstood(string text) => TryParse(text) is not null;

    private static CsType? TryParse(string text)
    {
        var parser = new TypeText(text);
        var type = parser.ReadType();
        parser.SkipSpaces();
        return parser._position == text.Length && !parser._failed ? type : null;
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
        if (_failed)
        {
            return Cs.Type("_");
        }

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
        ReadSegment();
        if (_text.AsSpan(start).StartsWith("global::", StringComparison.Ordinal) && _position - start == "global".Length)
        {
            _position += 2;
            ReadSegment();
        }

        while (!_failed && _position + 1 < _text.Length && _text[_position] == '.' && IsNameStart(_text[_position + 1]))
        {
            _position++;
            ReadSegment();
        }

        return _failed ? string.Empty : _text[start.._position];
    }

    private void ReadSegment()
    {
        if (_position >= _text.Length || !IsNameStart(_text[_position]))
        {
            _failed = true;
            return;
        }

        ReadIdentifier();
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
        return !_failed && _position < _text.Length ? _text[_position] : '\0';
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
            _failed = true;
        }
    }
}
