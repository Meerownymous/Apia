using Apia.Query;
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

namespace Timelines.UseCases.Tags.SharedQueries;

/// <summary>Every tag on any of the posts.</summary>
public sealed class TagsOfPostsQuery(IReadOnlyCollection<Guid> postIds) : AggregateQueryEnvelope<Tag>(
    recall =>
        recall.Vault<Tag>()
            .Matching(tag => postIds.Contains(tag.PostId))
);
