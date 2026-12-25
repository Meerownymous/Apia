namespace Apia.Tests.Counting;

/// <summary>Number that is counted, for example of commits.</summary>
public interface ICount
{
    /// <summary>Number, counted again each time.</summary>
    Task<long> Number();
}
