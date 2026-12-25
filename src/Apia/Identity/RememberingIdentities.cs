using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities, which remember their first answer for each entity.</summary>
public sealed class RememberingIdentities(IIdentities inner) : IIdentities
{
    private readonly KeptKindValues answers = new();

    public OneOf<EntityId<T>, None> Identity<T>() => answers.Value(inner, static identities => identities.Identity<T>());
}
