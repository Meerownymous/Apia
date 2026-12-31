using Apia.File;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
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

    [Fact]
    public async Task Result_Throws_WhenTheDirectoryIsAFile()
    {
        await Assert.ThrowsAnyAsync<IOException>(() =>
            new FileMemory(typeof(User).Assembly.Location, new ExampleBlueprint())
                .Recall()
                .Projection(new IsBackendReachableQuery<User>())
        );
    }
}
