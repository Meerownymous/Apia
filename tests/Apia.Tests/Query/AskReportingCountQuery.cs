using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts of an author, reported to a function once counted.</summary>
public sealed class AskReportingCountQuery(Guid authorId, List<int> askings, Func<int, Task> reported)
    : ProjectionQueryEnvelope<int>(async recall =>
    {
        var count = await recall.Entities<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId);
        askings.Add(askings.Count + 1);
        await reported(askings.Count);
        return count;
    });
