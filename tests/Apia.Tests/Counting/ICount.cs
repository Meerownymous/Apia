namespace Apia.Tests.Counting;

/// <summary>Number that comes from counting, for example the number of commits.</summary>
public interface ICount
{
    /// <summary>Number, counted again each time.</summary>
    Task<long> Number();
}
