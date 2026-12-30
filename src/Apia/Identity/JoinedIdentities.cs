using OneOf;

namespace Apia.Identity;

/// <summary>Several identities as one.</summary>
// The last one that knows an entity provides its id.
public sealed class JoinedIdentities(params IIdentities[] given) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>()
    {
        OneOf<EntityId<T>, None> answer = new None(typeof(T));
        for (var index = given.Length - 1; index >= 0 && answer.Match(static _ => false, static none => true); index--)
            answer = given[index].Identity<T>();
        return answer;
    }
}
