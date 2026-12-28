namespace Apia.Identity;

/// <summary>Identity that throws InvalidOperationException if it is unknown or gives an id of all zeroes.</summary>
public sealed class IdVerifyingIdentity<T>(IIdentities identities)
    : IdentityEnvelope<T>(() =>
        Verified(new KnownIdentity<T>(identities))
    )
{
    private static IIdentity<T> Verified(IIdentity<T> identity) =>
        new AsIdentity<T>(entity =>
            NonEmptyOrThrow(
                identity.Of(entity)
            )
        );

    private static Guid NonEmptyOrThrow(Guid id) =>
        id == Guid.Empty
            ? throw new InvalidOperationException(
                $"The id of this {typeof(T).Name} is all zeroes, which identifies nothing. Give the entity "
                + "an id of its own before saving it: Marten stores a document whose id is empty under a "
                + "fresh id of its making, so an entity saved under an empty one would be read back in RAM "
                + "and from a file and be absent from Postgres."
            )
            : id;
}
