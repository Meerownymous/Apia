using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The given commit, with every question that rests on a type written since asked again over the given stores
/// beforehand: an answer that changed makes the outcome Stale, and where the commit finds a type written in between,
/// the questions are asked again and the commit follows once more.
/// </summary>
public sealed class AnswerConfirmingCommit(IStores stores, ICommit inner) : ICommit
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var changed = await Changed(
            staged.Questions(),
            stores
        );
        return changed.Count > 0
            ? new Stale(
                await staged.Changes(stores)
                    .StaleReads(),
                changed
            )
            : await Confirmed(staged);
    }

    /// <summary>The outcome of the given commit over confirmed answers.</summary>
    private async Task<OneOf<Committed, Stale>> Confirmed(IStagings staged)
    {
        var outcome = await inner.Outcome(staged);
        return WasOvertaken(outcome)
            ? await Outcome(staged)
            : await Named(outcome, staged.Questions(), stores);
    }

    /// <summary>Whether questions alone kept the commit from writing, their types written since they were confirmed.</summary>
    private static bool WasOvertaken(OneOf<Committed, Stale> outcome) =>
        outcome.Match(
            _ => false,
            stale => stale.Changes.Count == 0 && stale.Answers.Count > 0
        );

    /// <summary>The outcome, a stale one naming the answers that changed among those whose types were written.</summary>
    private static async Task<OneOf<Committed, Stale>> Named(
        OneOf<Committed, Stale> outcome,
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    ) => await
        outcome.Match<Task<OneOf<Committed, Stale>>>(
            committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
            stale => Named(stale, questions, stores)
        );

    private static async Task<OneOf<Committed, Stale>> Named(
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

    /// <summary>The questions that are answered differently over these stores.</summary>
    private static async Task<IReadOnlyCollection<ChangedAnswer>> Changed(
        IReadOnlyCollection<IQuestion> questions,
        IStores stores
    )
    {
        var changed = new List<ChangedAnswer>();
        var versions = questions.Count == 0
            ? new List<TypeVersion>()
            : await stores
                .Store<TypeVersion>()
                .All()
                .ToListAsync();
        foreach (var question in questions)
            (await question.Confirmation(stores, versions))
                .Switch(_ => { }, changed.Add);
        return changed;
    }
}
