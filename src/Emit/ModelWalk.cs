using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One walk of a document, each node in the scope it is written in; the first fault ends it.
internal sealed class ModelWalk(ModelTypes types, bool lambdasShadow)
{
    private static readonly StatementKind[] Scoping =
        [StatementKind.For, StatementKind.While, StatementKind.DoWhile, StatementKind.Using, StatementKind.Switch];

    public string? Fault { get; private set; }

    public void Visit(CsNode node, ModelScope scope)
    {
        if (Fault is null && node is not (CsAttribute or CsComment or CsSyntaxTrivia))
        {
            Entered(node, scope);
        }
    }

    private void Entered(CsNode node, ModelScope scope)
    {
        switch (node)
        {
            case CsNamespace space:
                Space(space, scope);
                break;
            case CsTypeDeclaration type:
                Declared(type, scope);
                break;
            case CsMember or CsAccessor:
                Member(node, scope);
                break;
            case CsStatement statement:
                Statement(statement, scope);
                break;
            case CsExpression expression:
                Expression(expression, scope);
                break;
            case CsType type:
                Type(type, scope);
                break;
            default:
                Declaring(node, scope);
                break;
        }
    }

    private void Children(CsNode node, ModelScope scope)
    {
        foreach (var child in node.Children)
        {
            Visit(child, scope);
        }
    }

    private void Space(CsNamespace space, ModelScope scope)
    {
        Twice(ModelMembers.Twice(space));
        Children(space, scope);
    }

    private void Declared(CsTypeDeclaration type, ModelScope scope)
    {
        Twice(ModelMembers.Twice(type));
        var names = types.Members(type).Concat(type.TypeParameters.Select(parameter => parameter.Name));
        Children(type, scope.Type(names, types.Open(type)));
    }

    private void Member(CsNode member, ModelScope scope)
    {
        var inner = scope.Method();
        if (member is CsMethod method)
        {
            inner = inner.Type(method.TypeParameters.Select(parameter => parameter.Name), false).Method();
        }

        if (member is CsAccessor { Kind: "set" or "init" })
        {
            Declare(inner, "value");
        }

        Children(member, inner);
    }

    private void Declaring(CsNode node, ModelScope scope)
    {
        switch (node)
        {
            case CsBody body:
                Block(body, scope.Block());
                break;
            case CsCatch or CsSwitchArm or CsSwitchSection:
                var inner = scope.Block();
                Declare(inner, (node as CsCatch)?.Name);
                Children(node, inner);
                break;
            default:
                Children(node, scope);
                Declare(scope, Introduced(node));
                break;
        }
    }

    private static string? Introduced(CsNode node) => node switch
    {
        CsParameter parameter => parameter.Name,
        CsLambdaParameter parameter => parameter.Name,
        CsVariableDeclarator variable => variable.Name,
        CsPattern { Kind: PatternKind.Declaration or PatternKind.Var } pattern => pattern.Name,
        _ => null,
    };

    private void Block(CsBody body, ModelScope scope)
    {
        foreach (var function in body.Statements.Select(statement => statement.Function).OfType<CsMethod>())
        {
            Declare(scope, function.Name);
        }

        Children(body, scope);
    }

    private void Statement(CsStatement statement, ModelScope scope)
    {
        switch (statement.Kind)
        {
            case StatementKind.Local:
                Children(statement, scope);
                Declare(scope, statement.Text);
                break;
            case StatementKind.ForEach:
                Walked(statement, scope.Block());
                break;
            case var kind when Scoping.Contains(kind):
                Children(statement, scope.Block());
                break;
            case StatementKind.If:
                Branched(statement, scope);
                break;
            case StatementKind.Label when statement.Body is { } labelled:
                Children(labelled, scope);
                break;
            default:
                Children(statement, scope);
                break;
        }
    }

    private void Walked(CsStatement statement, ModelScope scope)
    {
        foreach (var header in new CsNode?[] { statement.Type, statement.Expression, statement.Binding })
        {
            if (header is not null)
            {
                Visit(header, scope);
            }
        }

        Declare(scope, statement.Binding is null ? statement.Text : null);
        if (statement.Body is { } body)
        {
            Visit(body, scope);
        }
    }

    private void Branched(CsStatement statement, ModelScope scope)
    {
        if (statement.Expression is { } condition)
        {
            Visit(condition, scope);
        }

        if (statement.Body is { } body)
        {
            Visit(body, scope);
        }

        if (statement.Else is { } other)
        {
            Visit(other, scope.Block());
        }
    }

    private void Expression(CsExpression expression, ModelScope scope)
    {
        if (NodeFactory.IsName(expression))
        {
            Used(expression, scope);
        }
        else if (NodeFactory.IsInitializer(expression))
        {
            Assigned(expression, scope);
        }
        else
        {
            if (NodeFactory.IsMember(expression))
            {
                Reached(expression, scope);
            }

            Children(expression, NodeFactory.IsFunction(expression) ? Function(scope) : scope);
            Declare(scope, NodeFactory.IsDeclared(expression) ? expression.Text : null);
        }
    }

    private ModelScope Function(ModelScope scope) => lambdasShadow ? scope.Method() : scope.Block();

    private void Assigned(CsExpression initializer, ModelScope scope)
    {
        foreach (var item in initializer.Arguments)
        {
            Visit(NodeFactory.IsAssignment(item) ? item.Arguments[item.Arguments.Count - 1] : item, scope);
        }
    }

    private void Used(CsExpression name, ModelScope scope)
    {
        Children(name, scope);
        var text = name.Text;
        if (!ModelTypes.IsSimple(text) || scope.Open || scope.Sees(text))
        {
            return;
        }

        if (!types.Names(text, name.TypeArguments.Count))
        {
            Fault ??= "No declaration of '" + text + "'.";
        }
    }

    private void Reached(CsExpression member, ModelScope scope)
    {
        var target = member.Arguments[0];
        var type = NodeFactory.IsName(target) && !scope.Sees(target.Text) ? target.Text
            : NodeFactory.IsTypeName(target) && target.Type is { } written ? ModelTypes.Unqualified(written)
            : null;
        if (type is not null && types.Declares(type) && !types.Has(type, member.Text))
        {
            Fault ??= "No member '" + member.Text + "' in '" + type + "'.";
        }
    }

    private void Type(CsType type, ModelScope scope)
    {
        switch (type.Form)
        {
            case TypeForm.Named or TypeForm.Parameter:
                Named(type.Name, 0, scope);
                break;
            case TypeForm.Generic when type.Element is { Form: TypeForm.Named } open:
                Named(open.Name, type.Arguments.Count, scope);
                foreach (var argument in type.Arguments)
                {
                    Visit(argument, scope);
                }

                break;
            default:
                Children(type, scope);
                break;
        }
    }

    private void Named(string name, int arity, ModelScope scope)
    {
        if (ModelTypes.IsSimple(name) && !scope.Open && !scope.Sees(name) && !types.Names(name, arity))
        {
            Fault ??= "No type '" + name + "'.";
        }
    }

    private void Declare(ModelScope scope, string? name)
    {
        if (!string.IsNullOrEmpty(name) && name != "_" && !scope.Declare(name!))
        {
            Twice(name);
        }
    }

    private void Twice(string? name)
    {
        if (name is not null)
        {
            Fault ??= "'" + name + "' is declared twice.";
        }
    }
}
