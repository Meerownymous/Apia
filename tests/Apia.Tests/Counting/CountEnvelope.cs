namespace Apia.Tests.Counting;

/// <summary>Count made of a function.</summary>
public abstract class CountEnvelope(Func<Task<long>> number) : ICount
{
    public Task<long> Number() => number();
}
