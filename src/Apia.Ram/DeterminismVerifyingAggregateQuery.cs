using Apia.Memory.Store;
using Apia.Memory.Branch.Questions;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>
/// The given query, answered twice within one turn of the given guard where the given kinds note its kind as new, and
/// throwing where the two answers differ; it prints as the given one does.
/// </summary>
/// <remarks>
/// The answers are compared as a multiset of the results. An answer that shows no values, such as a blob, passes. A
/// query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query, unless it was cancelled. A kind whose verification failed is new again.
/// Each ask of a kind that is not new is the query's own.
/// </remarks>
public sealed class DeterminismVerifyingAggregateQuery<T>(IGuard guard, IQueryKinds kinds, IAggregateQuery<T> query)
    : AggregateQueryEnvelope<T>(
        recall =>
            kinds.Note($"{query}")
                ? VerifiedResults(guard, kinds, query, recall)
                : query.Results(recall)
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The results of the query, asked twice.</summary>
    private static async IAsyncEnumerable<T> VerifiedResults(IGuard guard, IQueryKinds kinds, IAggregateQuery<T> query, IRecall recall)
    {
        foreach (var result in await VerifiedAnswer(guard, kinds, query, recall))
            yield return result;
    }

    /// <summary>The first answer of the query asked twice, its kind forgotten where the asks fail or the answers differ.</summary>
    private static async Task<List<T>> VerifiedAnswer(IGuard guard, IQueryKinds kinds, IAggregateQuery<T> query, IRecall recall)
    {
        try
        {
            var (first, second) = await guard.Run(() => TwoAnswers(query, recall));
            if (!await AnswersAgree(first, second, recall))
                throw new InvalidOperationException(
                    DifferingAnswersMessage(query)
                );
            return first;
        }
        catch
        {
            // A kind that failed its verification passed none, so its next query is verified again.
            kinds.Forget($"{query}");
            throw;
        }
    }

    /// <summary>The results of the query asked twice, the second ask answered by an exception where it throws, a cancellation excepted.</summary>
    private static async Task<(List<T> First, List<T> Second)> TwoAnswers(IAggregateQuery<T> query, IRecall recall)
    {
        var first = await query.Results(recall)
            .ToListAsync();
        List<T> second;
        try
        {
            second = await query.Results(recall)
                .ToListAsync();
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            throw new InvalidOperationException(
                SecondAskThrowingMessage(query),
                failure
            );
        }
        return (first, second);
    }

    /// <summary>Whether both answers show the same values, or the first shows none.</summary>
    private static async Task<bool> AnswersAgree(List<T> first, List<T> second, IRecall recall) =>
        AreSameInstances(first, second)
            || await FingerprintsAgree(first, second, recall);

    /// <summary>Whether both answers hold the very instances, in the same order.</summary>
    private static bool AreSameInstances(List<T> first, List<T> second) =>
        first.Count == second.Count
            && first
                .Zip(second)
                .All(pair => ReferenceEquals(pair.First, pair.Second));

    /// <summary>Whether the fingerprints of both answers are equal, or the first differs from its own repeat, as an answer that shows no values does.</summary>
    private static async Task<bool> FingerprintsAgree(List<T> first, List<T> second, IRecall recall)
    {
        var firstFingerprint = await Fingerprint(first, recall);
        var secondFingerprint = await Fingerprint(second, recall);
        // An answer that shows no values gets a fresh fingerprint each time, so one that differs from itself says nothing.
        return firstFingerprint == secondFingerprint
            || firstFingerprint != await Fingerprint(first, recall);
    }

    /// <summary>The fingerprint of the results, the same in whatever order they come.</summary>
    private static Task<UInt128> Fingerprint(List<T> results, IRecall recall) =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable())
        )
            .Result(recall);

    /// <summary>The message of a query whose two answers differ.</summary>
    private static string DifferingAnswersMessage(object query) =>
        $"The query {query} answered differently when asked twice of the same entities. A query is free of clock and "
        + "chance, and a projection sorts what it collects.";

    /// <summary>The message of a query that answered its first ask and threw its second.</summary>
    private static string SecondAskThrowingMessage(object query) =>
        $"The query {query} answered when asked and threw when asked again of the same entities. A query is free of "
        + "clock and chance.";
}
