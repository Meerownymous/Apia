using Apia.File;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Postgres;
using Npgsql;
using Xunit;

namespace Apia.Tests.Query;

public sealed class IsBackendReachableQueryTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Result_IsTrue_WhenTheBackendAnswers(IFreshMemories memories)
    {
        Assert.True(
            await memories.Memory(new EmptyWarps())
                .Recall()
                .Projection(new IsBackendReachableQuery<User>())
        );
    }

    [Fact]
    public async Task Result_Throws_WhenPostgresDoesNotAnswer()
    {
        await Assert.ThrowsAsync<NpgsqlException>(() =>
            new PostgresMemory("Host=localhost;Port=1;Database=none;Username=none;Password=none", new ExampleBlueprint())
                .Recall()
                .Projection(new IsBackendReachableQuery<User>())
        );
    }

    [SkippableFact]
    public async Task Result_Throws_OnceTheDatabaseIsGone()
    {
        var variable = $"APIA_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(
            variable,
            new PostgresServer()
                .ConnectionString()
        );
        var database = new TemporaryPostgresDatabase(variable);
        database.Create();
        var recall = new PostgresMemory(
            new EnvironmentVariables()
                .GetValueOrDefault(variable, ""),
            new ExampleBlueprint()
        ).Recall();
        await recall.Projection(new IsBackendReachableQuery<User>());
        database.Drop();

        await Assert.ThrowsAnyAsync<NpgsqlException>(() =>
            recall.Projection(new IsBackendReachableQuery<User>())
        );
    }

    [SkippableFact]
    public async Task Result_Throws_OnceThePoolIsUsedUp()
    {
        await using var documents = new ExampleDocumentStore(
            $"{new PostgresServer().ConnectionString()};Maximum Pool Size=1;Timeout=1"
        );
        var recall = new ExamplePostgresMemory(documents)
            .Recall();
        await recall.Projection(new IsBackendReachableQuery<User>());
        await using var session = documents.LightweightSession();
        await session.BeginTransactionAsync(CancellationToken.None);

        await Assert.ThrowsAnyAsync<NpgsqlException>(() =>
            recall.Projection(new IsBackendReachableQuery<User>())
        );
    }

    [Fact]
    public async Task Result_Throws_OnceAFileReplacesTheDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
        var recall = new FileMemory(directory, new ExampleBlueprint())
            .Recall();
        await recall.Projection(new IsBackendReachableQuery<User>());
        Directory.Delete(directory, true);
        await System.IO.File.WriteAllTextAsync(directory, "no directory");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            recall.Projection(new IsBackendReachableQuery<User>())
        );
    }
}
