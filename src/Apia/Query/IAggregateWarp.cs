using Apia.Memory;
using Apia.Memory.Vault;

namespace Apia.Query;

/// <summary>
/// A backend's own answer to one aggregate query, chosen at composition; the warp gives the same results as the
/// query itself.
/// </summary>
/// <remarks>
/// It receives the query, whose public values it reads, the recall and the conditions every entity read here
/// satisfies. Name in <c>ReadTypes()</c> the types its own statement reads, such as hand-written SQL, and narrow
/// that statement by the conditions to read less. Behind a scope its results pass the scope's inclusion rule.
/// Register it with <c>With</c> on the backend that needs the faster answer.
/// <para>
/// A read through the recall stays inside every scope by itself. A statement past the recall applies the
/// conditions itself, before any limit: the scope filters what the warp returns, so a warp that takes the first
/// twenty and leaves the narrowing to the filter answers with fewer, and <see cref="VerifiedWarps"/> stops it in
/// a test behind the scope. Behind a scope that states no condition for T, the query answers itself.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class PostgresLatestPosts(IDocumentStore store) : IAggregateWarp&lt;LatestPosts, Post&gt;
/// {
///     public IEnumerable&lt;Type&gt; ReadTypes() => [typeof(Post)];
///
///     public async IAsyncEnumerable&lt;Post&gt; Results(LatestPosts query, IRecall recall, IConditions conditions)
///     {
///         await using var session = store.QuerySession();
///         foreach (var post in await session.Query&lt;Post&gt;()
///                      .Where(conditions.Condition&lt;Post&gt;().Statement())
///                      .OrderByDescending(post => post.CreatedAt)
///                      .Take(query.Limit)
///                      .ToListAsync())
///             yield return post;
///     }
/// }
/// </code>
/// </example>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types this warp's own statement reads past its recall; a scoped type among them other than T leaves the query to answer itself inside that scope, and <see cref="VerifiedWarps"/> holds them to every type the query's own implementation opens.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, produced by this backend in the query's place; narrowing by the given conditions reads less.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, IConditions conditions);
}
