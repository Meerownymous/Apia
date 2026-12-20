namespace Apia.Tests.Counting;

/// <summary>A number of things that happened.</summary>
public interface ICount
{
    /// <summary>The number, counted anew each time it is asked for.</summary>
    Task<long> Number();
}
