using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class InterfaceCountRuleTests
{
    [Fact]
    public void Rule_ReportsAClassWithTwoInterfaces()
        => Assert.Contains(
            "APIA1002",
            new ReportedIds(
                new InterfaceCountRule(),
                """
                public interface IName { string Name(); }
                public interface IAge { int Age(); }
                public sealed class Person : IName, IAge
                {
                    public string Name() => "Ada";
                    public int Age() => 36;
                }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAClassAddingAnInterfaceToItsBaseClass()
        => Assert.Contains(
            "APIA1002",
            new ReportedIds(
                new InterfaceCountRule(),
                """
                public interface IName { string Name(); }
                public interface IAge { int Age(); }
                public abstract class Named : IName { public string Name() => "Ada"; }
                public sealed class Person : Named, IAge { public int Age() => 36; }
                """
            )
        );

    [Fact]
    public void Rule_PassesADerivedRecordWithOneInterface()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceCountRule(),
                """
                public interface IName { string Name(); }
                public record Named(string Given);
                public sealed record Person(string Given) : Named(Given), IName
                {
                    public string Name() => Given;
                }
                """
            )
        );

    [Fact]
    public void Rule_PassesARecordWithOneInterface()
        => Assert.Empty(
            new ReportedIds(
                new InterfaceCountRule(),
                """
                public interface IName { string Name(); }
                public sealed record Person(string Given) : IName
                {
                    public string Name() => Given;
                }
                """
            )
        );
}
