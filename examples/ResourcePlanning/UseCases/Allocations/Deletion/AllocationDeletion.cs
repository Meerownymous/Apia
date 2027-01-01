using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using OneOf;
using OneOf.Types;
using Replycate;

namespace ResourcePlanning.UseCases.Allocations.Deletion;

/// <summary>Deletes an allocation if the scopes allow it.</summary>
public sealed class AllocationDeletion(IMemorizing memorizing, IScopes scopes)
    : UseCaseEnvelope<AllocationDeletion.Wish, OneOf<Success, NoSuchAllocation, Conflict>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var allocation = await branch.Recall()
            .Entities<Allocation>()
            .Entity(wish.AllocationId);
        return await answer
            .Require(
                allocation.Match(
                    new EntityScope<Allocation>(scopes).CanDelete,
                    _ => false
                ),
                () => new NoSuchAllocation(wish.AllocationId)
            ).Then(async () =>
            {
                await branch.Delete<Allocation>(wish.AllocationId);
                return await branch.Commit() is { Value: Stale }
                    ? new Conflict("The allocation or your team changed in the meantime. Try again.")
                    : new Success();
            });
    })
{
    /// <summary>Manager's wish to delete an allocation.</summary>
    public sealed record Wish(Guid ManagerId, Guid AllocationId);
}
