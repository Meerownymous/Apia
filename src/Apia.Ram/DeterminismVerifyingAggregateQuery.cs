using Apia.Memory.Store;
using Apia.Memory.Branch.Questions;
using Apia.Memory;
using Apia.Query;
using System.Runtime.CompilerServices;

namespace Apia.Ram;

/// <summary>
/// The given query, answered twice within one turn of the given guard the first time it is asked, and throwing where
/// the two answers differ; it prints as the given one does.
/// </summary>
/// <remarks>
/// The answers are compared as a multiset of the results. An answer that shows no values, such as a blob, passes. A
/// query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query, unless it was cancelled. Each ask after the first is the query's own.
/// </remarks>
public sealed class DeterminismVerifyingAggregateQuery<T>(IGuard guard, IAggregateQuery<T> query)
    : AggregateQueryEnvelope<T>(
        RecallAsVerifiedResults(guard, query)
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The query's results, asked twice the first time and once each time after.</summary>
    private static Func<IRecall, IAsyncEnumerable<T>> RecallAsVerifiedResults(IGuard guard, IAggregateQuery<T> query) =>
        RecallAsResultsVerifiedOnce(guard, query, new StrongBox<int>());

    /// <summary>The query's results, verified for the first ask that finds the given box empty.</summary>
    private static Func<IRecall, IAsyncEnumerable<T>> RecallAsResultsVerifiedOnce(
        IGuard guard,
        IAggregateQuery<T> query,
        StrongBox<int> asked
    ) =>
        recall =>
            Interlocked.Exchange(ref asked.Value, 1) == 0
                ? VerifiedResults(guard, query, recall)
                : query.Results(recall);

    private static async IAsyncEnumerable<T> VerifiedResults(IGuard guard, IAggregateQuery<T> query, IRecall recall)
    {
        var (first, second) = await guard.Run(() => TwoAnswers(query, recall));
        if (!await ShowSameValues(first, second, recall))
            throw new InvalidOperationException(
                DifferingAnswersMessage(query)
            );
        foreach (var result in first)
            yield return result;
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
    private static async Task<bool> ShowSameValues(List<T> first, List<T> second, IRecall recall) =>
        AreSameInstances(first, second)
            || await ShowSameFingerprints(first, second, recall);

    /// <summary>Whether both answers hold the very instances, in the same order.</summary>
    private static bool AreSameInstances(List<T> first, List<T> second) =>
        first.Count == second.Count
            && first
                .Zip(second)
                .All(pair => ReferenceEquals(pair.First, pair.Second));

    private static async Task<bool> ShowSameFingerprints(List<T> first, List<T> second, IRecall recall)
    {
        var firstFingerprint = await Fingerprint(first, recall);
        var secondFingerprint = await Fingerprint(second, recall);
        // An answer that shows no values gets a fresh fingerprint each time, so one that differs from itself says nothing.
        var repeatedFingerprint = await Fingerprint(first, recall);
        return firstFingerprint == secondFingerprint
            || firstFingerprint != repeatedFingerprint;
    }

    /// <summary>The fingerprint of the results.</summary>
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
