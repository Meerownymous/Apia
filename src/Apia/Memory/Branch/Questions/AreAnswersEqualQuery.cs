using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether two answers have the same results, in any order.</summary>
// Where an answer may hide a value, the function decides.
public sealed class AreAnswersEqualQuery<T>(
    IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual
)
    : ProjectionQueryEnvelope<bool>(async recall =>
        AreSameInstances(first, second)
            || await FingerprintsAgree(first, second, undecidedAnswersEqual, recall)
    )
{
    private static bool AreSameInstances(IReadOnlyList<T> first, IReadOnlyList<T> second) =>
        first.Count == second.Count
            && first
                .Zip(second)
                .All(pair => ReferenceEquals(pair.First, pair.Second));

    private static async Task<bool> FingerprintsAgree(
        IReadOnlyList<T> first, IReadOnlyList<T> second, Func<bool> undecidedAnswersEqual, IRecall recall
    )
    {
        // Where an answer may hide a value, the fingerprints always differ, and the function decides.
        var identity = new ShownValuesIdentity<T>();
        var firstFingerprint = await OrderIndependentFingerprint(identity, first, recall);
        var secondFingerprint = await OrderIndependentFingerprint(identity, second, recall);
        // An answer that may hide a value gets a new fingerprint each time, so it differs even from itself.
        var agree = firstFingerprint == secondFingerprint;
        var firstMayHide = !agree && firstFingerprint != await OrderIndependentFingerprint(identity, first, recall);
        var oneMayHide = firstMayHide || !agree && secondFingerprint != await OrderIndependentFingerprint(identity, second, recall);
        return agree || oneMayHide && undecidedAnswersEqual();
    }

    private static Task<UInt128> OrderIndependentFingerprint(IIdentity<T> identity, IReadOnlyList<T> results, IRecall recall) =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable()),
            identity
        ).Result(recall);
}
