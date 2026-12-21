using System.Text.Json;
using SmartStudy.Infrastructure.Serialization;
using Xunit;

namespace SmartStudy.UnitTests;

/// <summary>
/// Kiểm thử bộ chuyển đổi UtcDateTimeJsonConverter đảm bảo mọi mốc thời gian từ EF Core
/// (kể cả DateTimeKind.Unspecified trên Postgres/SQLite/SQL Server) luôn xuất ra hậu tố 'Z' chuẩn UTC.
/// </summary>
public class UtcDateTimeJsonConverterTests
{
    private sealed record SamplePayload(DateTime CreatedAt, DateTime? UpdatedAt);

    private static JsonSerializerOptions CreateOptions()
    {
        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        opts.Converters.Add(new UtcDateTimeJsonConverter());
        opts.Converters.Add(new NullableUtcDateTimeJsonConverter());
        return opts;
    }

    [Fact]
    public void Write_ShouldAppendUtcZ_ForUnspecifiedAndUtcDateTimes()
    {
        var options = CreateOptions();
        var unspecified = new DateTime(2026, 12, 21, 15, 1, 0, DateTimeKind.Unspecified);
        var payload = new SamplePayload(unspecified, null);

        var json = JsonSerializer.Serialize(payload, options);

        Assert.Contains("\"createdAt\":\"2026-12-21T15:01:00.000Z\"", json);
        Assert.Contains("\"updatedAt\":null", json);
    }

    [Fact]
    public void Read_ShouldDeserializeWithoutTimezoneAsUtc()
    {
        var options = CreateOptions();
        var json = "{\"createdAt\":\"2026-12-21T15:01:00\",\"updatedAt\":\"2026-12-21T15:30:00Z\"}";

        var result = JsonSerializer.Deserialize<SamplePayload>(json, options)!;

        Assert.Equal(DateTimeKind.Utc, result.CreatedAt.Kind);
        Assert.Equal(15, result.CreatedAt.Hour);
        Assert.NotNull(result.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, result.UpdatedAt!.Value.Kind);
        Assert.Equal(30, result.UpdatedAt.Value.Minute);
    }
}
