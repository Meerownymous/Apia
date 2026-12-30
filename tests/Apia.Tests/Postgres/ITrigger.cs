namespace Apia.Tests.Postgres;

/// <summary>Trigger that a database runs at each write to a table.</summary>
public interface ITrigger
{
    /// <summary>Creates the trigger, which then runs at every write.</summary>
    Task Create();
}
