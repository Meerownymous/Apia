using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>A question a branch asked, kept with its answer and the commits of every entity type the answer rests on.</summary>
public interface IQuestion
{
    /// <summary>
    /// <see cref="Held"/> where the given commits, read from the given stores, record no write of a type the answer
    /// rests on since the answer was last confirmed, or where the question asked again over those stores, beside the
    /// branch's staged changes as they stood when it was first asked, answers the same, which confirms the answer at
    /// those commits; the changed answer naming the query otherwise.
    /// </summary>
    Task<OneOf<Held, ChangedAnswer>> Confirmation(IStores stores, IReadOnlyCollection<TypeCommit> commits);

    /// <summary>
    /// <see cref="Held"/> where the given commits record no write of a type the answer rests on since the answer was
    /// last confirmed; the changed answer naming the query otherwise, which asking again may still confirm.
    /// </summary>
    OneOf<Held, ChangedAnswer> Standing(IReadOnlyCollection<TypeCommit> commits);

    /// <summary>The ids that the <see cref="TypeCommit"/> records name the entity types the answer rests on by.</summary>
    IReadOnlyCollection<Guid> Types();
}
