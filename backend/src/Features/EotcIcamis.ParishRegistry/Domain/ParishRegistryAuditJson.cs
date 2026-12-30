using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace EotcIcamis.ParishRegistry.Domain;

/// <summary>
/// Serializes audit snapshots as UTF-8 JSON. The default System.Text.Json encoder escapes every
/// non-ASCII character as a \uXXXX sequence, and PostgreSQL's jsonb input rejects those escapes for
/// non-ASCII code points (SQLSTATE 22P05). Emitting every Unicode range keeps Amharic and other
/// scripts readable for jsonb while HTML-sensitive characters stay escaped.
/// </summary>
public static class ParishRegistryAuditJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public static string Serialize(object value) => JsonSerializer.Serialize(value, Options);
}
