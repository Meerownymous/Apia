using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Summaries that a function makes of a user, or none if the user is missing.</summary>
public sealed class SummariesOfUser(IRecall recall, Guid userId, Func<User, IAsyncEnumerable<UserPostSummary>> userAsSummaries)
    : IAsyncEnumerable<UserPostSummary>
{
    public async IAsyncEnumerator<UserPostSummary> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        await foreach (var summary in
            await recall.Entities<User>()
                .Entity(userId)
                .Match(userAsSummaries, _ => AsyncEnumerable.Empty<UserPostSummary>())
        )
            yield return summary;
    }
}
