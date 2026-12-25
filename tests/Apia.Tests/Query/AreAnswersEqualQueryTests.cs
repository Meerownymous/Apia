using Apia.Memory.Branch.Questions;
using Apia.Tests.Backend;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>Two answers are equal by what a caller can read, and the function decides where either may hide a value.</summary>
public sealed class AreAnswersEqualQueryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Result_IsTheDecision_WhenTheSecondAnswerAloneMayHideAValue(bool decision) =>
        Assert.Equal(
            decision,
            await new AreAnswersEqualQuery<IEnumerable<int>>(
                [new List<int> { 1 }],
                [new PictureNumbers([1], 2)],
                () => decision
            ).Result(
                new VerifiedRamMemory()
                    .Recall()
            )
        );

    [Fact]
    public async Task Result_IsFalse_WhenNeitherAnswerHidesAValueAndOneDiffers() =>
        Assert.False(
            await new AreAnswersEqualQuery<RatedPicture>(
                [new RatedPicture(1, 4)],
                [new RatedPicture(1, 5)],
                () => true
            ).Result(
                new VerifiedRamMemory()
                    .Recall()
            )
        );
}
