using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>
/// The given identities, each one recording into the given list every entity whose id it resolves. A
/// type no identity was given for stays without one, so what a memory refuses it still refuses.
/// </summary>
public sealed class RecordedIdentities(IIdentities inner, List<Guid> resolved) : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>()
        => inner.Identity<T>().Match<OneOf<IIdentity<T>, None>>(
            identity => new RecordedIdentity<T>(identity, resolved),
            missing => missing);
}
