namespace Apia.Tests.Postgres;

/// <summary>Work that a database does by itself at each write to a table.</summary>
public interface ITrigger
{
    /// <summary>Creates the trigger, which holds for every write from then on.</summary>
    Task Create();
}
