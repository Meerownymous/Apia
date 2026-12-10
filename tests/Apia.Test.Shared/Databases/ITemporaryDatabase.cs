namespace Apia.Test.Shared.Databases;

/// <summary>A database that exists for as long as tests need it.</summary>
public interface ITemporaryDatabase
{
    /// <summary>Creates the database and has the tests run against it.</summary>
    void Create();

    /// <summary>Drops the database together with everything the tests left in it.</summary>
    void Drop();
}
