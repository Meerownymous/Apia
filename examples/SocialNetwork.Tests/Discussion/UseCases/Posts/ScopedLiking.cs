using Apia.Memory;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Liking;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

/// <summary>The use case of liking a post, run with the scopes of the member who wishes it.</summary>
public sealed class ScopedLiking(IRecall recall, IMemorizing memorizing)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<Like, NoSuchPost, AlreadyLiked>>(
        new AsMemory(recall, memorizing)
            .ScopedUseCase(
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            )
    );
