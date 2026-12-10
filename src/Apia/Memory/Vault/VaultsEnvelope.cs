namespace Apia.Memory.Vault;

/// <summary>Answers as the given <see cref="IVaults"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class VaultsEnvelope : IVaults
{
    private readonly IVaults inner;

    /// <summary>Answers as the one given.</summary>
    public VaultsEnvelope(IVaults inner) => this.inner = inner;

    public IVault<T> Vault<T>() => inner.Vault<T>();
}
