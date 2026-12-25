using OneOf;

namespace Apia.Identity;

/// <summary>The identities of entities.</summary>
public interface IIdentities
{
    /// <summary>The id of an entity, or <see cref="None"/> if no identity is known for it.</summary>
    // The answer for an entity never changes.
    OneOf<EntityId<T>, None> Identity<T>();
}
