using Apia.Query;
using Apia.Tests.Foreign;
using Apia.Tests.Identity;

namespace Apia.Tests.Query;

/// <summary>Picture with number one, viewed once.</summary>
public sealed class ViewedPictureQuery() : ProjectionQueryEnvelope<ViewedPicture>(
    new TermedProjectionQuery<ViewedPictureQuery.Terms, ViewedPicture>(
        new Terms(),
        (_, _) => Task.FromResult(new ViewedPicture(1, 1))
    )
)
{
    /// <summary>No values.</summary>
    public sealed record Terms;
}
