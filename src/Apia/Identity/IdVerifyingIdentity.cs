namespace Apia.Identity;

/// <summary>
/// The identity of an entity, which throws InvalidOperationException if it is unknown or gives an id of all zeroes.
/// </summary>
public sealed class IdVerifyingIdentity<T>(IIdentities identities)
    : IdentityEnvelope<T>(() =>
        VerifyingIdentity(
            new KnownIdentity<T>(identities)
        )
    )
{
    /// <summary>The given identity, which checks each id it gives.</summary>
    private static IIdentity<T> VerifyingIdentity(IIdentity<T> identity) =>
        new AsIdentity<T>(entity =>
            Identified(
                identity.Of(entity)
            )
        );

    /// <summary>The id, refused if it is all zeroes.</summary>
    private static Guid Identified(Guid id) =>
        id == Guid.Empty
            ? throw new InvalidOperationException(
                $"The id of this {typeof(T).Name} is all zeroes, which identifies nothing. Give the entity "
                + "an id of its own before saving it: Marten stores a document whose id is empty under a "
                + "fresh id of its making, so an entity saved under an empty one would be read back in RAM "
                + "and from a file and be absent from Postgres."
            )
            : id;
}
