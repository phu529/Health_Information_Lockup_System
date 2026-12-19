using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;
using HealthClient.Network;
using HealthShared;

namespace HealthClient.Services;

/// <summary>
/// Đăng nhập / đăng ký / quên mật khẩu qua Server thật qua TcpClientHelper.Shared.
/// </summary>
public sealed class AuthServiceTcp : IAuthService
{
    public Task<KetQuaXacThuc> DangNhapAsync(
        string tenDangNhap, string matKhau, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.Login,
            new LoginPayload(tenDangNhap, matKhau, Environment.MachineName, Environment.OSVersion.ToString()),
            token);
    }

    public Task<KetQuaXacThuc> DangKyAsync(
        string tenDangNhap, string matKhau, string hoTen, string? email,
        CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.Register,
            new RegisterPayload(tenDangNhap, matKhau, hoTen, email),
            token);
    }

    public Task<KetQuaXacThuc> QuenMatKhauAsync(
        string tenDangNhap, string email, string matKhauMoi,
        CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.ForgotPassword,
            new ForgotPasswordPayload(tenDangNhap, email, matKhauMoi),
            token);
    }

    public Task<KetQuaXacThuc> GuiOtpQuenMatKhauAsync(
        string email, string? tenDangNhap = null, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.RequestPasswordResetOtp,
            new RequestPasswordResetOtpPayload(email, tenDangNhap),
            token);
    }

    public Task<KetQuaXacThuc> XacThucOtpQuenMatKhauAsync(
        string email, string otpCode, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.VerifyPasswordResetOtp,
            new VerifyPasswordResetOtpPayload(email, otpCode),
            token);
    }

    public Task<KetQuaXacThuc> DatLaiMatKhauBangTokenAsync(
        string resetToken, string matKhauMoi, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.ResetPasswordWithToken,
            new ResetPasswordWithTokenPayload(resetToken, matKhauMoi),
            token);
    }

    public Task<KetQuaXacThuc> GuiOtpAdminAsync(
    string? email = null, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.AdminOtpSend,
            string.IsNullOrWhiteSpace(email) ? null : new AdminOtpSendPayload(email.Trim()),
            token);
    }

    public Task<KetQuaXacThuc> XacThucOtpAdminAsync(
        string otpCode, CancellationToken token = default)
    {
        return GuiAsync(
            AuthCommands.AdminOtpVerify,
            new AdminOtpVerifyPayload(otpCode.Trim()),
            token);
    }

    public async Task DangXuatAsync(CancellationToken token = default)
    {
        try
        {
            if (TcpClientHelper.Shared.DangNoi)
                await TcpClientHelper.Shared.SendAsync(SessionCommands.Logout, null, token, TimeSpan.FromSeconds(2));
        }
        catch
        {
        }
        finally
        {
            TcpClientHelper.Shared.NgatKetNoi();
        }
    }

    private static async Task<KetQuaXacThuc> GuiAsync<TPayload>(
        string command, TPayload? payload, CancellationToken token)
    {
        try
        {
            string? serialized = payload is null ? null : ProtocolHelper.SerializeData(payload);
            BaseResponse response = await TcpClientHelper.Shared.SendAsync(
                command, serialized, token);

            if (response.Command != command)
            {
                return new KetQuaXacThuc(MaKetQua.LoiKhac,
                    ThongBao: "Phản hồi từ máy chủ không hợp lệ.");
            }

            if (command == AuthCommands.Login &&
                (response.Status == ErrorCode.Unauthorized ||
                 response.Status == ErrorCode.BadRequest))
            {
                return new KetQuaXacThuc(MaKetQua.SaiThongTin,
                    ThongBao: "Tên đăng nhập hoặc mật khẩu không đúng.");
            }

            if (command == AuthCommands.Register && response.Status == ErrorCode.Conflict)
            {
                string msg = string.IsNullOrWhiteSpace(response.Message)
                    ? "Tên đăng nhập hoặc email đã tồn tại."
                    : response.Message;

                bool coEmail = msg.Contains("email", StringComparison.OrdinalIgnoreCase);
                bool coTen = msg.Contains("tên đăng nhập", StringComparison.OrdinalIgnoreCase);
                MaKetQua ma = (coEmail && coTen)
                    ? MaKetQua.TenHoacEmailDaTonTai
                    : coEmail
                        ? MaKetQua.EmailDaTonTai
                        : MaKetQua.TenDaTonTai;

                return new KetQuaXacThuc(ma, ThongBao: msg);
            }

            if ((command == AuthCommands.ForgotPassword ||
                 command == AuthCommands.VerifyPasswordResetOtp ||
                 command == AuthCommands.ResetPasswordWithToken ||
                 command == AuthCommands.AdminOtpSend ||     
                 command == AuthCommands.AdminOtpVerify) &&
                (response.Status == ErrorCode.Unauthorized ||
                 response.Status == ErrorCode.BadRequest ||
                 response.Status == ErrorCode.NotFound))
            {
                return new KetQuaXacThuc(MaKetQua.SaiThongTin,
                    ThongBao: string.IsNullOrWhiteSpace(response.Message)
                        ? "Thông tin xác thực không hợp lệ."
                        : response.Message);
            }

            if (response.Status != ErrorCode.Success)
            {
                var message = string.IsNullOrWhiteSpace(response.Message)
                    ? "Máy chủ không xử lý được yêu cầu."
                    : response.Message;

                return new KetQuaXacThuc(MaKetQua.LoiKhac, ThongBao: message);
            }

            if (command == AuthCommands.ForgotPassword ||
                command == AuthCommands.RequestPasswordResetOtp ||
                command == AuthCommands.ResetPasswordWithToken ||
                command == AuthCommands.AdminOtpSend)
            {
                var okMessage = string.IsNullOrWhiteSpace(response.Message)
                    ? "Thao tác thành công."
                    : response.Message;

                return new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: okMessage);
            }

            if (command == AuthCommands.VerifyPasswordResetOtp)
            {
                if (string.IsNullOrWhiteSpace(response.Payload))
                {
                    return new KetQuaXacThuc(MaKetQua.LoiKhac,
                        ThongBao: "Phản hồi thiếu ResetToken.");
                }

                var otpResult = ProtocolHelper.DeserializeData<VerifyPasswordResetOtpResponsePayload>(response.Payload);
                return otpResult is null || string.IsNullOrWhiteSpace(otpResult.ResetToken)
                    ? new KetQuaXacThuc(MaKetQua.LoiKhac, ThongBao: "Không đọc được ResetToken.")
                    : new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: response.Message, ResetToken: otpResult.ResetToken);
            }

            if (string.IsNullOrWhiteSpace(response.Payload))
            {
                return new KetQuaXacThuc(MaKetQua.LoiKhac,
                    ThongBao: "Phản hồi thiếu thông tin tài khoản.");
            }

            if (command == AuthCommands.Login)
{
    bool requires2Fa = false;
    bool? needBindEmail2Fa = null;
    string? maskedEmail2Fa = null;
    string? vaiTro2Fa = null;
    string? hoTen2Fa = null;
    int userId2Fa = 0;

    try
    {
        using JsonDocument doc = JsonDocument.Parse(response.Payload);
        JsonElement root = doc.RootElement;
        if (ThuLayThuocTinhJson(root, "Requires2Fa", out JsonElement pReq) &&
            pReq.ValueKind == JsonValueKind.True)
        {
            requires2Fa = true;
            if (ThuLayThuocTinhJson(root, "NeedsInitialEmail", out JsonElement pBind) &&
                pBind.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                needBindEmail2Fa = pBind.GetBoolean();
            }
            if (ThuLayThuocTinhJson(root, "MaskedEmail", out JsonElement pMask) &&
                pMask.ValueKind == JsonValueKind.String)
            {
                maskedEmail2Fa = pMask.GetString();
            }
            if (ThuLayThuocTinhJson(root, "VaiTro", out JsonElement pRole) &&
                pRole.ValueKind == JsonValueKind.String)
            {
                vaiTro2Fa = pRole.GetString();
            }
            if (ThuLayThuocTinhJson(root, "HoTen", out JsonElement pName) &&
                pName.ValueKind == JsonValueKind.String)
            {
                hoTen2Fa = pName.GetString();
            }
            if (ThuLayThuocTinhJson(root, "UserId", out JsonElement pId) &&
                pId.ValueKind == JsonValueKind.Number)
            {
                userId2Fa = pId.GetInt32();
            }
        }
    }
    catch
    {
    }

    if (requires2Fa)
    {
        return new KetQuaXacThuc(
            MaKetQua.CanXacThuc2FaAdmin,
            ThongBao: "Vui lòng xác thực 2 bước qua email.",
            HoTen: hoTen2Fa,
            VaiTro: vaiTro2Fa,
            UserId: userId2Fa,
            NeedBindEmail: needBindEmail2Fa,
            MaskedEmail: maskedEmail2Fa);
    }
}

            var result = ProtocolHelper.DeserializeData<AuthSuccessPayload>(response.Payload);
            if (result is null)
            {
                return new KetQuaXacThuc(MaKetQua.LoiKhac,
                    ThongBao: "Phản hồi thiếu thông tin tài khoản.");
            }

            bool? needBindEmail = null;
            string? maskedEmail = null;
            string? pendingAuthToken = null;
            try
            {
                using JsonDocument doc = JsonDocument.Parse(response.Payload);
                JsonElement root = doc.RootElement;
                if (ThuLayThuocTinhJson(root, "NeedBindEmail", out JsonElement pBind) &&
                    pBind.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    needBindEmail = pBind.GetBoolean();
                }
                if (ThuLayThuocTinhJson(root, "MaskedEmail", out JsonElement pMask) &&
                    pMask.ValueKind == JsonValueKind.String)
                {
                    maskedEmail = pMask.GetString();
                }
                if (ThuLayThuocTinhJson(root, "PendingAuthToken", out JsonElement pTok) &&
                    pTok.ValueKind == JsonValueKind.String)
                {
                    pendingAuthToken = pTok.GetString();
                }
            }
            catch
            {
            }

            return new KetQuaXacThuc(
                MaKetQua.ThanhCong,
                HoTen: result.HoTen,
                VaiTro: result.VaiTro,
                UserId: result.UserId,
                NeedBindEmail: needBindEmail,
                MaskedEmail: maskedEmail,
                PendingAuthToken: pendingAuthToken);
        }
        catch (TimeoutException)
        {
            return new KetQuaXacThuc(MaKetQua.LoiKetNoi,
                ThongBao: $"Hết thời gian chờ phản hồi từ máy chủ ({TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port}). Kiểm tra tường lửa hoặc kết nối mạng.");
        }
        catch (AuthenticationException ex)
        {
            return new KetQuaXacThuc(MaKetQua.LoiKetNoi,
                ThongBao: $"Lỗi bắt tay bảo mật TLS tới {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port}: {ex.Message}");
        }
        catch (SocketException ex)
        {
            string goiY = ex.SocketErrorCode switch
            {
                SocketError.ConnectionRefused =>
                    $"Máy chủ từ chối kết nối tại {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port} (HealthServer chưa chạy hoặc sai cổng).",
                SocketError.TimedOut or SocketError.HostUnreachable or SocketError.NetworkUnreachable =>
                    $"Không tới được {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port} ({ex.SocketErrorCode}): kiểm tra cùng Wi-Fi/Hotspot/VPN và Firewall cổng {TcpClientHelper.Shared.Port}.",
                SocketError.HostNotFound =>
                    $"Không phân giải được địa chỉ máy chủ '{TcpClientHelper.Shared.Host}'.",
                _ => $"Không kết nối được với máy chủ {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port} ({ex.SocketErrorCode})."
            };
            return new KetQuaXacThuc(MaKetQua.LoiKetNoi, ThongBao: goiY);
        }
        catch (IOException ex)
        {
            string detail = ex.InnerException is SocketException sock
                ? $"{sock.SocketErrorCode}: {sock.Message}"
                : ex.Message;
            return new KetQuaXacThuc(MaKetQua.LoiKetNoi,
                ThongBao: $"Mất kết nối tới máy chủ {TcpClientHelper.Shared.Host}:{TcpClientHelper.Shared.Port} ({detail}).");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return new KetQuaXacThuc(MaKetQua.LoiKhac,
                ThongBao: "Yêu cầu hoặc phản hồi không hợp lệ.");
        }
    }

    private static bool ThuLayThuocTinhJson(JsonElement obj, string name, out JsonElement val)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty prop in obj.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    val = prop.Value;
                    return true;
                }
            }
        }
        val = default;
        return false;
    }
}
