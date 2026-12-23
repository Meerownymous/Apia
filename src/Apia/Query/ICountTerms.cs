namespace Apia.Query;

/// <summary>The terms of a count, which know the entity they count.</summary>
public interface ICountTerms
{
    /// <summary>The number of the entities, as the given counts have it.</summary>
    Task<int> Number(IEntityCounts counts);
}
