namespace Apia.Ram;

/// <summary>Changes of entities, waiting to be written.</summary>
public interface IWriting
{
    /// <summary>Writes the changes.</summary>
    Task Write();
}
