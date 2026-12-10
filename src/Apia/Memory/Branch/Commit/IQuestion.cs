using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A question and its answer, which rests on versions of entity types.</summary>
public interface IQuestion
{
    /// <summary>
    /// <see cref="Held"/> where the answer rests on the given versions, or the given stores answer the same, which
    /// rests it on these versions; the <see cref="ChangedAnswer"/> otherwise.
    /// </summary>
    Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> versions);

    /// <summary>Whether the answer rests on the given versions; those of other types count for nothing.</summary>
    bool RestsOn(IReadOnlyCollection<TypeVersion> versions);

    /// <summary>The ids of the types whose versions the answer rests on.</summary>
    IReadOnlyCollection<Guid> Types();
}
