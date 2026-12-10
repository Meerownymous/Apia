using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IQuestion"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class QuestionEnvelope : IQuestion
{
    private readonly IQuestion inner;

    /// <summary>Answers as the one given.</summary>
    public QuestionEnvelope(IQuestion inner) => this.inner = inner;

    public Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeCommit> commits) =>
        inner.Confirmation(stores, commits);

    public OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeCommit> commits) => inner.Standing(commits);

    public IReadOnlyCollection<Guid> Types() => inner.Types();
}
