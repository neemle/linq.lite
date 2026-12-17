using System;

namespace Neemle.LinqLite.Tools;

internal sealed class ToolFailure(string message) : Exception(message);
