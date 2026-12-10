using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Text.Json;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>
/// The given warps, failing where a warp's answer, narrowed by the condition it is handed, differs from its query's
/// own, or where the query reads an entity past the warp's recall whose scope the warp holds within.
/// </summary>
public sealed class AnswerVerifyingWarps(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition)
    {
        var recalled = new ConcurrentDictionary<string, IScopes>();
        return inner.Results(
            query,
            new EntityNotingRecall(recall, recalled),
            condition
        )
            .Match(
                warped =>
                    OneOf<IAsyncEnumerable<T>, None>.FromT0(
                        Verified(
                            query,
                            warped.Where(
                                condition.Statement()
                                    .Compile()
                            ),
                            recall,
                            recalled
                        )
                    ),
                none => none
            );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
    {
        var recalled = new ConcurrentDictionary<string, IScopes>();
        return inner.Result(
            query,
            new EntityNotingRecall(recall, recalled)
        )
            .Match(
                warped =>
                    OneOf<Task<T>, None>.FromT0(
                        Verified(query, warped, recall, recalled)
                    ),
                none => none
            );
    }

    public IWarps WarpsWithin(IScopes scopes) =>
        new AnswerVerifyingWarps(
            inner.WarpsWithin(scopes)
        );

    /// <summary>The warp's results, streamed once the query's own implementation has answered the same.</summary>
    private async IAsyncEnumerable<T> Verified<T>(
        IAggregateQuery<T> query,
        IAsyncEnumerable<T> warped,
        IRecall recall,
        IReadOnlyDictionary<string, IScopes> recalled
    )
    {
        var answer = await warped.ToListAsync();
        var opened = new ConcurrentDictionary<string, IScopes>();
        Hold(
            query.GetType(),
            CanonicalUnordered(answer),
            CanonicalUnordered(
                await query.Results(
                    new EntityNotingRecall(recall, opened)
                )
                    .ToListAsync()
            ),
            // A scope tests the results themselves, one by one.
            PastRecall(opened, recalled)
                .Where(entity => entity.Key != $"{typeof(T)}")
                .Where(entity =>
                    inner.WarpsWithin(entity.Value)
                        .Results(query, recall, new AlwaysTrue<T>())
                        .Match(_ => true, _ => false)
                )
        );
        foreach (var result in answer)
            yield return result;
    }

    /// <summary>The warp's result, once the query's own implementation has answered the same.</summary>
    private async Task<T> Verified<T>(
        IProjectionQuery<T> query,
        Task<T> warped,
        IRecall recall,
        IReadOnlyDictionary<string, IScopes> recalled
    )
    {
        var answer = await warped;
        var opened = new ConcurrentDictionary<string, IScopes>();
        Hold(
            query.GetType(),
            Canonical(answer),
            Canonical(
                await query.Result(
                    new EntityNotingRecall(recall, opened)
                )
            ),
            PastRecall(opened, recalled)
                .Where(entity =>
                    inner.WarpsWithin(entity.Value)
                        .Result(query, recall)
                        .Match(_ => true, _ => false)
                )
        );
        return answer;
    }

    /// <summary>Stops the question when the two answers differ or the warp leaks an entity.</summary>
    private static void Hold(Type asked, string warped, string own, IEnumerable<KeyValuePair<string, IScopes>> leaking)
    {
        if (warped != own)
            throw new InvalidOperationException(
                $"The warp of {asked.Name} answers {warped} where {asked.Name} itself answers {own}."
            );
        var leaked = leaking.Select(entity => entity.Key)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (leaked.Count > 0)
            throw new InvalidOperationException(
                $"The warp of {asked.Name} holds within a scope of {string.Join(", ", leaked)}, which {asked.Name} "
                + "reads. Have its HoldsWithin() deny every scope of what its own statement reads."
            );
    }

    /// <summary>The entities the query opened and the warp's recall did not.</summary>
    private static IEnumerable<KeyValuePair<string, IScopes>> PastRecall(
        IReadOnlyDictionary<string, IScopes> opened,
        IReadOnlyDictionary<string, IScopes> recalled
    ) =>
        opened.Where(entity => !recalled.ContainsKey(entity.Key));

    /// <summary>The given value as JSON.</summary>
    private static string Canonical<T>(T value) => JsonSerializer.Serialize(value);

    /// <summary>The given results as a JSON array, ordered by each result's own JSON so that order makes no difference.</summary>
    private static string CanonicalUnordered<T>(IEnumerable<T> results) =>
        $"[{string.Join(",", results.Select(result => JsonSerializer.Serialize(result)).Order(StringComparer.Ordinal))}]";

    /// <summary>
    /// The given recall, noting every entity opened through it, each with scopes that cover it alone; a query asked
    /// within answers by itself.
    /// </summary>
    private sealed class EntityNotingRecall(IRecall inner, ConcurrentDictionary<string, IScopes> opened) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

        public IEntities<T> Entities<T>()
        {
            opened.TryAdd(
                $"{typeof(T)}",
                new EmptyScopes()
                    .With(new ForbiddingScope<T>())
            );
            return inner.Entities<T>();
        }
    }

    /// <summary>A scope that no entity is in.</summary>
    private sealed class ForbiddingScope<T> : IScope<T>
    {
        public bool Includes(T entity) => false;

        public bool CanWrite(T entity) => false;

        public bool CanDelete(T entity) => false;

        public OneOf<Expression<Func<T, bool>>, None> Condition() => (Expression<Func<T, bool>>)(_ => false);
    }
}
