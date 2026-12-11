using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>
/// Fluent composition of <see cref="IIdentities"/>:
/// <c>new EmptyIdentities().With&lt;Post&gt;(post => post.PostId).With(new LikeIdentity())</c>.
/// </summary>
public static class IdentitySmarts
{
    /// <summary>These identities, extended by the identity of one more entity.</summary>
    public static IIdentities With<T>(this IIdentities identities, IIdentity<T> identity) =>
        new IdentitiesWith<T>(identities, identity);

    /// <summary>These identities, extended by one more entity, whose id the given member holds.</summary>
    public static IIdentities With<T>(this IIdentities identities, Expression<Func<T, Guid>> member) =>
        new JoinedIdentities(
            identities,
            new EntityIdentities<T>(member)
        );

    /// <summary>The id of an entity; InvalidOperationException naming the entity where these identities know none.</summary>
    public static EntityId<T> KnownIdentity<T>(this IIdentities identities) =>
        identities.Identity<T>()
            .Match(
                id => id,
                _ => throw new InvalidOperationException(
                    $"No identity was given for {typeof(T).Name}. Compose the memory with an EntityBlueprint<{typeof(T).Name}>."
                )
            );
}
