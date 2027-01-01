using Eluvion.Craft;
using System.Security.Cryptography;
using System.Text;
using Timelines.UseCases.Tags;

namespace Timelines.Eluvion.UseCases.Posts.Tagging;

/// <summary>Tag with the label in the wish, and an id made from its post and label.</summary>
public sealed class WishAsTag() : CraftEnvelope<PostTagging.Wish, Tag>(wish =>
    new Tag(
        StableTagId(wish),
        wish.PostId,
        wish.OwnerId,
        wish.Label
    )
)
{
    private static Guid StableTagId(PostTagging.Wish wish) =>
        new(
            MD5.HashData(Encoding.UTF8.GetBytes($"{wish.PostId:N}/{wish.Label}"))
        );
}
