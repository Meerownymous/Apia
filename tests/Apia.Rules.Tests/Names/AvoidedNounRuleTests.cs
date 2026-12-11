using Apia.Rules.Names;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Apia.Rules.Tests.Names;

public sealed class AvoidedNounRuleTests
{
    [Theory]
    [InlineData("public class PostHandler { }")]
    [InlineData("public class PostProducer { }")]
    [InlineData("public class PostFactory { }")]
    [InlineData("public interface IPostFactory { }")]
    [InlineData("public record PostHandler(int Id);")]
    [InlineData("public struct PostHandler { }")]
    [InlineData("public class Factory { }")]
    public void Rule_ReportsATypeEndingInAnAvoidedNoun(string snippet) =>
        Assert.Contains(
            "APIA4007",
            new ReportedIds(new AvoidedNounRule(), snippet)
        );

    [Theory]
    [InlineData("public class PostTagging { }")]
    [InlineData("public class HandlerPosts { }")]
    [InlineData("public class Handling { }")]
    [InlineData("public class Factorial { }")]
    [InlineData("public class Post { public void Handler() { } }")]
    public void Rule_PassesATypeThatEndsInAnotherWord(string snippet) =>
        Assert.Empty(
            new ReportedIds(new AvoidedNounRule(), snippet)
        );

    [Fact]
    public void Rule_Fails() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            new AvoidedNounRule().SupportedDiagnostics[0].DefaultSeverity
        );
}
