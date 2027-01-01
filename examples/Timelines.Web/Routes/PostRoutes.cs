using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases;
using Timelines.UseCases.Images;
using Timelines.UseCases.Images.ByPost;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.TaggedByOwner;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines.Reposting;
using Timelines.UseCases.Videos.ByPost;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>Web addresses for a visitor's posts in all their timelines.</summary>
public sealed class PostRoutes(IMemory memory, Func<DateTime> now)
    : RoutesEnvelope(application =>
        MapRoutes(
            application.MapGroup("/people/{person}/posts"),
            memory,
            now
        )
    )
{
    private static void MapRoutes(RouteGroupBuilder posts, IMemory memory, Func<DateTime> now)
    {
        posts.MapGet("", (string person, string label) => Tagged(memory, person, label));
        posts.MapPost("/{postId:guid}/tags", (string person, Guid postId, NewTag tag) => AddTag(memory, person, postId, tag));
        posts.MapGet("/{postId:guid}/image", (string person, Guid postId) => ImageShown(memory, person, postId));
        posts.MapGet("/{postId:guid}/video", (string person, Guid postId) => VideoShown(memory, person, postId));
        posts.MapPost("/{postId:guid}/reposts", (string person, Guid postId, NewRepost repost) => Repost(memory, now, person, postId, repost));
        posts.MapDelete("/{postId:guid}", (string person, Guid postId) => DeletePost(memory, person, postId));
    }

    private static Task<IReadOnlyList<TaggedPostsByOwner.LabelledPost>> Tagged(IMemory memory, string person, string label) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TaggedPostsByOwner(owned.Recall())
        ).Run(
            new(
                Id(person),
                label
            )
        );

    private static Task<IResult> AddTag(IMemory memory, string person, Guid postId, NewTag tag) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostTagging(owned.Memorizing())
        ).Run(
            new(
                Id(person),
                postId,
                tag.Label
            )
        ).Match(
            _ => Results.NoContent(),
            _ => Results.NotFound(),
            unacceptable => Results.BadRequest(unacceptable.Content()),
            conflict => Results.Conflict(conflict.Content())
        );

    private static Task<IResult> ImageShown(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new ImageByPost(owned.Recall())
        ).Run(
            new(
                Id(person),
                postId
            )
        ).Match(
            image => StreamWithRanges(image, image.Details().MediaType),
            _ => Task.FromResult<IResult>(Results.NotFound())
        ).Unwrap();

    private static Task<IResult> VideoShown(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new VideoByPost(owned.Recall())
        ).Run(
            new(
                Id(person),
                postId
            )
        ).Match(
            video => StreamWithRanges(video, video.Details().MediaType),
            _ => Task.FromResult<IResult>(Results.NotFound())
        ).Unwrap();

    private static Task<IResult> Repost(IMemory memory, Func<DateTime> now, string person, Guid postId, NewRepost repost) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineReposting(owned.Memorizing(), now)
        ).Run(
            new(
                Id(person),
                repost.TimelineId,
                postId,
                repost.Caption
            )
        ).Match(
            _ => Results.NoContent(),
            _ => Results.NotFound(),
            _ => Results.NotFound(),
            unacceptable => Results.BadRequest(unacceptable.Content()),
            conflict => Results.Conflict(conflict.Content())
        );

    private static Task<IResult> DeletePost(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostDeletion(owned.Memorizing())
        ).Run(
            new(
                Id(person),
                postId
            )
        ).Match(
            _ => Results.NoContent(),
            _ => Results.NotFound(),
            conflict => Results.Conflict(conflict.Content())
        );

    private static Guid Id(string person) =>
        new VisitorIdentity()
            .Of(new Visitor(person));

    private static async Task<IResult> StreamWithRanges<TDetails>(IBlob<TDetails> blob, string mediaType) =>
        Results.Stream(
            await blob.RawData(),
            mediaType,
            enableRangeProcessing: true
        );

    private sealed record NewTag(string Label);

    /// <summary>Timeline for the new post, and its caption there.</summary>
    private sealed record NewRepost(Guid TimelineId, string Caption);
}
