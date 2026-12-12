using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// How many posts one author has written; each ask is noted in the given list and handed to the given function, which
/// runs once the count is known.
/// </summary>
public sealed class AskReportingPostCountQuery(Guid authorId, List<int> askings, Func<int, Task> reported)
    : ProjectionQueryEnvelope<int>(async recall =>
    {
        var count = await recall.All<Post>()
            .CountAsync(post => post.AuthorId == authorId);
        askings.Add(askings.Count + 1);
        await reported(askings.Count);
        return count;
    });
