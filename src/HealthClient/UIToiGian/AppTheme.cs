using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    // Bo Design Token Ban 8 (toi gian kieu Cleveland Clinic / tai lieu y khoa, sach se, khong mau me):
    //  - Font Segoe UI gon gang, de doc, ty le can doi
    //  - Bang mau tiet che: Chu den than (#1E293B), chu phu xam (#475569), 1 mau nhan Navy (#1F4B82), nen trang/xanh nhat.
    internal static class AppTheme
    {
        public static readonly bool EmailBatBuoc = true;
        public static readonly bool BatHopThoaiQuenMatKhau = true;
        public static readonly bool YeuCauDongYDieuKhoan = true;
        public static readonly bool CheDoDemoMail = false;

        // ---- Nen & be mat ----
        public static Color NenTrang { get; private set; } = Color.White;
        public static Color Nen { get; private set; } = Color.FromArgb(247, 250, 254);         // #F7FAFE (Nen trang chuan)
        public static Color NenXanh { get; private set; } = Color.FromArgb(238, 244, 251);     // #EEF4FB
        public static Color NenGradTren { get; private set; } = Color.FromArgb(247, 250, 254); // #F7FAFE
        public static Color NenGradDuoi { get; private set; } = Color.FromArgb(233, 242, 253); // #E9F2FD
        public static Color NenSong { get; private set; } = Color.FromArgb(228, 239, 252);
        public static Color NenHover { get; private set; } = Color.FromArgb(241, 245, 249);
        public static Color NenChip { get; private set; } = Color.FromArgb(235, 242, 250);
        public static Color NenChipHover { get; private set; } = Color.FromArgb(221, 233, 247);
        public static Color ChipXanh { get; private set; } = Color.FromArgb(235, 243, 252);    // #EBF3FC
        public static readonly Color ChipMint = Color.FromArgb(226, 246, 243);    // #E2F6F3
        public static readonly Color ChipCam = Color.FromArgb(255, 243, 230);

        // ---- Vien ----
        public static Color Vien { get; private set; } = Color.FromArgb(220, 230, 242);        // #DCE6F2 (Vien nhe chuan)
        public static Color VienO { get; private set; } = Color.FromArgb(196, 208, 222);
        public static Color VienDam { get; private set; } = Color.FromArgb(156, 173, 194);

        // ---- Chu (den than tu nhien, de doc) ----
        public static Color TieuDeMau { get; private set; } = Color.FromArgb(24, 38, 58);      // #18263A
        public static Color Chu { get; private set; } = Color.FromArgb(30, 41, 59);            // #1E293B
        public static Color ChuPhu { get; private set; } = Color.FromArgb(71, 85, 105);        // #475569
        public static Color ChuMo { get; private set; } = Color.FromArgb(148, 163, 184);       // #94A3B8

        // ---- Mau nhan chinh (co the tuy chinh trong Cai dat, giu co dinh do 115 / cam canh bao) ----
        public static Color Chinh { get; private set; } = Color.FromArgb(31, 75, 130);         // #1F4B82 (Navy chu dao)
        public static Color ChinhSang { get; private set; } = Color.FromArgb(29, 99, 184);     // #1D63B8 (Medical blue)
        public static readonly Color BluePhu = Color.FromArgb(37, 99, 235);       // #2563EB (Blue phu)
        public static Color ChinhDam { get; private set; } = Color.FromArgb(22, 56, 99);
        public static Color ChinhNhat { get; private set; } = Color.FromArgb(150, 178, 216);
        public static readonly Color XanhPhu = Color.FromArgb(112, 163, 215);
        public static Color VienOCoFocus { get; private set; } = Color.FromArgb(88, 29, 99, 184);

        public static int BoGocNutTangThem { get; private set; }
        public static bool GiamChuyenDong => HealthClient.Services.CauHinhCucBo.GiamChuyenDong;
        public static event Action? GiaoDienThayDoi;

        public static void ApDungGiaoDien(string? maBangMau, int kieuBoGoc, string? cheDoHienThi = null, int coChuDoc = 0)
        {
            string mode = string.IsNullOrWhiteSpace(cheDoHienThi) ? "Sang" : cheDoHienThi.Trim();
            switch (mode)
            {
                case "DiuMat":
                    NenTrang = Color.FromArgb(253, 251, 245);
                    Nen = Color.FromArgb(247, 243, 234);
                    NenXanh = Color.FromArgb(238, 232, 219);
                    NenGradTren = Color.FromArgb(248, 244, 235);
                    NenGradDuoi = Color.FromArgb(238, 233, 220);
                    NenSong = Color.FromArgb(232, 226, 212);
                    NenHover = Color.FromArgb(241, 236, 225);
                    NenChip = Color.FromArgb(238, 233, 221);
                    NenChipHover = Color.FromArgb(228, 221, 206);
                    Vien = Color.FromArgb(216, 208, 192);
                    VienO = Color.FromArgb(189, 180, 162);
                    VienDam = Color.FromArgb(148, 139, 122);
                    TieuDeMau = Color.FromArgb(28, 25, 23);
                    Chu = Color.FromArgb(41, 37, 36);
                    ChuPhu = Color.FromArgb(87, 83, 78);
                    ChuMo = Color.FromArgb(135, 128, 118);
                    break;
                case "TuongPhanCao":
                    NenTrang = Color.White;
                    Nen = Color.FromArgb(241, 245, 249);
                    NenXanh = Color.FromArgb(226, 232, 240);
                    NenGradTren = Color.FromArgb(241, 245, 249);
                    NenGradDuoi = Color.FromArgb(226, 232, 240);
                    NenSong = Color.FromArgb(218, 226, 236);
                    NenHover = Color.FromArgb(226, 232, 240);
                    NenChip = Color.FromArgb(226, 232, 240);
                    NenChipHover = Color.FromArgb(203, 213, 225);
                    Vien = Color.FromArgb(100, 116, 139);
                    VienO = Color.FromArgb(71, 85, 105);
                    VienDam = Color.FromArgb(30, 41, 59);
                    TieuDeMau = Color.FromArgb(15, 23, 42);
                    Chu = Color.FromArgb(15, 23, 42);
                    ChuPhu = Color.FromArgb(30, 41, 59);
                    ChuMo = Color.FromArgb(71, 85, 105);
                    break;
                default:
                    NenTrang = Color.White;
                    Nen = Color.FromArgb(247, 250, 254);
                    NenXanh = Color.FromArgb(238, 244, 251);
                    NenGradTren = Color.FromArgb(247, 250, 254);
                    NenGradDuoi = Color.FromArgb(233, 242, 253);
                    NenSong = Color.FromArgb(228, 239, 252);
                    NenHover = Color.FromArgb(241, 245, 249);
                    NenChip = Color.FromArgb(235, 242, 250);
                    NenChipHover = Color.FromArgb(221, 233, 247);
                    Vien = Color.FromArgb(220, 230, 242);
                    VienO = Color.FromArgb(196, 208, 222);
                    VienDam = Color.FromArgb(156, 173, 194);
                    TieuDeMau = Color.FromArgb(24, 38, 58);
                    Chu = Color.FromArgb(30, 41, 59);
                    ChuPhu = Color.FromArgb(71, 85, 105);
                    ChuMo = Color.FromArgb(148, 163, 184);
                    break;
            }

            string ma = string.IsNullOrWhiteSpace(maBangMau) ? "NavyYTe" : maBangMau.Trim();
            switch (ma)
            {
                case "XanhHienDai":
                    Chinh = Color.FromArgb(37, 99, 235);
                    ChinhSang = Color.FromArgb(29, 78, 216);
                    ChinhDam = Color.FromArgb(30, 64, 175);
                    ChinhNhat = Color.FromArgb(147, 197, 253);
                    ChipXanh = Color.FromArgb(239, 246, 255);
                    VienOCoFocus = Color.FromArgb(88, 37, 99, 235);
                    break;
                case "NgocLamSang":
                    Chinh = Color.FromArgb(15, 118, 110);
                    ChinhSang = Color.FromArgb(13, 148, 136);
                    ChinhDam = Color.FromArgb(17, 94, 89);
                    ChinhNhat = Color.FromArgb(153, 246, 228);
                    ChipXanh = Color.FromArgb(240, 253, 250);
                    VienOCoFocus = Color.FromArgb(88, 13, 148, 136);
                    break;
                case "ChamThanhLich":
                    Chinh = Color.FromArgb(55, 48, 163);
                    ChinhSang = Color.FromArgb(67, 56, 202);
                    ChinhDam = Color.FromArgb(49, 46, 129);
                    ChinhNhat = Color.FromArgb(165, 180, 252);
                    ChipXanh = Color.FromArgb(238, 242, 255);
                    VienOCoFocus = Color.FromArgb(88, 67, 56, 202);
                    break;
                case "DoRuouTinhGon":
                    Chinh = Color.FromArgb(122, 31, 61);
                    ChinhSang = Color.FromArgb(158, 43, 80);
                    ChinhDam = Color.FromArgb(98, 22, 48);
                    ChinhNhat = Color.FromArgb(194, 69, 107);
                    ChipXanh = Color.FromArgb(248, 237, 241);
                    VienOCoFocus = Color.FromArgb(96, 122, 31, 61);
                    if (mode == "Sang")
                    {
                        NenTrang = Color.White;
                        Nen = Color.FromArgb(247, 247, 248);
                        NenXanh = Color.FromArgb(242, 242, 245);
                        NenGradTren = Color.FromArgb(247, 247, 248);
                        NenGradDuoi = Color.FromArgb(241, 241, 244);
                        NenSong = Color.FromArgb(236, 236, 240);
                        NenHover = Color.FromArgb(244, 244, 246);
                        NenChip = Color.FromArgb(245, 238, 241);
                        NenChipHover = Color.FromArgb(239, 225, 230);
                        Vien = Color.FromArgb(228, 228, 232);
                        VienO = Color.FromArgb(204, 204, 212);
                        VienDam = Color.FromArgb(138, 138, 143);
                        TieuDeMau = Color.FromArgb(31, 31, 35);
                        Chu = Color.FromArgb(31, 31, 35);
                        ChuPhu = Color.FromArgb(82, 82, 91);
                        ChuMo = Color.FromArgb(138, 138, 143);
                    }
                    break;
                default:
                    Chinh = Color.FromArgb(31, 75, 130);
                    ChinhSang = Color.FromArgb(29, 99, 184);
                    ChinhDam = Color.FromArgb(22, 56, 99);
                    ChinhNhat = Color.FromArgb(150, 178, 216);
                    ChipXanh = Color.FromArgb(235, 243, 252);
                    VienOCoFocus = Color.FromArgb(88, 29, 99, 184);
                    break;
            }

            float d = Math.Clamp(coChuDoc, -1, 1) switch
            {
                -1 => -0.75F,
                1 => 1.5F,
                _ => 0F
            };
            ChuNho = TaoFont(9.5F + d * 0.5F);
            ChuNhoDam = TaoFont(9.5F + d * 0.5F, semibold: true);
            ChuThuong = TaoFont(10F + d * 0.7F);
            ChuNhap = TaoFont(10.5F + d * 0.6F);
            ChuDam = TaoFont(10.5F + d * 0.6F, semibold: true);
            ChuLon = TaoFont(10.5F + d * 0.8F);
            ChuDocLon = TaoFont(10.8F + d);
            ChuDoc = TaoFont(11.5F + d);
            ChuDocDam = TaoFont(11.5F + d, semibold: true);
            ChuDocMoDau = TaoFont(12F + d);

            BoGocNutTangThem = kieuBoGoc == 1 ? 4 : 0;
            GiaoDienThayDoi?.Invoke();
        }

        public static readonly Color Loi = Color.FromArgb(185, 28, 28);           // #B91C1C
        public static readonly Color NhanDoBatBuoc = Loi;

        // ---- Mau nhan phu & trang thai ----
        public static readonly Color Phu = Color.FromArgb(13, 148, 136);          // #0D9488 (Xanh ngoc phu)
        public static readonly Color PhuDam = Color.FromArgb(15, 118, 110);
        public static readonly Color PhuNhat = Color.FromArgb(226, 245, 243);
        public static readonly Color ThanhCong = Color.FromArgb(22, 163, 74);
        public static readonly Color ManhYeu = Color.FromArgb(220, 53, 69);
        public static readonly Color Cam = Color.FromArgb(217, 119, 6);
        public static readonly Color CamDam = Color.FromArgb(180, 83, 9);
        public static readonly Color Vang = Color.FromArgb(202, 138, 4);
        public static readonly Color NenThanhManh = Color.FromArgb(226, 232, 240);

        // ---- Canh bao y khoa (dang tinh) ----
        public static readonly Color CanhBaoDo1 = Color.FromArgb(183, 28, 28);
        public static readonly Color CanhBaoDo2 = Color.FromArgb(220, 53, 69);

        // ---- Hop thong bao "che do demo" ----
        public static readonly Color DemoNen = Color.FromArgb(255, 250, 235);
        public static readonly Color DemoVien = Color.FromArgb(238, 214, 142);
        public static readonly Color DemoChu = Color.FromArgb(118, 82, 8);

        // ---- Mau minh hoa du phong ----
        public static readonly Color MH1 = Color.FromArgb(223, 236, 252);
        public static readonly Color MH2 = Color.FromArgb(188, 213, 244);
        public static readonly Color MH3 = Color.FromArgb(136, 178, 228);
        public static readonly Color MH4 = Color.FromArgb(72, 130, 202);
        public static readonly Color LaCay1 = Color.FromArgb(174, 212, 246);
        public static readonly Color LaCay2 = Color.FromArgb(142, 198, 236);
        public static readonly Color LaNgoc = Color.FromArgb(144, 186, 186);
        public static readonly Color OngNghe = Color.FromArgb(24, 62, 118);
        public static readonly Color BongDo = Color.FromArgb(22, 30, 41, 59);

        public const int BoGoc = 6;
        public const int BoGocThe = 8;

        // Font sach se, chuan he thong Windows, uu tien Segoe UI Variable tren Windows 11 de net chu dam va deu hon
        private static readonly bool CoSegoeVariable =
            FontFamily.Families.Any(f => f.Name.Equals("Segoe UI Variable Text", StringComparison.OrdinalIgnoreCase));
        private static readonly bool CoSegoeVariableDisplay =
            FontFamily.Families.Any(f => f.Name.Equals("Segoe UI Variable Display", StringComparison.OrdinalIgnoreCase));
        private static readonly bool CoSegoeSemibold =
            FontFamily.Families.Any(f => f.Name.Equals("Segoe UI Semibold", StringComparison.OrdinalIgnoreCase));

        private static readonly string FontChinh = CoSegoeVariable ? "Segoe UI Variable Text" : "Segoe UI";
        private static readonly string FontTieuDe = CoSegoeVariableDisplay ? "Segoe UI Variable Display" : FontChinh;
        private static readonly string FontSemibold = CoSegoeVariable
            ? (FontFamily.Families.Any(f => f.Name.Equals("Segoe UI Variable Text Semibold", StringComparison.OrdinalIgnoreCase))
                ? "Segoe UI Variable Text Semibold"
                : FontChinh)
            : (CoSegoeSemibold ? "Segoe UI Semibold" : FontChinh);

        private static Font TaoFont(float co, bool semibold = false, bool bold = false, bool tieuDe = false)
        {
            if (bold)
                return new Font(tieuDe ? FontTieuDe : FontChinh, co, FontStyle.Bold);
            if (semibold)
                return new Font(FontSemibold, co, FontSemibold == FontChinh ? FontStyle.Bold : FontStyle.Regular);
            return new Font(FontChinh, co, FontStyle.Regular);
        }

        public static Font ChuNho { get; private set; } = TaoFont(9.5F);
        public static Font ChuNhoDam { get; private set; } = TaoFont(9.5F, semibold: true);
        public static readonly Font ChuNhan = TaoFont(10F, semibold: true);
        public static Font ChuThuong { get; private set; } = TaoFont(10F);
        public static Font ChuNhap { get; private set; } = TaoFont(10.5F);
        public static Font ChuDam { get; private set; } = TaoFont(10.5F, semibold: true);
        public static readonly Font ChuNut = TaoFont(10F, semibold: true);
        public static readonly Font ChuTab = TaoFont(10.5F, bold: true);
        public static readonly Font ChuTabPhu = TaoFont(10.5F, semibold: true);
        public static Font ChuLon { get; private set; } = TaoFont(10.5F);
        public static readonly Font ChuMuc = TaoFont(11.5F, semibold: true);
        public static readonly Font ChuMucLon = TaoFont(12.5F, semibold: true);
        public static readonly Font ChuTheNho = TaoFont(10.5F, semibold: true);
        public static readonly Font KhauHieu = TaoFont(10.5F, semibold: true);
        public static readonly Font KhauHieuLon = TaoFont(12F, semibold: true);
        public static readonly Font KhauHieuNghieng = new Font(FontChinh, 10.5F, FontStyle.Italic | FontStyle.Bold);
        public static readonly Font TieuDe = TaoFont(20F, semibold: true, tieuDe: true);
        public static readonly Font TieuDeLon = TaoFont(24F, bold: true, tieuDe: true);
        public static readonly Font ChuCanhBao = TaoFont(10F, semibold: true);

        // Bo font ro net cho cac man nhieu van ban (Tra cuu / Khao sat / Hop thoai tu van)
        public static readonly Font ChuTieuDeMan = TaoFont(16F, bold: true, tieuDe: true);
        public static readonly Font ChuTieuDeThe = TaoFont(11F, bold: true);
        public static readonly Font ChuNhanDam = TaoFont(10F, semibold: true);
        public static readonly Font ChuPhuRo = TaoFont(9.5F);
        public static Font ChuDocLon { get; private set; } = TaoFont(10.8F);

        public static void MoUrlAnToan(Control? owner, string? url)
        {
            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                MessageBox.Show(owner?.FindForm(), "Đường dẫn nguồn chưa hợp lệ.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner?.FindForm(), $"Không thể mở trình duyệt cho liên kết:\n{uri.AbsoluteUri}\n\nChi tiết: {ex.Message}",
                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Bo font doc lon, thoang, than thien cho nguoi lon tuoi (Tab Gioi thieu & Ho tro)
        public static Font ChuDoc { get; private set; } = TaoFont(11.5F);
        public static Font ChuDocDam { get; private set; } = TaoFont(11.5F, semibold: true);
        public static readonly Font ChuDocLoc = TaoFont(10.5F, semibold: true);
        public static Font ChuDocMoDau { get; private set; } = TaoFont(12F);
        public static readonly Font ChuDocMuc = TaoFont(13F, semibold: true, tieuDe: true);
        public static readonly Font ChuDocMucLon = TaoFont(14.5F, bold: true, tieuDe: true);

        public static readonly bool CoFontIcon =
            FontFamily.Families.Any(f => f.Name == "Segoe MDL2 Assets");
        public static readonly Font? FontIcon = CoFontIcon ? new Font("Segoe MDL2 Assets", 10.5F) : null;
        public static readonly Font? FontIconNho = CoFontIcon ? new Font("Segoe MDL2 Assets", 9F) : null;
        public static readonly Font? FontIconLon = CoFontIcon ? new Font("Segoe MDL2 Assets", 15F) : null;

        public const string IcNguoi = "\uE77B";
        public const string IcKhoa = "\uE72E";
        public const string IcTim = "\uE721";
        public const string IcHien = "\uE7B3";
        public const string IcAn = "\uED1A";
        public const string IcThu = "\uE715";
        public const string IcXoa = "\uE711";
        public const string IcThongTin = "\uE946";
        public const string IcQuayLai = "\uE72B";
        public const string IcTick = "\uE73E";
        public const string IcSach = "\uE82D";
        public const string IcKhien = "\uEA18";
        public const string IcTimMach = "\uEB51";
        public const string IcHoi = "\uE897";
        public const string IcMuiTen = "\uE72A";
        public const string IcCanhBao = "\uE7BA";

        public static int Px(this Control c, int v) =>
            (int)Math.Round(v * c.DeviceDpi / 96.0);

        public static float DpiScale(this Control c) =>
            c.DeviceDpi / 96f;

        public static Color Tron(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                a.A + (int)((b.A - a.A) * t), a.R + (int)((b.R - a.R) * t),
                a.G + (int)((b.G - a.G) * t), a.B + (int)((b.B - a.B) * t));
        }

        public static float EaseOut(float t) => EaseOutCubic(t);

        public static float EaseOutCubic(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float EaseInOutCubic(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
        }

        public static GraphicsPath DuongBoGoc(RectangleF r, float banKinh)
        {
            float d = Math.Max(1f, Math.Min(banKinh * 2f, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
