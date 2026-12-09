using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one aggregate query, chosen at composition; the warp gives the same results as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, the recall and the conditions every entity read here satisfies. A query that asks with
/// values keeps them private and nests an envelope for its warps, which hands them over. Name in <c>ReadTypes()</c> the types its own statement reads, such as hand-written SQL. Register it
/// with <c>With</c> on the backend that needs the faster answer.
/// <para>
/// A read through the recall stays inside every scope by itself. A statement past the recall narrows by the
/// conditions before any limit, since the scope filters only what the warp returns; <see cref="AnswerVerifyingWarps"/>
/// catches a warp whose limit comes first. Behind a scope that states no condition for T, the query answers
/// itself.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class LatestPostsQuery(int limit) : AggregateQueryEnvelope&lt;Post&gt;(...)
/// {
///     private readonly int limit = limit;
///
///     public abstract class WarpEnvelope : IAggregateWarp&lt;LatestPostsQuery, Post&gt;
///     {
///         // a public constructor takes the answer and the types its statement reads
///
///         public IEnumerable&lt;Type&gt; ReadTypes() => read;
///
///         public IAsyncEnumerable&lt;Post&gt; Results(LatestPostsQuery query, IRecall recall, IConditions conditions)
///             => answer(query.limit, recall, conditions);
///     }
/// }
///
/// public sealed class PostgresLatestPosts(IDocumentStore store) : LatestPostsQuery.WarpEnvelope(
///     (limit, recall, conditions) => Latest(store, limit, conditions),
///     typeof(Post)
/// );
/// </code>
/// </example>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them other than T leaves the query to answer itself inside that scope, and <see cref="AnswerVerifyingWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place and narrowed by the given conditions before any limit.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, IConditions conditions);
}
