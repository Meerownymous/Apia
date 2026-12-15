using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>An identity of the id that the given function makes on first use.</summary>
public abstract class IdentityEnvelope<TEntity>(Func<EntityId<TEntity>> id) : IIdentity<TEntity>
{
    private readonly Lazy<EntityId<TEntity>> known = new(id);

    /// <summary>An identity that the given expression states.</summary>
    public IdentityEnvelope(Expression<Func<TEntity, Guid>> statement)
        : this(() =>
            new EntityId<TEntity>(
                statement,
                statement.Compile()
            )
        )
    {
    }

    /// <summary>The identity that answers as the one given.</summary>
    public IdentityEnvelope(IIdentity<TEntity> inner) : this(() => inner) { }

    /// <summary>An identity that the given function makes on first use.</summary>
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
