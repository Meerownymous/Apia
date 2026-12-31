using Apia.Memory.Entities;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class LanguageVerifyingConditionTests
{
    [Fact]
    public void Statement_NamesTheConstruct_WhenAnyAsksRawBytes() =>
        Assert.Contains(
            "uses Enumerable.Any in signature.Ink.Any()",
            Assert.Throws<InvalidOperationException>(
                () =>
                    new LanguageVerifyingCondition<Signature>(signature => signature.Ink.Any())
                        .Statement()
            ).Message
        );
}
