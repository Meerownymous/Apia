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

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
        var tag = NewTag(wish);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(
                !string.IsNullOrWhiteSpace(wish.Label),
                () => new Unacceptable("A tag needs a label.")
            )
            .Then(async () =>
            {
                await branch.Save(tag);
                return await branch.Commit() is { Value: Stale stale } ? stale : tag;
            });
    })
{
    /// <summary>A person's wish to label one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);

    /// <summary>The tag the wish asks for.</summary>
    private static Tag NewTag(Wish wish) =>
        new(
            new TagIdentityFromPostAndLabel()
                .Of(wish),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>The id of a tag derived from its post and label: the same label on the same post has one id.</summary>
    private sealed class TagIdentityFromPostAndLabel() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new Guid(
                MD5.HashData(
                    Encoding.UTF8.GetBytes($"{wish.PostId:N}/{wish.Label}")
                )
            )
        )
    );
}
