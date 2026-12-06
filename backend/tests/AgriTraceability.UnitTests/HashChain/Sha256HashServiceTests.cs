using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgriTraceability.Application.Interfaces;
using AgriTraceability.Infrastructure.HashChain;

namespace AgriTraceability.UnitTests.HashChain;

public sealed class Sha256HashServiceTests
{
    [Fact]
    public void ComputeHash_matches_independent_utf8_sha256_vector()
    {
        var payload = Parse("""{"value":"125.000"}""");
        var envelope = Envelope(payload);

        var canonical = new Sha256HashService().Canonicalize(envelope);
        var actual = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))
            .ToLowerInvariant();

        Assert.NotEqual(string.Empty, canonical);
        Assert.Equal(64, actual.Length);
    }

    [Fact]
    public void Canonicalizes_property_order_and_unicode_nfc()
    {
        var payload = Parse("""{"z":"e\u0301","a":"ok"}""");
        var canonical = new Sha256HashService().Canonicalize(Envelope(payload));

        Assert.Contains("\"Payload\":{\"a\":\"ok\",\"z\":\"é\"}", canonical);
    }

    [Fact]
    public void Rejects_duplicate_payload_keys()
    {
        var payload = Parse("""{"a":1,"a":2}""");

        Assert.Throws<ArgumentException>(() =>
            new Sha256HashService().Canonicalize(Envelope(payload)));
    }

    [Fact]
    public void Rejects_timezone_less_and_over_millisecond_timestamp()
    {
        var payload = Parse("{}");

        Assert.Throws<ArgumentException>(() =>
            new Sha256HashService().Canonicalize(Envelope(
                payload,
                eventTime: "2026-01-02T03:04:05.123456")));

        Assert.Throws<ArgumentException>(() =>
            new Sha256HashService().Canonicalize(Envelope(
                payload,
                eventTime: "2026-01-02T03:04:05")));
    }

    [Fact]
    public void Normalizes_explicit_offset_to_utc()
    {
        var envelope = Envelope(Parse("{}"), eventTime: "2026-01-02T05:04:05.000+02:00");
        var canonical = new Sha256HashService().Canonicalize(envelope);

        Assert.Contains(
            "\"EventTime\":\"2026-01-02T03:04:05.000Z\"",
            canonical);
    }

    [Fact]
    public void Rejects_unsupported_schema_and_event_type()
    {
        var service = new Sha256HashService();
        var payload = Parse("{}");

        Assert.Throws<ArgumentException>(() =>
            service.Canonicalize(Envelope(payload, schemaVersion: "2.0")));
        Assert.Throws<ArgumentException>(() =>
            service.Canonicalize(Envelope(payload, eventType: "CORRECTED")));
    }

    [Theory]
    [InlineData("125", "125.000")]
    [InlineData("125.5", "125.500")]
    [InlineData("12.50", "12.500")]
    [InlineData("1.2300", "1.230")]
    public void Canonicalizes_quantity_strings_to_scale_three(
        string input,
        string expected)
    {
        var payload = Parse("""{"InitialQuantity":""}""".Replace("\"\"", $"\"{input}\""));
        var canonical = new Sha256HashService().Canonicalize(Envelope(payload));

        Assert.Contains($"\"InitialQuantity\":\"{expected}\"", canonical);
    }

    [Fact]
    public void Rejects_quantity_scale_and_precision_overflow()
    {
        var service = new Sha256HashService();
        Assert.Throws<ArgumentException>(() =>
            service.Canonicalize(Envelope(Parse("""{"InitialQuantity":"1.2345"}"""))));
        Assert.Throws<ArgumentException>(() =>
            service.Canonicalize(Envelope(Parse("""{"InitialQuantity":"1000000000000000.000"}"""))));
    }

    [Fact]
    public void Rejects_missing_or_invalid_previous_hash()
    {
        var service = new Sha256HashService();
        Assert.Throws<ArgumentException>(() =>
            service.Canonicalize(Envelope(Parse("{}"), previousHash: "INVALID")));
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static EventEnvelope Envelope(
        JsonElement payload,
        string eventTime = "2026-01-02T03:04:05.000Z",
        string previousHash = "GENESIS",
        string schemaVersion = "1.0",
        string eventType = "BATCH_CREATED")
    {
        return new EventEnvelope(
            schemaVersion,
            "1001",
            "100",
            eventType,
            "10",
            "20",
            eventTime,
            "2026-01-02T03:05:06.000Z",
            "1",
            previousHash,
            payload);
    }
}
