using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The staged changes of a branch, one entry per entity type it has touched, and the questions it asked; commit steps read them.</summary>
public interface IStagings
{
    /// <summary>
    /// The staged saves, removals and reads for entities of type T, empty until the branch touches the type.
    /// </summary>
    IStagedEntries<T> Entries<T>();

    /// <summary>
    /// The staged changes of every entity type the branch touched, over the given stores; a commit step
    /// compares and writes them.
    /// </summary>
    IReadOnlyCollection<IStagedChanges> Changes(IStores stores);

    /// <summary>The questions the branch asked, in the order asked, for the commit to ask again.</summary>
    IReadOnlyCollection<IQuestion> Questions();

    /// <summary>Keeps the given question among those the commit asks again.</summary>
    void Remember(IQuestion question);

    /// <summary>A copy of the staged changes as they stand now, untouched by what the branch stages later, holding no questions.</summary>
    IStagings Snapshot();
}
