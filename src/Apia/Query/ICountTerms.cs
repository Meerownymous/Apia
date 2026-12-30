namespace Apia.Query;

/// <summary>Terms of a count that know which entity to count.</summary>
public interface ICountTerms
{
    /// <summary>Number of entities, taken from the counts.</summary>
    Task<int> Number(IEntityCounts counts);
}
