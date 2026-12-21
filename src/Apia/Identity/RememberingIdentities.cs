using Apia.Kinds;
using OneOf;

namespace Apia.Identity;

/// <summary>The given identities, answering for each entity again what they answered first.</summary>
public sealed class RememberingIdentities(IIdentities inner) : IIdentities
{
    private readonly KeptKindValues answers = new();

    public OneOf<EntityId<T>, None> Identity<T>() => answers.Value(inner, static identities => identities.Identity<T>());
}
