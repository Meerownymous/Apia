using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Ram;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a memory of every backend promises about the texts of its entities.</summary>
public sealed class TextTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForATextHoldingANul(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new Note(Guid.NewGuid(), "a\0b")
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForATextHoldingHalfASurrogatePair(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new Note(Guid.NewGuid(), "a\ud800b")
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForASurrogatePairInReverse(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new Note(Guid.NewGuid(), "a\udc00\ud800b")
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForALetterThatIsANul(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Sign>(sign => sign.SignId)
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new Sign(Guid.NewGuid(), '\0', new Dictionary<string, string>())
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForAKeyHoldingANul(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Sign>(sign => sign.SignId)
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new Sign(Guid.NewGuid(), 'A', new Dictionary<string, string> { ["a\0b"] = "alpha" })
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_Fails_ForABlobWhoseDetailsHoldANul(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Note>(
                note => note.NoteId,
                new BlobFeature(new RamContents())
            )
        )
            .Branches()
            .Branch();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            branch.Save(
                new AsBlob<Note>(
                    new Note(Guid.NewGuid(), "a\0b"),
                    new GivenContent(new MemoryStream())
                )
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Branch_Save_NamesTheText_ThatItRefuses(ITheoryMemory memories)
    {
        var branch = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        )
            .Branches()
            .Branch();

        Assert.Contains(
            "The Note holds a text at $.Text",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(async () => await
                    branch.Save(
                        new Note(Guid.NewGuid(), "a\0b")
                    )
                )
            ).Message
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Entity_ReturnsTheText_WithASurrogatePair(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        );
        var smile = new Note(Guid.NewGuid(), "a\U0001F600b");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(smile);
        await branch.Commit();

        Assert.Equal(
            smile,
            await memory.Entity<Note>(smile.NoteId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_Fails_ForATextHoldingANul(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        );

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            memory.Matching<Note>(note => note.Text == "a\0b")
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_Fails_ForATextToContainHoldingHalfASurrogatePair(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        );

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            memory.Matching<Note>(note => note.Text.Contains("a\ud800b"))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_Fails_ForOneOfSeveralTextsHoldingANul(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Note>(note => note.NoteId)
        );
        var texts = new[] { "hello", "a\0b" };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await
            memory.Matching<Note>(note => texts.Contains(note.Text))
                .ToListAsync()
        );
    }
}
