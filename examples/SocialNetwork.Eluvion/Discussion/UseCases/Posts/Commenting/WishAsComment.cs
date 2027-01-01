using Eluvion.Craft;
using SocialNetwork.Discussion.UseCases.Comments;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;

/// <summary>Comment with a new id, written now.</summary>
public sealed class WishAsComment(Func<DateTime> now) : CraftEnvelope<PostCommenting.Wish, Comment>(wish =>
    new Comment(Guid.NewGuid(), wish.PostId, wish.AuthorId, wish.Text, now())
);
