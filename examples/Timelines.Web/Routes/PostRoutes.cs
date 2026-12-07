using Apia;
using Apia.Identity;
using Apia.Memory;
using Timelines.Query;
using Timelines.UseCases;
using Timelines.UseCases.DeletingPost;
using Timelines.UseCases.FindingTagged;
using Timelines.UseCases.TaggingPost;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's posts across all timelines: find them by label, label one and forget one.</summary>
public sealed class PostRoutes(IMemory memory) : IRoutes
{
    private readonly IIdentity<Visitor> owner = new OwnerIdOfVisitor();

    public void Map(IEndpointRouteBuilder application)
    {
        var posts = application.MapGroup("/people/{person}/posts");
        posts.MapGet("", Tagged);
        posts.MapPost("/{postId:guid}/tags", Labelled);
        posts.MapDelete("/{postId:guid}", Forgotten);
    }

    private Task<IReadOnlyList<ListedPost>> Tagged(string person, string label) =>
        new TaggedFinding(memory.Recall()).Run(new FindTagged(Id(person), label));

    private Task<IResult> Labelled(string person, Guid postId, NewTag tag) =>
        new PostTagging(memory.Branches())
            .Run(new TagPost(Id(person), postId, tag.Label))
            .Match(
                labelled => Results.Ok(labelled),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private Task<IResult> Forgotten(string person, Guid postId) =>
        new PostDeletion(memory.Branches())
            .Run(new DeletePost(Id(person), postId))
            .Match(
                _ => Results.NoContent(),
                _ => Results.NotFound(),
                _ => Results.Conflict()
            );

    private Guid Id(string person) => owner.Of(new Visitor(person));

    /// <summary>What a visitor sends to label a post.</summary>
    private sealed record NewTag(string Label);
}
