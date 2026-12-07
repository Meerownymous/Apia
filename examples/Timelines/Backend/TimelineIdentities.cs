using Apia.Composition;
using Apia.Identity;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.Backend;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new TimelineIdentity())
        .With(new PostIdentity())
        .With(new TagIdentity())
);
