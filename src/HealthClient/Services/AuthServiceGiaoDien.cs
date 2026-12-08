namespace HealthClient.Services
{
    /// <summary>
    /// Dich vu xac thuc UI thuan (khong can server, khong co tai khoan demo san).
    /// Cho phep nhap tay bat ky ten dang nhap va mat khau khac rong nao de vao Trang chu.
    /// </summary>
    internal sealed class AuthServiceGiaoDien : IAuthService
    {
        private readonly Dictionary<string, (string MatKhau, string HoTen, string Email)> _taiKhoanPhien =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> _otpTheoEmail =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> _emailTheoToken =
            new(StringComparer.Ordinal);

        public async Task<KetQuaXacThuc> DangNhapAsync(
            string tenDangNhap, string matKhau, CancellationToken token = default)
        {
            await Task.Delay(120, token);

            string ten = (tenDangNhap ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(ten) || string.IsNullOrEmpty(matKhau))
                return new KetQuaXacThuc(MaKetQua.SaiThongTin, ThongBao: "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");

            string vaiTro = XacDinhVaiTroOffline(ten);
            int userId = vaiTro switch
            {
                "SystemAdmin" => 1,
                "ContentAdmin" => 2,
                _ => 10
            };

            if (_taiKhoanPhien.TryGetValue(ten, out var daDangKy))
                return new KetQuaXacThuc(MaKetQua.ThanhCong, HoTen: daDangKy.HoTen, VaiTro: vaiTro, UserId: userId);

            return new KetQuaXacThuc(MaKetQua.ThanhCong, HoTen: ten, VaiTro: vaiTro, UserId: userId);
        }

        private static string XacDinhVaiTroOffline(string ten)
        {
            if (ten.Equals("admin01", StringComparison.OrdinalIgnoreCase) ||
                ten.Equals("sysadmin", StringComparison.OrdinalIgnoreCase) ||
                ten.Equals("systemadmin", StringComparison.OrdinalIgnoreCase))
                return "SystemAdmin";

            if (ten.Equals("bacsi01", StringComparison.OrdinalIgnoreCase) ||
                ten.Equals("admin_content", StringComparison.OrdinalIgnoreCase) ||
                ten.Equals("bacsi", StringComparison.OrdinalIgnoreCase))
                return "ContentAdmin";

            return "User";
        }

        public async Task<KetQuaXacThuc> DangKyAsync(
            string tenDangNhap, string matKhau, string hoTen, string? email, CancellationToken token = default)
        {
            await Task.Delay(120, token);

            string ten = (tenDangNhap ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(ten) || string.IsNullOrEmpty(matKhau))
                return new KetQuaXacThuc(MaKetQua.LoiKhac, ThongBao: "Vui lòng nhập đầy đủ thông tin đăng ký.");

            if (_taiKhoanPhien.ContainsKey(ten))
                return new KetQuaXacThuc(MaKetQua.TenDaTonTai, ThongBao: "Tên đăng nhập này đã được tạo trong phiên hiện tại.");

            string hoTenChuan = string.IsNullOrWhiteSpace(hoTen) ? ten : hoTen.Trim();
            _taiKhoanPhien[ten] = (matKhau, hoTenChuan, (email ?? string.Empty).Trim());
            return new KetQuaXacThuc(MaKetQua.ThanhCong, HoTen: hoTenChuan);
        }

        public async Task<KetQuaXacThuc> QuenMatKhauAsync(
            string tenDangNhap, string email, string matKhauMoi, CancellationToken token = default)
        {
            await Task.Delay(100, token);
            string ten = (tenDangNhap ?? string.Empty).Trim();
            if (_taiKhoanPhien.TryGetValue(ten, out var cu))
                _taiKhoanPhien[ten] = (matKhauMoi, cu.HoTen, cu.Email);

            return new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: "Đã đặt lại mật khẩu thành công.");
        }

        public async Task<KetQuaXacThuc> GuiOtpQuenMatKhauAsync(
            string email, string? tenDangNhap = null, CancellationToken token = default)
        {
            await Task.Delay(100, token);
            string mail = (email ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(mail))
                return new KetQuaXacThuc(MaKetQua.LoiKhac, ThongBao: "Vui lòng nhập email để nhận mã OTP.");

            _otpTheoEmail[mail] = "123456";
            return new KetQuaXacThuc(
                MaKetQua.ThanhCong,
                ThongBao: "Chế độ giao diện offline: nhập mã OTP 123456 để tiếp tục.");
        }

        public async Task<KetQuaXacThuc> XacThucOtpQuenMatKhauAsync(
            string email, string otpCode, CancellationToken token = default)
        {
            await Task.Delay(100, token);
            string mail = (email ?? string.Empty).Trim();
            string ma = (otpCode ?? string.Empty).Trim();

            if (!_otpTheoEmail.TryGetValue(mail, out string? kyVong))
                kyVong = "123456";

            if (!string.Equals(ma, kyVong, StringComparison.Ordinal))
                return new KetQuaXacThuc(MaKetQua.SaiThongTin, ThongBao: "Mã OTP không đúng (thử 123456).");

            string resetToken = Guid.NewGuid().ToString("N");
            _emailTheoToken[resetToken] = mail;
            return new KetQuaXacThuc(MaKetQua.ThanhCong, ResetToken: resetToken);
        }

        public async Task<KetQuaXacThuc> DatLaiMatKhauBangTokenAsync(
            string resetToken, string matKhauMoi, CancellationToken token = default)
        {
            await Task.Delay(100, token);
            if (_emailTheoToken.TryGetValue(resetToken, out string? mail))
            {
                string? key = _taiKhoanPhien
                    .Where(kv => string.Equals(kv.Value.Email, mail, StringComparison.OrdinalIgnoreCase))
                    .Select(kv => kv.Key)
                    .FirstOrDefault();

                if (key != null && _taiKhoanPhien.TryGetValue(key, out var cu))
                    _taiKhoanPhien[key] = (matKhauMoi, cu.HoTen, cu.Email);

                _emailTheoToken.Remove(resetToken);
            }
            return new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: "Đã đặt lại mật khẩu thành công.");
        }
    }
}
