namespace Neemle.LinqLite.Emit;

/// <summary>
/// Hands out the identifiers of one emitted query: <c>prefix + hint + counter</c>, one counter per query, never a name that is reserved by the host or already taken. Names the front has baked into text (the slots) are claimed as they
/// are, and a clash is refused rather than renamed.
/// </summary>
public sealed class NameAllocator
{
    private readonly string prefix;
    private readonly HashSet<string> taken;
    private int counter;

    public NameAllocator(string prefix, IEnumerable<string> reserved)
    {
        this.prefix = prefix;
        taken = new HashSet<string>(reserved, StringComparer.Ordinal);
    }

    /// <summary>A new unique name for a handle; the hint is reduced to letters and digits.</summary>
    public string New(string hint)
    {
        var clean = new string(hint.Where(char.IsAsciiLetterOrDigit).ToArray());
        while (true)
        {
            var name = prefix + clean + counter++;
            if (taken.Add(name)) return name;
        }
    }

    /// <summary>Takes exactly this name, or throws <see cref="NameClashException"/> when the host or an earlier claim has it.</summary>
    public string Claim(string name)
    {
        if (!taken.Add(name)) throw new NameClashException(name);
        return name;
    }
}

/// <summary>A name the emitter has to use as it is is already taken; the emitter reports it as OutOfScope.</summary>
public sealed class NameClashException(string name) : Exception($"the name {name} is already in use")
{
    public string Name { get; } = name;
}
