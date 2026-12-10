namespace Apia.Ram;

/// <summary>A write held back until the memory's commit publishes it, its ids resolved and its reads compared.</summary>
public interface IWriting
{
    /// <summary>Writes what this stands for, once.</summary>
    Task Write();
}
