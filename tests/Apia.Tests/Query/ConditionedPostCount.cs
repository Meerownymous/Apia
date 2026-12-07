using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostCount"/>, counting the author's posts by a condition every backend evaluates, through its recall alone.</summary>
public sealed class ConditionedPostCount() : PostCount.WarpEnvelope(
    async (authorId, recall) =>
        await recall.Vault<Post>()
            .Matching(post => post.AuthorId == authorId)
            .CountAsync()
);
