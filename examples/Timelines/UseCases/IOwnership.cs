namespace Timelines.UseCases;

/// <summary>What one person owns of one kind of entity.</summary>
public interface IOwnership
{
    /// <summary>
    /// Whether the entity of that id is the person's, read by id, so the commit of a branch protects the answer.
    /// </summary>
    Task<bool> Includes(Guid id);
}
