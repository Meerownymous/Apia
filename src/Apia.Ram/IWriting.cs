namespace Apia.Ram;

/// <summary>Saves and removals of entities.</summary>
public interface IWriting
{
    /// <summary>Writes the saves and removals, once.</summary>
    Task Write();
}
