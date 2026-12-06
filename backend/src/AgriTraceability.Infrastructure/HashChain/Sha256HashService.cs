using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgriTraceability.Application.Interfaces;

namespace AgriTraceability.Infrastructure.HashChain;

public sealed class Sha256HashService : IHashService
{
    private static readonly HashSet<string> AllowedEventTypes = new(StringComparer.Ordinal)
    {
        "BATCH_CREATED",
        "TRANSFER_CREATED",
        "RECEIVED",
        "TRANSFER_CONFIRMED",
        "PROCESSED",
        "QUALITY_CHECKED",
        "RECALLED",
        "TRANSPORTED"
    };

    public string Canonicalize(EventEnvelope envelope)
    {
        envelope = envelope with
        {
            Payload = CanonicalizeQuantityPayload(envelope.Payload)
        };
        ValidateEnvelope(envelope);

        using var document = JsonDocument.Parse(
            BuildEnvelopeJson(envelope),
            new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 64
            });

        return CanonicalizeElement(document.RootElement);
    }

    public string ComputeHash(EventEnvelope envelope)
    {
        var canonicalJson = Canonicalize(envelope);
        var bytes = Encoding.UTF8.GetBytes(canonicalJson);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static void ValidateEnvelope(EventEnvelope envelope)
    {
        if (envelope.SchemaVersion != "1.0")
            throw new ArgumentException("Unsupported SchemaVersion.", nameof(envelope));
        if (!AllowedEventTypes.Contains(envelope.EventType))
            throw new ArgumentException("Unsupported EventType.", nameof(envelope));

        if (!IsPositiveBigInt(envelope.EventId) ||
            !IsPositiveBigInt(envelope.BatchId) ||
            !IsPositiveBigInt(envelope.OrganizationId) ||
            !IsPositiveBigInt(envelope.ActorId))
            throw new ArgumentException("BIGINT envelope fields must contain positive decimal-integer strings.", nameof(envelope));

        if (!long.TryParse(envelope.ChainSequence, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence) ||
            sequence < 1)
            throw new ArgumentException("ChainSequence must be a positive signed BIGINT string.", nameof(envelope));

        if (envelope.PreviousHash != "GENESIS" &&
            (envelope.PreviousHash.Length != 64 ||
             envelope.PreviousHash.Any(c => !Uri.IsHexDigit(c))))
            throw new ArgumentException("PreviousHash is invalid.", nameof(envelope));

        NormalizeTimestamp(envelope.EventTime, nameof(envelope.EventTime));
        NormalizeTimestamp(envelope.RecordedAt, nameof(envelope.RecordedAt));

        if (envelope.Payload.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Payload must be a JSON object.", nameof(envelope));

        ValidateNoDuplicateKeys(envelope.Payload);
    }

    private static bool IsPositiveBigInt(string value)
    {
        if (value.Length == 0 || (value.Length > 1 && value[0] == '0'))
            return false;
        if (value.Any(c => c is < '0' or > '9'))
            return false;
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) &&
               parsed > 0;
    }

    private static string NormalizeTimestamp(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value != value.Trim())
            throw new ArgumentException("Invalid timestamp.", parameterName);
        if (!Regex.IsMatch(value, @"(?:Z|[+-]\d{2}:\d{2})$", RegexOptions.CultureInvariant))
            throw new ArgumentException("Timestamp requires a timezone.", parameterName);

        if (!DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var offset))
            throw new ArgumentException("Invalid timestamp.", parameterName);

        var dot = value.IndexOf('.');
        if (dot >= 0)
        {
            var fractionEnd = value.Length;
            for (var i = dot + 1; i < value.Length; i++)
            {
                if (!char.IsDigit(value[i]))
                {
                    fractionEnd = i;
                    break;
                }
            }

            var fractionLength = fractionEnd - dot - 1;
            if (fractionLength > 3)
                throw new ArgumentException("Timestamp precision exceeds milliseconds.", parameterName);
        }

        var utc = offset.UtcDateTime;
        return utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }

    private static string BuildEnvelopeJson(EventEnvelope envelope)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("SchemaVersion", envelope.SchemaVersion);
            writer.WriteString("EventId", envelope.EventId);
            writer.WriteString("BatchId", envelope.BatchId);
            writer.WriteString("EventType", envelope.EventType);
            writer.WriteString("OrganizationId", envelope.OrganizationId);
            writer.WriteString("ActorId", envelope.ActorId);
            writer.WriteString("EventTime", NormalizeTimestamp(envelope.EventTime, "EventTime"));
            writer.WriteString("RecordedAt", NormalizeTimestamp(envelope.RecordedAt, "RecordedAt"));
            writer.WriteString("ChainSequence", envelope.ChainSequence);
            writer.WriteString("PreviousHash", envelope.PreviousHash);
            writer.WritePropertyName("Payload");
            envelope.Payload.WriteTo(writer);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static JsonElement CanonicalizeQuantityPayload(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
            return payload;

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var property in payload.EnumerateObject())
            {
                writer.WritePropertyName(property.Name);
                if (IsQuantityField(property.Name) &&
                    property.Value.ValueKind == JsonValueKind.String)
                {
                    writer.WriteStringValue(CanonicalizeQuantity(property.Value.GetString() ?? string.Empty));
                }
                else
                {
                    property.Value.WriteTo(writer);
                }
            }
            writer.WriteEndObject();
        }

        using var document = JsonDocument.Parse(stream.ToArray());
        return document.RootElement.Clone();
    }

    private static bool IsQuantityField(string name)
    {
        return name is "InitialQuantity" or "TransferredQuantity" or "AcceptedQuantity" or
            "RejectedQuantity" or "ProducedQuantity" or "Quantity" or "RecalledQuantity" or
            "PackageQuantity" or "OutputQuantity";
    }

    private static string CanonicalizeQuantity(string value)
    {
        if (value.Length == 0 ||
            value.Length != value.Trim().Length ||
            value.Contains('+') ||
            value.Contains('e') ||
            value.Contains('E') ||
            value.Contains(',') ||
            value.Any(char.IsWhiteSpace))
            throw new ArgumentException("Invalid decimal quantity.");

        var sign = value.StartsWith('-');
        var unsigned = sign ? value[1..] : value;
        var dot = unsigned.IndexOf('.');
        var integer = dot >= 0 ? unsigned[..dot] : unsigned;
        var fraction = dot >= 0 ? unsigned[(dot + 1)..] : string.Empty;

        if (integer.Length == 0 ||
            (integer.Length > 1 && integer[0] == '0') ||
            integer.Any(c => c is < '0' or > '9') ||
            fraction.Any(c => c is < '0' or > '9') ||
            (dot >= 0 && fraction.Length == 0))
            throw new ArgumentException("Invalid decimal quantity.");

        var meaningfulFraction = fraction.TrimEnd('0');
        if (integer.Length > 15)
            throw new ArgumentException("Quantity exceeds DECIMAL(18,3) precision.");
        if (meaningfulFraction.Length > 3)
            throw new ArgumentException("Quantity exceeds DECIMAL(18,3) scale.");

        var canonicalInteger = integer;
        var canonicalFraction = meaningfulFraction.PadRight(3, '0');
        return (sign ? "-" : string.Empty) + canonicalInteger + "." + canonicalFraction;
    }

    private static void ValidateNoDuplicateKeys(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new ArgumentException("Duplicate JSON object keys are not allowed.");
                ValidateNoDuplicateKeys(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                ValidateNoDuplicateKeys(item);
        }
    }

    private static string CanonicalizeElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var properties = element.EnumerateObject()
                    .Select(p => (p.Name, CanonicalizeElement(p.Value)))
                    .OrderBy(p => p.Name, StringComparer.Ordinal)
                    .ToArray();
                return "{" + string.Join(",", properties.Select(p =>
                    EncodeString(p.Name) + ":" + p.Item2)) + "}";

            case JsonValueKind.Array:
                return "[" + string.Join(",", element.EnumerateArray()
                    .Select(CanonicalizeElement)) + "]";

            case JsonValueKind.String:
                return EncodeString(NormalizeNfc(element.GetString() ?? string.Empty));

            case JsonValueKind.Number:
                var raw = element.GetRawText();
                if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                    throw new ArgumentException("Non-integer JSON numbers are not supported in the current canonical profile.");
                return raw;

            case JsonValueKind.True:
                return "true";
            case JsonValueKind.False:
                return "false";
            case JsonValueKind.Null:
                return "null";
            default:
                throw new ArgumentException("Invalid JSON value.");
        }
    }

    private static string NormalizeNfc(string value)
    {
        if (!value.IsNormalized(NormalizationForm.FormC))
            value = value.Normalize(NormalizationForm.FormC);
        return value;
    }

    private static string EncodeString(string value)
    {
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (var character in value)
        {
            switch (character)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\b': builder.Append("\\b"); break;
                case '\t': builder.Append("\\t"); break;
                case '\n': builder.Append("\\n"); break;
                case '\f': builder.Append("\\f"); break;
                case '\r': builder.Append("\\r"); break;
                default:
                    if (character < 0x20)
                        builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    else
                        builder.Append(character);
                    break;
            }
        }
        builder.Append('"');
        return builder.ToString();
    }
}
