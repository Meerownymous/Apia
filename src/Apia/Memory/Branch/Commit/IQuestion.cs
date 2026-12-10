using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A question that was asked, kept with its answer and the versions of the entity types the answer rests on.</summary>
public interface IQuestion
{
    /// <summary>
    /// <see cref="Held"/> where the types stand at the versions the answer rests on, or where the question asked
    /// again over the given stores is answered the same, so that the answer rests on the given versions from now on;
    /// the <see cref="ChangedAnswer"/> otherwise.
    /// </summary>
    Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeVersion> versions);

    /// <summary>
    /// <see cref="Held"/> where the types stand at the versions the answer rests on; the <see cref="ChangedAnswer"/>
    /// otherwise, which a <see cref="Confirmation"/> may still find held.
    /// </summary>
    OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeVersion> versions);

    /// <summary>The ids of the entity types the answer rests on, as a <see cref="TypeVersion"/> names them.</summary>
    IReadOnlyCollection<Guid> Types();
}
