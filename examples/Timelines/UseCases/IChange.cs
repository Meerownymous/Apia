using Apia.Memory.Branch;

namespace Timelines.UseCases;

/// <summary>A change that several use cases make.</summary>
public interface IChange
{
    /// <summary>Stages the change into the branch, whose commit stays the caller's.</summary>
    Task Stage(IBranch branch);
}
