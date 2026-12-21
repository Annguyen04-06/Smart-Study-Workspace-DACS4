using SmartStudy.Domain.Common;

namespace SmartStudy.Domain.Entities;

/// <summary>
/// Thực thể lưu mã OTP xác thực Email khi đăng ký tài khoản mới (chống tạo tài khoản bằng Email ảo).
/// Mã OTP 6 chữ số được băm bảo mật BCrypt, thời hạn 10 phút, tối đa 5 lần nhập sai.
/// </summary>
public class EmailVerificationToken : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string OtpHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public int AttemptCount { get; set; }
}
