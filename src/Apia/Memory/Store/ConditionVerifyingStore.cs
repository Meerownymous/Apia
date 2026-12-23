using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given store, read only by conditions in Apia's condition language; any other throws, naming the construct.
/// </summary>
public sealed class ConditionVerifyingStore<T>(IStore<T> inner)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        inner.All,
        conditions =>
            inner.Matching(
                conditions.Select(condition =>
                    new LanguageVerifyingCondition<T>(condition)
                        .Statement()
                ).ToArray()
            ),
        inner.Write
    );
