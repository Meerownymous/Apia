using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>A query for whether two answers hold the same results, in any order.</summary>
// Where an answer may hide a value, the function decides.
public sealed class AreAnswersEqualQuery<T>(
    IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual
)
    : ProjectionQueryEnvelope<bool>(async recall =>
        AreSameInstances(first, second)
            || await FingerprintsAgree(first, second, undecidedAnswersEqual, recall)
    )
{
    /// <summary>Whether both answers hold the same objects, in the same order.</summary>
    private static bool AreSameInstances(IReadOnlyList<T> first, IReadOnlyList<T> second) =>
        first.Count == second.Count
            && first
                .Zip(second)
                .All(pair => ReferenceEquals(pair.First, pair.Second));

    /// <summary>Whether the fingerprints of both answers are equal.</summary>
    // Where an answer may hide a value, they always differ, and the function decides.
    private static async Task<bool> FingerprintsAgree(
        IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual, IRecall recall
    )
    {
        var identity = new ShownValuesIdentity<T>();
        var firstFingerprint = await Fingerprint(identity, first, recall);
        var secondFingerprint = await Fingerprint(identity, second, recall);
        // An answer that may hide a value gets a new fingerprint each time, so it differs even from itself.
        var agree = firstFingerprint == secondFingerprint;
        var firstMayHide = !agree && firstFingerprint != await Fingerprint(identity, first, recall);
        var oneMayHide = firstMayHide || !agree && secondFingerprint != await Fingerprint(identity, second, recall);
        return agree || oneMayHide && undecidedAnswersEqual();
    }

    /// <summary>One number that stands for all results, in any order.</summary>
    private static Task<UInt128> Fingerprint(IIdentity<T> identity, IReadOnlyList<T> results, IRecall recall) =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable()),
            identity
        ).Result(recall);
}
