namespace Apia.Query;

/// <summary>The terms of a count, which know the kind of entity they count.</summary>
public interface ICountTerms
{
    /// <summary>The number of entities, taken from the given counts.</summary>
    Task<int> Number(IEntityCounts counts);
}
