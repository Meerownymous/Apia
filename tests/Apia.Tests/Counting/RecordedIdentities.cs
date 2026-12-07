using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>The given identities, each recording every id it resolves.</summary>
public sealed class RecordedIdentities(IIdentities inner, List<Guid> resolved) : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match<OneOf<IIdentity<T>, None>>(
                identity => new RecordedIdentity<T>(identity, resolved),
                missing => missing
            );

    public void NoteIdMembers(IIdMembers members) => inner.NoteIdMembers(members);
}
