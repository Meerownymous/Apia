using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>The given entity JSON, which notes how many bytes it parses for each entity.</summary>
public sealed class BodySizeNotingJson<T>(IEntityJson<T> inner, List<int> bodySizes)
    : EntityJsonEnvelope<T>(
        body =>
        {
            bodySizes.Add(body.Length);
            return inner.Entity(body);
        },
        inner.Body
    );
