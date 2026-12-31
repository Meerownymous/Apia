using System.Security.Cryptography;
using System.Text;
using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.Tagging;

/// <summary>Adds a label to a person's post.</summary>
// Adding the same label again changes nothing.
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<PostTagging.Tagged, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        var tag = NewTag(wish);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(
                !string.IsNullOrWhiteSpace(wish.Label),
                () => new Unacceptable("A tag needs a label.")
            ).Then(async () =>
            {
                await branch.Save(tag);
                return await branch.Commit() is { Value: Stale stale } ? stale : new Tagged(wish.PostId);
            });
    })
{
    /// <summary>Wish to label a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);

    /// <summary>Outcome: the post has the label.</summary>
    public readonly record struct Tagged(Guid PostId);

    private static Tag NewTag(Wish wish) =>
        new(
            new TagPairIdentity()
                .Of(wish),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>Identity that gives the same post and label the same id.</summary>
    private sealed class TagPairIdentity() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new Guid(
                MD5.HashData(
                    Encoding.UTF8.GetBytes($"{wish.PostId:N}/{wish.Label}")
                )
            )
        )
    );
}
