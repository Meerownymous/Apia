using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// A query for whether two answers are equal in any order; the function decides where one of them may hide a value.
/// </summary>
public sealed class EqualAnswersQuery<T>(
    IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual
)
    : ProjectionQueryEnvelope<bool>(async recall =>
        AreSameInstances(first, second)
            || await FingerprintsAgree(first, second, undecidedAnswersEqual, recall)
    )
{
    /// <summary>Whether both answers hold the very instances, in the same order.</summary>
    private static bool AreSameInstances(IReadOnlyList<T> first, IReadOnlyList<T> second) =>
        first.Count == second.Count
            && first
                .Zip(second)
                .All(pair => ReferenceEquals(pair.First, pair.Second));

    /// <summary>Whether the fingerprints of both answers are equal, or the function says so of answers that hide a value.</summary>
    private static async Task<bool> FingerprintsAgree(
        IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual, IRecall recall
    )
    {
        var identity = new ShownValuesIdentity<T>();
        var firstFingerprint = await Fingerprint(identity, first, recall);
        var secondFingerprint = await Fingerprint(identity, second, recall);
        // An answer that may hide a value gets a fresh fingerprint each time, so one that differs from itself says nothing.
        var agree = firstFingerprint == secondFingerprint;
        var firstMayHide = !agree && firstFingerprint != await Fingerprint(identity, first, recall);
        var oneMayHide = firstMayHide || !agree && secondFingerprint != await Fingerprint(identity, second, recall);
        return agree || oneMayHide && undecidedAnswersEqual();
    }

    /// <summary>The fingerprint of the results, the same in whatever order they come.</summary>
    private static Task<UInt128> Fingerprint(IIdentity<T> identity, IReadOnlyList<T> results, IRecall recall) =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable()),
            identity
        ).Result(recall);
}
