using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises of two entities that share a name in different namespaces.</summary>
public sealed class SharedNameTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsEachEntity_WhereBothStandUnderOneId(ITheoryMemory backend)
    {
        var memory = new SharedNameBlueprint()
            .In(backend);
        var id = Guid.NewGuid();
        var buyer = new Entities.Sales.Customer(id, "Ada");
        var recipient = new Entities.Shipping.Customer(id, "1 Main Street");
        await memory.CommitOrThrow(async branch =>
        {
            await branch.Save(buyer);
            await branch.Save(recipient);
        });
        var foundBuyer = await memory.Entities<Entities.Sales.Customer>()
            .EntityOrThrow(id);

        Assert.Equal(
            (buyer, recipient),
            (
                foundBuyer,
                await memory.Entities<Entities.Shipping.Customer>()
                    .EntityOrThrow(id)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsEachGenericEntity_WhereTheirArgumentsShareAName(ITheoryMemory backend)
    {
        var memory = new SharedNameBlueprint()
            .In(backend);
        var id = Guid.NewGuid();
        var buyer = new Draft<Entities.Sales.Customer>(
            id,
            new Entities.Sales.Customer(Guid.NewGuid(), "Ada")
        );
        var recipient = new Draft<Entities.Shipping.Customer>(
            id,
            new Entities.Shipping.Customer(Guid.NewGuid(), "1 Main Street")
        );
        await memory.CommitOrThrow(async branch =>
        {
            await branch.Save(buyer);
            await branch.Save(recipient);
        });
        var foundBuyer = await memory.Entities<Draft<Entities.Sales.Customer>>()
            .EntityOrThrow(id);

        Assert.Equal(
            (buyer, recipient),
            (
                foundBuyer,
                await memory.Entities<Draft<Entities.Shipping.Customer>>()
                    .EntityOrThrow(id)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Commit_Commits_WhereAnEntityOfTheSameNameWasSavedSinceTheQuestion(ITheoryMemory backend)
    {
        var memory = new SharedNameBlueprint()
            .In(backend);
        var branch = memory.NewBranch();
        await branch.Entities<Entities.Sales.Customer>()
            .All()
            .CountAsync();
        await memory.CommitOrThrow(overtakingBranch =>
            overtakingBranch.Save(
                new Entities.Shipping.Customer(Guid.NewGuid(), "1 Main Street")
            )
        );
        await branch.Save(
            new Entities.Sales.Customer(Guid.NewGuid(), "Ada")
        );

        Assert.True(
            await branch.Commit()
                .Match(committed => true, _ => false)
        );
    }
}
