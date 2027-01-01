using Apia.Memory;
using Apia.Memory.Branch;
using OneOf;
using OneOf.Types;
using Replycate;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Liking;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

/// <summary>Use case that likes a post with the scopes of the member who makes the wish.</summary>
public sealed class ScopedLiking(IRecall recall, IMemorizing memorizing)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<Success, NoSuchPost, AlreadyLiked, Conflict>>(
        new AsMemory(recall, memorizing)
            .ScopedUseCase(
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            )
    );
