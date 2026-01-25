using System.Text.Json;
using System.Text.Json.Serialization;

namespace csharp.Features.DTO.TransactionDto.Metadata;

public class TransactionMetadata
{
    private readonly JsonElement _jsonElement;
    
    public TransactionMetadata(JsonElement jsonElement)
    {
        _jsonElement = jsonElement;
    }
    
    
    public JsonElement JsonElement => _jsonElement;
    
    public static TransactionMetadata? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
            
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(json);
            return new TransactionMetadata(jsonElement);
        }
        catch
        {
            return null;
        }
    }
    
    public string ToJsonString()
    {
        return JsonSerializer.Serialize(_jsonElement);
    }

    // public static TransactionMetadata Empty()
    // {
    //     string json = "{}";
    //     var jsonElement = JsonSerializer.Deserialize<JsonElement>(json);
    //     return new TransactionMetadata(jsonElement);
    // }
}
