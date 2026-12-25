namespace Apia.Memory.Branch;

/// <summary>The side of a memory that takes changes, where each new branch is a unit of work.</summary>
public interface IMemorizing
{
    /// <summary>A new branch.</summary>
    IBranch NewBranch();
}
