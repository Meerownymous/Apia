using Apia.Rules.Types;
using Xunit;

namespace Apia.Rules.Tests.Types;

public sealed class ClassArgumentRuleTests
{
    [Fact]
    public void Rule_ReportsAClassAsTypeArgument() =>
        Assert.Contains(
            "APIA1019",
            new ReportedIds(
                new ClassArgumentRule(),
                """
                public interface IBlob { int Size(); }
                public sealed class AsBlob : IBlob { public int Size() => 0; }
                public sealed class Blobs { public System.Collections.Generic.List<AsBlob> All() => new(); }
                """
            )
        );

    [Fact]
    public void Rule_ReportsAnAbstractClassAsTypeArgument() =>
        Assert.Contains(
            "APIA1019",
            new ReportedIds(
                new ClassArgumentRule(),
                """
                public abstract class BlobEnvelope { public int Size() => 0; }
                public sealed class Blobs { public System.Collections.Generic.List<BlobEnvelope> All() => new(); }
                """
            )
        );

    [Fact]
    public void Rule_PassesAnInterfaceAsTypeArgument() =>
        Assert.Empty(
            new ReportedIds(
                new ClassArgumentRule(),
                """
                public interface IBlob { int Size(); }
                public sealed class Blobs { public System.Collections.Generic.List<IBlob> All() => new(); }
                """
            )
        );

    [Fact]
    public void Rule_PassesARecordAsTypeArgument() =>
        Assert.Empty(
            new ReportedIds(
                new ClassArgumentRule(),
                """
                public sealed record Post(string Text);
                public sealed class Posts { public System.Collections.Generic.List<Post> All() => new(); }
                """
            )
        );

    [Fact]
    public void Rule_PassesAClassOfTheSdkAsTypeArgument() =>
        Assert.Empty(
            new ReportedIds(
                new ClassArgumentRule(),
                "public sealed class Texts { public System.Collections.Generic.List<string> All() => new(); }"
            )
        );
}
