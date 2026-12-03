using Microsoft.Extensions.Options;

namespace SmartStudy.API.Services;

/// <summary>
/// Tùy chọn cấu hình cơ chế Self Keep-Alive Ping giúp duy trì dịch vụ Cloud miễn phí (Render.com) luôn thức.
/// </summary>
public sealed class KeepAliveOptions
{
    public const string SectionName = "KeepAlive";

    public bool Enabled { get; set; } = false;
    public int IntervalMinutes { get; set; } = 13;
    public string? SelfBaseUrl { get; set; }
    public bool PingAiService { get; set; } = true;
}

/// <summary>
/// Dịch vụ nền (BackgroundService) tự động ping nhẹ tới /api/health (và /api/v1/health của AI Service)
/// theo chu kỳ để giữ phiên dịch vụ Cloud ổn định 24/7 mà không ảnh hưởng hiệu năng xử lý chính.
/// </summary>
public sealed class SelfKeepAliveService : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly KeepAliveOptions _options;
    private readonly ILogger<SelfKeepAliveService> _logger;

    public SelfKeepAliveService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IOptions<KeepAliveOptions> options,
        ILogger<SelfKeepAliveService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsActive =>
        _options.Enabled
        || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL"));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!IsActive)
        {
            return;
        }

        var intervalMinutes = Math.Clamp(_options.IntervalMinutes, 1, 60);
        var selfBaseUrl = ResolveSelfBaseUrl();
        var aiBaseUrl = _configuration["AiMicroservice:BaseUrl"]?.Trim().TrimEnd('/');

        _logger.LogInformation(
            "Self Keep-Alive Ping đã bật (chu kỳ {Interval} phút) -> Self: {SelfUrl}, AI: {AiUrl}",
            intervalMinutes,
            selfBaseUrl,
            aiBaseUrl ?? "N/A");

        // Chờ 45 giây sau khi ứng dụng khởi động hoàn tất mới bắt đầu chu kỳ ping
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));
        while (!stoppingToken.IsCancellationRequested)
        {
            await PingTargetAsync($"{selfBaseUrl}/api/health", "Backend Self-Ping", stoppingToken);

            if (_options.PingAiService && !string.IsNullOrWhiteSpace(aiBaseUrl))
            {
                await PingTargetAsync($"{aiBaseUrl}/api/v1/health", "AI Service Keep-Alive", stoppingToken);
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private string ResolveSelfBaseUrl()
    {
        var renderUrl = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL")?.Trim().TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(renderUrl))
        {
            return renderUrl;
        }

        if (!string.IsNullOrWhiteSpace(_options.SelfBaseUrl))
        {
            return _options.SelfBaseUrl.Trim().TrimEnd('/');
        }

        var port = Environment.GetEnvironmentVariable("PORT")?.Trim();
        var effectivePort = int.TryParse(port, out var parsed) && parsed > 0 ? parsed : 5000;
        return $"http://127.0.0.1:{effectivePort}";
    }

    private async Task PingTargetAsync(string targetUrl, string label, CancellationToken cancellationToken)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient("SelfKeepAlive");
            client.Timeout = TimeSpan.FromSeconds(15);
            using var response = await client.GetAsync(targetUrl, cancellationToken);
            _logger.LogDebug("[{Label}] GET {Url} -> HTTP {StatusCode}", label, targetUrl, (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Bỏ qua khi máy chủ đang tắt
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "[{Label}] Ping tới {Url} chưa phản hồi.", label, targetUrl);
        }
    }
}
