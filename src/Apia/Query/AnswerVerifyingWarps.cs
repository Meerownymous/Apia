using System.Collections.Concurrent;
using System.Text.Json;
using Apia.Memory;
using Apia.Memory.Branch.Questions;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using OneOf;

namespace Apia.Query;

/// <summary>The given warps, which throw if a warp and its query answer differently.</summary>
// They also throw if the query reads an entity that the warp neither read nor asked a scope for.
public sealed class AnswerVerifyingWarps(IWarps inner) : IWarps
{
    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
    {
        var reachedEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Results(
            query,
            new EntityNotingRecall(recall, reachedEntities),
            new EntityNotingScopes(scopes, reachedEntities)
        ).Match(
            warpResults =>
                OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    Verified(query, warpResults, recall, reachedEntities)
                ),
            none => none
        );
    }

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
    {
        var reachedEntities = new ConcurrentDictionary<Type, bool>();
        return inner.Result(
            query,
            new EntityNotingRecall(recall, reachedEntities),
            new EntityNotingScopes(scopes, reachedEntities)
        ).Match(
            warpResult =>
                OneOf<Task<T>, None>.FromT0(
                    Verified(query, warpResult, recall, reachedEntities)
                ),
            none => none
        );
    }

    /// <summary>The results of the warp, once the query itself has given the same.</summary>
    private static async IAsyncEnumerable<T> Verified<T>(
        IAggregateQuery<T> query,
        IAsyncEnumerable<T> warpResults,
        IRecall recall,
        IReadOnlyDictionary<Type, bool> reachedEntities
    )
    {
        var answer = await warpResults.ToListAsync();
        var openedEntities = new ConcurrentDictionary<Type, bool>();
        await Verify(
            // Only its class gives a query a name.
#pragma warning disable STRICT1022
            query.GetType(),
#pragma warning restore STRICT1022
            answer,
            await query.Results(
                new EntityNotingRecall(recall, openedEntities)
            ).ToListAsync(),
            AsSortedJson,
            recall,
            UnreachedEntities(openedEntities, reachedEntities)
        );
        foreach (var result in answer)
            yield return result;
    }

    /// <summary>The result of the warp, once the query itself has given the same.</summary>
    private static async Task<T> Verified<T>(
        IProjectionQuery<T> query,
        Task<T> warpResult,
        IRecall recall,
        IReadOnlyDictionary<Type, bool> reachedEntities
    )
    {
        var answer = await warpResult;
        var openedEntities = new ConcurrentDictionary<Type, bool>();
        await Verify(
            // Only its class gives a query a name.
#pragma warning disable STRICT1022
            query.GetType(),
#pragma warning restore STRICT1022
            [answer],
            [
                await query.Result(
                    new EntityNotingRecall(recall, openedEntities)
                )
            ],
            AsJson,
            recall,
            UnreachedEntities(openedEntities, reachedEntities)
        );
        return answer;
    }

    /// <summary>Throws if the two answers differ or if the warp missed an entity that the query reads.</summary>
    private static async Task Verify<T>(
        Type query,
        IReadOnlyList<T> warpAnswer,
        IReadOnlyList<T> queryAnswer,
        Func<IReadOnlyList<T>, string> answerAsJson,
        IRecall recall,
        IEnumerable<Type> unreachedEntities
    )
    {
        // Some answers cannot be compared in full. For those, the JSON of both answers has to be equal.
        if (
            !await new AreAnswersEqualQuery<T>(
                warpAnswer,
                queryAnswer,
                () => answerAsJson(warpAnswer) == answerAsJson(queryAnswer)
            ).Result(recall)
        )
            throw new InvalidOperationException(
                DifferingAnswersMessage(
                    query,
                    answerAsJson(warpAnswer),
                    answerAsJson(queryAnswer)
                )
            );
        var names = unreachedEntities.Select(entity => $"{entity}")
            .Order(StringComparer.Ordinal)
            .ToList();
        if (names.Count > 0)
            throw new InvalidOperationException(
                $"The warp of {query.Name} asks no scope of {string.Join(", ", names)}, which {query.Name} reads. Have "
                + "it narrow every entity it reads past its recall by new IsInScope<T>(scopes)."
            );
    }

    /// <summary>The message for a warp that answers differently than its query.</summary>
    private static string DifferingAnswersMessage(Type query, string warpAnswer, string queryAnswer) =>
        $"The warp of {query.Name} answers {warpAnswer} where {query.Name} itself answers {queryAnswer}."
            + (warpAnswer == queryAnswer ? " They differ in what JSON leaves out." : "");

    /// <summary>The entities that the query read and the warp did not reach.</summary>
    private static IEnumerable<Type> UnreachedEntities(
        IReadOnlyDictionary<Type, bool> openedEntities,
        IReadOnlyDictionary<Type, bool> reachedEntities
    ) =>
        openedEntities.Keys.Where(entity => !reachedEntities.ContainsKey(entity));

    /// <summary>The only result of the answer, as JSON.</summary>
    private static string AsJson<T>(IReadOnlyList<T> answer) => JsonSerializer.Serialize(answer[0]);

    /// <summary>The given results as a JSON array, in the order of their texts.</summary>
    private static string AsSortedJson<T>(IReadOnlyList<T> results) =>
        $"[{string.Join(",", results.Select(result => JsonSerializer.Serialize(result)).Order(StringComparer.Ordinal))}]";

    /// <summary>The given recall, which notes every entity that is read and uses no warp.</summary>
    private sealed class EntityNotingRecall(IRecall inner, ConcurrentDictionary<Type, bool> openedEntities) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

        public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

        public IEntities<T> Entities<T>()
        {
            openedEntities.TryAdd(typeof(T), true);
            return inner.Entities<T>();
        }
    }

    /// <summary>The given scopes, which note every entity they are asked for.</summary>
    private sealed class EntityNotingScopes(IScopes inner, ConcurrentDictionary<Type, bool> askedEntities) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            askedEntities.TryAdd(typeof(T), true);
            return inner.Scope<T>();
        }
    }
}
