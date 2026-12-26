using Apia.Sources;
using OneOf;

namespace Apia.Identity;

/// <summary>Identities that remember their first answer for each entity.</summary>
public sealed class RememberingIdentities(IIdentities inner) : IIdentities
{
    private readonly StickyObjectSource answers = new();

    public OneOf<EntityId<T>, None> Identity<T>() => answers.Object(inner, static identities => identities.Identity<T>());
}
