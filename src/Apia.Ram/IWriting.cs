namespace Apia.Ram;

/// <summary>Changes of entities that wait to be written.</summary>
public interface IWriting
{
    /// <summary>Writes the changes, once.</summary>
    Task Write();
}
