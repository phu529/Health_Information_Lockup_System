using HealthServer.Network;
using HealthShared;
using HealthShared.Validation;
using Microsoft.Data.SqlClient;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace HealthServer;

internal sealed class AuthRequestHandler
{
    private const int MaxSessionsUser = 5;
    private const int MaxSessionsAdmin = 2;
    private readonly UserRepository _users;
    private readonly Action<int>? _thuHoiPhien;
    private readonly PasswordResetService? _passwordReset;
    private readonly Func<int, List<ClientSession>>? _layPhienTheoUser;
    private readonly Func<ClientSession, string, object, Task>? _guiThongBaoDay;
    private sealed record PendingAdmin2FaState(
        int UserId,
        string Username,
        string Role,
        string FullName,
        string BoundEmail,
        byte[]? OtpHash = null,
        DateTime ExpiresAtUtc = default,
        int FailedAttempts = 0);

    private readonly SmtpEmailSender? _emailSender;
    private readonly MailQueue? _mailQueue;
    private readonly ResetRateLimiter? _rateLimiter;
    private readonly ConcurrentDictionary<string, PendingAdmin2FaState> _pending2Fa = new();

    public AuthRequestHandler(
        UserRepository users,
        Action<int>? thuHoiPhien = null,
        PasswordResetService? passwordReset = null,
        Func<int, List<ClientSession>>? layPhienTheoUser = null,
        Func<ClientSession, string, object, Task>? guiThongBaoDay = null,
        SmtpEmailSender? emailSender = null,
        MailQueue? mailQueue = null,
        ResetRateLimiter? rateLimiter = null)
    {
        _users = users;
        _thuHoiPhien = thuHoiPhien;
        _passwordReset = passwordReset;
        _layPhienTheoUser = layPhienTheoUser;
        _guiThongBaoDay = guiThongBaoDay;
        _emailSender = emailSender;
        _mailQueue = mailQueue;
        _rateLimiter = rateLimiter;
    }

    public async Task<BaseResponse> LoginAsync(LoginPayload? payload, ClientSession? session = null)
    {
        // Kiểm tra dữ liệu đầu vào -> kiểm trạng thái khóa tạm 15 phút -> đối chiếu mật khẩu PBKDF2-HMAC-SHA256 tại Server.
        if (payload is null ||
            InputValidator.KiemTraDangNhap(payload.TenDangNhap, payload.MatKhau).Count > 0)
        {
            return LoginResponse(ErrorCode.BadRequest, "Thiếu tên đăng nhập hoặc mật khẩu.");
        }

        var user = await _users.FindForLoginAsync(payload.TenDangNhap.Trim());

        if (user?.LockedUntil is { } lockedUntil && lockedUntil > DateTime.UtcNow)
        {
            int minutes = (int)Math.Ceiling((lockedUntil - DateTime.UtcNow).TotalMinutes);
            return LoginResponse(ErrorCode.Locked,
                $"Tài khoản đang bị khóa, thử lại sau {minutes} phút.");
        }

        if (user is null || !await VerifyAndRecordAsync(user, payload.MatKhau))
        {
            return LoginResponse(ErrorCode.Unauthorized, "Đăng nhập bị từ chối.");
        }

        var profile = await _users.GetProfileAsync(user.UserId);
        if (profile is null)
        {
            return LoginResponse(ErrorCode.InternalServerError, "Không đọc được hồ sơ.");
        }

        // Yêu cầu 2FA OTP cho Admin hoặc Bác sĩ
        bool require2Fa = UserRoles.CanManageContent(user.Role) ||
                          string.Equals(user.Role, "Doctor", StringComparison.OrdinalIgnoreCase);

        if (require2Fa)
        {
            if (session is null)
                return LoginResponse(ErrorCode.Unauthorized, "Phiên kết nối không hợp lệ cho tài khoản quản trị.");

            bool hasRealEmail = !string.IsNullOrWhiteSpace(profile.Email) &&
                                !profile.Email.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) &&
                                !profile.Email.EndsWith(".local", StringComparison.OrdinalIgnoreCase) &&
                                !profile.Email.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);

            if (!hasRealEmail)
            {
                return LoginResponse(
                    ErrorCode.Forbidden,
                    "Tài khoản chưa có email xác thực hợp lệ. Vui lòng liên hệ Quản trị viên hệ thống để cập nhật email.");
            }

            string boundEmail = profile.Email!.Trim();

