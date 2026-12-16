using Apia.File;

namespace Apia.Tests.Counting;

/// <summary>The given JSON, noting the size of every body it parses.</summary>
public sealed class BodySizeNotingEntityJson<T>(IEntityJson<T> inner, List<int> bodySizes)
    : EntityJsonEnvelope<T>(
        body =>
        {
            bodySizes.Add(body.Length);
            return inner.Entity(body);
        },
        inner.Body
    );
