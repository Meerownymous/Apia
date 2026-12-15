using OneOf;

namespace Apia.Identity;

/// <summary>The identities of entities.</summary>
public interface IIdentities
{
    /// <summary>The id of an entity, or <see cref="None"/> where none is known; the answer stays the same.</summary>
    OneOf<EntityId<T>, None> Identity<T>();
}