            // Chưa gọi session.GanNguoiDung(...) => chưa cấp quyền vào hệ thống
            _pending2Fa[session.Id] = new PendingAdmin2FaState(
                UserId: user.UserId,
                Username: profile.Username,
                Role: user.Role,
                FullName: profile.FullName,
                BoundEmail: boundEmail);

            return LoginResponse(
                ErrorCode.Success,
                "Yêu cầu xác thực 2 bước qua email.",
                ProtocolHelper.SerializeData(new AdminOtpRequiredPayload(
                    Requires2Fa: true,
                    MaskedEmail: MaskEmail(boundEmail),
                    VaiTro: user.Role)));
        }

        // Kiểm tra giới hạn thiết bị đăng nhập song song (User: tối đa 5, Admin/Bác sĩ: tối đa 2) trước khi cấp phiên.
        bool isAdmin = UserRoles.CanManageContent(user.Role);
        int gioiHan = isAdmin ? MaxSessionsAdmin : MaxSessionsUser;

        var cacPhienCu = _layPhienTheoUser?.Invoke(user.UserId)
            .Where(p => session is null || p.Id != session.Id)
            .ToList() ?? new List<ClientSession>();

        if (cacPhienCu.Count >= gioiHan)
        {
            return LoginResponse(
                ErrorCode.Conflict,
                $"Tài khoản đã đạt giới hạn tối đa {gioiHan} thiết bị đăng nhập cùng lúc. Vui lòng đăng xuất bớt thiết bị cũ trước khi đăng nhập thêm.");
        }

        session?.GanNguoiDung(user.UserId, user.Role);

        // Đẩy cảnh báo NEW_LOGIN_ALERT về các thiết bị cũ đang đăng nhập cùng tài khoản.
        if (cacPhienCu.Count > 0 && _guiThongBaoDay is not null && session is not null)
        {
            string ipMoi = (session.DiaChiClient as System.Net.IPEndPoint)?.Address.ToString() ?? "không rõ";
            var alert = new NewLoginAlertPayload(session.TenMay, ipMoi, DateTime.UtcNow);
            foreach (var phienCu in cacPhienCu)
                _ = _guiThongBaoDay(phienCu, SessionCommands.NewLoginAlert, alert);
        }

        return LoginResponse(
            ErrorCode.Success,
            "Đăng nhập thành công.",
            ProtocolHelper.SerializeData(new AuthSuccessPayload(profile.FullName, user.Role, user.UserId)));
    }

    public async Task<BaseResponse> SendAdminOtpAsync(AdminOtpSendPayload? _, ClientSession session)
    {
        if (!_pending2Fa.TryGetValue(session.Id, out var state))
            return Response(AuthCommands.AdminOtpSend, ErrorCode.Unauthorized, "Không tìm thấy phiên đăng nhập chờ 2FA.");

        string targetEmail = state.BoundEmail;
        if (string.IsNullOrWhiteSpace(targetEmail))
            return Response(AuthCommands.AdminOtpSend, ErrorCode.Forbidden, "Tài khoản chưa có email xác thực hợp lệ. Vui lòng liên hệ Quản trị viên hệ thống để cập nhật email.");

        string clientIp = session.DiaChiClient?.ToString() ?? "unknown";
        if (_rateLimiter is not null)
        {
            var (choPhep, _, thongBaoGioiHan) = _rateLimiter.KiemTraVaGhiNhanGuiMa(targetEmail, clientIp);
            if (!choPhep)
                return Response(AuthCommands.AdminOtpSend, ErrorCode.Locked, thongBaoGioiHan);
        }

        // Sinh mã OTP 6 số ngẫu nhiên -> băm SHA-256 lưu RAM (hiệu lực 5 phút) -> đẩy job gửi email vào hàng đợi MailQueue.
        string otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        byte[] otpHash = SHA256.HashData(Encoding.UTF8.GetBytes(otpCode));

        _pending2Fa[session.Id] = state with
        {
            OtpHash = otpHash,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5),
            FailedAttempts = 0
        };

        if (_mailQueue is not null)
            await _mailQueue.EnqueueAsync(new MailJob(targetEmail, state.FullName, otpCode, state.Role, state.Username));
        else if (_emailSender is not null)
            await _emailSender.SendPasswordResetOtpAsync(targetEmail, state.FullName, otpCode, state.Role, state.Username);

        string thongBao = _emailSender is not null && !_emailSender.IsConfigured
            ? "Dịch vụ gửi email trên máy chủ hiện chưa sẵn sàng. Vui lòng thử lại sau hoặc liên hệ quản trị viên."
            : "Đã gửi mã OTP về email.";
        return Response(AuthCommands.AdminOtpSend, ErrorCode.Success, thongBao);
    }

    public async Task<BaseResponse> VerifyAdminOtpAsync(AdminOtpVerifyPayload? payload, ClientSession session)
    {
        if (!_pending2Fa.TryGetValue(session.Id, out var state) || state.OtpHash is null)
            return Response(AuthCommands.AdminOtpVerify, ErrorCode.Unauthorized, "Chưa có yêu cầu OTP hoặc phiên đã hết hạn.");

        if (DateTime.UtcNow > state.ExpiresAtUtc)
        {
            _pending2Fa.TryRemove(session.Id, out _);
            return Response(AuthCommands.AdminOtpVerify, ErrorCode.Unauthorized, "Mã OTP đã hết hạn. Vui lòng gửi lại mã mới.");
        }

        if (state.FailedAttempts >= 5)
        {
            _pending2Fa.TryRemove(session.Id, out _);
            return Response(AuthCommands.AdminOtpVerify, ErrorCode.Locked, "Bạn đã nhập sai OTP quá 5 lần. Vui lòng đăng nhập lại.");
        }

        if (InputValidator.KiemTraOtp(payload?.OtpCode).Count > 0)
            return Response(AuthCommands.AdminOtpVerify, ErrorCode.BadRequest, "Mã OTP phải gồm 6 chữ số.");

        byte[] inputHash = SHA256.HashData(Encoding.UTF8.GetBytes(payload!.OtpCode.Trim()));
        if (!CryptographicOperations.FixedTimeEquals(state.OtpHash, inputHash))
        {
            int nextFailed = state.FailedAttempts + 1;
            _pending2Fa[session.Id] = state with { FailedAttempts = nextFailed };
            if (nextFailed >= 5)
            {
                if (!string.IsNullOrWhiteSpace(state.BoundEmail))
                    _rateLimiter?.KhoaEmailTamThoi(state.BoundEmail);
                _pending2Fa.TryRemove(session.Id, out _);
                return Response(AuthCommands.AdminOtpVerify, ErrorCode.Locked, "Bạn đã nhập sai OTP quá 5 lần.");
            }
            return Response(AuthCommands.AdminOtpVerify, ErrorCode.Unauthorized, $"Mã OTP không đúng. Còn {5 - nextFailed} lần thử.");
        }

        _pending2Fa.TryRemove(session.Id, out _);

        int gioiHan = MaxSessionsAdmin;
        var cacPhienCu = _layPhienTheoUser?.Invoke(state.UserId)
            .Where(p => p.Id != session.Id)
            .ToList() ?? new List<ClientSession>();

        if (cacPhienCu.Count >= gioiHan)
        {
            return Response(
                AuthCommands.AdminOtpVerify,
                ErrorCode.Conflict,
                $"Tài khoản đã đạt giới hạn tối đa {gioiHan} thiết bị đăng nhập cùng lúc.");
        }

        session.GanNguoiDung(state.UserId, state.Role);

        if (cacPhienCu.Count > 0 && _guiThongBaoDay is not null)
        {
            string ipMoi = (session.DiaChiClient as IPEndPoint)?.Address.ToString() ?? "không rõ";
            var alert = new NewLoginAlertPayload(session.TenMay, ipMoi, DateTime.UtcNow);
            foreach (var phienCu in cacPhienCu)
                _ = _guiThongBaoDay(phienCu, SessionCommands.NewLoginAlert, alert);
        }

        return Response(
            AuthCommands.AdminOtpVerify,
            ErrorCode.Success,
            "Xác thực 2 bước thành công.",
            ProtocolHelper.SerializeData(new AuthSuccessPayload(state.FullName, state.Role, state.UserId)));
    }

    private static string MaskEmail(string email)
    {
        int at = email.IndexOf('@');
        if (at <= 1) return email;
        string name = email[..at];
        string domain = email[at..];
        string visible = name.Length <= 2 ? name[..1] : name[..2];
        return $"{visible}***{domain}";
    }

    private async Task<bool> VerifyAndRecordAsync(LoginUser user, string password)
    {
        bool matches = MatKhau.KiemTra(password, user.Salt, user.PasswordHash, user.Iterations);
        return await _users.RecordLoginResultAsync(user.UserId, matches);
    }

    private static BaseResponse LoginResponse(
        ErrorCode status, string message, string payload = "")
    {
        return new BaseResponse
        {
            Command = AuthCommands.Login,
            Status = status,
            Message = message,
            Payload = payload
        };
    }

    public async Task<BaseResponse> RegisterAsync(RegisterPayload? payload)
    {
        var username = payload?.TenDangNhap?.Trim();
        var password = payload?.MatKhau;
        var fullName = payload?.HoTen?.Trim();
        var email = payload?.Email?.Trim();

        var errors = InputValidator.KiemTraDangKy(
            fullName, username, password, password, email);
        if (errors.Count > 0)
            return RegisterResponse(ErrorCode.BadRequest, string.Join(" ", errors.Values));

        username = username!;
        fullName = fullName!;
        password = password!;
        email = email!;

        var (saltBase64, hashBase64) = MatKhau.Tao(password!);

        try
        {
            await _users.CreateUserAsync(
                username!,
                hashBase64,
                saltBase64,
                fullName!,
                email);
        }
        catch (ArgumentException ex)
        {
            return RegisterResponse(ErrorCode.BadRequest, ex.Message);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            if (ex.Message.Contains("UX_Users_Email", StringComparison.OrdinalIgnoreCase))
                return RegisterResponse(ErrorCode.Conflict, "Email đã được sử dụng.");

            if (await _users.FindForLoginAsync(username) is not null)
                return RegisterResponse(ErrorCode.Conflict, "Tên đăng nhập đã được sử dụng.");

            return RegisterResponse(ErrorCode.Conflict, "Email đã được sử dụng.");
        }

        return RegisterResponse(
            ErrorCode.Success,
            "Đăng ký thành công.",
            ProtocolHelper.SerializeData(new AuthSuccessPayload(fullName)));
    }

    private static BaseResponse RegisterResponse(
        ErrorCode status, string message, string payload = "")
    {
        return new BaseResponse
        {
            Command = AuthCommands.Register,
            Status = status,
            Message = message,
            Payload = payload
        };
    }

    public async Task<BaseResponse> RequestPasswordResetOtpAsync(RequestPasswordResetOtpPayload? payload, ClientSession? session = null)
    {
        if (_passwordReset is null)
            return Response(AuthCommands.RequestPasswordResetOtp, ErrorCode.InternalServerError, "Dịch vụ quên mật khẩu chưa được cấu hình.");

        var errors = InputValidator.KiemTraEmail(payload?.Email);
        if (errors.Count > 0)
            return Response(AuthCommands.RequestPasswordResetOtp, ErrorCode.BadRequest, string.Join(" ", errors.Values));

        string? clientIp = session?.DiaChiClient?.ToString();
        var reqResult = await _passwordReset.RequestResetOtpAsync(payload!.Email.Trim(), payload.TenDangNhap, clientIp);
        if (!reqResult.Success)
        {
            return Response(
                AuthCommands.RequestPasswordResetOtp,
                reqResult.RateLimited ? ErrorCode.Locked : ErrorCode.Unauthorized,
                reqResult.Message);
        }

        return Response(
            AuthCommands.RequestPasswordResetOtp,
            ErrorCode.Success,
            reqResult.Message);
    }

    public async Task<BaseResponse> VerifyPasswordResetOtpAsync(VerifyPasswordResetOtpPayload? payload)
    {
        if (_passwordReset is null)
            return Response(AuthCommands.VerifyPasswordResetOtp, ErrorCode.InternalServerError, "Dịch vụ quên mật khẩu chưa được cấu hình.");

        var emailErrors = InputValidator.KiemTraEmail(payload?.Email);
        var otpErrors = InputValidator.KiemTraOtp(payload?.OtpCode);
        if (emailErrors.Count > 0 || otpErrors.Count > 0)
        {
            var allErrors = emailErrors.Values.Concat(otpErrors.Values);
            return Response(AuthCommands.VerifyPasswordResetOtp, ErrorCode.BadRequest, string.Join(" ", allErrors));
        }

        var (result, resetToken) = await _passwordReset.VerifyOtpAsync(payload!.Email.Trim(), payload.OtpCode.Trim());

        return result.Status switch
        {
            OtpVerifyStatus.Success when resetToken is not null => Response(
                AuthCommands.VerifyPasswordResetOtp,
                ErrorCode.Success,
                "Xác thực OTP thành công.",
                ProtocolHelper.SerializeData(new VerifyPasswordResetOtpResponsePayload(resetToken))),

            OtpVerifyStatus.TooManyAttempts => Response(
                AuthCommands.VerifyPasswordResetOtp,
                ErrorCode.Locked,
                "Bạn đã nhập sai OTP quá 5 lần. Vui lòng yêu cầu mã OTP mới."),

            _ => Response(
                AuthCommands.VerifyPasswordResetOtp,
                ErrorCode.Unauthorized,
                result.RemainingAttempts > 0
                    ? $"Mã OTP không đúng hoặc đã hết hạn. Còn {result.RemainingAttempts} lần thử."
                    : "Mã OTP không đúng hoặc đã hết hạn.")
        };
    }

    public async Task<BaseResponse> ResetPasswordWithTokenAsync(ResetPasswordWithTokenPayload? payload, ClientSession? session = null)
    {
        if (_passwordReset is null)
            return Response(AuthCommands.ResetPasswordWithToken, ErrorCode.InternalServerError, "Dịch vụ quên mật khẩu chưa được cấu hình.");

        if (InputValidator.KiemTraResetToken(payload?.ResetToken).Count > 0)
            return Response(AuthCommands.ResetPasswordWithToken, ErrorCode.BadRequest, "Phiên đặt lại mật khẩu không hợp lệ.");

        var pwdErrors = InputValidator.KiemTraDatLaiMatKhau(payload!.MatKhauMoi);
        if (pwdErrors.Count > 0)
            return Response(AuthCommands.ResetPasswordWithToken, ErrorCode.BadRequest, string.Join(" ", pwdErrors.Values));

        string? clientIp = session?.DiaChiClient?.ToString();
        var (outcome, userId) = await _passwordReset.ResetPasswordWithCheckAsync(payload.ResetToken, payload.MatKhauMoi, clientIp);
        if (outcome == ResetPasswordOutcome.SameAsOldPassword)
        {
            return Response(
                AuthCommands.ResetPasswordWithToken,
                ErrorCode.BadRequest,
                "Mật khẩu mới không được trùng với mật khẩu hiện tại.");
        }

        if (outcome != ResetPasswordOutcome.Success || userId is null)
        {
            return Response(
                AuthCommands.ResetPasswordWithToken,
                ErrorCode.Unauthorized,
                "Phiên đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
        }

        _thuHoiPhien?.Invoke(userId.Value);

        return Response(
            AuthCommands.ResetPasswordWithToken,
            ErrorCode.Success,
            "Đặt lại mật khẩu thành công.");
    }

    public async Task<BaseResponse> ForgotPasswordAsync(ForgotPasswordPayload? payload)
    {
        var username = payload?.TenDangNhap?.Trim();
        var email = payload?.Email?.Trim();
        var newPassword = payload?.MatKhauMoi;

        if (InputValidator.KiemTraQuenMatKhau(username, email, newPassword).Count > 0)
            return ForgotResponse(ErrorCode.BadRequest, "Thông tin nhập chưa hợp lệ.");

        const string VerifyFailed = "Thông tin xác minh không đúng.";

        var user = await _users.FindForLoginAsync(username!);
        if (user is null || !user.IsActive)
            return ForgotResponse(ErrorCode.Unauthorized, VerifyFailed);

        if (user.LockedUntil is { } until && until > DateTime.UtcNow)
            return ForgotResponse(ErrorCode.Locked, "Tài khoản đang bị khóa, thử lại sau.");

        var profile = await _users.GetProfileAsync(user.UserId);
        if (profile?.Email is null ||
            !string.Equals(profile.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return ForgotResponse(ErrorCode.Unauthorized, VerifyFailed);
        }

        var (saltBase64, hashBase64) = MatKhau.Tao(newPassword!);

        bool updated = await _users.UpdatePasswordAsync(
            user.UserId, hashBase64, saltBase64, MatKhau.VONG_LAP_MAC_DINH);

        if (!updated)
        {
            return ForgotResponse(ErrorCode.InternalServerError, "Không đổi được mật khẩu.");
        }

        _thuHoiPhien?.Invoke(user.UserId);

        return ForgotResponse(ErrorCode.Success, "Đổi mật khẩu thành công.");
    }

    private static BaseResponse ForgotResponse(ErrorCode status, string message)
        => Response(AuthCommands.ForgotPassword, status, message);

    private static BaseResponse Response(
        string command, ErrorCode status, string message, string payload = "")
    {
        return new BaseResponse
        {
            Command = command,
            Status = status,
            Message = message,
            Payload = payload
        };
    }
}
