using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Extensions.Options;

namespace SmartStudy.API.Services;

/// <summary>
/// Thông tin mở App trên điện thoại: đường dẫn HTTPS công khai (VPS/Cloud) và đường dẫn mạng nội bộ (nếu cùng LAN).
/// </summary>
public sealed record MobileAccessInfo(
    string? PublicHttpsUrl,
    string? LanUrl,
    bool IsTunnelActive,
    DateTime? UpdatedAt
);

public sealed class MobileAccessOptions
{
    public const string SectionName = "MobileAccess";

    /// <summary>URL HTTPS công khai của VPS/Cloud thật (ví dụ https://study.yourdomain.com).</summary>
    public string? PublicBaseUrl { get; set; }

    public int LanPort { get; set; } = 5000;
}

/// <summary>
/// Cung cấp URL HTTPS công khai (từ cấu hình VPS/Cloud hoặc RENDER_EXTERNAL_URL) và danh sách IP LAN
/// phục vụ nút Mã QR Kết nối Điện thoại mà không cần bất kỳ tiến trình chạy nền hay Local VPS nào trên máy tính cá nhân.
/// </summary>
public sealed class MobileAccessProvider
{
    private static readonly TimeSpan LanIpCacheDuration = TimeSpan.FromSeconds(30);
    private static readonly string[] VirtualAdapterMarkers = ["vEthernet", "VirtualBox", "VMware", "Hyper-V", "WSL", "Docker", "Radmin", "NordLynx", "Loopback"];

    private readonly MobileAccessOptions _options;
    private readonly object _lanLock = new();
    private IReadOnlyList<string> _cachedLanIps = Array.Empty<string>();
    private DateTime _lanIpCachedAtUtc = DateTime.MinValue;

    public MobileAccessProvider(IOptions<MobileAccessOptions> options)
    {
        _options = options.Value;
    }

    public int ConfiguredLanPort => _options.LanPort > 0 ? _options.LanPort : 5000;

    public MobileAccessInfo GetMobileAccess(bool includeLanUrl)
    {
        var publicUrl = ResolvePublicHttpsUrl();
        var isPublicHttps = publicUrl is not null;
        var lanIp = includeLanUrl ? GetPrimaryLanIpAddress() : null;

        return new MobileAccessInfo(
            PublicHttpsUrl: publicUrl,
            LanUrl: lanIp is null ? null : $"http://{lanIp}:{ConfiguredLanPort}",
            IsTunnelActive: isPublicHttps,
            UpdatedAt: isPublicHttps ? DateTime.UtcNow : null);
    }

    /// <summary>
    /// Trả về danh sách địa chỉ IPv4 mạng LAN vật lý hiện tại của máy chủ (loại trừ card ảo/VPN).
    /// </summary>
    public IReadOnlyList<string> GetAllLanIpAddresses()
    {
        lock (_lanLock)
        {
            if (DateTime.UtcNow - _lanIpCachedAtUtc < LanIpCacheDuration)
            {
                return _cachedLanIps;
            }

            _cachedLanIps = DetectLanIpAddresses();
            _lanIpCachedAtUtc = DateTime.UtcNow;
            return _cachedLanIps;
        }
    }

    public string? GetPrimaryLanIpAddress() => GetAllLanIpAddresses().FirstOrDefault();

    public static bool IsLocalNetworkAddress(IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }
        if (IPAddress.IsLoopback(address))
        {
            return true;
        }
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal || address.IsIPv6UniqueLocal;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            || (bytes[0] == 192 && bytes[1] == 168)
            || (bytes[0] == 169 && bytes[1] == 254);
    }

    private string? ResolvePublicHttpsUrl()
    {
        var raw = !string.IsNullOrWhiteSpace(_options.PublicBaseUrl)
            ? _options.PublicBaseUrl.Trim()
            : Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL")?.Trim();

        if (Uri.TryCreate(raw, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
        {
            return uri.GetLeftPart(UriPartial.Authority);
        }
        return null;
    }

    private static IReadOnlyList<string> DetectLanIpAddresses()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up
                && nic.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .SelectMany(nic =>
            {
                var properties = nic.GetIPProperties();
                var hasDefaultGateway = properties.GatewayAddresses.Any(gateway =>
                    gateway.Address.AddressFamily == AddressFamily.InterNetwork && !gateway.Address.Equals(IPAddress.Any));
                var isVirtual = VirtualAdapterMarkers.Any(marker =>
                    nic.Name.Contains(marker, StringComparison.OrdinalIgnoreCase)
                    || nic.Description.Contains(marker, StringComparison.OrdinalIgnoreCase));

                return properties.UnicastAddresses
                    .Select(unicast => unicast.Address)
                    .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork
                        && !IPAddress.IsLoopback(ip)
                        && !ip.ToString().StartsWith("169.254.", StringComparison.Ordinal))
                    .Select(ip => (Address: ip.ToString(), HasDefaultGateway: hasDefaultGateway, IsVirtual: isVirtual));
            })
            .Where(candidate => !candidate.IsVirtual)
            .OrderByDescending(candidate => candidate.HasDefaultGateway)
            .Select(candidate => candidate.Address)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
