namespace Apia;

public interface IMemory
{
    IAggregateSource<T> Aggregate<T>();
    IProjectionSource<T> Projection<T>();
    IVault<T> Vault<T>();
    IBranch Branch();
}
