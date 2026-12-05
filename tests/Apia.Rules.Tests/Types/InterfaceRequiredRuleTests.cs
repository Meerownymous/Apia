using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class InterfaceRequiredRuleTests
{
    [Fact]
    public void Rule_ReportsAClassWithoutInterface()
        => Assert.Contains(
            "APIA1003",
            new ReportedIds(
                new InterfaceRequiredRule(),
                "public sealed class Person { public string Name() => \"Ada\"; }"
            )
        );

    [Fact]
    public void Rule_ReportsARecordWithBehaviourAndWithoutInterface()
        => Assert.Contains(
            "APIA1003",
            new ReportedIds(
                new InterfaceRequiredRule(),
                "public sealed record Person(string Given) { public string Name() => Given; }"
            )
        );

    [Fact]
    public void Rule_ReportsARecordWithComputedPropertyAndWithoutInterface()
        => Assert.Contains(
            "APIA1003",
            new ReportedIds(
                new InterfaceRequiredRule(),
                "public sealed record Person(string Given) { public string Shouted => Given.ToUpper(); }"
            )
        );

    [Fact]
    public void Rule_ReportsADerivedRecordWithBehaviourAndWithoutInterface()
        => Assert.Contains(
            "APIA1003",
            new ReportedIds(
                new InterfaceRequiredRule(),
                """
                public record Named(string Given);
                public sealed record Person(string Given) : Named(Given) { public string Name() => Given; }
                """
            )
        );

    [Fact]
    public void Rule_PassesAClassWithInterface()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceRequiredRule(),
                """
                public interface IName { string Name(); }
                public sealed class Person : IName { public string Name() => "Ada"; }
                """
            )
        );

    [Fact]
    public void Rule_PassesARecordThatCarriesValues()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceRequiredRule(),
                "public sealed record Person(string Given, int Age);"
            )
        );

    [Fact]
    public void Rule_PassesATestClass()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceRequiredRule(),
                """
                public sealed class PersonTests
                {
                    [Xunit.Fact]
                    public void Person_IsNamed() => Xunit.Assert.True(true);
                }
                """
            )
        );
}
