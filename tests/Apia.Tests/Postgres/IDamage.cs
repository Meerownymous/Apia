namespace Apia.Tests.Postgres;

/// <summary>Damage to data stored in a database.</summary>
public interface IDamage
{
    /// <summary>Damages everything stored now.</summary>
    Task Happen();
}
