using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>
/// The one object all state of a bounded context goes through: a recall for use cases that read, branches for
/// use cases that write.
/// </summary>
/// <remarks>
/// Compose it once per bounded context (RamMemory for tests and prototypes, FileMemory, PostgresMemory) and
/// give each use case the side it needs. The use cases stay the same on every backend.
/// </remarks>
public interface IMemory
{
    /// <summary>What this memory gives back; hand it to a use case that only reads.</summary>
    IRecall Recall();

    /// <summary>
    /// Where writing starts; hand it to a use case that writes, which reads through its branch so that the
    /// commit protects its decisions.
    /// </summary>
    IBranches Branches();
}
