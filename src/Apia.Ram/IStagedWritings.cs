using Apia.Memory.Branch.Commit;

namespace Apia.Ram;

/// <summary>The writings the stores of a memory in process stage, written together once a commit publishes them.</summary>
public interface IStagedWritings
{
    /// <summary>Takes this writing, to be written when these writings are published.</summary>
    void Stage(IWriting writing);

    /// <summary>Writes every staged writing in the order it was staged, and leaves none staged.</summary>
    Task Publish();

    /// <summary>Drops every staged writing unwritten; a stale or failed commit calls it.</summary>
    Task Discard();
}
