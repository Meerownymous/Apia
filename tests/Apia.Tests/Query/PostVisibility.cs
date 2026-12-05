using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Whether the given post is visible, answered from the question alone as visible; the post is readable for a warp.</summary>
public sealed record PostVisibility(Post Post) : IProjectionQuery<bool>
{
    public Task<bool> Result(IRecall recall) => Task.FromResult(true);
}
