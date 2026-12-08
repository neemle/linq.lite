using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private CsStatement LowerDeclare(Declare declare)
    {
        var initializer = declare.Initializer == null ? null : Lower(declare.Initializer);
        return Cs.Local(Type(declare.Local.Type), NameOf(declare.Local), initializer);
    }

    /// <summary>Gives a local its name at the one place it is declared; a second declaration of the same handle is refused.</summary>
    private string NameOf(LocalVar local)
    {
        if (localNames.ContainsKey(local.Id)) throw new InvalidOperationException($"the local {local.Hint}#{local.Id} is declared twice");
        return localNames[local.Id] = names.New(local.Hint);
    }
}
