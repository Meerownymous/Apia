using Marten.Linq.Members;

namespace Apia.Postgres;

/// <summary>Values that a column takes from entities.</summary>
public interface IColumnValues
{
    /// <summary>One value for each entity, in the same order.</summary>
    // An entity without a value leaves its entry empty.
    Array Values(DuplicatedField column, object[] entities);
}
