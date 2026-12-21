using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Domain.Exceptions;

namespace SmartStudy.Infrastructure.ExternalServices;

/// <summary>
/// Cấu hình gửi Email OTP đa kênh:
/// - Render Free Tier chặn cổng SMTP ra ngoài (25/465/587), nên ưu tiên các API HTTPS cổng 443 chuyên nghiệp:
///   1. Resend Email API (ResendApiKey + ResendFromEmail — miễn phí 3.000 thư/tháng, xác thực tên miền riêng)
///   2. Brevo Transactional Email API v3 (BrevoApiKey + BrevoSenderEmail/SenderEmail — miễn phí 300 thư/ngày)
///   3. Google Apps Script / HTTPS Mail Relay (RelayUrl + RelaySecret — kênh dự phòng miễn phí)
/// - Trên máy Local Windows hoặc VPS chuẩn (cổng 587 mở): gửi trực tiếp qua Google Gmail SMTP.
/// </summary>
public class GoogleSmtpSettings
{
    public const string SectionName = "GoogleSmtp";

    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string SenderName { get; set; } = "Smart Study Workspace VKU";
    public string SenderEmail { get; set; } = string.Empty;
    public string AppPassword { get; set; } = string.Empty;

    // Các kênh gửi thư qua HTTPS (Port 443) dùng cho Cloud Hosting (Render Free Tier)
    public string RelayUrl { get; set; } = string.Empty;
    public string RelaySecret { get; set; } = string.Empty;
    public string BrevoApiKey { get; set; } = string.Empty;
    public string BrevoSenderEmail { get; set; } = string.Empty;
    public string ResendApiKey { get; set; } = string.Empty;
    public string ResendFromEmail { get; set; } = string.Empty;
}

/// <summary>
/// Dịch vụ gửi Email mã OTP thật cho cả Quên Mật khẩu và Xác thực Gmail Đăng ký tài khoản.
/// Tự động chọn kênh theo độ tin cậy: Resend API -> Brevo API v3 -> HTTPS Relay -> Google Gmail SMTP (Port 587).
/// </summary>
public class GoogleSmtpEmailSender : IEmailSender
{
    private readonly GoogleSmtpSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GoogleSmtpEmailSender> _logger;

    public GoogleSmtpEmailSender(
        IOptionsSnapshot<GoogleSmtpSettings> options,
        IHttpClientFactory httpClientFactory,
        ILogger<GoogleSmtpEmailSender> logger)
    {
        _settings = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public Task<EmailDeliveryResult> SendPasswordResetOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        CancellationToken cancellationToken = default)
    {
        var subject = $"[{otpCode}] Mã xác thực đặt lại mật khẩu — Smart Study Workspace";
        var htmlBody = BuildOtpEmailHtml(
            fullName: recipientName,
            otpCode: otpCode,
            badgeText: "Smart Study Workspace VKU",
            headingText: "Yêu cầu Đặt lại Mật khẩu",
            introText: "Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản học tập của bạn. Vui lòng nhập mã xác thực 6 chữ số dưới đây để tiếp tục:",
            safetyNote: "Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua thư này và giữ an toàn cho tài khoản.");

        return SendEmailWithFallbackAsync(
            recipientEmail,
            recipientName,
            subject,
            htmlBody,
            "Mã xác thực đặt lại mật khẩu gồm 6 chữ số đã được gửi tới hộp thư Email của bạn.",
            cancellationToken);
    }

