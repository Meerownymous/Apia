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
        while (true)
        {
            var changed = await Changed(staged.Questions(), stores);
            if (changed.Count > 0)
                return new Stale(Array.Empty<Changed>(), changed);
            var outcome = await inner.Outcome(staged);
            if (!WasOvertaken(outcome))
                return await Named(outcome, staged.Questions(), stores);
        }
    }

    /// <summary>Whether the inner step found nothing stale beyond questions whose types another commit wrote meanwhile.</summary>
    private static bool WasOvertaken(OneOf<Committed, Stale> outcome)
        => outcome.Match(_ => false, stale => stale.Changes.Count == 0 && stale.Answers.Count > 0);

    /// <summary>The outcome, its questions named once asked again, so a stale outcome names only answers that changed.</summary>
    private static async Task<OneOf<Committed, Stale>> Named(
        OneOf<Committed, Stale> outcome,
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    )
        => await outcome.Match<Task<OneOf<Committed, Stale>>>(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            async stale => stale.Answers.Count == 0
                ? stale
                : new Stale(stale.Changes, await Changed(questions, stores))
        );

    /// <summary>The questions whose answer differs when asked again over these stores.</summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> Changed(
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    )
    {
        if (questions.Count == 0)
            return Array.Empty<ChangedAnswer>();
        var commits = await stores.Store<TypeCommit>().All().ToListAsync();
        var changed = new List<ChangedAnswer>();
        foreach (var question in questions)
            (await question.Confirmation(stores, commits)).Switch(_ => { }, changed.Add);
        return changed;
    }
}
