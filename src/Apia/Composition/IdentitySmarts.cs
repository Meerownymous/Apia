using Apia.Identity;

namespace Apia.Composition;

/// <summary>
/// Fluent composition of <see cref="IIdentities"/>: <c>new EmptyIdentities().With(new UserId()).With(new
/// PostId())</c>.
/// </summary>
public static class IdentitySmarts
{
    /// <summary>
    /// These identities, extended by the identity of one more entity type; add one for every type the memory
    /// stores.
    /// </summary>
    public static IIdentities With<T>(this IIdentities identities, IIdentity<T> identity)
        => new IdentitiesWith<T>(identities, identity);
}
