using Apia.Query;
using Apia.Tests.Foreign;
using Apia.Tests.Identity;

namespace Apia.Tests.Query;

/// <summary>Picture with number one, viewed once.</summary>
public sealed class ViewedPictureQuery() : ProjectionQueryEnvelope<ViewedPicture>(
    new UntermedProjectionQuery<ViewedPictureQuery, ViewedPicture>(_ => Task.FromResult(new ViewedPicture(1, 1)))
);
