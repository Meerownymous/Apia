using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts one author has written.</summary>
public sealed class PostCountQuery(Guid authorId) : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.Vault<Post>()
            .All()
            .CountAsync(post => post.AuthorId == authorId)
)
{
    private readonly Guid authorId = authorId;

    /// <summary>A warp of <see cref="PostCountQuery"/>, handed the author the query asks about.</summary>
    public abstract class WarpEnvelope : IProjectionWarp<PostCountQuery, int>
    {
        private readonly Func<Guid, IRecall, Task<int>> answer;
        private readonly Type[] read;

        /// <summary>The warp answering as the lambda does, whose own statement reads the given types.</summary>
        public WarpEnvelope(Func<Guid, IRecall, Task<int>> answer, params Type[] read)
        {
            this.answer = answer;
            this.read = read;
        }

        public IEnumerable<Type> ReadTypes() => read;

        public Task<int> Result(PostCountQuery query, IRecall recall) => answer(query.authorId, recall);
    }
}
