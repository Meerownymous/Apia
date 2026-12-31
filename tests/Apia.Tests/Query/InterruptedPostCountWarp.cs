using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that does something else after each count.</summary>
// For an author id of all zeroes, it counts no posts and asks for no scope.
public sealed class InterruptedPostCountWarp(IMemory memory, Func<Task> interruption)
    : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
#pragma warning disable APIA7003_WarpRecall // it hands its recall on to another warp
        async (terms, recall, scopes) =>
#pragma warning restore APIA7003_WarpRecall
        {
            var count = 0;
            if (terms.AuthorId != Guid.Empty)
            {
                count = await new MemoryWideCountWarp(memory)
                    .Result(terms, recall, scopes);
                await interruption();
            }
            return count;
        }
    );
