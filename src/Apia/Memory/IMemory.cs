using Apia.Memory.Scope;
using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>
/// The one object that an application's state goes through, read by a recall and changed by branches.
/// </summary>
public interface IMemory
{
    /// <summary>The side that reads what this memory has stored.</summary>
    IRecall Recall();

    /// <summary>The side that changes what this memory has stored.</summary>
    IMemorizing Memorizing();

    /// <summary>This memory, limited to what the given scopes let a caller see and change.</summary>
    IMemory Scoped(IScopes scopes);
}
