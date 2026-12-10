namespace Apia.Test.Shared.Databases;

/// <summary>A database that exists between its creation and its drop.</summary>
public interface ITemporaryDatabase
{
    /// <summary>Creates the database, empty.</summary>
    void Create();

    /// <summary>Drops the database together with everything in it.</summary>
    void Drop();
}
