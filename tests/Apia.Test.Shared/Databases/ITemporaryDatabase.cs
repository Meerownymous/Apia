namespace Apia.Test.Shared.Databases;

/// <summary>A database that exists only for a time, for example for one test run.</summary>
public interface ITemporaryDatabase
{
    /// <summary>Creates the database without any content.</summary>
    void Create();

    /// <summary>Deletes the database and everything in it.</summary>
    void Drop();
}
