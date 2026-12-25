using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apia.Memory;

/// <summary>
/// The given memory, which throws InvalidOperationException for an entity with a text that not every backend can store.
/// </summary>
public sealed class TextVerifyingMemory(IMemory inner)
    : MemoryEnvelope(() =>
        new AsMemory(
            inner.Recall(),
            new TextVerifyingMemorizing(inner.Memorizing())
        )
    )
{
    /// <summary>The given memorizing, whose branches check every text before they save.</summary>
    private sealed class TextVerifyingMemorizing : MemorizingEnvelope
    {
        /// <summary>The given memorizing, whose branches check every text.</summary>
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

        // System.Text.Json keeps what it learns about a type in these options, so all branches share them.
        private TextVerifyingMemorizing(IMemorizing inner, JsonSerializerOptions options)
            : base(() => new TextVerifyingBranch(inner.NewBranch(), options))
        {
        }
    }

    /// <summary>The given branch, which checks every text of an entity before it saves.</summary>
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

        /// <summary>Throws if a text of the entity cannot be stored.</summary>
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

    /// <summary>A converter that writes values and throws for a text that cannot be stored.</summary>
    private sealed class TextVerifyingConverter<T>(Func<T, string> valueAsText) : JsonConverter<T>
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

        /// <summary>The text of the value, refused if it cannot be stored.</summary>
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
