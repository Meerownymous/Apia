using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace Apia.Identity;

/// <summary>
/// The identity a memory uses for entities of type T. A type without a given identity and an entity whose id is
/// all zeroes throw InvalidOperationException naming the type; give every stored type an identity and every
/// entity an id of its own.
/// </summary>
public sealed class GivenIdentity<T>(IIdentities identities) : IIdentity<T>
{
    /// <summary>Each id expression compiled once, kept as long as the expression itself.</summary>
    private static readonly ConditionalWeakTable<Expression<Func<T, Guid>>, Func<T, Guid>> Compiled = new();

    public Guid Of(T entity)
        => identities.Identity<T>().Match(
            stated => Identified(Compiled.GetValue(stated, static id => id.Compile())(entity)),
            _ => throw new InvalidOperationException(
                $"No identity was given for {typeof(T).Name}. Add one to the identities the memory was composed from.")
        );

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
