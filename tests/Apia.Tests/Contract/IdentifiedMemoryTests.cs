using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>
/// What a memory composed from identities alone promises on every backend, each type's id declared once as a
/// member.
/// </summary>
public sealed class IdentifiedMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(IdentifiedBackends))]
    public async Task Vault_Entity_ReturnsTheEntity_UnderTheIdItsMemberHolds(IIdentifiedMemories memories)
    {
        var memory = memories.Memory(
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await memory.Recall()
                .Vault<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(IdentifiedBackends))]
    public async Task Vault_Entity_ReturnsTheEntity_WhenEveryTypesIdentityIsListed(IIdentifiedMemories memories)
    {
        var memory = memories.Memory(
            new IdentityFor<User>(user => user.UserId),
            new IdentityFor<Post>(post => post.PostId)
        );
        var post = new Post(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "hello",
            0,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        );
        var branch = memory.Branches()
            .Branch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            post,
            await memory.Recall()
                .Vault<Post>()
                .Entity(post.PostId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(IdentifiedBackends))]
    public async Task Vault_Entity_ReturnsTheEntity_UnderAMemberItsBaseDeclares(IIdentifiedMemories memories)
    {
        var memory = memories.Memory(
            new EmptyIdentities()
                .With<Photo>(photo => photo.MediumId)
        );
        var photo = new Photo(Guid.NewGuid());
        var branch = memory.Branches()
            .Branch();
        await branch.Save(photo);
        await branch.Commit();

        Assert.Equal(
            photo,
            await memory.Recall()
                .Vault<Photo>()
                .Entity(photo.MediumId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(IdentifiedBackends))]
    public async Task Branch_Commit_IsStale_WhenAnotherBranchWroteWhatItRead(IIdentifiedMemories memories)
    {
        var memory = memories.Memory(
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var seeding = memory.Branches()
            .Branch();
        await seeding.Save(ada);
        await seeding.Commit();
        var reading = memory.Branches()
            .Branch();
        await reading.Recall()
            .Vault<User>()
            .Entity(ada.UserId);
        var writing = memory.Branches()
            .Branch();
        await writing.Save(ada with { Username = "Grace" });
        await writing.Commit();
        await reading.Save(ada with { Username = "Ralph" });

        Assert.True(
            await reading.Commit()
                .Match(_ => false, _ => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(IdentifiedBackends))]
    public async Task Branch_Commit_Fails_ForATypeNoIdentityWasGivenFor(IIdentifiedMemories memories)
    {
        var branch = memories.Memory(
            new EmptyIdentities()
                .With<User>(user => user.UserId)
        )
            .Branches()
            .Branch();

        Assert.Contains(
            "No identity was given for Note",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                {
                    await branch.Save(
                        new Note(Guid.NewGuid(), "nobody gave an identity")
                    );
                    await branch.Commit();
                })
            ).Message
        );
    }
}
