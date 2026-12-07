using Apia;
using Apia.Composition;
using Apia.Identity;
using OneOf;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities : IIdentities
{
    private readonly IIdentities identities =
        new EmptyIdentities()
            .With(new TimelineId())
            .With(new PostId())
            .With(new TagId());

    public OneOf<IIdentity<T>, None> Identity<T>() => identities.Identity<T>();

    public void NoteIdMembers(IIdMembers members) => identities.NoteIdMembers(members);
}
