namespace Apia.Tests.Postgres;

/// <summary>Damage to data that a database has stored.</summary>
public interface IDamage
{
    /// <summary>Damages everything that is stored now.</summary>
    Task Happen();
}
