using System.Linq.Expressions;
using Apia.Composition;
using Apia.Identity;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>The given identities, each recording every id it resolves.</summary>
public sealed class RecordedIdentities(IIdentities inner, List<Guid> resolved) : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                _ =>
                    new EmptyIdentities()
                        .With(
                            new RecordedIdentity<T>(
                                new GivenIdentity<T>(inner),
                                resolved
                            )
                        )
                        .Identity<T>(),
                missing => missing
            );
}
