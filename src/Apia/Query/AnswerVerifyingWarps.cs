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
/// own, or where the warp bypasses a scope without saying so.
/// </summary>
public sealed class AnswerVerifyingWarps(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition)
    {
        var recalledEntities = new ConcurrentDictionary<string, IScopes>();
        return inner.Results(
            query,
            new EntityNotingRecall(recall, recalledEntities),
            condition
        )
            .Match(
                warpResults =>
                    OneOf<IAsyncEnumerable<T>, None>.FromT0(
                        Verified(
                            query,
                            warpResults.Where(
                                condition.Statement()
                                    .Compile()
                            ),
                            recall,
                            recalledEntities
                        )
                    ),
                none => none
            );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall)
    {
        var recalledEntities = new ConcurrentDictionary<string, IScopes>();
        return inner.Result(
            query,
            new EntityNotingRecall(recall, recalledEntities)
        )
            .Match(
                warpResult =>
                    OneOf<Task<T>, None>.FromT0(
                        Verified(query, warpResult, recall, recalledEntities)
                    ),
                none => none
            );
    }

    public IWarps Within(IScopes scopes) =>
        new AnswerVerifyingWarps(
            inner.Within(scopes)
        );

    /// <summary>The warp's results, streamed once the query's own implementation has answered the same.</summary>
    private async IAsyncEnumerable<T> Verified<T>(
        IAggregateQuery<T> query,
        IAsyncEnumerable<T> warpResults,
        IRecall recall,
        IReadOnlyDictionary<string, IScopes> recalledEntities
    )
    {
        var answer = await warpResults.ToListAsync();
        var openedEntities = new ConcurrentDictionary<string, IScopes>();
        Verify(
            query.GetType(),
            AsSortedJson(answer),
            AsSortedJson(
                await query.Results(
                    new EntityNotingRecall(recall, openedEntities)
                )
                    .ToListAsync()
            ),
            // A scope tests the results themselves, one by one.
            PastRecall(openedEntities, recalledEntities)
                .Where(entity => entity.Key != $"{typeof(T)}")
                .Where(entity =>
                    inner.Within(entity.Value)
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
        Task<T> warpResult,
        IRecall recall,
        IReadOnlyDictionary<string, IScopes> recalledEntities
    )
    {
        var answer = await warpResult;
        var openedEntities = new ConcurrentDictionary<string, IScopes>();
        Verify(
            query.GetType(),
            AsJson(answer),
            AsJson(
                await query.Result(
                    new EntityNotingRecall(recall, openedEntities)
                )
            ),
            PastRecall(openedEntities, recalledEntities)
                .Where(entity =>
                    inner.Within(entity.Value)
                        .Result(query, recall)
                        .Match(_ => true, _ => false)
                )
        );
        return answer;
    }

    /// <summary>Throws where the two answers differ or the warp bypasses the scope of an entity without saying so.</summary>
    private static void Verify(Type query, string warpAnswer, string queryAnswer, IEnumerable<KeyValuePair<string, IScopes>> bypassedEntities)
    {
        if (warpAnswer != queryAnswer)
            throw new InvalidOperationException(
                $"The warp of {query.Name} answers {warpAnswer} where {query.Name} itself answers {queryAnswer}."
            );
        var names = bypassedEntities.Select(entity => entity.Key)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (names.Count > 0)
            throw new InvalidOperationException(
                $"The warp of {query.Name} bypasses a scope of {string.Join(", ", names)}, which {query.Name} "
                + "reads. Have its Bypasses() answer true for every scope of what its own statement reads."
            );
    }

    /// <summary>The entities the query opened and the warp's recall did not.</summary>
    private static IEnumerable<KeyValuePair<string, IScopes>> PastRecall(
        IReadOnlyDictionary<string, IScopes> openedEntities,
        IReadOnlyDictionary<string, IScopes> recalledEntities
    ) =>
        openedEntities.Where(entity => !recalledEntities.ContainsKey(entity.Key));

    /// <summary>The given value as JSON.</summary>
    private static string AsJson<T>(T value) => JsonSerializer.Serialize(value);

    /// <summary>The given results as a JSON array, ordered by each result's own JSON so that order makes no difference.</summary>
    private static string AsSortedJson<T>(IEnumerable<T> results) =>
        $"[{string.Join(",", results.Select(result => JsonSerializer.Serialize(result)).Order(StringComparer.Ordinal))}]";

    /// <summary>
    /// The given recall, noting every entity opened through it, each with scopes that cover it alone; a query asked
    /// within answers by itself.
    /// </summary>
    private sealed class EntityNotingRecall(IRecall inner, ConcurrentDictionary<string, IScopes> openedEntities) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

        public IEntities<T> Entities<T>()
        {
            openedEntities.TryAdd(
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
