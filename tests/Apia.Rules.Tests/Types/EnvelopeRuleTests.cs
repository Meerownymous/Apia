using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class EnvelopeRuleTests
{
    private const string FACTS =
        """
        public interface IFact { bool Holds(); }
        public abstract class FactEnvelope(System.Func<bool> holds) : IFact { public bool Holds() => holds(); }

        """;

    private const string STORES =
        """
        public interface IStores { T Store<T>(); }
        public abstract class StoresEnvelope(IStores inner) : IStores { public T Store<T>() => inner.Store<T>(); }

        """;

    private const string LAMBDA_STORES =
        """
        public sealed class LambdaStores(System.Func<object> store) : IStores { public T Store<T>() => (T)store(); }

        """;

    [Fact]
    public void Rule_ReportsAClassBesideTheEnvelope() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public sealed class IsTrue : IFact { public bool Holds() => true; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsARecordBesideTheEnvelope() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public sealed record IsTrue(bool Held) : IFact { public bool Holds() => Held; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsANestedClassBesideTheEnvelope() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public static class Facts { private sealed class IsTrue : IFact { public bool Holds() => true; } }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassOfLambdas_WhereEveryMemberTakesOne() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public sealed class LambdaFact(System.Func<bool> holds) : IFact { public bool Holds() => holds(); }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnAbstractClassOfAnotherName() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public abstract class FactBase : IFact { public bool Holds() => true; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassThatIsGivenItsInterface() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                STORES +
                """
                public sealed class NotingStores(IStores inner) : IStores { public T Store<T>() => inner.Store<T>(); }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassThatIsGivenItsInterfaceByAFunction() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                STORES +
                """
                public sealed class LateStores(System.Func<IStores> inner) : IStores { public T Store<T>() => inner().Store<T>(); }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassBesideTheClassOfLambdas() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                STORES + LAMBDA_STORES +
                """
                public sealed class TextStores(string text) : IStores { public T Store<T>() => (T)(object)text; }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassOfLambdasInANamespaceOfItsOwn() =>
        Assert.Contains(
            "APIA1020",
            new ReportedIds(
                new EnvelopeRule(),
                STORES + LAMBDA_STORES +
                """
                namespace Own { public sealed class OwnStores(System.Func<object> store) : IStores { public T Store<T>() => (T)store(); } }
                """
            )
        );

    [Fact]
    public void Rule_PassesTheEnvelopeAndItsWearer() =>
        Assert.Empty(
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public sealed class IsTrue() : FactEnvelope(() => true);
                """
            )
        );

    [Fact]
    public void Rule_PassesTheClassOfLambdas_WhereAMemberIsGeneric() =>
        Assert.Empty(
            new ReportedIds(
                new EnvelopeRule(),
                STORES + LAMBDA_STORES +
                """
                public sealed class TextStores(string text) : StoresEnvelope(new LambdaStores(() => text));
                """
            )
        );

    [Fact]
    public void Rule_PassesAClassThatAnswersAGenericMemberByItself() =>
        Assert.Empty(
            new ReportedIds(
                new EnvelopeRule(),
                STORES +
                """
                public sealed class EmptyStores : IStores { public T Store<T>() => throw new System.InvalidOperationException(); }
                """
            )
        );

    [Fact]
    public void Rule_PassesAClassOfAnInterfaceWithoutEnvelope() =>
        Assert.Empty(
            new ReportedIds(
                new EnvelopeRule(),
                FACTS +
                """
                public interface IName { string Name(); } public sealed class Ada : IName { public string Name() => "Ada"; }
                """
            )
        );
}
