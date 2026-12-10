using System.Collections.Concurrent;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities, answering for each entity again what they answered first.</summary>
public sealed class RememberingIdentities(IIdentities inner) : IIdentities
{
    private readonly ConcurrentDictionary<Type, object> answers = new();

    public OneOf<EntityId<T>, None> Identity<T>() =>
        (OneOf<EntityId<T>, None>)answers.GetOrAdd(typeof(T), static (_, identities) => identities.Identity<T>(), inner);
}
