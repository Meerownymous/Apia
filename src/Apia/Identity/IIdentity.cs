namespace Apia.Identity;

/// <summary>The id an entity of type T is stored under; implement it by returning the entity's own id.</summary>
/// <remarks>
/// Derive the id from the natural key where one fact must exist once, such as a like from the user and the
/// post, a follow from the two profiles, or a username from its text. Saving it twice is one entity, and racing
/// commits meet on one id, so a branch that read that id first commits once and the other answers Stale, with
/// no lock held in between. The id of an entity stays the same for its life and is never all zeroes.
/// </remarks>
public interface IIdentity<T>
{
    /// <summary>The id of the given entity; the same entity gives the same id on every call.</summary>
    Guid Of(T entity);
}
