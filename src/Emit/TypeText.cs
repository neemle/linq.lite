using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed partial class TypeText
{
    private static readonly HashSet<string> Small =
        ["bool", "byte", "sbyte", "char", "short", "ushort", "int", "uint", "float"];

    private static readonly HashSet<string> Whole =
        ["long", "ulong", "double", "nint", "nuint", "string", "object", "string?", "object?"];

    private static readonly HashSet<UnicodeCategory> Joining =
    [
        UnicodeCategory.LetterNumber,
        UnicodeCategory.ConnectorPunctuation,
        UnicodeCategory.NonSpacingMark,
        UnicodeCategory.SpacingCombiningMark,
    ];

    // The document may hold 128 nodes on one path, and the code around a type takes its share of them.
    public const int Deepest = 64;

    private readonly string _text;
    private readonly bool _runTime;
    private readonly bool _spelled;
    private readonly List<string> _names = [];
    private int _position;
    private bool _failed;
    private int _height;

    private TypeText(string text, bool runTime, bool spelled = false)
    {
        _text = text;
        _runTime = runTime;
        _spelled = spelled;
    }

    public static CsType Parse(string text) => TryParse(text, false) ?? throw NotUnderstood(text);

    // The key of a run-time type: two texts of one type give one value, which is not the spelling C# reads back.
    public static CsType RunTimeType(string text) => TryParse(text, true) ?? throw NotUnderstood(text);

    // The run-time type as generated code writes it: no annotation or tuple name, ranks in the order C# reads them.
    public static CsType ErasedType(string text) =>
        new TypeText(text, true, true).ReadWhole() ?? throw NotUnderstood(text);

    public static bool IsUnderstood(string text)
    {
        var parser = new TypeText(text, false);
        return parser.ReadWhole() is not null && parser._height <= Deepest;
    }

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

    private static CsType? TryParse(string text, bool runTime) => new TypeText(text, runTime).ReadWhole();

    private CsType? ReadWhole()
    {
        var type = ReadType();
        SkipSpaces();
        return _position == _text.Length && !_failed ? type : null;
    }

    private CsType ReadType()
    {
        var type = Peek() == '(' ? ReadTuple() : Follows(FunctionPointer) ? ReadFunctionPointer() : ReadNamed();
        _height++;
        var erased = new List<int>();
        while (true)
        {
            SkipSpaces();
            if (Accept('?'))
            {
                type = _runTime ? type : Cs.Nullable(type);
                _height++;
            }
            else if (Accept('*'))
            {
                type = type.Pointer();
                _height++;
            }
            else if (Peek() == '[')
            {
                type = Ranked(type, erased);
            }
            else
            {
                return Arrayed(type, erased);
            }
        }
    }

    // A group behind an annotation is the outer one, so with the annotation erased it is written first.
    private CsType Ranked(CsType element, List<int> erased)
    {
        var ranks = ReadRanks();
        if (_spelled)
        {
            erased.InsertRange(0, ranks);
            return element;
        }

        if (_runTime)
        {
            ranks.Reverse();
        }

        return Arrayed(element, ranks);
    }

    private static CsType Arrayed(CsType element, List<int> ranks) =>
        ranks.Aggregate(element, (inner, rank) => Cs.Array(inner, rank));

    private List<int> ReadRanks()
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

        _height += ranks.Count;
        return ranks;
    }

    private CsType ReadTuple()
    {
        Expect('(');
        var elements = new List<TupleElement>();
        var deepest = 0;
        do
        {
            var type = ReadType();
            deepest = Math.Max(deepest, _height);
            var name = AtName(SkippedTo()) ? ReadIdentifier() : null;
            elements.Add(new TupleElement(type, _runTime ? null : name));
        }
        while (Accept(','));
        Expect(')');
        _height = deepest;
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

        _names.Add(name.Replace("@", string.Empty));
        var type = ReadArguments(Cs.Type(name));
        while (Peek() == '.' && AtName(_position + 1))
        {
            _position++;
            var under = _height + 1;
            type = ReadArguments(new CsType(ReadIdentifier()) { Form = TypeForm.Nested, Element = type });
            _height = Math.Max(_height, under);
        }

        return type;
    }

    private CsType ReadArguments(CsType open)
    {
        _height = 0;
        if (!Accept('<'))
        {
            return open;
        }

        var arguments = new List<CsType>();
        var deepest = 0;
        do
        {
            arguments.Add(ReadType());
            deepest = Math.Max(deepest, _height);
        }
        while (Accept(','));
        Expect('>');
        _height = deepest;
        return open.Generic([.. arguments]);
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

        while (!_failed && _position < _text.Length && _text[_position] == '.' && AtName(_position + 1))
        {
            _position++;
            ReadSegment();
        }

        return _failed ? string.Empty : _text[start.._position];
    }

    private void ReadSegment()
    {
        if (!AtName(_position))
        {
            _failed = true;
            return;
        }

        ReadIdentifier();
    }

    private string ReadIdentifier()
    {
        var start = _position;
        _position += _position < _text.Length && _text[_position] == '@' ? 1 : 0;
        while (_position < _text.Length && IsNamePart(_text[_position]))
        {
            _position++;
        }

        return _text[start.._position];
    }

    private bool AtName(int at)
    {
        var start = at < _text.Length && _text[at] == '@' ? at + 1 : at;
        return start < _text.Length && IsNameStart(_text[start]);
    }

    private static bool IsNameStart(char c) =>
        char.IsLetter(c) || c == '_' || char.GetUnicodeCategory(c) == UnicodeCategory.LetterNumber;

    internal static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || Joining.Contains(char.GetUnicodeCategory(c));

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
