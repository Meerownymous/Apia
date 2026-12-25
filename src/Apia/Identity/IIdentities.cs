using OneOf;

namespace Apia.Identity;

/// <summary>Identities of entities.</summary>
public interface IIdentities
{
    /// <summary>Id of an entity, or <see cref="None"/> if unknown.</summary>
    OneOf<EntityId<T>, None> Identity<T>();
}
