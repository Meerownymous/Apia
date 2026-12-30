using Apia.Query;
using Apia.Tests.Foreign;
using Apia.Tests.Identity;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="ViewedPictureQuery"/> that always gives the picture with the given number.</summary>
public sealed class GivenViewedPictureWarp(int number)
    : ProjectionWarpEnvelope<NoTerms<ViewedPictureQuery>, ViewedPicture>((_, _, _) => Task.FromResult(new ViewedPicture(number, 1)));
