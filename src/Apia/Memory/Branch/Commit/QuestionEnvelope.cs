using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A question that answers as the one given.</summary>
public abstract class QuestionEnvelope(IQuestion inner) : IQuestion
{
    public Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> versions) =>
        inner.Confirmation(stores, versions);

    public OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeVersion> versions) => inner.Standing(versions);

    public IReadOnlyCollection<Guid> Types() => inner.Types();
}
