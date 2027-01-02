using System.Runtime.CompilerServices;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory;

/// <summary>Memory whose reads and commits never end.</summary>
public sealed class SilentMemory(IMemory inner) : MemoryEnvelope(
    () => new AsRecall(new SilentAllEntities()),
    () => new SilentMemorizing(inner.Memorizing())
)
{
    /// <summary>Entities of all kinds that no read ever finds.</summary>
    private sealed class SilentAllEntities : IAllEntities
    {
        public IEntities<T> Entities<T>() => new SilentEntities<T>();
    }

    /// <summary>Entities that no read ever finds.</summary>
    private sealed class SilentEntities<T>() : EntitiesEnvelope<T>(
        _ => new TaskCompletionSource<OneOf<T, Replycate.NoSuch<Guid>>>().Task,
        () => Silence(),
        _ => Silence()
    )
    {
        private static async IAsyncEnumerable<T> Silence([EnumeratorCancellation] CancellationToken cancel = default)
        {
            await Task.Delay(Timeout.Infinite, cancel);
            yield break;
        }
    }

    /// <summary>Memorizing whose branches never read or commit anything.</summary>
    private sealed class SilentMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
        new SilentBranch(inner.NewBranch())
    );

    /// <summary>Branch that never reads or commits anything.</summary>
    private sealed class SilentBranch(IBranch inner) : BranchEnvelope(
        inner,
        () => new AsRecall(new SilentAllEntities()),
        () => new TaskCompletionSource<OneOf<Committed, Stale>>().Task
    );
}
