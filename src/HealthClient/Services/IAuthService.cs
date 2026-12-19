namespace HealthClient.Services
{
    public enum MaKetQua
    {
        ThanhCong,
        CanXacThuc2FaAdmin,
        SaiThongTin,   // sai ten dang nhap hoac mat khau (cung mot thong bao)
        TenDaTonTai,   // dang ky trung ten
        EmailDaTonTai, // dang ky trung email
        TenHoacEmailDaTonTai, // dang ky trung ten hoac email (server tra thong bao gop)
        LoiKetNoi,     // khong noi duoc server / mat mang
        LoiKhac
    }

    public sealed record KetQuaXacThuc(
        MaKetQua Ma,
        string? HoTen = null,
        string? ThongBao = null,
        string? ResetToken = null,
        string? VaiTro = null,
        int UserId = 0,
        bool? NeedBindEmail = null,
        string? MaskedEmail = null,
        string? PendingAuthToken = null);

    /// <summary>
    /// Cua ngo giua giao dien va tang mang. Form chi biet interface nay.
    /// </summary>
    public interface IAuthService
    {
        Task<KetQuaXacThuc> DangNhapAsync(
            string tenDangNhap, string matKhau,
            CancellationToken token = default);

        Task<KetQuaXacThuc> DangKyAsync(
            string tenDangNhap, string matKhau, string hoTen, string? email,
            CancellationToken token = default);

        Task<KetQuaXacThuc> QuenMatKhauAsync(
            string tenDangNhap, string email, string matKhauMoi,
            CancellationToken token = default);

        Task<KetQuaXacThuc> GuiOtpQuenMatKhauAsync(
            string email,
            string? tenDangNhap = null,
            CancellationToken token = default);

        Task<KetQuaXacThuc> XacThucOtpQuenMatKhauAsync(
            string email, string otpCode,
            CancellationToken token = default);

        Task<KetQuaXacThuc> DatLaiMatKhauBangTokenAsync(
            string resetToken, string matKhauMoi,
            CancellationToken token = default);

        Task<KetQuaXacThuc> GuiOtpAdminAsync(
            string? email = null,
            CancellationToken token = default)
            => Task.FromResult(new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: "Đã gửi OTP (giả lập: 123456)."));

        Task<KetQuaXacThuc> XacThucOtpAdminAsync(
            string otpCode,
            CancellationToken token = default)
            => Task.FromResult(otpCode == "123456"
                ? new KetQuaXacThuc(MaKetQua.ThanhCong, ThongBao: "Xác thực thành công.")
                : new KetQuaXacThuc(MaKetQua.SaiThongTin, ThongBao: "Sai mã OTP."));

        Task DangXuatAsync(CancellationToken token = default) => Task.CompletedTask;
    }

    public static class AppServices
    {
        public static IAuthService Auth { get; set; } = new AuthServiceTam();
    }
}
