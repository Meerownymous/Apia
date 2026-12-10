using Apia.Memory.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory;
using Apia;
using OneOf;
using Timelines.UseCases.Photos.ByPost;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's posts across all timelines: find them by label, label one, see the picture of one and forget one.</summary>
public sealed class PostRoutes(IMemory memory)
    : RoutesEnvelope(application =>
        Mapped(
            application.MapGroup("/people/{person}/posts"),
            memory
        )
    )
{
    /// <summary>Maps each route of the group onto its handler, every handler handed the memory.</summary>
    private static void Mapped(RouteGroupBuilder posts, IMemory memory)
    {
        posts.MapGet("", (string person, string label) => Tagged(memory, person, label));
        posts.MapPost("/{postId:guid}/tags", (string person, Guid postId, NewTag tag) => Labelled(memory, person, postId, tag));
        posts.MapGet("/{postId:guid}/photo", (string person, Guid postId) => Pictured(memory, person, postId));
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

    /// <summary>The picture of the post's photo, streamed out of the memory in its own media type.</summary>
    private static Task<IResult> Pictured(IMemory memory, string person, Guid postId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PhotoByPost(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                photo => Results.Stream(
                    body => Copy(photo, body),
                    photo.Details().MediaType
                ),
                _ => Results.NotFound()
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

    /// <summary>Copies the picture of the photo into the body of the response.</summary>
    private static async Task Copy(IBlob<Photo> photo, Stream body)
    {
        await using var picture = await photo.Stream();
        await picture.CopyToAsync(body);
    }

    /// <summary>The label to put on a post.</summary>
    private sealed record NewTag(string Label);
}
