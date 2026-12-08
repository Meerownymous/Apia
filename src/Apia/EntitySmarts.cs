using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using OneOf;

namespace Apia;

/// <summary>
/// Reads the entities of one type from a recall, a branch or a memory in one call:
/// <c>recall.Entity&lt;Post&gt;(id)</c>.
/// </summary>
public static class EntitySmarts
{
    /// <summary>The entity of type T with the given id, or NotFound.</summary>
    public static Task<OneOf<T, NotFound>> Entity<T>(this IRecall recall, Guid id) =>
        recall.Entities<T>()
            .Entity(id);

    /// <summary>Every entity of type T.</summary>
    public static IAsyncEnumerable<T> All<T>(this IRecall recall) =>
        recall.Entities<T>()
            .All();

    /// <summary>Every entity of type T that meets all the conditions.</summary>
    public static IAsyncEnumerable<T> Matching<T>(
        this IRecall recall, params Expression<Func<T, bool>>[] conditions
    ) =>
        recall.Entities<T>()
            .Matching(conditions);

    /// <summary>The entity of type T with the given id as this branch holds it, which its commit protects.</summary>
    public static Task<OneOf<T, NotFound>> Entity<T>(this IBranch branch, Guid id) =>
        branch.Recall()
            .Entity<T>(id);

    /// <summary>Every entity of type T as this branch holds them.</summary>
    public static IAsyncEnumerable<T> All<T>(this IBranch branch) =>
        branch.Recall()
            .All<T>();

    /// <summary>Every entity of type T that meets all the conditions, as this branch holds them.</summary>
    public static IAsyncEnumerable<T> Matching<T>(
        this IBranch branch, params Expression<Func<T, bool>>[] conditions
    ) =>
        branch.Recall()
            .Matching(conditions);

    /// <summary>The entity of type T with the given id as this memory holds it, or NotFound.</summary>
    public static Task<OneOf<T, NotFound>> Entity<T>(this IMemory memory, Guid id) =>
        memory.Recall()
            .Entity<T>(id);

    /// <summary>Every entity of type T this memory holds.</summary>
    public static IAsyncEnumerable<T> All<T>(this IMemory memory) =>
        memory.Recall()
            .All<T>();

    /// <summary>Every entity of type T this memory holds that meets all the conditions.</summary>
    public static IAsyncEnumerable<T> Matching<T>(
        this IMemory memory, params Expression<Func<T, bool>>[] conditions
    ) =>
        memory.Recall()
            .Matching(conditions);
}
