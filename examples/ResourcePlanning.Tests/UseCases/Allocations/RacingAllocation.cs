using Apia.Memory;
using Apia.Memory.Branch;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations.Creation;

namespace ResourcePlanning.Tests.UseCases.Allocations;

/// <summary>Plans several wishes at once, all decided before the first one commits, and answers how many came true.</summary>
public sealed class RacingAllocation(IMemory memory)
    : UseCaseEnvelope<IReadOnlyCollection<AllocationCreation.Wish>, int>(async wishes =>
    {
        using var decisions = new CountdownEvent(wishes.Count);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // Held in a variable: every wish has to be on its way before the gate opens.
        var racingUseCases = wishes
            .Select(wish => Task.Run(() => ComesTrue(
                memory,
                wish,
                async () =>
                {
                    decisions.Signal();
                    await release.Task;
                }
            ))).ToList();
        // Every wish is decided before the gate opens.
        var decided = await Task.Run(() =>
            decisions.Wait(
                TimeSpan.FromSeconds(MAX_WAIT_SECONDS)
            )
        );
        release.SetResult();
        return decided
            ? (
                await Task.WhenAll(racingUseCases)
            ).Count(cameTrue => cameTrue)
            : throw new TimeoutException("A racing wish was refused before its commit.");
    })
{
    private const int MAX_WAIT_SECONDS = 30;

    /// <summary>Whether the wish comes true, its commit delayed by the given work.</summary>
    private static async Task<bool> ComesTrue(IMemory memory, AllocationCreation.Wish wish, Func<Task> workAhead) =>
        (
            await memory.ScopedUseCase(
                given => given.ManagerId,
                (scopedMemory, scopes) =>
                    new AllocationCreation(
                        new CommitDelayingMemorizing(
                            scopedMemory.Memorizing(),
                            workAhead
                        ),
                        scopes
                    )
            ).Run(wish)
        ).Match(allocation => true, _ => false, _ => false, _ => false, _ => false, _ => false);
}
