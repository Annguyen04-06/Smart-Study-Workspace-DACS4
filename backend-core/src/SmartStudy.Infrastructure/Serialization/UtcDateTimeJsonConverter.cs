using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartStudy.Infrastructure.Serialization;

/// <summary>
/// Bộ chuyển đổi JSON bắt buộc chuẩn hóa mọi DateTime về ISO 8601 UTC kèm hậu tố 'Z'.
/// Khắc phục triệt để lỗi SQLite / PostgreSQL (LegacyTimestampBehavior) / SQL Server trả DateTimeKind.Unspecified
/// khiến trình duyệt ở Việt Nam (UTC+7) hiểu nhầm giờ UTC thành giờ địa phương và hiển thị lệch 7 tiếng.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    private const string IsoUtcFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString();
            if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto))
            {
                return dto.UtcDateTime;
            }
        }

        var value = reader.GetDateTime();
        return NormalizeToUtc(value);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utcValue = NormalizeToUtc(value);
        writer.WriteStringValue(utcValue.ToString(IsoUtcFormat, CultureInfo.InvariantCulture));
    }

    internal static DateTime NormalizeToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}

/// <summary>
/// Phiên bản Nullable của UtcDateTimeJsonConverter cho các trường ngày giờ có thể null.
/// </summary>
public sealed class NullableUtcDateTimeJsonConverter : JsonConverter<DateTime?>
{
    private static readonly UtcDateTimeJsonConverter Inner = new();

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        return Inner.Read(ref reader, typeof(DateTime), options);
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (!value.HasValue)
        {
            writer.WriteNullValue();
            return;
        }

        Inner.Write(writer, value.Value, options);
    }
}
