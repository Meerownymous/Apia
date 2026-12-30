using Apia.Memory.Scope;
using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>One object for all state of an application, read through a recall and changed through branches.</summary>
public interface IMemory
{
    /// <summary>Side that reads what is stored.</summary>
    IRecall Recall();

    /// <summary>Side that changes what is stored.</summary>
    IMemorizing Memorizing();

    /// <summary>Memory limited to what the scopes let a caller see and change.</summary>
    IMemory Scoped(IScopes scopes);
}
