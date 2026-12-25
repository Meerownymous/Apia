using Apia.Indexes;
using Apia.Memory.Blueprint;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Memory;

/// <summary>The blueprint of the social network, with its members, follows, posts, comments and likes.</summary>
public sealed class SocialNetworkBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Member>(member => member.MemberId),
    new EntityBlueprint<Follow>(
        follow => follow.FollowId,
        new EntityIndexes<Follow>(
            follow => follow.FollowedId,
            follow => new { follow.FollowerId, follow.FollowedId }
        )
    ),
    new EntityBlueprint<Post>(
        post => post.PostId,
        new EntityIndexes<Post>(post => post.AuthorId)
    ),
    new EntityBlueprint<Comment>(
        comment => comment.CommentId,
        new EntityIndexes<Comment>(comment => comment.PostId)
    ),
    new EntityBlueprint<Like>(
        like => like.LikeId,
        new EntityIndexes<Like>(like => like.PostId)
    )
);
