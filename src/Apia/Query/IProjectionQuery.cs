using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// A question with exactly one computed answer, carrying its own implementation so that it runs unchanged on
/// every backend.
/// </summary>
/// <remarks>
/// Statistics such as likes of a post or followers of a profile belong here as projections over facts: save one
/// entity per event and count them in the query. A counter entity that every writer updates makes all racing
/// writers but one answer Stale. A rule that must hold, such as seats left, rests on an entity every writer
/// reads by id, as <see cref="Apia.Memory.Branch.IBranch"/> describes, or on a projection every writer asks. Write it as a class wearing
/// <see cref="ProjectionQueryEnvelope{T}"/>, keep its values private, and register an
/// <see cref="IProjectionWarp{TQuery,T}"/> where counting through the vault is too slow.
/// A query is deterministic: asked of the same entities it answers the same, reading neither clock nor
/// randomness. Asked through a branch, its result is remembered and compared at commit by value, a collection
/// inside it in its order, so a projection collecting entities sorts them.
/// </remarks>
public interface IProjectionQuery<T>
{
    /// <summary>The result of this query, read through the given recall.</summary>
    Task<T> Result(IRecall recall);
}
