using Apia.Eluvion;
using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Npgsql;
using Replycate;
using Xunit;

namespace Apia.Tests.Eluvion;

public sealed class AnswerInTimeTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsDone_WhenTheStorageAnswers(IFreshMemories memories) =>
        Assert.Equal(
            new Done(),
            await new AnswerInTime<User>(
                memories.Memory(new EmptyWarps())
                    .Recall(),
                TimeSpan.FromSeconds(30),
                TimeProvider.System
            ).Yield(ValueTuple.Create())
        );

    [Fact]
    public async Task Yield_Throws_WhenTheStorageStaysSilent()
    {
        await Assert.ThrowsAsync<TimeoutException>(() =>
            new AnswerInTime<User>(
                new SilentMemory(new RamMemory(new ExampleBlueprint()))
                    .Recall(),
                TimeSpan.FromMilliseconds(20),
                TimeProvider.System
            ).Yield(ValueTuple.Create())
        );
    }

    [Fact]
    public async Task Yield_ThrowsTheFailure_WhenTheStorageIsGone()
    {
        await Assert.ThrowsAsync<NpgsqlException>(() =>
            new AnswerInTime<User>(
                new PostgresMemory("Host=localhost;Port=1;Database=none;Username=none;Password=none", new ExampleBlueprint())
                    .Recall(),
                TimeSpan.FromSeconds(30),
                TimeProvider.System
            ).Yield(ValueTuple.Create())
        );
    }

    [Fact]
    public async Task Yield_Ends_OnceItIsCancelled()
    {
        using var source = new CancellationTokenSource();
        var read = new AnswerInTime<User>(
            new SilentMemory(new RamMemory(new ExampleBlueprint()))
                .Recall(),
            TimeSpan.FromMinutes(5),
            TimeProvider.System
        ).Yield(ValueTuple.Create(), source.Token);
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
    }
}
