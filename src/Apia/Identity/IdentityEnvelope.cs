using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>Identity whose id the function defines on first use.</summary>
public abstract class IdentityEnvelope<TEntity>(Func<EntityId<TEntity>> id) : IIdentity<TEntity>
{
    private readonly Lazy<EntityId<TEntity>> known = new(id);

    /// <summary>Identity whose id the expression reads.</summary>
    public IdentityEnvelope(Expression<Func<TEntity, Guid>> statement)
        : this(() =>
            new EntityId<TEntity>(
                statement,
                statement.Compile()
            )
        )
    {
    }

    /// <summary>Identity that behaves as the given one.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(() => inner) { }

    /// <summary>Identity, made by the function on first use.</summary>
    public IdentityEnvelope(Func<IIdentity<TEntity>> inner)
        : this(
            new Lazy<IIdentity<TEntity>>(inner)
        )
    {
    }

    private IdentityEnvelope(Lazy<IIdentity<TEntity>> inner)
        : this(() =>
            new EntityId<TEntity>(
                inner.Value.Statement(),
                inner.Value.Of
            )
        )
    {
    }

    public Guid Of(TEntity entity) => known.Value.EntityAsId(entity);

    public Expression<Func<TEntity, Guid>> Statement() => known.Value.Expression;
}
