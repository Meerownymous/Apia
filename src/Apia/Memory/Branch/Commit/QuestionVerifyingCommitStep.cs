using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step that answers Stale before the given step writes where another commit wrote a type one of the
/// branch's questions rests on since the question was confirmed, found by the given number of records for each type.
/// </summary>
public sealed class QuestionVerifyingCommitStep(IStores stores, int spread, ICommitStep inner)
    : CommitStepEnvelope(async staged =>
    {
        var changes = new StagedBranchChanges(
            staged.Changes(stores)
        );
        // Resolving every change first makes an unidentifiable entity throw before any answer is found changed.
        changes.Resolution();
        var unconfirmed = await Unconfirmed(staged.Questions(), stores, spread);
        return unconfirmed.Count > 0
            ? new Stale(await changes.StaleReads(), unconfirmed)
            : await inner.Outcome(staged);
    })
{
    /// <summary>
    /// The questions whose types another commit wrote since their answers were last confirmed, read from the records
    /// of their types alone, so that a commit orders itself only against the commits that wrote those types.
    /// </summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> Unconfirmed(
        IReadOnlyCollection<IQuestion> questions, IStores stores, int spread
    )
    {
        var unconfirmed = new List<ChangedAnswer>();
        var commits = await Commits(
            Records(questions, spread),
            stores
        );
        foreach (var question in questions)
            question
                .Standing(commits)
                .Switch(_ => { }, unconfirmed.Add);
        return unconfirmed;
    }

    /// <summary>The commits under these records, where there is a record to read.</summary>
    private static async Task<IReadOnlyCollection<TypeCommit>> Commits(Guid[] records, IStores stores) =>
        records.Length == 0
            ? Array.Empty<TypeCommit>()
            : await stores
                .Store<TypeCommit>()
                .Matching(commit => records.Contains(commit.Id))
                .ToListAsync();

    /// <summary>The ids of every record the commits of the questions' types are spread across.</summary>
    private static Guid[] Records(IEnumerable<IQuestion> questions, int spread) =>
        questions
            .SelectMany(question => question.Types())
            .Distinct()
            .SelectMany(type => Records(type, spread))
            .ToArray();

    /// <summary>The ids of every record the commits of the type with this id are spread across.</summary>
    private static IEnumerable<Guid> Records(Guid type, int spread) =>
        Enumerable
            .Range(0, spread)
            .Select(number => Record(type, number));

    private static Guid Record(Guid type, int number) =>
        new TypeRecordId(number)
            .Of(type);
}
