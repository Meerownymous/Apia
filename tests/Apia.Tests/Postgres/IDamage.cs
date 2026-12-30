namespace Apia.Tests.Postgres;

/// <summary>Damage to data stored in a database.</summary>
public interface IDamage
{
    /// <summary>Damages everything that is stored now.</summary>
    Task Happen();
}
