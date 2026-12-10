namespace Apia.Ram;

/// <summary>A write that waits to be written, its ids resolved.</summary>
public interface IWriting
{
    /// <summary>Writes it, once.</summary>
    Task Write();
}
