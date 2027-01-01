namespace Apia.Tests.Postgres;

/// <summary>Damage made of a function.</summary>
public abstract class DamageEnvelope(Func<Task> happen) : IDamage
{
    public Task Happen() => happen();
}
