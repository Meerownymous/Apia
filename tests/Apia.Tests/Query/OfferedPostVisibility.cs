using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="PostVisibility"/>: whether the post satisfies the condition this warp is offered.</summary>
public sealed class OfferedPostVisibility : IProjectionWarp<PostVisibility, bool>
{
    public IEnumerable<Type> ReadTypes() => [];

    public Task<bool> Result(PostVisibility query, IRecall recall, IConditions conditions)
        => Task.FromResult(conditions.Condition<Post>().Statement().Compile()(query.Post));
}
