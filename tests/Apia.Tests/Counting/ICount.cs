namespace Apia.Tests.Counting;

/// <summary>A number that a test counts, for example of commits.</summary>
public interface ICount
{
    /// <summary>The number, counted again each time.</summary>
    Task<long> Number();
}
