namespace Apia.Test.Shared.Databases;

/// <summary>Database to create and delete.</summary>
public interface IDatabase
{
    /// <summary>Creates the database.</summary>
    void Create();

    /// <summary>Deletes the database and everything in it.</summary>
    void Drop();
}
