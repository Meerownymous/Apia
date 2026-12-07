using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// Those of the given identities that were given as a member, which a document store mapped from them agrees
/// with; asking for a hand-written one throws InvalidOperationException naming the type.
/// </summary>
public sealed class IdentitiesByMember(IIdentities inner) : IIdentities
{
    private readonly ISet<Type> membered = MemberedTypes(inner);

    public OneOf<IIdentity<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match<OneOf<IIdentity<T>, None>>(
                identity => membered.Contains(typeof(T))
                    ? OneOf<IIdentity<T>, None>.FromT0(identity)
                    : throw new InvalidOperationException(
                        $"The identity of {typeof(T).Name} is hand-written, so it names no member Marten could keep "
                        + $"the id in. Give it as With<{typeof(T).Name}>(entity => entity.Member), or compose "
                        + "PostgresMemory with a Marten document store of your own."
                    ),
                none => none
            );

    public void NoteIdMembers(IIdMembers members) => inner.NoteIdMembers(members);

    private static ISet<Type> MemberedTypes(IIdentities identities)
    {
        var types = new HashSet<Type>();
        identities.NoteIdMembers(
            new IdMembersNotingTypes(types)
        );
        return types;
    }

    /// <summary>Id members that gather into the given set every entity type one is noted for.</summary>
    private sealed class IdMembersNotingTypes(ISet<Type> types) : IIdMembers
    {
        public void Note<T>(Expression<Func<T, Guid>> member) => types.Add(typeof(T));
    }
}
