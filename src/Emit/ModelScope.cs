using System;
using System.Collections.Generic;

namespace LinqLite.Emit;

// Names in sight: a method, lambda or local function may repeat outer ones, a block may not.
internal sealed class ModelScope
{
    private readonly ModelScope? _parent;
    private readonly bool _boundary;
    private readonly HashSet<string> _declared = new(StringComparer.Ordinal);
    private readonly HashSet<string> _below = new(StringComparer.Ordinal);

    private ModelScope(ModelScope? parent, bool boundary, bool open)
    {
        _parent = parent;
        _boundary = boundary;
        Open = open;
    }

    public bool Open { get; }

    public static ModelScope Root() => new(null, true, false);

    public ModelScope Block() => new(this, false, Open);

    public ModelScope Method() => new(this, true, Open);

    public ModelScope Type(IEnumerable<string> members, bool open)
    {
        var scope = new ModelScope(this, true, open || Open);
        scope._declared.UnionWith(members);
        return scope;
    }

    public bool Declare(string name)
    {
        for (var scope = this; scope is not null; scope = scope._boundary ? null : scope._parent)
        {
            if (scope._declared.Contains(name))
            {
                return false;
            }
        }

        if (_below.Contains(name))
        {
            return false;
        }

        _declared.Add(name);
        for (var scope = _boundary ? null : _parent; scope is not null;
            scope = scope._boundary ? null : scope._parent)
        {
            scope._below.Add(name);
        }

        return true;
    }

    public bool Sees(string name)
    {
        for (var scope = this; scope is not null; scope = scope._parent)
        {
            if (scope._declared.Contains(name))
            {
                return true;
            }
        }

        return false;
    }
}
