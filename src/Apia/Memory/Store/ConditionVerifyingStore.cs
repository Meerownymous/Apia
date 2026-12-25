using Apia.Memory.Entities;

namespace Apia.Memory.Store;

/// <summary>
/// The given store, which refuses a condition outside Apia's condition language and names the part at fault.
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
