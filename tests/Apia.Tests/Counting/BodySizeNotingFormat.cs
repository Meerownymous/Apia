using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>Entity format that notes how many bytes it parses for each entity.</summary>
public sealed class BodySizeNotingFormat<T>(IEntityFormat<T> inner, List<int> bodySizes)
    : EntityFormatEnvelope<T>(
        body =>
        {
            bodySizes.Add(body.Length);
            return inner.Entity(body);
        },
        inner.Body
    );
