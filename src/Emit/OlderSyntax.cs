using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;
using Parameters = Neemle.CSharpComposer.Model.Values<Neemle.CSharpComposer.Model.TypeParameter>;

namespace LinqLite.Emit;

// The document for C# 7.3 to 10: no file type, no nullable annotation, no scoped, a method in place of a static local
// function.
internal sealed class OlderSyntax
{
    private readonly List<CsMember> _hoisted = [];

    private Dictionary<string, string> _functions = [];

    private Parameters _parameters = Parameters.Empty;

    public static CsDocument Of(CsDocument document, CsLanguageVersion version) => document with
    {
        LanguageVersion = version,
        NullableContext = NullableMode.Omit,
        Items = Each(document.Items, Item),
    };

    private static CsNode Item(CsNode item) => item switch
    {
        CsNamespace space => space with { Items = Each(space.Items, Item) },
        CsTypeDeclaration type => new OlderSyntax().Declared(type),
        _ => item,
    };

    private static Values<T> Each<T>(Values<T> items, Func<T, T> change) => new([.. items.Select(change)]);

    private static T? Optional<T>(T? value, Func<T, T> change)
        where T : class => value is null ? null : change(value);

    private CsTypeDeclaration Declared(CsTypeDeclaration type)
    {
        CsMember[] members = [.. type.Members.Select(Member)];
        return type with
        {
            Modifiers = Each(type.Modifiers, modifier => modifier == "file" ? "internal" : modifier),
            Attributes = Each(type.Attributes, Attribute),
            BaseTypes = Each(type.BaseTypes, Type),
            Members = new Values<CsMember>([.. members, .. _hoisted]),
        };
    }

    private CsMember Member(CsMember member) => member switch
    {
        CsTypeDeclaration type => new OlderSyntax().Declared(type),
        CsMethod method => Method(method),
        CsField field => field with
        {
            Attributes = Each(field.Attributes, Attribute),
            Type = Type(field.Type),
            Initializer = Optional(field.Initializer, Value),
        },
        CsProperty property => property with
        {
            Attributes = Each(property.Attributes, Attribute),
            Type = Type(property.Type),
            Initializer = Optional(property.Initializer, Value),
        },
        _ => member,
    };

    private CsMethod Method(CsMethod method)
    {
        _parameters = method.TypeParameters;
        return Written(method);
    }

    private CsMethod Written(CsMethod method) => method with
    {
        ReturnType = Type(method.ReturnType),
        ExplicitInterface = Optional(method.ExplicitInterface, Type),
        Attributes = Each(method.Attributes, Attribute),
        Parameters = Each(method.Parameters, Parameter),
        Body = Optional(method.Body, Body),
    };

    // A plain ref narrows what the method returns to the local it is given, and every caller keeps it that long.
    private static CsParameter Parameter(CsParameter parameter) => parameter with
    {
        Modifier = parameter.Modifier == "scoped ref" ? "ref" : parameter.Modifier,
        Type = Optional(parameter.Type, Type),
    };

    private CsBody Body(CsBody body)
    {
        var outer = _functions;
        _functions = new Dictionary<string, string>(outer);
        foreach (var function in body.Statements.Select(statement => statement.Function).OfType<CsMethod>())
        {
            _functions[function.Name] = Hoisted(function);
        }

        var kept = body.Statements.Where(statement => statement.Kind != StatementKind.LocalFunction);
        var written = body with
        {
            Expression = Optional(body.Expression, Value),
            Statements = new Values<CsStatement>([.. kept.Select(Statement)]),
        };
        _functions = outer;
        return written;
    }

    private string Hoisted(CsMethod function)
    {
        var name = function.Name + (_hoisted.Count == 0 ? string.Empty : _hoisted.Count);
        _hoisted.Add(Written(function) with
        {
            Name = name,
            Modifiers = new Values<string>(["private", "static"]),
            TypeParameters = _parameters,
        });
        return name;
    }

    private CsStatement Statement(CsStatement statement) => statement with
    {
        Type = Optional(statement.Type, Type),
        Expression = Optional(statement.Expression, Value),
        ForInitializer = Optional(statement.ForInitializer, Started),
        Iterators = Each(statement.Iterators, Value),
        Body = Optional(statement.Body, Body),
        Else = Optional(statement.Else, Statement),
        Finally = Optional(statement.Finally, Body),
        Sections = Each(statement.Sections, section => section with { Body = Body(section.Body) }),
    };

    private CsForInitializer Started(CsForInitializer start) => start with
    {
        Type = Optional(start.Type, Type),
        Variables = Each(
            start.Variables,
            variable => variable with { Initializer = Optional(variable.Initializer, Value) }),
    };

    private CsExpression Value(CsExpression value)
    {
        if (NodeFactory.Forgiven(value) is { } forgiven)
        {
            return Value(forgiven);
        }

        if (NodeFactory.IsName(value) && _functions.TryGetValue(value.Text, out var function))
        {
            var arguments = _parameters.Select(parameter => Cs.TypeParameter(parameter.Name));
            return Cs.Id(function) with { TypeArguments = new Values<CsType>([.. arguments]) };
        }

        return value with
        {
            Arguments = Each(value.Arguments, Value),
            TypeArguments = Each(value.TypeArguments, Type),
            Type = Optional(value.Type, Type),
            Pattern = Optional(value.Pattern, pattern => pattern with { Type = Optional(pattern.Type, Type) }),
        };
    }

    private CsAttribute Attribute(CsAttribute attribute) => attribute with { Type = Type(attribute.Type) };

    private static CsType Type(CsType type) => type switch
    {
        { Form: TypeForm.Nullable, Element: { } annotated } => Type(annotated),
        { Form: TypeForm.Array } => Ranked(type),
        { Form: TypeForm.Named, Name: "nint" } => Cs.Type("global::System.IntPtr"),
        { Form: TypeForm.Named, Name: "nuint" } => Cs.Type("global::System.UIntPtr"),
        _ => type with
        {
            Element = Optional(type.Element, Type),
            Arguments = Each(type.Arguments, Type),
            Elements = Each(type.Elements, element => element with { Type = Type(element.Type) }),
            FunctionParameters = Each(
                type.FunctionParameters,
                parameter => parameter with { Type = Type(parameter.Type) }),
        },
    };

    private static CsType Ranked(CsType type)
    {
        var ranks = new List<int>();
        var element = NodeFactory.Unannotated(type);
        while (element.Form == TypeForm.Array)
        {
            var group = new Stack<int>();
            for (; element is { Form: TypeForm.Array, Element: { } inner }; element = inner)
            {
                group.Push(element.Rank);
            }

            ranks.AddRange(group);
            element = NodeFactory.Unannotated(element);
        }

        return ranks.Aggregate(Type(element), Cs.Array);
    }
}
