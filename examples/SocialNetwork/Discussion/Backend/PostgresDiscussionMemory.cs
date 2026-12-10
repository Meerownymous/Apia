using Apia.Memory;
using SocialNetwork.Backend;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion.Backend;

/// <summary>The posts with their comments and likes, kept in a Postgres schema.</summary>
public sealed class PostgresDiscussionMemory(string connection, string schema) : MemoryEnvelope(
    new MappedPostgresMemory(
        connection,
        schema,
        new DiscussionBlueprint(),
        options =>
        {
            options.Schema.For<Post>()
                .Identity(post => post.PostId)
                .Index(post => post.AuthorId);
            options.Schema.For<Comment>()
                .Identity(comment => comment.CommentId)
                .Index(comment => comment.PostId);
            options.Schema.For<Like>()
                .Identity(like => like.LikeId)
                .Index(like => like.PostId);
        }
    )
);
