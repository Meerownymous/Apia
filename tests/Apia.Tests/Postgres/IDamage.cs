namespace Apia.Tests.Postgres;

/// <summary>Harm to what a database has stored.</summary>
public interface IDamage
{
    /// <summary>Does the harm to all that is stored by now.</summary>
    Task Happen();
}
