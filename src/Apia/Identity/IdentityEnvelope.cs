using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>An identity that answers as the id the given function makes, once, when it is first asked.</summary>
public abstract class IdentityEnvelope<TEntity>(Func<EntityId<TEntity>> id) : IIdentity<TEntity>
{
    private readonly Lazy<EntityId<TEntity>> known = new(id);

    /// <summary>The identity stated by the given expression, a member identity where it reads a member of the entity.</summary>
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

    /// <summary>The identity that answers as the one the given function makes, once, when it is first asked.</summary>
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
