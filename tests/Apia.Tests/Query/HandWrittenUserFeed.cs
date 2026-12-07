using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="UserFeed"/>, answered from the question alone.</summary>
public sealed class HandWrittenUserFeed : IAggregateWarp<UserFeed, UserPostSummary>
{
    public IEnumerable<Type> ReadTypes() => [typeof(User), typeof(Post), typeof(Comment)];

    public IAsyncEnumerable<UserPostSummary> Results(UserFeed query, IRecall recall, IConditions conditions)
        => Enumerable
            .Range(0, query.Limit)
            .Select(_ => new UserPostSummary(
                PostId: Guid.Empty,
                AuthorName: query.UserId.ToString(),
                Content: string.Empty,
                LikeCount: 0,
                CommentCount: 0,
                CreatedAt: DateTime.UnixEpoch
            ))
            .ToAsyncEnumerable();
}
