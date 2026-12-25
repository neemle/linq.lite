namespace LinqLite.Emit;

// SPIKE: the body of a lambda that the loop computes itself. The body names its parameter by Parameter.
public sealed record InlinedLambda(string Parameter, string Body);
