using OneOf;

namespace Apia.Identity;

/// <summary>The given identities as one, the later one holding for an entity two of them identify.</summary>
public sealed class JoinedIdentities(params IIdentities[] given) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>()
    {
        // The latest part knowing the entity answers, allocating nothing.
        OneOf<EntityId<T>, None> answer = new None(typeof(T));
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Identity<T>();
        return answer;
    }
}
