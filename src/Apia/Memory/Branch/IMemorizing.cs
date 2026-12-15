namespace Apia.Memory.Branch;

/// <summary>The side of a memory that takes changes, each new branch a unit of work of its own.</summary>
public interface IMemorizing
{
    /// <summary>A new branch.</summary>
    IBranch NewBranch();
}
