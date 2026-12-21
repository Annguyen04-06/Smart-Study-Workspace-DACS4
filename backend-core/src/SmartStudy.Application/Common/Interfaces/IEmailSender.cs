namespace SmartStudy.Application.Common.Interfaces;

/// <summary>
/// Kết quả chuyển phát thư điện tử OTP (qua HTTPS Email API/Relay hoặc Google Gmail SMTP).
/// </summary>
public sealed record EmailDeliveryResult(bool SentViaSmtp, string DeliveryNote);

/// <summary>
/// Hợp đồng dịch vụ gửi Email mã xác thực OTP cho Khôi phục Mật khẩu và Đăng ký tài khoản.
/// </summary>
public interface IEmailSender
{
    Task<EmailDeliveryResult> SendPasswordResetOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        CancellationToken cancellationToken = default);

    Task<EmailDeliveryResult> SendRegistrationOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        CancellationToken cancellationToken = default);
}
