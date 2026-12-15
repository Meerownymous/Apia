namespace Apia.Identity;

/// <summary>
/// The identity of an entity among the given identities, which throws InvalidOperationException where none is known
/// or an id is all zeroes.
/// </summary>
public sealed class IdVerifyingIdentity<T>(IIdentities identities)
    : IdentityEnvelope<T>(() =>
        VerifyingIdentity(
            new KnownIdentity<T>(identities)
        )
    )
{
    /// <summary>The identity that gives the id, checking it for each entity.</summary>
    private static IIdentity<T> VerifyingIdentity(IIdentity<T> identity) =>
        new AsIdentity<T>(entity =>
            Identified(
                identity.Of(entity)
            )
        );

    /// <summary>The id, where it identifies the entity it came from.</summary>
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
