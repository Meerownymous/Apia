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

/// <summary>Labels a post of the person, where the same label on the same post is one tag.</summary>
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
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
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : tag;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to label one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);

    /// <summary>The tag the wish asks for.</summary>
    private static Tag NewTag(Wish wish) =>
        new(
            new TagPairIdentity()
                .Of(wish),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>The identity of a tag, one for each post and label.</summary>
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
