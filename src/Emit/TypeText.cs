using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed class TypeText
{
    private static readonly HashSet<string> Small =
        ["bool", "byte", "sbyte", "char", "short", "ushort", "int", "uint", "float"];

    private static readonly HashSet<string> Whole =
        ["long", "ulong", "double", "nint", "nuint", "string", "object", "string?", "object?"];

    private readonly string _text;
    private readonly bool _runTime;
    private readonly List<string> _names = [];
    private int _position;
    private bool _failed;

    private TypeText(string text, bool runTime)
    {
        _text = text;
        _runTime = runTime;
    }

    public static CsType Parse(string text) => TryParse(text, false) ?? throw NotUnderstood(text);

    public static CsType RunTimeType(string text) => TryParse(text, true) ?? throw NotUnderstood(text);

    public static bool IsUnderstood(string text) => TryParse(text, false) is not null;

    public static bool FitsEightBytes(string text) =>
        Small.Contains(text.TrimEnd('?')) || Whole.Contains(text)
        || text.EndsWith(']') || text.EndsWith("]?", StringComparison.Ordinal);

    public static IReadOnlyList<string> Names(string text)
    {
        var parser = new TypeText(text, false);
        parser.ReadType();
        return parser._names;
    }

    private static ArgumentException NotUnderstood(string text) =>
        new("The type text '" + text + "' is not understood.");

    private static CsType? TryParse(string text, bool runTime)
    {
        var parser = new TypeText(text, runTime);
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
                type = _runTime ? type : Cs.Nullable(type);
            }
            else if (Peek() == '[')
            {
                type = ReadRankGroup(type);
            }
            else
            {
                return type;
            }
        }
    }

    private CsType ReadRankGroup(CsType element)
    {
        var ranks = new List<int>();
        while (Accept('['))
        {
            var rank = 1;
            while (Accept(','))
            {
                rank++;
            }

            Expect(']');
            ranks.Add(rank);
        }

        if (_runTime)
        {
            ranks.Reverse();
        }

        return ranks.Aggregate(element, (inner, rank) => Cs.Array(inner, rank));
    }

    private CsType ReadTuple()
    {
        Expect('(');
        var elements = new List<TupleElement>();
        do
        {
            var type = ReadType();
            SkipSpaces();
            var name = IsNameStart(Peek()) ? ReadIdentifier() : null;
            elements.Add(new TupleElement(type, _runTime ? null : name));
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

        _names.Add(name);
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
        if (_text.AsSpan(start).StartsWith("global::", StringComparison.Ordinal)
            && _position - start == "global".Length)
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

    internal static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || c == '_';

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
