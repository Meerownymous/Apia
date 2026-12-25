using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>Identities that note every kind of entity they are asked for.</summary>
public sealed class RequestNotingIdentities(IIdentities inner, List<Type> asked) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>()
    {
        asked.Add(typeof(T));
        return inner.Identity<T>();
    }
}
