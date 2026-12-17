using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using MovieCore.DTOs.Update;

namespace MovieApi
{
    /// <summary>Converts JSON Patch arrays for movie update requests.</summary>
    public sealed class MoviePatchDocumentConverter : JsonConverter<JsonPatchDocument<PatchMovieDto>>
    {
        /// <inheritdoc />
        public override JsonPatchDocument<PatchMovieDto>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("A JSON Patch document must be an array.");
            }
            foreach (var operation in document.RootElement.EnumerateArray())
            {
                if (operation.ValueKind != JsonValueKind.Object
                    || !operation.TryGetProperty("op", out var op)
                    || op.ValueKind != JsonValueKind.String
                    || !operation.TryGetProperty("path", out var path)
                    || path.ValueKind != JsonValueKind.String)
                {
                    throw new JsonException("Each patch operation must contain an op and a path.");
                }
                if (op.GetString() is "add" or "replace" or "test" && !operation.TryGetProperty("value", out _))
                {
                    throw new JsonException("The patch operation requires a value.");
                }
            }
            return JsonSerializer.Deserialize<JsonPatchDocument<PatchMovieDto>>(document.RootElement, WithoutThisConverter(options));
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, JsonPatchDocument<PatchMovieDto> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, WithoutThisConverter(options));

        private static JsonSerializerOptions WithoutThisConverter(JsonSerializerOptions options)
        {
            var copy = new JsonSerializerOptions(options);
            for (var i = copy.Converters.Count - 1; i >= 0; i--)
            {
                if (copy.Converters[i] is MoviePatchDocumentConverter)
                {
                    copy.Converters.RemoveAt(i);
                }
            }
            return copy;
        }
    }
}
