using System.Collections.Concurrent;
using System.Text.Json;
using Apia.Memory;
using Apia.Memory.Vault;
using OneOf;

namespace Apia.Query;

/// <summary>Warps for an application's tests that fail where a warp's answer, narrowed by the conditions it is handed, differs from its query's own, or where the query opens a type the warp neither names nor opens through its recall.</summary>
public sealed class VerifiedWarps(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IConditions conditions)
    {
        var warpOpened = new ConcurrentBag<Type>();
        return inner.Results(
            query,
            new TypeObservingRecall(recall, this, warpOpened),
            conditions
        )
            .Match<OneOf<IAsyncEnumerable<T>, None>>(
                warped =>
                    OneOf<IAsyncEnumerable<T>, None>.FromT0(
                        Verified(
                            query,
                            warped.Where(
                                conditions.Condition<T>()
                                    .Statement()
                                    .Compile()
                            ),
                            Named(
                                inner.ReadTypes(query)
                            )
                                .Concat(warpOpened),
                            recall,
                            this
                        )
                    ),
                none => none
            );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
    {
        var warpOpened = new ConcurrentBag<Type>();
        return inner.Result(
            query,
            new TypeObservingRecall(recall, this, warpOpened)
        )
            .Match<OneOf<Task<T>, None>>(
                warped =>
                    OneOf<Task<T>, None>.FromT0(
                        Verified(
                            query,
                            warped,
                            Named(
                                inner.ReadTypes(query)
                            )
                                .Concat(warpOpened),
                            recall,
                            this
                        )
                    ),
                none => none
            );
    }

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IAggregateQuery<T> query) => inner.ReadTypes(query);

    public OneOf<IEnumerable<Type>, None> ReadTypes<T>(IProjectionQuery<T> query) => inner.ReadTypes(query);

    /// <summary>The warp's results, streamed once the query's own implementation has answered the same.</summary>
    private static async IAsyncEnumerable<T> Verified<T>(
        IAggregateQuery<T> query,
        IAsyncEnumerable<T> warped,
        IEnumerable<Type> covered,
        IRecall recall,
        IWarps warps
    )
    {
        var answer = await warped.ToListAsync();
        var opened = new ConcurrentBag<Type>();
        Hold(
            query.GetType(),
            CanonicalUnordered(answer),
            CanonicalUnordered(
                await query.Results(
                    new TypeObservingRecall(recall, warps, opened)
                )
                    .ToListAsync()
            ),
            opened,
            covered
        );
        foreach (var result in answer)
            yield return result;
    }

    /// <summary>The warp's result, once the query's own implementation has answered the same.</summary>
    private static async Task<T> Verified<T>(
        IProjectionQuery<T> query,
        Task<T> warped,
        IEnumerable<Type> covered,
        IRecall recall,
        IWarps warps
    )
    {
        var answer = await warped;
        var opened = new ConcurrentBag<Type>();
        Hold(
            query.GetType(),
            Canonical(answer),
            Canonical(
                await query.Result(
                    new TypeObservingRecall(recall, warps, opened)
                )
            ),
            opened,
            covered
        );
        return answer;
    }

    /// <summary>Stops the question when the two answers differ or the query opened a type the warp leaves out.</summary>
    private static void Hold(Type asked, string warped, string own, IEnumerable<Type> opened, IEnumerable<Type> covered)
    {
        if (warped != own)
            throw new InvalidOperationException(
                $"The warp of {asked.Name} answers {warped} where {asked.Name} itself answers {own}."
            );
        var missing = opened.Except(covered)
            .Select(type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"{asked.Name} reads {string.Join(", ", missing)}, which its warp leaves out. Name " +
                $"{string.Join(", ", missing.Select(name => $"typeof({name})"))} in the ReadTypes() of the warp " +
                $"of {asked.Name}, which lists every entity type the warp's own statement reads."
            );
    }

    /// <summary>The types a warp names, none where no warp was given.</summary>
    private static IEnumerable<Type> Named(OneOf<IEnumerable<Type>, None> readTypes) =>
        readTypes.Match(named => named, _ => Type.EmptyTypes);

    /// <summary>The given value as JSON.</summary>
    private static string Canonical<T>(T value) => JsonSerializer.Serialize(value);

    /// <summary>The given results as a JSON array, ordered by each result's own JSON so that order makes no difference.</summary>
    private static string CanonicalUnordered<T>(IEnumerable<T> results) =>
        $"[{string.Join(",", results.Select(result => JsonSerializer.Serialize(result)).Order(StringComparer.Ordinal))}]";
}
