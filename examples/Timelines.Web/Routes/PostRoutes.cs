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
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines.Reposting;
using Timelines.UseCases.Videos.ByPost;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's posts across all timelines: find them by label, label one, see the image or the video of one, post one again into another timeline and forget one.</summary>
public sealed class PostRoutes(IMemory memory, Func<DateTime> now)
    : RoutesEnvelope(application =>
        Mapped(
            application.MapGroup("/people/{person}/posts"),
            memory,
            now
        )
    )
{
    /// <summary>Maps each route of the group onto its handler, every handler handed the memory.</summary>
    private static void Mapped(RouteGroupBuilder posts, IMemory memory, Func<DateTime> now)
    {
        posts.MapGet("", (string person, string label) => Tagged(memory, person, label));
        posts.MapPost("/{postId:guid}/tags", (string person, Guid postId, NewTag tag) => Labelled(memory, person, postId, tag));
        posts.MapGet("/{postId:guid}/image", (string person, Guid postId) => ImageShown(memory, person, postId));
        posts.MapGet("/{postId:guid}/video", (string person, Guid postId) => VideoShown(memory, person, postId));
        posts.MapPost("/{postId:guid}/reposts", (string person, Guid postId, NewRepost repost) => Reposted(memory, now, person, postId, repost));
        posts.MapDelete("/{postId:guid}", (string person, Guid postId) => Forgotten(memory, person, postId));
    }

    private static Task<IReadOnlyList<PostAndLabels>> Tagged(IMemory memory, string person, string label) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostsByOwnerAndTag(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    label
                )
            );

    private static Task<IResult> Labelled(IMemory memory, string person, Guid postId, NewTag tag) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostTagging(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    postId,
                    tag.Label
                )
            )
            .Match(
                labelled => Results.Ok(labelled),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    /// <summary>The picture of the post's image, streamed out of the memory in its own media type.</summary>
    private static Task<IResult> ImageShown(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new ImageByPost(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                image => Results.Stream(
                    body => Copy(image, body),
                    image.Details().MediaType
                ),
                _ => Results.NotFound()
            );

    /// <summary>The footage of the post's video, streamed out of the memory in its own media type.</summary>
    private static Task<IResult> VideoShown(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new VideoByPost(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                video => Results.Stream(
                    body => Copy(video, body),
                    video.Details().MediaType
                ),
                _ => Results.NotFound()
            );

    /// <summary>The post that shows what the given post shows, in the timeline the request names.</summary>
    private static async Task<IResult> Reposted(IMemory memory, Func<DateTime> now, string person, Guid postId, NewRepost repost) =>
        (
            await memory.OwnedUseCase(
                wish => wish.OwnerId,
                owned => new TimelineReposting(owned.Branches(), now)
            )
                .Run(
                    new(
                        Id(person),
                        repost.TimelineId,
                        postId,
                        repost.Caption
                    )
                )
        )
            .Match(
                posted => Results.Ok(posted),
                _ => Results.NotFound(),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private static Task<IResult> Forgotten(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostDeletion(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                _ => Results.NoContent(),
                _ => Results.NotFound(),
                _ => Results.Conflict()
            );

    private static Guid Id(string person) =>
        new VisitorIdentity()
            .Of(
                new Visitor(person)
            );

    /// <summary>Copies the raw data of the blob into the body of the response.</summary>
    private static async Task Copy<TDetails>(IBlob<TDetails> blob, Stream body)
    {
        await using var raw = await blob.Stream();
        await raw.CopyToAsync(body);
    }

    /// <summary>The label to put on a post.</summary>
    private sealed record NewTag(string Label);

    /// <summary>The timeline to show a post in, and the caption it gets there.</summary>
    private sealed record NewRepost(Guid TimelineId, string Caption);
}
