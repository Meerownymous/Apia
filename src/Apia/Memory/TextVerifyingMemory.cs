using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Memory;

/// <summary>
/// The given memory, where the save of an entity with an unstorable text throws InvalidOperationException naming the
/// entity and the text's place.
/// </summary>
public sealed class TextVerifyingMemory(IMemory inner)
    : MemoryEnvelope(() =>
        new AsMemory(
            inner.Recall(),
            new TextVerifyingMemorizing(inner.Memorizing())
        )
    )
{
    /// <summary>The given memorizing, whose branches take storable texts alone.</summary>
    private sealed class TextVerifyingMemorizing : MemorizingEnvelope
    {
        /// <summary>The given memorizing, its branches verifying texts.</summary>
        public TextVerifyingMemorizing(IMemorizing inner)
            : this(
                inner,
                new JsonSerializerOptions
                {
                    NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                    Converters =
                    {
                        new TextVerifyingConverter<string>(text => text),
                        new TextVerifyingConverter<char>(letter => $"{letter}")
                    }
                }
            )
        {
        }

        // System.Text.Json keeps what it learns of an entity in these options, so all branches share them.
        private TextVerifyingMemorizing(IMemorizing inner, JsonSerializerOptions options)
            : base(() => new TextVerifyingBranch(inner.NewBranch(), options))
        {
        }
    }

    /// <summary>The given branch, taking the entities whose texts pass the converters of the options.</summary>
    private sealed class TextVerifyingBranch(IBranch inner, JsonSerializerOptions options) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity)
        {
            Verify(entity);
            return inner.Save(entity);
        }

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

        /// <summary>Throws where a text of the entity is refused.</summary>
        private void Verify<T>(T entity)
        {
            try
            {
                JsonSerializer.Serialize(Stream.Null, entity, options);
            }
            catch (JsonException refusal)
            {
                throw new InvalidOperationException(
                    $"The {typeof(T).Name} holds a text at {refusal.Path} with a NUL or half of a surrogate pair, "
                    + "which Postgres and a file give back changed or refuse. Take such characters out before "
                    + "the entity is saved.",
                    refusal
                );
            }
        }
    }

    /// <summary>A converter that writes the values whose texts are storable and throws at the rest.</summary>
    // System.Text.Json takes a converter as a class derived from its own.
#pragma warning disable STRICT1003
    private sealed class TextVerifyingConverter<T>(Func<T, string> valueAsText) : JsonConverter<T>
#pragma warning restore STRICT1003
    {
        public override T Read(ref Utf8JsonReader reader, Type converted, JsonSerializerOptions options) =>
            throw new NotSupportedException("This converter writes.");

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(
                StorableText(value)
            );

        public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WritePropertyName(
                StorableText(value)
            );

        /// <summary>The text of the value, where it is storable.</summary>
        private string StorableText(T value)
        {
            var text = valueAsText(value);
            return new IsStorable(text)
                .Holds()
                    ? text
                    : throw new JsonException($"The text of this {typeof(T).Name} is not storable.");
        }
    }
}
