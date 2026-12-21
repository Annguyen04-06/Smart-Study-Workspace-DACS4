using FluentValidation;
using SmartStudy.Application.DTOs.Auth;

namespace SmartStudy.Application.Validators;

/// <summary>
/// Kiểm tra chặn các tên miền Email ảo / rác / dùng một lần (disposable email) khi đăng ký tài khoản.
/// </summary>
public static class EmailDomainPolicy
{
    private static readonly HashSet<string> DisposableDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "10minutemail.com", "10minutemail.net", "tempmail.com", "temp-mail.org", "temp-mail.io",
        "tmpmail.net", "tmpmail.org", "guerrillamail.com", "guerrillamail.net", "guerrillamail.org",
        "guerrillamailblock.com", "grr.la", "sharklasers.com", "mailinator.com", "mailinator.net",
        "yopmail.com", "yopmail.fr", "yopmail.net", "trashmail.com", "trashmail.net",
        "getnada.com", "nada.email", "fakeinbox.com", "fakemailgenerator.com", "throwawaymail.com",
        "dispostable.com", "maildrop.cc", "mohmal.com", "emailondeck.com", "burnermail.io",
        "mailnesia.com", "mytemp.email", "mintemail.com", "spam4.me", "bccto.me",
        "anonbox.net", "discard.email", "moakt.com", "inboxkitten.com", "crazymailing.com",
        "emailfake.com", "generator.email", "mailcatch.com", "tempail.com", "tempr.email"
    };

    public static bool IsAllowedEmailDomain(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var atIdx = email.LastIndexOf('@');
        if (atIdx <= 0 || atIdx == email.Length - 1)
        {
            return false;
        }

        var domain = email[(atIdx + 1)..].Trim().ToLowerInvariant();
        if (!domain.Contains('.') || domain.StartsWith('.') || domain.EndsWith('.'))
        {
            return false;
        }

        return !DisposableDomains.Contains(domain);
    }
}

/// <summary>
/// Bộ kiểm tra dữ liệu đầu vào cho Đăng ký (kèm xác thực OTP Gmail), Đăng nhập, Cập nhật hồ sơ và Đổi mật khẩu.
/// </summary>
public class SendRegistrationOtpRequestValidator : AbstractValidator<SendRegistrationOtpRequestDto>
{
    public SendRegistrationOtpRequestValidator()
    {
        RuleFor(x => x.StudentCode)
            .NotEmpty().WithMessage("Mã số sinh viên không được để trống.")
            .MaximumLength(20).WithMessage("Mã số sinh viên tối đa 20 ký tự.")
            .Matches("^[A-Za-z0-9_-]+$").WithMessage("Mã số sinh viên chỉ gồm chữ cái, chữ số, gạch ngang hoặc gạch dưới.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên không được để trống.")
            .MinimumLength(2).WithMessage("Họ và tên phải từ 2 ký tự trở lên.")
            .MaximumLength(100).WithMessage("Họ và tên tối đa 100 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Định dạng Email không hợp lệ.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.")
            .Must(EmailDomainPolicy.IsAllowedEmailDomain)
            .WithMessage("Hệ thống không chấp nhận Email ảo / tạm thời. Vui lòng sử dụng Gmail hoặc Email học tập thật (@vku.udn.vn).");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Mật khẩu xác nhận không khớp.");
    }
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.StudentCode)
            .NotEmpty().WithMessage("Mã số sinh viên không được để trống.")
            .MaximumLength(20).WithMessage("Mã số sinh viên tối đa 20 ký tự.")
            .Matches("^[A-Za-z0-9_-]+$").WithMessage("Mã số sinh viên chỉ gồm chữ cái, chữ số, gạch ngang hoặc gạch dưới.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên không được để trống.")
            .MinimumLength(2).WithMessage("Họ và tên phải từ 2 ký tự trở lên.")
            .MaximumLength(100).WithMessage("Họ và tên tối đa 100 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Định dạng Email không hợp lệ.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.")
            .Must(EmailDomainPolicy.IsAllowedEmailDomain)
            .WithMessage("Hệ thống không chấp nhận Email ảo / tạm thời. Vui lòng sử dụng Gmail hoặc Email học tập thật (@vku.udn.vn).");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Mật khẩu xác nhận không khớp.");

        RuleFor(x => x.OtpCode)
            .NotEmpty().WithMessage("Vui lòng nhập mã OTP 6 chữ số đã gửi về Gmail của bạn.")
            .Matches("^[0-9]{6}$").WithMessage("Mã xác thực OTP phải gồm đúng 6 chữ số.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập Email đăng nhập.")
            .EmailAddress().WithMessage("Định dạng Email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.");
    }
}

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequestDto>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên không được để trống.")
            .MaximumLength(100).WithMessage("Họ và tên tối đa 100 ký tự.");

        RuleFor(x => x.StudentCode)
            .MaximumLength(20).WithMessage("Mã số sinh viên tối đa 20 ký tự.")
            .When(x => !string.IsNullOrWhiteSpace(x.StudentCode));
    }
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequestDto>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu hiện tại.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu mới.")
            .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.");

        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword).WithMessage("Xác nhận mật khẩu mới không khớp.");
    }
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequestDto>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập địa chỉ Email đã đăng ký.")
            .EmailAddress().WithMessage("Định dạng địa chỉ Email không hợp lệ.");
    }
}

public class ResetPasswordWithOtpRequestValidator : AbstractValidator<ResetPasswordWithOtpRequestDto>
{
    public ResetPasswordWithOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Định dạng Email không hợp lệ.");

        RuleFor(x => x.OtpCode)
            .NotEmpty().WithMessage("Vui lòng nhập mã xác thực 6 chữ số.")
            .Matches("^[0-9]{6}$").WithMessage("Mã xác thực phải gồm đúng 6 chữ số.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu mới.")
            .MinimumLength(6).WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.");

        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword).WithMessage("Xác nhận mật khẩu mới không khớp.");
    }
}
