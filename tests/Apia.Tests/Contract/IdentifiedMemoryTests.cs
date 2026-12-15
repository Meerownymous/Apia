using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises when its identities name each id as a member.</summary>
public sealed class IdentifiedMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsTheEntity_UnderTheIdItsMemberHolds(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.NewBranch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await memory.Entities<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsTheEntity_WhenEveryEntitysIdentityIsListed(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId),
            new EntityBlueprint<Post>(post => post.PostId)
        );
        var post = new Post(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "hello",
            0,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        );
        var branch = memory.NewBranch();
        await branch.Save(post);
        await branch.Commit();

        Assert.Equal(
            post,
            await memory.Entities<Post>()
                .Entity(post.PostId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsTheEntity_UnderAMemberItsBaseDeclares(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Photo>(photo => photo.MediumId)
        );
        var photo = new Photo(Guid.NewGuid());
        var branch = memory.NewBranch();
        await branch.Save(photo);
        await branch.Commit();

        Assert.Equal(
            photo,
            await memory.Entities<Photo>()
                .Entity(photo.MediumId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Commit_IsStale_WhenAnotherBranchWroteWhatItRead(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(ada);
        await seedingBranch.Commit();
        var readingBranch = memory.NewBranch();
        await readingBranch.Entities<User>()
            .Entity(ada.UserId);
        var writingBranch = memory.NewBranch();
        await writingBranch.Save(ada with { Username = "Grace" });
        await writingBranch.Commit();
        await readingBranch.Save(ada with { Username = "Ralph" });

        Assert.True(
            await readingBranch.Commit()
                .Match(_ => false, stale => true)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Commit_Fails_ForAnEntityNoIdentityWasGivenFor(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        ).NewBranch();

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

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_Fails_ForAnEntityNoIdentityWasGivenFor(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );

        Assert.Contains(
            "No identity was given for Note",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                    await memory.Entities<Note>()
                        .Entity(Guid.NewGuid())
                )
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_Fails_ForAnEntityNoIdentityWasGivenFor(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );

        Assert.Contains(
            "No identity was given for Note",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await
                    memory.Entities<Note>()
                        .Matching(note => note.Text == "hello")
                        .ToListAsync()
                )
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Entity_Fails_ForAnEntityNoIdentityWasGivenFor(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );

        Assert.Contains(
            "No identity was given for Note",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await
                    memory.NewBranch()
                        .Entities<Note>()
                        .Entity(Guid.NewGuid())
                )
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Delete_Fails_ForAnEntityNoIdentityWasGivenFor(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<User>(user => user.UserId)
        );

        Assert.Contains(
            "No identity was given for Note",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await
                    memory.NewBranch()
                        .Delete<Note>(Guid.NewGuid())
                )
            ).Message
        );
    }
}
