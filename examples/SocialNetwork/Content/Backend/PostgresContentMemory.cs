using Apia.Memory;
using SocialNetwork.Backend;
using SocialNetwork.Content.UseCases.Comments;
using SocialNetwork.Content.UseCases.Likes;
using SocialNetwork.Content.UseCases.Posts;

namespace SocialNetwork.Content.Backend;

/// <summary>The posts with their comments and likes, kept in a Postgres schema.</summary>
public sealed class PostgresContentMemory(string connection, string schema) : MemoryEnvelope(
    new IndexedPostgresMemory(
        connection,
        schema,
        new ContentBlueprint(),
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
