using System.Runtime.CompilerServices;

namespace Apia.Identity;

/// <summary>
/// The identity a memory uses for entities of type T. A type without a given identity and an entity whose id is
/// all zeroes throw InvalidOperationException naming the type; give every stored type an identity and every
/// entity an id of its own.
/// </summary>
public sealed class GivenIdentity<T>(IIdentities identities) : IdentityEnvelope<T>(entity =>
    Identified(
        Compiled.GetValue(identities, static known => Read(known))(entity)
    )
)
{
    /// <summary>The id of type T as the identities state it, compiled once and kept as long as they live.</summary>
    private static readonly ConditionalWeakTable<IIdentities, Func<T, Guid>> Compiled = new();

    /// <summary>The id of type T as those identities state it, ready to be read from an entity.</summary>
    private static Func<T, Guid> Read(IIdentities identities) =>
        identities.Identity<T>()
            .Match(
                stated => stated.Compile(),
                _ => throw new InvalidOperationException(
                    $"No identity was given for {typeof(T).Name}. Add one to the identities the memory was composed from."
                )
            );

    /// <summary>That id, where it identifies the entity it came from.</summary>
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
