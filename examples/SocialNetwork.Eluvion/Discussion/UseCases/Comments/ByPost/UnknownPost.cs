using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Comments.ByPost;

/// <summary>NoSuch if the recall has no post with the id in the wish.</summary>
public sealed class UnknownPost(IRecall recall)
    : CraftEnvelope<CommentsByPost.Wish, IOptional<OneOf<IReadOnlyList<CommentsByPost.WrittenComment>, NoSuch<Guid>>>>(
        new ConditionalCraft<CommentsByPost.Wish, OneOf<IReadOnlyList<CommentsByPost.WrittenComment>, NoSuch<Guid>>>(
            wish =>
                recall.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