    public Task<EmailDeliveryResult> SendRegistrationOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        CancellationToken cancellationToken = default)
    {
        var subject = $"[{otpCode}] Mã xác thực Email đăng ký — Smart Study Workspace";
        var htmlBody = BuildOtpEmailHtml(
            fullName: recipientName,
            otpCode: otpCode,
            badgeText: "Xác thực Tài khoản Sinh viên",
            headingText: "Chào mừng đến Smart Study Workspace!",
            introText: "Cảm ơn bạn đã đăng ký tài khoản học tập tại Smart Study Workspace. Để hoàn tất tạo tài khoản và đảm bảo Email chính chủ, vui lòng nhập mã xác thực 6 chữ số dưới đây:",
            safetyNote: "Nếu bạn không thực hiện đăng ký tài khoản này, vui lòng bỏ qua thư điện tử này.");

        return SendEmailWithFallbackAsync(
            recipientEmail,
            recipientName,
            subject,
            htmlBody,
            "Mã xác thực đăng ký gồm 6 chữ số đã được gửi tới hộp thư Gmail/Email của bạn.",
            cancellationToken);
    }

    private async Task<EmailDeliveryResult> SendEmailWithFallbackAsync(
        string recipientEmail,
        string recipientName,
        string subject,
        string htmlBody,
        string successNote,
        CancellationToken cancellationToken)
    {
        var senderEmail = FirstNonEmpty(_settings.SenderEmail, Environment.GetEnvironmentVariable("GOOGLE_SMTP_EMAIL"));
        var rawAppPassword = FirstNonEmpty(_settings.AppPassword, Environment.GetEnvironmentVariable("GOOGLE_SMTP_APP_PASSWORD"));
        var normalizedAppPassword = new string(rawAppPassword.Where(c => !char.IsWhiteSpace(c)).ToArray());

        var relayUrl = FirstNonEmpty(_settings.RelayUrl, Environment.GetEnvironmentVariable("EMAIL_RELAY_URL"));
        var relaySecret = FirstNonEmpty(_settings.RelaySecret, Environment.GetEnvironmentVariable("EMAIL_RELAY_SECRET"));
        var brevoKey = FirstNonEmpty(_settings.BrevoApiKey, Environment.GetEnvironmentVariable("BREVO_API_KEY"));
        var brevoSender = FirstNonEmpty(_settings.BrevoSenderEmail, Environment.GetEnvironmentVariable("BREVO_SENDER_EMAIL"), senderEmail);
        var resendKey = FirstNonEmpty(_settings.ResendApiKey, Environment.GetEnvironmentVariable("RESEND_API_KEY"));
        var resendFrom = FirstNonEmpty(_settings.ResendFromEmail, Environment.GetEnvironmentVariable("RESEND_FROM_EMAIL"), senderEmail);

        var hasHttpsChannel = !string.IsNullOrWhiteSpace(resendKey)
            || !string.IsNullOrWhiteSpace(brevoKey)
            || !string.IsNullOrWhiteSpace(relayUrl);
        var hasSmtpChannel = !string.IsNullOrWhiteSpace(senderEmail) && !string.IsNullOrWhiteSpace(normalizedAppPassword);

        if (!hasHttpsChannel && !hasSmtpChannel)
        {
            throw new DomainException("Dịch vụ gửi thư xác thực OTP hiện chưa được cấu hình máy chủ gửi Email. Vui lòng liên hệ Quản trị viên.");
        }

        var channelErrors = new List<string>();

        // 1. Kênh Resend API (cổng 443 HTTPS — hiện đại, ổn định, miễn phí 3.000 thư/tháng với tên miền riêng)
        if (!string.IsNullOrWhiteSpace(resendKey) && !string.IsNullOrWhiteSpace(resendFrom))
        {
            try
            {
                await SendViaResendApiAsync(resendKey, resendFrom, recipientEmail, subject, htmlBody, cancellationToken);
                _logger.LogInformation("[SmartStudy OTP] Đã gửi Email qua Resend API từ {Sender} tới {Recipient}.", resendFrom, recipientEmail);
                return new EmailDeliveryResult(true, successNote);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SmartStudy OTP] Gửi qua Resend API thất bại tới {Recipient}.", recipientEmail);
                channelErrors.Add($"Resend API: {ex.Message}");
            }
        }

        // 2. Kênh Brevo Transactional Email API v3 (cổng 443 HTTPS — miễn phí 300 thư/ngày, tốc độ cao)
        if (!string.IsNullOrWhiteSpace(brevoKey) && !string.IsNullOrWhiteSpace(brevoSender))
        {
            try
            {
                await SendViaBrevoApiAsync(brevoKey, brevoSender, recipientEmail, recipientName, subject, htmlBody, cancellationToken);
                _logger.LogInformation("[SmartStudy OTP] Đã gửi Email qua Brevo API v3 từ {Sender} tới {Recipient}.", brevoSender, recipientEmail);
                return new EmailDeliveryResult(true, successNote);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SmartStudy OTP] Gửi qua Brevo API v3 thất bại tới {Recipient}.", recipientEmail);
                channelErrors.Add($"Brevo API: {ex.Message}");
            }
        }

        // 3. Kênh HTTPS Relay dự phòng (Google Apps Script Web App — vượt rào cản cổng 587 trên Render Free)
        if (!string.IsNullOrWhiteSpace(relayUrl))
        {
            try
            {
                await SendViaHttpsRelayAsync(relayUrl, relaySecret, recipientEmail, recipientName, subject, htmlBody, cancellationToken);
                _logger.LogInformation("[SmartStudy OTP] Đã gửi Email qua HTTPS Relay tới {Recipient}.", recipientEmail);
                return new EmailDeliveryResult(true, successNote);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SmartStudy OTP] Gửi qua HTTPS Relay thất bại tới {Recipient}.", recipientEmail);
                channelErrors.Add($"HTTPS Relay: {ex.Message}");
            }
        }

        // 4. Kênh Google Gmail SMTP trực tiếp (smtp.gmail.com:587 — hoạt động mượt trên Local Windows & VPS chuẩn)
        if (hasSmtpChannel)
        {
            try
            {
                await SendViaGmailSmtpAsync(senderEmail, normalizedAppPassword, recipientEmail, recipientName, subject, htmlBody, cancellationToken);
                _logger.LogInformation("[SmartStudy OTP] Đã gửi Email qua Gmail SMTP từ {Sender} tới {Recipient}.", senderEmail, recipientEmail);
                return new EmailDeliveryResult(true, successNote);
            }
            catch (SmtpException ex)
            {
                _logger.LogError(ex, "[SmartStudy OTP] Lỗi xác thực/gửi thư Gmail SMTP với SenderEmail={Sender}.", senderEmail);
                channelErrors.Add($"Gmail SMTP: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SmartStudy OTP] Lỗi kết nối Gmail SMTP tới {Recipient}.", recipientEmail);
                channelErrors.Add($"Gmail SMTP timeout/network: {ex.Message}");
            }
        }

        var combinedErrors = string.Join(" | ", channelErrors);
        _logger.LogError("[SmartStudy OTP] Toàn bộ kênh gửi thư đều thất bại cho {Recipient}: {Details}", recipientEmail, combinedErrors);

        if (combinedErrors.Contains("User-rate limit exceeded", StringComparison.OrdinalIgnoreCase)
            || combinedErrors.Contains("giới hạn", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Hộp thư gửi OTP của hệ thống tạm chạm giới hạn tốc độ Gmail. Vui lòng thử lại sau ít phút hoặc liên hệ Quản trị viên.");
        }

        throw new DomainException("Không thể gửi thư xác thực OTP tới địa chỉ Email này lúc này. Vui lòng thử lại sau giây lát.");
    }

    private async Task SendViaHttpsRelayAsync(
        string relayUrl,
        string relaySecret,
        string recipientEmail,
        string recipientName,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("EmailHttpsDelivery");
        var payloadJson = JsonSerializer.Serialize(new
        {
            secret = relaySecret,
            to = recipientEmail.Trim(),
            toName = recipientName.Trim(),
            senderName = _settings.SenderName,
            subject,
            htmlBody
        });

        // Dùng StringContent (luôn kèm Content-Length rõ ràng) thay vì chunked stream để Google Apps Script không trả lỗi 411
        using var content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(relayUrl, content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {Truncate(body, 220)}");
        }

        // Google Apps Script trả HTTP 200 kể cả khi JSON bên trong là { "ok": false }
        if (body.Contains("\"ok\":false", StringComparison.OrdinalIgnoreCase)
            || body.Contains("\"ok\": false", StringComparison.OrdinalIgnoreCase)
            || body.Contains("\"success\":false", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Relay báo lỗi: {Truncate(body, 220)}");
        }
    }

    private async Task SendViaBrevoApiAsync(
        string apiKey,
        string senderEmail,
        string recipientEmail,
        string recipientName,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("EmailHttpsDelivery");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = _settings.SenderName, email = senderEmail.Trim() },
                to = new[] { new { email = recipientEmail.Trim(), name = recipientName.Trim() } },
                subject,
                htmlContent = htmlBody
            })
        };
        request.Headers.Add("api-key", apiKey.Trim());
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {Truncate(err, 180)}");
        }
    }

    private async Task SendViaResendApiAsync(
        string apiKey,
        string fromEmail,
        string recipientEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("EmailHttpsDelivery");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(new
            {
                from = $"{_settings.SenderName} <{fromEmail.Trim()}>",
                to = new[] { recipientEmail.Trim() },
                subject,
                html = htmlBody
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {Truncate(err, 180)}");
        }
    }

    private async Task SendViaGmailSmtpAsync(
        string senderEmail,
        string normalizedAppPassword,
        string recipientEmail,
        string recipientName,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(senderEmail, _settings.SenderName, Encoding.UTF8),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };
        message.To.Add(new MailAddress(recipientEmail.Trim(), recipientName, Encoding.UTF8));

        using var smtpClient = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl,
            TargetName = $"STARTTLS/{_settings.Host}",
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(senderEmail, normalizedAppPassword),
            Timeout = 10000
        };

        // Timeout thực cho SendMailAsync vì SmtpClient.Timeout không luôn hủy đúng lúc trên Linux/Docker
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));
        await smtpClient.SendMailAsync(message, timeoutCts.Token);
    }

    private static string FirstNonEmpty(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim();
            }
        }
        return string.Empty;
    }

    private static string Truncate(string input, int maxLength)
    {
        if (string.IsNullOrEmpty(input) || input.Length <= maxLength)
        {
            return input;
        }
        return input[..maxLength];
    }

    private static string BuildOtpEmailHtml(
        string fullName,
        string otpCode,
        string badgeText,
        string headingText,
        string introText,
        string safetyNote)
    {
        var safeName = WebUtility.HtmlEncode(fullName);
        var safeBadge = WebUtility.HtmlEncode(badgeText);
        var safeHeading = WebUtility.HtmlEncode(headingText);
        var safeIntro = WebUtility.HtmlEncode(introText);
        var safeNote = WebUtility.HtmlEncode(safetyNote);

        return $@"
<!DOCTYPE html>
<html lang=""vi"">
<body style=""margin:0;padding:24px;background-color:#f8fafc;font-family:'Segoe UI',Inter,Arial,sans-serif;color:#0f172a;"">
  <div style=""max-width:520px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:20px;overflow:hidden;box-shadow:0 10px 30px rgba(15,23,42,0.06);"">
    <div style=""background:linear-gradient(135deg,#4f46e5,#7c3aed);padding:24px 28px;color:#ffffff;"">
      <div style=""font-size:12px;font-weight:700;letter-spacing:0.08em;text-transform:uppercase;opacity:0.9;"">{safeBadge}</div>
      <h1 style=""margin:8px 0 0;font-size:20px;font-weight:800;"">{safeHeading}</h1>
    </div>
    <div style=""padding:28px;"">
      <p style=""margin:0 0 12px;font-size:14px;line-height:1.6;"">Xin chào <strong>{safeName}</strong>,</p>
      <p style=""margin:0 0 20px;font-size:14px;line-height:1.6;color:#475569;"">{safeIntro}</p>
      <div style=""text-align:center;margin:24px 0;padding:18px;background:#eef2ff;border:1px dashed #6366f1;border-radius:16px;"">
        <span style=""font-family:'Courier New',monospace;font-size:32px;font-weight:800;letter-spacing:8px;color:#4338ca;"">{otpCode}</span>
      </div>
      <p style=""margin:0 0 8px;font-size:13px;color:#64748b;line-height:1.6;"">
        &bull; Mã xác thực có hiệu lực trong vòng <strong>10 phút</strong>.<br/>
        &bull; Tuyệt đối không chia sẻ mã này cho bất kỳ ai khác.<br/>
        &bull; {safeNote}
      </p>
    </div>
    <div style=""padding:16px 28px;background:#f8fafc;border-top:1px solid #f1f5f9;font-size:12px;color:#94a3b8;text-align:center;"">
      &copy; 2026 Smart Study Workspace &mdash; Nền tảng Học tập Hợp tác Thông minh
    </div>
  </div>
</body>
</html>";
    }
}
