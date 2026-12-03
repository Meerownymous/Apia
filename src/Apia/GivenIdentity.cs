namespace Apia;

/// <summary>
/// The identity given for entities of type T, refusing a type no identity was given for and an entity
/// whose id identifies nothing. An id of all zeroes is such an id — see
/// docs/adr/0013-an-id-of-all-zeroes-identifies-nothing.md — and it is refused here, where every
/// backend reads the id of what a branch staged, so that none of them stores one.
/// </summary>
public sealed class GivenIdentity<T>(IIdentities identities) : IIdentity<T> where T : notnull
{
    public Guid Of(T entity)
        => identities.Identity<T>().Match(
            identity => Identified(identity.Of(entity)),
            _ => throw new InvalidOperationException(
                $"No identity was given for {typeof(T).Name}. Add one to the identities the memory was composed from."));

    /// <summary>That id, where it identifies the entity it came from.</summary>
    private static Guid Identified(Guid id)
        => id == Guid.Empty
            ? throw new InvalidOperationException(
                $"The id of this {typeof(T).Name} is all zeroes, which identifies nothing. Give the entity "
                + "an id of its own before saving it: Marten stores a document whose id is empty under a "
                + "fresh id of its making, so an entity saved under an empty one would be read back in RAM "
                + "and from a file and be absent from Postgres.")
            : id;
}
