using System;
using System.Collections.Generic;

namespace LinqLite.Emit;

public sealed record FormSignature(
    IReadOnlyList<(string Name, Func<string, string, string, string> Type, bool Checked)> Arguments,
    IReadOnlyList<string> TypeParameters);
