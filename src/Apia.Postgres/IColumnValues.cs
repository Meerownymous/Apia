using Marten.Linq.Members;

namespace Apia.Postgres;

/// <summary>Values that entities have for a column.</summary>
public interface IColumnValues
{
    /// <summary>One value for each entity, in the same order.</summary>
    // If an entity has no value, its entry stays empty.
    Array Values(DuplicatedField column, object[] entities);
}
