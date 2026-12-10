using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings, one for each entity type, and the questions they rest on.</summary>
public interface IStagings
{
    /// <summary>The staging of entities of type T.</summary>
    IStaging<T> Staging<T>();

    /// <summary>What every staging holds, as one write into the given stores.</summary>
    IStagedChanges Changes(IStores stores);

    /// <summary>Notes a question that what is staged rests on.</summary>
    void Note(IQuestion question);

    /// <summary>The questions noted, in their order.</summary>
    IReadOnlyCollection<IQuestion> Questions();

    /// <summary>The saves and removals of every staging as they stand now, in stagings of their own that rest on nothing.</summary>
    IStagings Snapshot();
}
