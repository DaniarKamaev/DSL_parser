using System.Text.Json;
using System.Text.Json.Serialization;

namespace csharp.Features.DTO.TransactionDto.Metadata;

public class MetadataJsonConverter : JsonConverter<TransactionMetadata>
{
    public override TransactionMetadata Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        return new TransactionMetadata(doc.RootElement.Clone());
    }
    
    public override void Write(
        Utf8JsonWriter writer,
        TransactionMetadata value,
        JsonSerializerOptions options)
    {
        value.JsonElement.WriteTo(writer);
    }
}
