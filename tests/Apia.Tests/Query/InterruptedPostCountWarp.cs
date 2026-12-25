using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="PostCountQuery"/> that does something else after each count.</summary>
// It counts no posts for an author of all zeroes, and asks for no scope then.
public sealed class InterruptedPostCountWarp(IMemory memory, Func<Task> interruption)
    : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
        async (terms, recall, scopes) =>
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
