using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step that asks the branch's questions again over the given stores before the inner step takes its turn,
/// so the turn compares commits alone; where another commit wrote a question's types in between, it asks again and
/// takes another turn.
/// </summary>
public sealed class ConfirmedCommitStep(IStores stores, ICommitStep inner) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changed = await Changed(
            staged.Questions(),
            stores
        );
        return changed.Count > 0
            ? new Stale(Array.Empty<Changed>(), changed)
            : await Turn(staged);
    }

    /// <summary>The outcome of the inner step's turn, taken again where another commit overtook the questions meanwhile.</summary>
    private async Task<OneOf<Committed, Stale>> Turn(IStagings staged)
    {
        var outcome = await inner.Outcome(staged);
        return WasOvertaken(outcome)
            ? await Outcome(staged)
            : await Named(outcome, staged.Questions(), stores);
    }

    /// <summary>Whether the inner step found nothing stale beyond questions whose types another commit wrote meanwhile.</summary>
    private static bool WasOvertaken(OneOf<Committed, Stale> outcome) =>
        outcome.Match(
            _ => false,
            stale => stale.Changes.Count == 0 && stale.Answers.Count > 0
        );

    /// <summary>The outcome, its questions named once asked again, so a stale outcome names only answers that changed.</summary>
    private static async Task<OneOf<Committed, Stale>> Named(
        OneOf<Committed, Stale> outcome,
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    ) => await
        outcome.Match<Task<OneOf<Committed, Stale>>>(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => Renamed(stale, questions, stores)
        );

    /// <summary>The stale outcome naming the answers that differ when asked again, where it names answers at all.</summary>
    private static async Task<OneOf<Committed, Stale>> Renamed(
        Stale stale,
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    ) =>
        stale.Answers.Count == 0
            ? stale
            : new Stale(
                stale.Changes,
                await Changed(questions, stores)
            );

    /// <summary>The questions whose answer differs when asked again over these stores.</summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> Changed(
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    )
    {
        var changed = new List<ChangedAnswer>();
        var commits = questions.Count == 0
            ? new List<TypeCommit>()
            : await stores
                .Store<TypeCommit>()
                .All()
                .ToListAsync();
        foreach (var question in questions)
            (await question.Confirmation(stores, commits))
                .Switch(_ => { }, changed.Add);
        return changed;
    }
}
