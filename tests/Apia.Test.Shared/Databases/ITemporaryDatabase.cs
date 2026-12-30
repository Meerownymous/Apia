namespace Apia.Test.Shared.Databases;

/// <summary>Database that only exists for a while.</summary>
public interface ITemporaryDatabase
{
    /// <summary>Creates the empty database.</summary>
    void Create();

    /// <summary>Deletes the database and everything in it.</summary>
    void Drop();
}
