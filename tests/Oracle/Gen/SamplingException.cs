namespace LinqLite.Oracle;

public sealed class SamplingException : InvalidOperationException
{
    public SamplingException(string message)
        : base(message)
    {
    }
}
