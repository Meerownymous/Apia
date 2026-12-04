using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>Read access to the entities of a single type within a memory.</summary>
public interface IVault<T>
{
    /// <summary>The entity with the given id, or <see cref="NotFound"/> when the memory holds none.</summary>
    Task<OneOf<T, NotFound>> Entity(Guid id);

    /// <summary>Every entity of type T the memory holds.</summary>
    IAsyncEnumerable<T> All();

    /// <summary>
    /// Every entity of type T satisfying every one of the given conditions, and every entity of type T
    /// where none is given. This is the single channel through which a backend pushes filtering into
    /// its own query language, and it takes several conditions so that everything which narrows a read
    /// goes down it together: a caller's condition and the condition a scope states alike.
    /// <para>
    /// A condition is written in Apia's condition language, the subset of condition expressions every
    /// backend translates. The language holds:
    /// </para>
    /// <list type="bullet">
    /// <item>a member of the entity read;</item>
    /// <item>
    /// a value, meaning any piece that names no parameter, the entity read and the parameter of a
    /// lambda written inside the condition alike: however it is written, it reaches every backend as
    /// the value it evaluates to;
    /// </item>
    /// <item>a comparison of two of those with ==, !=, &lt;, &lt;=, &gt; or &gt;=;</item>
    /// <item>such comparisons joined with &amp;&amp; and ||, and negated with !;</item>
    /// <item>Contains, StartsWith and EndsWith over a string, asked with values;</item>
    /// <item>
    /// Contains over a collection of values, which answers whether one of them is a member's value.
    /// </item>
    /// </list>
    /// <para>
    /// A construct outside the language — a member of a member, arithmetic over a member, a method of
    /// its own, a choice, a type test, a lambda, a string read asked with a comparison rule — stops the
    /// read with a message naming that construct, on every backend alike, so that a condition one
    /// backend translates and another evaluates in process reaches neither and green in RAM means
    /// green on Postgres — see
    /// docs/adr/0005-every-backend-behaves-the-same.md and
    /// docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md. Narrow by what the
    /// language holds and work the rest out over what the read returns, or give the query an override.
    /// </para>
    /// <para>
    /// A time among those values reaches every backend as the clock time it stands for, its zone
    /// dropped, so that a condition over a <see cref="DateTime"/> in UTC answers everywhere — see
    /// docs/adr/0015-a-conditions-times-reach-a-backend-without-a-zone.md.
    /// </para>
    /// </summary>
    IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions);
}
