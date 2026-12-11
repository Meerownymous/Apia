using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Discussion.Backend;

/// <summary>The posts with their comments and likes, kept in a Postgres schema.</summary>
public sealed class PostgresDiscussionMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new EmptyWarps(),
        [
            new MemberIndexingPolicy<Post>(post => post.AuthorId),
            new MemberIndexingPolicy<Comment>(comment => comment.PostId),
            new MemberIndexingPolicy<Like>(like => like.PostId)
        ],
        new DiscussionBlueprint()
    )
);
