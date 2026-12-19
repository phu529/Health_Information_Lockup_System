namespace HealthShared;

public static class AuthCommands
{
    public const string Login = "LOGIN";
    public const string Register = "REGISTER";
    public const string ForgotPassword = "FORGOT_PWD";

    public const string RequestPasswordResetOtp = "FORGOT_PWD_REQUEST_OTP";
    public const string VerifyPasswordResetOtp = "FORGOT_PWD_VERIFY_OTP";
    public const string ResetPasswordWithToken = "FORGOT_PWD_RESET";

    // Xác thực 2 bước (OTP) cho Admin và Bác sĩ
    public const string AdminOtpSend = "ADMIN_OTP_SEND";
    public const string AdminOtpVerify = "ADMIN_OTP_VERIFY";
}

public sealed record LoginPayload(
    string TenDangNhap,
    string MatKhau,
    string? TenMay = null,
    string? HeDieuHanh = null);

public sealed record RegisterPayload(
    string TenDangNhap,
    string MatKhau,
    string HoTen,
    string? Email);

public sealed record ForgotPasswordPayload(
    string TenDangNhap,
    string Email,
    string MatKhauMoi);

public sealed record RequestPasswordResetOtpPayload(
    string Email,
    string? TenDangNhap = null);

public sealed record VerifyPasswordResetOtpPayload(
    string Email,
    string OtpCode);

public sealed record VerifyPasswordResetOtpResponsePayload(
    string ResetToken);

public sealed record ResetPasswordWithTokenPayload(
    string ResetToken,
    string MatKhauMoi);

public sealed record AdminOtpSendPayload(
    string? Email = null);

public sealed record AdminOtpVerifyPayload(
    string OtpCode);

public sealed record AdminOtpRequiredPayload(
    bool Requires2Fa = true,
    bool NeedsInitialEmail = false,
    string? MaskedEmail = null);

public sealed record AuthSuccessPayload(
    string HoTen,
    string VaiTro = "User",
    int UserId = 0);


