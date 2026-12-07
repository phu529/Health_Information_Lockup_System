using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HealthClient.Services
{
    public sealed class TuyChonThongBaoNguoiDung
    {
        public bool NhacTaiKham { get; set; } = true;
        public bool TinNhanTuVanMoi { get; set; } = true;
        public bool BaoLoiHoTroMoi { get; set; } = true;
        public bool YeuCauCapQuyenMoi { get; set; } = true;
        public bool ThongBaoYTe { get; set; } = true;
        public bool ThongBaoBaoTri { get; set; } = true;
        public bool CanhBaoBaoMat { get; set; } = true;

        public TuyChonThongBaoNguoiDung BanSao() => new()
        {
            NhacTaiKham = NhacTaiKham,
            TinNhanTuVanMoi = TinNhanTuVanMoi,
            BaoLoiHoTroMoi = BaoLoiHoTroMoi,
            YeuCauCapQuyenMoi = YeuCauCapQuyenMoi,
            ThongBaoYTe = ThongBaoYTe,
            ThongBaoBaoTri = ThongBaoBaoTri,
            CanhBaoBaoMat = CanhBaoBaoMat
        };
    }

    public sealed record TaiKhoanQuanTriItem(
        int UserId,
        string TenDangNhap,
        string HoTen,
        string Email,
        string VaiTro,
        DateTime NgayCap,
        string NguoiCap,
        bool LaMacDinh);

    public sealed record ThietBiTinCayItem(
        string TenMay,
        string HeDieuHanh,
        DateTime NgayTinCay);

    public sealed record KhoaTruyCapItem(
        string Id,
        string TenKhoa,
        string TenMay,
        DateTime NgayTao);

    /// <summary>
    /// Quản lý cấu hình cục bộ cho client: nhớ tài khoản/mật khẩu (mã hóa DPAPI khi cho phép lưu giữa các phiên),
    /// cấu hình âm thanh, tùy chỉnh giao diện, mã khóa PIN và danh sách quản trị trong phiên làm việc.
    /// </summary>
    public static class CauHinhCucBo
    {
        private static readonly string _duongDanTen = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HealthClient", "tai-khoan.txt");
        private static readonly string _duongDanMatKhau = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HealthClient", "mat-khau.bin");

        private static string? _tenDaNho;
        private static string? _matKhauDaNho;
        private static bool _chiPhienNay;
        private static int _soPhutTuDangXuat = 15;

        // Cau hinh am thanh thong bao (2 tuy chon: Mac dinh Windows & Tep .wav tuy chinh)
        private static bool _batAmThanhThongBao = true;
        private static string _kieuAmThanhThongBao = TrinhPhatAmThanh.KieuMacDinhWindows;
        private static string? _duongDanAmThanhTuyChinh;
        private static bool _luonPhatAm115 = true;

        // Tuy chinh giao dien
        private static string _maBangMauGiaoDien = "NavyYTe";
        private static int _kieuBoGocNut;

        // Luu hash PBKDF2 cho Ma khoa PIN 6 so theo ten dang nhap (khong luu PIN goc)
        private static readonly Dictionary<string, (byte[] Salt, byte[] Hash)> _pinAdmins =
            new(StringComparer.OrdinalIgnoreCase);

        // Luu che do het thoi gian cho theo tai khoan: true = Khoa man hinh bang PIN, false = Tu dong dang xuat
        private static readonly Dictionary<string, bool> _khoaManHinhKhiHetGioTheoUser =
            new(StringComparer.OrdinalIgnoreCase);

        // Luu Thiet bi tin cay & Khoa truy cap trong RAM theo tung TenDangNhap (khong ghi file dung chung de 2 cua so khong de nhau)
        private sealed class KhoaTruyCapEntry
        {
            public required KhoaTruyCapItem Info { get; init; }
            public required byte[] Salt { get; init; }
            public required byte[] Hash { get; init; }
        }

        private static readonly Dictionary<string, List<ThietBiTinCayItem>> _thietBiTinCayTheoUser =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, List<KhoaTruyCapEntry>> _khoaTruyCapTheoUser =
            new(StringComparer.OrdinalIgnoreCase);

        // Kho da tai khoan Quan tri (SystemAdmin / ContentAdmin), bam mat khau bang PBKDF2-SHA256
        private sealed class AdminCredentialEntry
        {
            public required TaiKhoanQuanTriItem Info { get; set; }
            public required byte[] Salt { get; init; }
            public required byte[] Hash { get; init; }
        }

        private static readonly List<AdminCredentialEntry> _taiKhoanAdmins = new();
        private static int _nextAdminUserId = 100;

        public static event Action? CaiDatAmThanhThayDoi;
        public static event Action? DanhSachQuanTriThayDoi;

        private static void ThemNoiBo(
            int userId,
            string tenDangNhap,
            string hoTen,
            string email,
            string vaiTro,
            string matKhau,
            string nguoiCap,
            bool laMacDinh)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(matKhau, salt, 100_000, HashAlgorithmName.SHA256, 32);
            _taiKhoanAdmins.Add(new AdminCredentialEntry
            {
                Info = new TaiKhoanQuanTriItem(userId, tenDangNhap, hoTen, email, vaiTro, DateTime.Now, nguoiCap, laMacDinh),
                Salt = salt,
                Hash = hash
            });
        }

        public static string? DocTenDaNho()
        {
            if (!string.IsNullOrWhiteSpace(_tenDaNho)) return _tenDaNho;
            if (_chiPhienNay) return null;
            try
            {
                if (File.Exists(_duongDanTen))
                {
                    string doc = File.ReadAllText(_duongDanTen).Trim();
                    if (!string.IsNullOrEmpty(doc))
                    {
                        _tenDaNho = doc;
                        return doc;
                    }
                }
            }
            catch { }
            return null;
        }

        public static void LuuTenDaNho(string? ten)
        {
            _tenDaNho = string.IsNullOrWhiteSpace(ten) ? null : ten.Trim();
            try
            {
                if (string.IsNullOrEmpty(_tenDaNho) || _chiPhienNay)
                {
                    if (File.Exists(_duongDanTen)) File.Delete(_duongDanTen);
                    return;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(_duongDanTen)!);
                File.WriteAllText(_duongDanTen, _tenDaNho);
            }
            catch { }
        }

        public static string? DocMatKhauDaNho()
        {
            if (!string.IsNullOrEmpty(_matKhauDaNho)) return _matKhauDaNho;
            if (_chiPhienNay) return null;
            try
            {
                if (!File.Exists(_duongDanMatKhau)) return null;
                byte[]? giai = Boc(File.ReadAllBytes(_duongDanMatKhau), maHoa: false);
                if (giai == null) return null;
                _matKhauDaNho = Encoding.UTF8.GetString(giai);
                return _matKhauDaNho;
            }
            catch
            {
                return null;
            }
        }

        public static void LuuMatKhauDaNho(string? matKhau)
        {
            _matKhauDaNho = string.IsNullOrEmpty(matKhau) ? null : matKhau;
            try
            {
                if (string.IsNullOrEmpty(_matKhauDaNho) || _chiPhienNay)
                {
                    if (File.Exists(_duongDanMatKhau)) File.Delete(_duongDanMatKhau);
                    return;
                }
                byte[]? ma = Boc(Encoding.UTF8.GetBytes(_matKhauDaNho), maHoa: true);
                if (ma == null) return;
                Directory.CreateDirectory(Path.GetDirectoryName(_duongDanMatKhau)!);
                File.WriteAllBytes(_duongDanMatKhau, ma);
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DataBlob
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DataBlob dataIn, string? moTa, IntPtr entropy, IntPtr danhChoSau,
            IntPtr prompt, int co, out DataBlob dataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DataBlob dataIn, IntPtr moTa, IntPtr entropy, IntPtr danhChoSau,
            IntPtr prompt, int co, out DataBlob dataOut);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr h);

        private static byte[]? Boc(byte[] vao, bool maHoa)
        {
            var blobVao = new DataBlob { cbData = vao.Length, pbData = Marshal.AllocHGlobal(vao.Length) };
            DataBlob blobRa = default;
            try
            {
                Marshal.Copy(vao, 0, blobVao.pbData, vao.Length);
                bool ok = maHoa
                    ? CryptProtectData(ref blobVao, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out blobRa)
                    : CryptUnprotectData(ref blobVao, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out blobRa);
                if (!ok) return null;
                var ra = new byte[blobRa.cbData];
                Marshal.Copy(blobRa.pbData, ra, 0, blobRa.cbData);
                return ra;
            }
            finally
            {
                Marshal.FreeHGlobal(blobVao.pbData);
                if (blobRa.pbData != IntPtr.Zero) LocalFree(blobRa.pbData);
            }
        }

        public static bool DocCheDoChiPhienNay() => _chiPhienNay;

        public static void LuuCheDoChiPhienNay(bool chiPhienNay) => _chiPhienNay = chiPhienNay;

        public static int DocSoPhutTuDangXuat() => _soPhutTuDangXuat;

        public static void LuuSoPhutTuDangXuat(int phut) =>
            _soPhutTuDangXuat = Math.Clamp(phut, 1, 300);

        public static bool BatAmThanhThongBao
        {
            get => _batAmThanhThongBao;
            set
            {
                if (_batAmThanhThongBao == value) return;
                _batAmThanhThongBao = value;
                CaiDatAmThanhThayDoi?.Invoke();
            }
        }

        public static string KieuAmThanhThongBao
        {
            get => _kieuAmThanhThongBao;
            set
            {
                string? trimmed = value?.Trim();
                string val = string.Equals(trimmed, TrinhPhatAmThanh.KieuTepTuyChinh, StringComparison.Ordinal)
                    ? TrinhPhatAmThanh.KieuTepTuyChinh
                    : string.Equals(trimmed, TrinhPhatAmThanh.KieuChuongHeThong, StringComparison.Ordinal)
                        ? TrinhPhatAmThanh.KieuChuongHeThong
                        : TrinhPhatAmThanh.KieuMacDinhWindows;
                if (string.Equals(_kieuAmThanhThongBao, val, StringComparison.Ordinal)) return;
                _kieuAmThanhThongBao = val;
                CaiDatAmThanhThayDoi?.Invoke();
            }
        }

        public static string? DuongDanAmThanhTuyChinh
        {
            get => _duongDanAmThanhTuyChinh;
            set
            {
                string? val = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
                if (string.Equals(_duongDanAmThanhTuyChinh, val, StringComparison.Ordinal)) return;
                _duongDanAmThanhTuyChinh = val;
                CaiDatAmThanhThayDoi?.Invoke();
            }
        }

        public static bool LuonPhatAm115
        {
            get => _luonPhatAm115;
            set
            {
                if (_luonPhatAm115 == value) return;
                _luonPhatAm115 = value;
                CaiDatAmThanhThayDoi?.Invoke();
            }
        }

        public static string MaBangMauGiaoDien
        {
            get => _maBangMauGiaoDien;
            set => _maBangMauGiaoDien = string.IsNullOrWhiteSpace(value) ? "NavyYTe" : value.Trim();
        }

        public static int KieuBoGocNut
        {
            get => _kieuBoGocNut;
            set => _kieuBoGocNut = value == 1 ? 1 : 0;
        }

        public static IReadOnlyList<TaiKhoanQuanTriItem> LayDanhSachTaiKhoanQuanTri()
            => _taiKhoanAdmins.Select(x => x.Info).ToList();

        public static TaiKhoanQuanTriItem? TimTaiKhoanQuanTri(string? tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return null;
            string user = tenDangNhap.Trim();
            return _taiKhoanAdmins
                .FirstOrDefault(x => string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase))
                ?.Info;
        }

        public static bool CapNhatMatKhauQuanTri(string? tenDangNhap, string matKhauMoi)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrEmpty(matKhauMoi))
                return false;
            string user = tenDangNhap.Trim();
            int idx = _taiKhoanAdmins.FindIndex(x =>
                string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return false;

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(matKhauMoi, salt, 100_000, HashAlgorithmName.SHA256, 32);
            _taiKhoanAdmins[idx] = new AdminCredentialEntry
            {
                Info = _taiKhoanAdmins[idx].Info,
                Salt = salt,
                Hash = hash
            };
            return true;
        }

        public static bool CapNhatEmailQuanTri(string? tenDangNhap, string? emailMoi)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(emailMoi))
                return false;
            string user = tenDangNhap.Trim();
            string mail = emailMoi.Trim();
            int idx = _taiKhoanAdmins.FindIndex(x =>
                string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return false;
            var cur = _taiKhoanAdmins[idx];
            _taiKhoanAdmins[idx] = new AdminCredentialEntry
            {
                Info = cur.Info with { Email = mail },
                Salt = cur.Salt,
                Hash = cur.Hash
            };
            return true;
        }

        public static bool XacThucTaiKhoanQuanTri(string? tenDangNhap, string? matKhau, out TaiKhoanQuanTriItem? taiKhoan)
        {
            taiKhoan = null;
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrEmpty(matKhau))
                return false;

            string user = tenDangNhap.Trim();
            var entry = _taiKhoanAdmins.FirstOrDefault(x =>
                string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
                return false;

            if (!string.Equals(entry.Info.VaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(entry.Info.VaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(matKhau, entry.Salt, 100_000, HashAlgorithmName.SHA256, 32);
            if (!CryptographicOperations.FixedTimeEquals(actual, entry.Hash))
                return false;

            taiKhoan = entry.Info;
            return true;
        }

        private static readonly Regex RegexEmailChuan = new(
            @"^[A-Za-z0-9](?:[A-Za-z0-9._%+\-]{0,62}[A-Za-z0-9])?@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,12}$",
            RegexOptions.Compiled);

        private static readonly HashSet<string> TenMienLoiGoNhieu = new(StringComparer.OrdinalIgnoreCase)
        {
            "gmial.com", "gmal.com", "gamil.com", "gmail.con", "gmail.cm"
        };

        public static bool KiemTraEmailHopLe(string? email, out string loiChiTiet, bool choPhepNoiBo = false)
        {
            loiChiTiet = string.Empty;
            string mail = (email ?? string.Empty).Trim();
            if (mail.Length == 0)
            {
                loiChiTiet = "Vui lòng nhập địa chỉ email.";
                return false;
            }
            if (mail.Length > 100)
            {
                loiChiTiet = "Email không được vượt quá 100 ký tự.";
                return false;
            }
            if (mail.Any(char.IsWhiteSpace) || mail.Contains(',') || mail.Contains(';') || mail.Contains("..") || !mail.All(char.IsAscii))
            {
                loiChiTiet = "Email không đúng định dạng (chỉ dùng chữ không dấu, số, dấu chấm/gạch ngang — VD: ten@gmail.com, ten@gm.edu.vn hoặc email công việc).";
                return false;
            }
            if (!RegexEmailChuan.IsMatch(mail))
            {
                loiChiTiet = "Email không đúng định dạng (chỉ dùng chữ không dấu, số, dấu chấm/gạch ngang — VD: ten@gmail.com, ten@gm.edu.vn hoặc email công việc).";
                return false;
            }

            int at = mail.IndexOf('@');
            string domain = mail[(at + 1)..];
            if (TenMienLoiGoNhieu.Contains(domain))
            {
                loiChiTiet = "Tên miền email có vẻ bị gõ nhầm (VD: phải là @gmail.com, @gm.edu.vn hoặc email công việc hợp lệ).";
                return false;
            }
            if (!choPhepNoiBo &&
                (domain.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
                 domain.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) ||
                 domain.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)))
            {
                loiChiTiet = "Địa chỉ email nội bộ không thể nhận thư. Vui lòng nhập email đang hoạt động (VD: ten@gmail.com, ten@gm.edu.vn).";
                return false;
            }
            return true;
        }

        public static bool KiemTraThongTinTaiKhoanQuanTri(
            string tenDangNhap,
            string hoTen,
            string email,
            string matKhau,
            out string loi,
            out string truongLoi)
        {
            loi = string.Empty;
            truongLoi = string.Empty;

            string name = (hoTen ?? string.Empty).Trim();
            if (name.Length < 2 || name.Length > 50)
            {
                loi = "Vui lòng nhập họ và tên (2–50 ký tự).";
                truongLoi = "HoTen";
                return false;
            }

            string user = (tenDangNhap ?? string.Empty).Trim();
            if (user.Length is < 3 or > 20 || !user.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            {
                loi = "Tên đăng nhập phải dài 3–20 ký tự (chữ không dấu, số hoặc dấu _).";
                truongLoi = "TenDangNhap";
                return false;
            }
            if (_taiKhoanAdmins.Any(x => string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase)))
            {
                loi = $"Tên đăng nhập '{user}' đã tồn tại trong danh sách nhân sự nội bộ.";
                truongLoi = "TenDangNhap";
                return false;
            }

            string mail = (email ?? string.Empty).Trim();
            if (!KiemTraEmailHopLe(mail, out loi, choPhepNoiBo: false))
            {
                truongLoi = "Email";
                return false;
            }
            if (_taiKhoanAdmins.Any(x => string.Equals(x.Info.Email, mail, StringComparison.OrdinalIgnoreCase)))
            {
                loi = "Email này đã gắn với một tài khoản khác (mỗi tài khoản dùng 1 Email duy nhất).";
                truongLoi = "Email";
                return false;
            }

            if (string.IsNullOrEmpty(matKhau) || matKhau.Length is < 8 or > 64 ||
                !matKhau.Any(char.IsLetter) || !matKhau.Any(char.IsDigit))
            {
                loi = "Mật khẩu phải dài 8–64 ký tự và chứa ít nhất 1 chữ cái cùng 1 chữ số.";
                truongLoi = "MatKhau";
                return false;
            }

            return true;
        }

        public static bool ThemTaiKhoanQuanTri(
            string tenDangNhap,
            string hoTen,
            string email,
            string vaiTro,
            string matKhau,
            string nguoiCap,
            out string loi,
            out TaiKhoanQuanTriItem? taiKhoanMoi)
        {
            taiKhoanMoi = null;
            if (!KiemTraThongTinTaiKhoanQuanTri(tenDangNhap, hoTen, email, matKhau, out loi, out _))
                return false;

            string user = tenDangNhap.Trim();
            string name = hoTen.Trim();
            string mail = email.Trim();
            string role = string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                ? "SystemAdmin"
                : "ContentAdmin";

            int userId = _nextAdminUserId++;
            string capBoi = string.IsNullOrWhiteSpace(nguoiCap) ? "Hệ thống" : nguoiCap.Trim();
            ThemNoiBo(userId, user, name, mail, role, matKhau, capBoi, laMacDinh: false);
            taiKhoanMoi = _taiKhoanAdmins[^1].Info;
            DanhSachQuanTriThayDoi?.Invoke();
            return true;
        }

        public static void CapNhatVaiTroQuanTri(string? tenDangNhap, string vaiTroMoi)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return;
            string user = tenDangNhap.Trim();
            int idx = _taiKhoanAdmins.FindIndex(x => string.Equals(x.Info.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;
            _taiKhoanAdmins[idx].Info = _taiKhoanAdmins[idx].Info with { VaiTro = vaiTroMoi };
            DanhSachQuanTriThayDoi?.Invoke();
        }

        public static event Action<string>? MaPinThayDoi;

        public static bool DaCoMaPinAdmin(string? username)
            => !string.IsNullOrWhiteSpace(username) && _pinAdmins.ContainsKey(username.Trim());

        public static void LuuMaPinAdmin(string username, string pin)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(pin)) return;
            string u = username.Trim();
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(pin.Trim(), salt, 100_000, HashAlgorithmName.SHA256, 32);
            _pinAdmins[u] = (salt, hash);
            MaPinThayDoi?.Invoke(u);
        }

        public static void XoaMaPinAdmin(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            string user = username.Trim();
            _pinAdmins.Remove(user);
            _khoaManHinhKhiHetGioTheoUser.Remove(user);
            MaPinThayDoi?.Invoke(user);
        }

        public static bool DocKhoaManHinhKhiHetGio(string? username, string? vaiTro)
        {
            if (string.IsNullOrWhiteSpace(username))
                return string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
            if (_khoaManHinhKhiHetGioTheoUser.TryGetValue(username.Trim(), out bool saved))
                return saved;
            return string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
        }

        public static void LuuKhoaManHinhKhiHetGio(string? username, bool khoaManHinh)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            _khoaManHinhKhiHetGioTheoUser[username.Trim()] = khoaManHinh;
        }

        public static bool KiemTraMaPinAdmin(string? username, string? pin)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(pin))
                return false;
            if (!_pinAdmins.TryGetValue(username.Trim(), out var entry))
                return false;
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(pin.Trim(), entry.Salt, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, entry.Hash);
        }

        public static IReadOnlyList<ThietBiTinCayItem> LayDanhSachThietBiTinCay(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return Array.Empty<ThietBiTinCayItem>();
            return _thietBiTinCayTheoUser.TryGetValue(username.Trim(), out var ds)
                ? ds.OrderByDescending(x => x.NgayTinCay).ToList()
                : Array.Empty<ThietBiTinCayItem>();
        }

        public static bool LaThietBiTinCay(string? username, string? tenMay)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(tenMay))
                return false;
            if (!_thietBiTinCayTheoUser.TryGetValue(username.Trim(), out var ds))
                return false;
            string may = tenMay.Trim();
            return ds.Any(x => string.Equals(x.TenMay, may, StringComparison.OrdinalIgnoreCase));
        }

        public static void DanhDauThietBiTinCay(string? username, string tenMay, string heDieuHanh)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(tenMay))
                return;
            string user = username.Trim();
            string may = tenMay.Trim();
            if (!_thietBiTinCayTheoUser.TryGetValue(user, out var ds))
            {
                ds = new List<ThietBiTinCayItem>();
                _thietBiTinCayTheoUser[user] = ds;
            }
            ds.RemoveAll(x => string.Equals(x.TenMay, may, StringComparison.OrdinalIgnoreCase));
            ds.Insert(0, new ThietBiTinCayItem(may, string.IsNullOrWhiteSpace(heDieuHanh) ? "Windows" : heDieuHanh.Trim(), DateTime.Now));
        }

        public static int GoThietBiTinCay(string? username, string tenMay)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(tenMay))
                return 0;
            string user = username.Trim();
            string may = tenMay.Trim();
            if (_thietBiTinCayTheoUser.TryGetValue(user, out var ds))
                ds.RemoveAll(x => string.Equals(x.TenMay, may, StringComparison.OrdinalIgnoreCase));

            int revokedKeys = 0;
            if (_khoaTruyCapTheoUser.TryGetValue(user, out var keys))
                revokedKeys = keys.RemoveAll(x => string.Equals(x.Info.TenMay, may, StringComparison.OrdinalIgnoreCase));
            return revokedKeys;
        }

        public static IReadOnlyList<KhoaTruyCapItem> LayDanhSachKhoaTruyCap(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return Array.Empty<KhoaTruyCapItem>();
            return _khoaTruyCapTheoUser.TryGetValue(username.Trim(), out var ds)
                ? ds.Select(x => x.Info).OrderByDescending(x => x.NgayTao).ToList()
                : Array.Empty<KhoaTruyCapItem>();
        }

        public static bool ThemKhoaTruyCap(
            string? username,
            string tenKhoa,
            string tenMay,
            string ma6So,
            out string loi,
            out KhoaTruyCapItem? khoaMoi)
        {
            loi = string.Empty;
            khoaMoi = null;
            if (string.IsNullOrWhiteSpace(username))
            {
                loi = "Không xác định được tài khoản đang đăng nhập.";
                return false;
            }

            string ten = (tenKhoa ?? string.Empty).Trim();
            if (ten.Length is < 2 or > 50)
            {
                loi = "Tên gợi nhớ khóa truy cập cần từ 2–50 ký tự.";
                return false;
            }

            string ma = (ma6So ?? string.Empty).Trim();
            if (ma.Length != 6 || !ma.All(char.IsDigit))
            {
                loi = "Mã khóa truy cập phải gồm đúng 6 chữ số (0–9).";
                return false;
            }

            string user = username.Trim();
            string may = string.IsNullOrWhiteSpace(tenMay) ? Environment.MachineName : tenMay.Trim();
            if (!_khoaTruyCapTheoUser.TryGetValue(user, out var ds))
            {
                ds = new List<KhoaTruyCapEntry>();
                _khoaTruyCapTheoUser[user] = ds;
            }

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(ma, salt, 100_000, HashAlgorithmName.SHA256, 32);
            var info = new KhoaTruyCapItem(Guid.NewGuid().ToString("N")[..8], ten, may, DateTime.Now);
            ds.Insert(0, new KhoaTruyCapEntry { Info = info, Salt = salt, Hash = hash });
            khoaMoi = info;
            return true;
        }

        public static bool KiemTraKhoaTruyCap(string? username, string? tenMay, string? ma6So)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(tenMay) || string.IsNullOrWhiteSpace(ma6So))
                return false;
            if (!_khoaTruyCapTheoUser.TryGetValue(username.Trim(), out var ds))
                return false;

            string may = tenMay.Trim();
            string ma = ma6So.Trim();
            foreach (var entry in ds)
            {
                if (!string.Equals(entry.Info.TenMay, may, StringComparison.OrdinalIgnoreCase))
                    continue;
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(ma, entry.Salt, 100_000, HashAlgorithmName.SHA256, 32);
                if (CryptographicOperations.FixedTimeEquals(actual, entry.Hash))
                    return true;
            }
            return false;
        }

        public static bool XoaKhoaTruyCap(string? username, string khoaId)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(khoaId))
                return false;
            if (!_khoaTruyCapTheoUser.TryGetValue(username.Trim(), out var ds))
                return false;
            return ds.RemoveAll(x => string.Equals(x.Info.Id, khoaId, StringComparison.Ordinal)) > 0;
        }

        public static bool TuDongDoServerLan { get; set; } = true;
        public static string DiaChiServerThuCong { get; set; } = string.Empty;
        public static int CongTcpServer { get; set; } = 5000;
        public static string CheDoHienThi { get; set; } = "Sang";
        public static int CoChuDoc { get; set; } = 0;
        public static bool GiamChuyenDong { get; set; } = false;

        public static void XoaThongTinPhienTam()
        {
            _tenDaNho = null;
            _matKhauDaNho = null;
            _chiPhienNay = true;
            try
            {
                if (File.Exists(_duongDanTen)) File.Delete(_duongDanTen);
                if (File.Exists(_duongDanMatKhau)) File.Delete(_duongDanMatKhau);
            }
            catch { }
        }

        private static readonly string _notifPrefsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HealthClient",
            "notification_prefs.json");
        private static readonly JsonSerializerOptions _notifPrefsJsonOpts = new() { WriteIndented = true };
        private static readonly object _notifPrefsLock = new();
        private static Dictionary<string, TuyChonThongBaoNguoiDung> _tuyChonThongBaoTheoUser =
            new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _notifPrefsWriteUtc = DateTime.MinValue;
        private static bool _daNapTuyChonThongBao;

        public static event Action? TuyChonThongBaoThayDoi;

        private static void DongBoTuyChonThongBao_NoLock()
        {
            try
            {
                if (!File.Exists(_notifPrefsFilePath))
                {
                    _daNapTuyChonThongBao = true;
                    return;
                }
                DateTime wt = File.GetLastWriteTimeUtc(_notifPrefsFilePath);
                if (_daNapTuyChonThongBao && wt <= _notifPrefsWriteUtc) return;
                string json = File.ReadAllText(_notifPrefsFilePath);
                var dict = JsonSerializer.Deserialize<Dictionary<string, TuyChonThongBaoNguoiDung>>(json, _notifPrefsJsonOpts);
                _tuyChonThongBaoTheoUser = dict != null
                    ? new Dictionary<string, TuyChonThongBaoNguoiDung>(dict, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, TuyChonThongBaoNguoiDung>(StringComparer.OrdinalIgnoreCase);
                _notifPrefsWriteUtc = wt;
                _daNapTuyChonThongBao = true;
            }
            catch
            {
                _daNapTuyChonThongBao = true;
            }
        }

        public static TuyChonThongBaoNguoiDung DocTuyChonThongBao(string? tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
                return new TuyChonThongBaoNguoiDung();
            string key = tenDangNhap.Trim();
            lock (_notifPrefsLock)
            {
                DongBoTuyChonThongBao_NoLock();
                return _tuyChonThongBaoTheoUser.TryGetValue(key, out var item)
                    ? item.BanSao()
                    : new TuyChonThongBaoNguoiDung();
            }
        }

        public static void LuuTuyChonThongBao(string? tenDangNhap, TuyChonThongBaoNguoiDung tuyChon)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || tuyChon == null) return;
            string key = tenDangNhap.Trim();
            lock (_notifPrefsLock)
            {
                DongBoTuyChonThongBao_NoLock();
                _tuyChonThongBaoTheoUser[key] = tuyChon.BanSao();
                try
                {
                    string? dir = Path.GetDirectoryName(_notifPrefsFilePath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    string json = JsonSerializer.Serialize(_tuyChonThongBaoTheoUser, _notifPrefsJsonOpts);
                    File.WriteAllText(_notifPrefsFilePath, json);
                    _notifPrefsWriteUtc = File.GetLastWriteTimeUtc(_notifPrefsFilePath);
                    _daNapTuyChonThongBao = true;
                }
                catch
                {
                }
            }
            TuyChonThongBaoThayDoi?.Invoke();
        }

        public static bool ChoPhepThongBaoLoai(string? tenDangNhap, string? maLoai)
        {
            if (string.IsNullOrWhiteSpace(maLoai)) return true;
            var tc = DocTuyChonThongBao(tenDangNhap);
            string k = maLoai.Trim().ToLowerInvariant();
            return k switch
            {
                "dichbenh" or "dịch bệnh" or "thuoc" or "thuốc" or "bacsi" or "bác sĩ" or "yte" => tc.ThongBaoYTe,
                "baotri" or "bảo trì" => tc.ThongBaoBaoTri,
                "nhactaikham" or "lichnhacmoi" or "dengiotaikham" => tc.NhacTaiKham,
                "baomat" or "baomatthietbi" => tc.CanhBaoBaoMat,
                "tuvan" or "tinnhantuvan" => tc.TinNhanTuVanMoi,
                "baoloi" or "baoloihotro" => tc.BaoLoiHoTroMoi,
                "capquyen" => tc.YeuCauCapQuyenMoi,
                "khan115" or "khancap115" => true,
                "hososuckhoe" => true,
                _ => true
            };
        }

        private static readonly string _hiddenBroadcastsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HealthClient",
            "hidden_broadcasts.json");
        private static readonly object _hiddenBroadcastsLock = new();
        private static Dictionary<string, HashSet<string>> _hiddenBroadcastsTheoUser =
            new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _hiddenBroadcastsWriteUtc = DateTime.MinValue;
        private static bool _daNapHiddenBroadcasts;

        public static event Action? ThongBaoAnThayDoi;

        private static string ChuanHoaUserAnThongBao(string? tenDangNhap)
            => string.IsNullOrWhiteSpace(tenDangNhap) ? "__guest__" : tenDangNhap.Trim();

        private static void DongBoHiddenBroadcasts_NoLock()
        {
            try
            {
                if (!File.Exists(_hiddenBroadcastsFilePath))
                {
                    _daNapHiddenBroadcasts = true;
                    return;
                }
                DateTime wt = File.GetLastWriteTimeUtc(_hiddenBroadcastsFilePath);
                if (_daNapHiddenBroadcasts && wt <= _hiddenBroadcastsWriteUtc) return;
                string json = File.ReadAllText(_hiddenBroadcastsFilePath);
                var dict = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json, _notifPrefsJsonOpts);
                var rebuilt = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
                if (dict != null)
                {
                    foreach (var kv in dict)
                    {
                        var set = new HashSet<string>(kv.Value ?? new List<string>(), StringComparer.Ordinal);
                        rebuilt[kv.Key] = set;
                    }
                }
                _hiddenBroadcastsTheoUser = rebuilt;
                _hiddenBroadcastsWriteUtc = wt;
                _daNapHiddenBroadcasts = true;
            }
            catch
            {
                _daNapHiddenBroadcasts = true;
            }
        }

        private static void GhiHiddenBroadcasts_NoLock()
        {
            try
            {
                string? dir = Path.GetDirectoryName(_hiddenBroadcastsFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var serializable = _hiddenBroadcastsTheoUser.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value.ToList(),
                    StringComparer.OrdinalIgnoreCase);
                string json = JsonSerializer.Serialize(serializable, _notifPrefsJsonOpts);
                File.WriteAllText(_hiddenBroadcastsFilePath, json);
                _hiddenBroadcastsWriteUtc = File.GetLastWriteTimeUtc(_hiddenBroadcastsFilePath);
                _daNapHiddenBroadcasts = true;
            }
            catch
            {
            }
        }

        public static bool DaAnThongBaoHeThong(string? tenDangNhap, string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            string key = ChuanHoaUserAnThongBao(tenDangNhap);
            lock (_hiddenBroadcastsLock)
            {
                DongBoHiddenBroadcasts_NoLock();
                return _hiddenBroadcastsTheoUser.TryGetValue(key, out var set) && set.Contains(id);
            }
        }

        public static void AnThongBaoHeThong(string? tenDangNhap, string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            string key = ChuanHoaUserAnThongBao(tenDangNhap);
            bool changed = false;
            lock (_hiddenBroadcastsLock)
            {
                DongBoHiddenBroadcasts_NoLock();
                if (!_hiddenBroadcastsTheoUser.TryGetValue(key, out var set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    _hiddenBroadcastsTheoUser[key] = set;
                }
                if (set.Add(id))
                {
                    GhiHiddenBroadcasts_NoLock();
                    changed = true;
                }
            }
            if (changed) ThongBaoAnThayDoi?.Invoke();
        }

        public static int AnTatCaThongBaoHeThong(string? tenDangNhap, IEnumerable<string> ids)
        {
            if (ids == null) return 0;
            string key = ChuanHoaUserAnThongBao(tenDangNhap);
            int added = 0;
            lock (_hiddenBroadcastsLock)
            {
                DongBoHiddenBroadcasts_NoLock();
                if (!_hiddenBroadcastsTheoUser.TryGetValue(key, out var set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    _hiddenBroadcastsTheoUser[key] = set;
                }
                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id) && set.Add(id))
                        added++;
                }
                if (added > 0)
                    GhiHiddenBroadcasts_NoLock();
            }
            if (added > 0) ThongBaoAnThayDoi?.Invoke();
            return added;
        }

        public static void XoaDanhSachThongBaoDaAn(string? tenDangNhap)
        {
            string key = ChuanHoaUserAnThongBao(tenDangNhap);
            bool changed = false;
            lock (_hiddenBroadcastsLock)
            {
                DongBoHiddenBroadcasts_NoLock();
                if (_hiddenBroadcastsTheoUser.Remove(key))
                {
                    GhiHiddenBroadcasts_NoLock();
                    changed = true;
                }
            }
            if (changed) ThongBaoAnThayDoi?.Invoke();
        }

        private sealed class UserProfileMetaEntry
        {
            public bool DaXoaHoSo { get; set; }
            public string Email { get; set; } = string.Empty;
            public string TenBacSiHienThi { get; set; } = string.Empty;
        }

        private static readonly string _profileMetaFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HealthClient",
            "user_profile_meta.json");
        private static readonly object _profileMetaLock = new();
        private static Dictionary<string, UserProfileMetaEntry> _profileMetaTheoUser =
            new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _profileMetaWriteUtc = DateTime.MinValue;
        private static bool _daNapProfileMeta;

        private static void DongBoProfileMeta_NoLock()
        {
            try
            {
                if (!File.Exists(_profileMetaFilePath))
                {
                    _daNapProfileMeta = true;
                    return;
                }
                DateTime wt = File.GetLastWriteTimeUtc(_profileMetaFilePath);
                if (_daNapProfileMeta && wt <= _profileMetaWriteUtc) return;
                string json = File.ReadAllText(_profileMetaFilePath);
                var dict = JsonSerializer.Deserialize<Dictionary<string, UserProfileMetaEntry>>(json, _notifPrefsJsonOpts);
                _profileMetaTheoUser = dict != null
                    ? new Dictionary<string, UserProfileMetaEntry>(dict, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, UserProfileMetaEntry>(StringComparer.OrdinalIgnoreCase);
                _profileMetaWriteUtc = wt;
                _daNapProfileMeta = true;
            }
            catch
            {
                _daNapProfileMeta = true;
            }
        }

        private static void GhiProfileMeta_NoLock()
        {
            try
            {
                string? dir = Path.GetDirectoryName(_profileMetaFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string json = JsonSerializer.Serialize(_profileMetaTheoUser, _notifPrefsJsonOpts);
                File.WriteAllText(_profileMetaFilePath, json);
                _profileMetaWriteUtc = File.GetLastWriteTimeUtc(_profileMetaFilePath);
                _daNapProfileMeta = true;
            }
            catch
            {
            }
        }

        public static bool DaXoaHoSoSucKhoe(string? tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return false;
            string key = tenDangNhap.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                return _profileMetaTheoUser.TryGetValue(key, out var entry) && entry.DaXoaHoSo;
            }
        }

        public static void DatDaXoaHoSoSucKhoe(string? tenDangNhap, bool daXoa)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return;
            string key = tenDangNhap.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                if (!_profileMetaTheoUser.TryGetValue(key, out var entry))
                {
                    entry = new UserProfileMetaEntry();
                    _profileMetaTheoUser[key] = entry;
                }
                if (entry.DaXoaHoSo == daXoa) return;
                entry.DaXoaHoSo = daXoa;
                GhiProfileMeta_NoLock();
            }
        }

        public static string DocEmailNguoiDung(string? tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return string.Empty;
            string key = tenDangNhap.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                return _profileMetaTheoUser.TryGetValue(key, out var entry) ? (entry.Email ?? string.Empty) : string.Empty;
            }
        }

        public static void LuuEmailNguoiDung(string? tenDangNhap, string? email)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(email)) return;
            string key = tenDangNhap.Trim();
            string clean = email.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                if (!_profileMetaTheoUser.TryGetValue(key, out var entry))
                {
                    entry = new UserProfileMetaEntry();
                    _profileMetaTheoUser[key] = entry;
                }
                if (string.Equals(entry.Email, clean, StringComparison.Ordinal)) return;
                entry.Email = clean;
                GhiProfileMeta_NoLock();
            }
        }

        public static string DocTenHienThiBacSi(string? tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return string.Empty;
            string key = tenDangNhap.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                return _profileMetaTheoUser.TryGetValue(key, out var entry) ? (entry.TenBacSiHienThi ?? string.Empty) : string.Empty;
            }
        }

        public static void LuuTenHienThiBacSi(string? tenDangNhap, string? tenHienThi)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return;
            string key = tenDangNhap.Trim();
            string clean = string.IsNullOrWhiteSpace(tenHienThi) ? string.Empty : tenHienThi.Trim();
            lock (_profileMetaLock)
            {
                DongBoProfileMeta_NoLock();
                if (!_profileMetaTheoUser.TryGetValue(key, out var entry))
                {
                    entry = new UserProfileMetaEntry();
                    _profileMetaTheoUser[key] = entry;
                }
                if (string.Equals(entry.TenBacSiHienThi, clean, StringComparison.Ordinal)) return;
                entry.TenBacSiHienThi = clean;
                GhiProfileMeta_NoLock();
            }
        }
    }
}
