using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A question that was asked, its answer resting on versions of entity types.</summary>
public interface IQuestion
{
    /// <summary>
    /// <see cref="Held"/> where the answer rests on the given versions, or where the question asked again over the
    /// given stores is answered the same, so that it rests on them from now on; the <see cref="ChangedAnswer"/>
    /// otherwise.
    /// </summary>
    Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> versions);

    /// <summary>Whether the answer rests on the given versions; those of other types count for nothing.</summary>
    bool RestsOn(IReadOnlyCollection<TypeVersion> versions);

    /// <summary>The types whose versions the answer rests on, as a <see cref="TypeVersion"/> names them.</summary>
    IReadOnlyCollection<Guid> Types();
}
