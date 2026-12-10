using Apia.Rules.Names;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class InterfaceNounRuleTests
{
    [Fact]
    public void Rule_ReportsAClassNamedLikeItsInterface() =>
        Assert.Contains(
            "APIA4001",
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public interface IBlob { string Name(); }
                public sealed class Blob : IBlob { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsTheSingularOfAPluralInterface() =>
        Assert.Contains(
            "APIA4001",
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public interface IBlueprints { string Name(); }
                public sealed class Blueprint<T> : IBlueprints { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassInTheOtherNumber() =>
        Assert.Contains(
            "APIA4001",
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public interface IStore { string Name(); }
                public sealed class FileStores : IStore { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassWithoutTheNoun() =>
        Assert.Contains(
            "APIA4001",
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public interface IEntities { string Name(); }
                public sealed class FileVault : IEntities { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsTheWearerOfAnEnvelope() =>
        Assert.Contains(
            "APIA4001",
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public interface IStore { string Name(); }
                public abstract class StoreEnvelope : IStore { public string Name() => "Ada"; }
                public sealed class Shelf : StoreEnvelope;
                """
            )
        );

    [Theory]
    [InlineData("IStore", "FileStore")]
    [InlineData("IStore", "StoreEnvelope")]
    [InlineData("IStores", "FileStores")]
    [InlineData("IIdentities", "IdentitiesWith")]
    [InlineData("IAllEntities", "AllStoredEntities")]
    public void Rule_PassesAClassCarryingTheNoun(string contract, string named) =>
        Assert.Empty(
            new ReportedIds(
                new InterfaceNounRule(),
                $$"""
                public interface {{contract}} { string Name(); }
                public class {{named}} : {{contract}} { public string Name() => "Ada"; }
                """
            )
        );

    [Theory]
    [InlineData("ICondition", "AlwaysTrue")]
    [InlineData("IUseCase", "PostTagging")]
    [InlineData("IPlantable", "Seed")]
    public void Rule_PassesAClassNamedForAFactOrADeed(string contract, string named) =>
        Assert.Empty(
            new ReportedIds(
                new InterfaceNounRule(),
                $$"""
                public interface {{contract}} { string Name(); }
                public sealed class {{named}} : {{contract}} { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceOfTheSystem() =>
        Assert.Empty(
            new ReportedIds(
                new InterfaceNounRule(),
                """
                public sealed class Lease : System.IDisposable { public void Dispose() { } }
                """
            )
        );
}
