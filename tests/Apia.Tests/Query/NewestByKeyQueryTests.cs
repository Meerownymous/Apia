using Apia.Query;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Query;

public sealed class NewestByKeyQueryTests
{
    [Fact]
    public void ToString_NamesEveryValueItAsksWith() =>
        Assert.Equal(
            "NewestByKeyQuery { Entity = Apia.Tests.Entities.Post, Key = post => post.Content, Keys = [a, b], "
            + "Moment = post => DateTimeOffset.UnixEpoch, Start = 1970-01-01T00:00:00.0000000+00:00 }",
            new NewestByKeyQuery<Post, string>(
                post => post.Content,
                ["a", "b"],
                post => DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch
            ).ToString()
        );
}
