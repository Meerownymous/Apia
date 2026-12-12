using Apia.Memory.Scope;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>Posts, comments and likes unrestricted, every other entity read only.</summary>
public sealed class DiscussionScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Post), typeof(Comment), typeof(Like))
);
