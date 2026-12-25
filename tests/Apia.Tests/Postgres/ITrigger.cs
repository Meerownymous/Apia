namespace Apia.Tests.Postgres;

/// <summary>A trigger, which a database runs at each write to a table.</summary>
public interface ITrigger
{
    /// <summary>Creates the trigger, which runs at every later write.</summary>
    Task Create();
}
