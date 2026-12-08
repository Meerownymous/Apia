namespace Apia.Identity;

/// <summary>
/// Lambda as Identity.
/// </summary>
public sealed class AsIdentity<TEntity>(Func<TEntity, Guid> inner) : IIdentity<TEntity>
{
    public Guid Of(TEntity entity) => inner(entity);
}