using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using HealthClient.UI;

namespace HealthClient.UIToiGian
{
    internal enum LoaiThongBaoHeThong
    {
        DichBenh,
        BaoTri,
        Thuoc,
        BacSi
    }

    internal enum CheDoSapXepThongBao
    {
        UuTienKhanCap,
        MoiNhatTruoc
    }

    internal sealed record DuLieuThongBaoHeThong(
        string Id,
        LoaiThongBaoHeThong Loai,
        string NhanLoai,
        string TieuDe,
        DateTime ThoiGianPhat,
        string ThoiGian,
        string NoiDungChiTiet,
        Color MauNen,
        Color MauVien,
        Color MauNhan,
        LucideIconKind Icon,
        bool UuTienCao = false,
        bool ChuaDoc = true,
        bool LaQuanTrong = false,
        bool DaBiGo = false);

    internal static class BoGocHelper
    {
        public static void CapNhatRegionBoGoc(Control c, float banKinhPx)
        {
            if (c.Width < 8 || c.Height < 8)
            {
                var old = c.Region;
                c.Region = null;
                old?.Dispose();
                return;
            }

            using var path = AppTheme.DuongBoGoc(new RectangleF(0.5f, 0.5f, c.Width - 1.5f, c.Height - 1.5f), banKinhPx);
            using var pExpand = (GraphicsPath)path.Clone();
            using var pen = new Pen(Color.Black, 2.0f);
            pExpand.Widen(pen);
            var moi = new Region(path);
            moi.Union(pExpand);
            var cu = c.Region;
            c.Region = moi;
            cu?.Dispose();
        }
    }

    /// <summary>
    /// Kho quan ly hang doi va do uu tien thong bao he thong (Man 16).
    /// Thu tu uu tien mac dinh: Chua doc -> Khan cap / Dich benh > Bao tri > Thuoc > Bac si -> Moi nhat.
    /// </summary>
    internal sealed class KhoThongBaoHeThong
    {
        private readonly List<DuLieuThongBaoHeThong> _ds = new();
        private readonly HashSet<string> _removedIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> _lockedClickIds = new(StringComparer.Ordinal);

        public bool BannerDangAn { get; set; }
        public event Action? ThayDoi;
        public event Action<DuLieuThongBaoHeThong>? CoTinMoi;
        public event Action<string>? ThongBaoBiGo;

        public KhoThongBaoHeThong(bool napDuLieuDemo)
        {
            if (napDuLieuDemo)
                _ds.AddRange(TaoDuLieuMauDemo());
        }

        public int TongSo => _ds.Count;
        public int SoChuaDoc => _ds.Count(x => x.ChuaDoc);
        public int SoQuanTrong => _ds.Count(x => x.LaQuanTrong);

        public int DemTheoLoai(LoaiThongBaoHeThong loai) => _ds.Count(x => x.Loai == loai);

        public static int TrongSoLoai(LoaiThongBaoHeThong loai) => loai switch
        {
            LoaiThongBaoHeThong.DichBenh => 4,
            LoaiThongBaoHeThong.BaoTri => 3,
            LoaiThongBaoHeThong.Thuoc => 2,
            LoaiThongBaoHeThong.BacSi => 1,
            _ => 0
        };

        public static List<DuLieuThongBaoHeThong> SapXep(
            IEnumerable<DuLieuThongBaoHeThong> nguon,
            CheDoSapXepThongBao cheDo,
            bool tinhTrangThaiDoc = true)
        {
            return cheDo == CheDoSapXepThongBao.MoiNhatTruoc
                ? nguon
                    .OrderByDescending(x => x.ThoiGianPhat)
                    .ThenByDescending(x => tinhTrangThaiDoc && x.ChuaDoc)
                    .ThenByDescending(x => TrongSoLoai(x.Loai))
                    .ToList()
                : nguon
                    .OrderByDescending(x => tinhTrangThaiDoc && x.ChuaDoc)
                    .ThenByDescending(x => x.UuTienCao || x.LaQuanTrong || x.Loai == LoaiThongBaoHeThong.DichBenh)
                    .ThenByDescending(x => TrongSoLoai(x.Loai))
                    .ThenByDescending(x => x.ThoiGianPhat)
                    .ToList();
        }

        public List<DuLieuThongBaoHeThong> Loc(
            LoaiThongBaoHeThong? loai,
            bool chiChuaDoc,
            string? tuKhoa,
            CheDoSapXepThongBao cheDo,
            bool tinhTrangThaiDoc = true)
        {
            IEnumerable<DuLieuThongBaoHeThong> q = _ds;
            if (loai.HasValue)
                q = q.Where(x => x.Loai == loai.Value);
            if (chiChuaDoc)
                q = q.Where(x => x.ChuaDoc);
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string tk = tuKhoa.Trim();
                q = q.Where(x =>
                    x.TieuDe.Contains(tk, StringComparison.OrdinalIgnoreCase) ||
                    x.NoiDungChiTiet.Contains(tk, StringComparison.OrdinalIgnoreCase) ||
                    x.NhanLoai.Contains(tk, StringComparison.OrdinalIgnoreCase));
            }
            return SapXep(q, cheDo, tinhTrangThaiDoc);
        }

        // Chi hien toi da 1 thong bao QUAN TRONG moi nhat cho moi loai Admin (DichBenh, BaoTri, Thuoc, BacSi => toi da 4 slot),
        // tin moi den chiem slot 1/N va day tin cu ve sau; tat ca tin cu van duoc luu day du trong Chuong & Man 16.
        public List<DuLieuThongBaoHeThong> LayThongBaoQuanTrongHienThi()
        {
            return _ds
                .Where(x => x.LaQuanTrong && !x.DaBiGo && !_removedIds.Contains(x.Id))
                .GroupBy(x => x.Loai)
                .Select(g => g
                    .OrderByDescending(x => x.ThoiGianPhat)
                    .ThenByDescending(x => x.UuTienCao)
                    .First())
                .OrderByDescending(x => x.ThoiGianPhat)
                .ThenByDescending(x => x.UuTienCao)
                .ThenByDescending(x => TrongSoLoai(x.Loai))
                .Take(4)
                .ToList();
        }

        public List<DuLieuThongBaoHeThong> LayTatCaChoChuong()
        {
            return _ds
                .OrderByDescending(x => x.ThoiGianPhat)
                .ThenByDescending(x => x.LaQuanTrong)
                .ThenByDescending(x => x.ChuaDoc)
                .ToList();
        }

        public List<DuLieuThongBaoHeThong> LayMoiLoaiMotTinMoiNhat() => LayThongBaoQuanTrongHienThi();

        public void CapNhatDanhSach(IEnumerable<DuLieuThongBaoHeThong>? danhSach)
        {
            _ds.Clear();
            BannerDangAn = false;
            if (danhSach != null)
                _ds.AddRange(danhSach);
            ThayDoi?.Invoke();
        }

        public void ThemThongBaoMoi(DuLieuThongBaoHeThong tinMoi)
        {
            var tin = tinMoi with { ChuaDoc = true };
            int idx = _ds.FindIndex(x => x.Id == tin.Id);
            if (idx >= 0) _ds[idx] = tin;
            else _ds.Insert(0, tin);

            if (tin.LaQuanTrong)
                BannerDangAn = false;

            CoTinMoi?.Invoke(tin);
            ThayDoi?.Invoke();
        }

        public DuLieuThongBaoHeThong PhatThongBaoQuanTrongMau(int buoc)
        {
            Color bgDich = Color.FromArgb(254, 226, 226), bdDich = Color.FromArgb(220, 38, 38), fgDich = Color.FromArgb(185, 28, 28);
            Color bgBao = Color.FromArgb(255, 247, 237), bdBao = Color.FromArgb(217, 119, 6), fgBao = Color.FromArgb(217, 119, 6);
            Color bgThuoc = Color.FromArgb(255, 247, 237), bdThuoc = Color.FromArgb(217, 119, 6), fgThuoc = Color.FromArgb(217, 119, 6);
            Color bgBs = Color.FromArgb(240, 253, 250), bdBs = Color.FromArgb(15, 118, 110), fgBs = Color.FromArgb(15, 118, 110);

            DateTime now = DateTime.Now;
            string gioStr = now.ToString("dd/MM/yyyy · HH:mm:ss");
            string lanStr = buoc >= 4 ? $" (lần #{buoc + 1})" : string.Empty;

            DuLieuThongBaoHeThong tin = (buoc % 4) switch
            {
                0 => new DuLieuThongBaoHeThong(
                    $"db-live-{buoc}", LoaiThongBaoHeThong.DichBenh, "Dịch bệnh",
                    $"Cảnh báo sốt xuất huyết tăng mạnh cuối tháng 11{lanStr}. Chủ động theo dõi khi sốt cao kéo dài.",
                    now, gioStr,
                    "Thông báo toàn máy chủ từ Quản trị viên:\n\nSố ca sốt xuất huyết có xu hướng tăng tại nhiều khu vực TP.HCM.\n• Dọn sạch vật chứa nước đọng, ngủ màn và theo dõi sát thân nhiệt.\n• Khi sốt cao liên tục trên 2 ngày hoặc xuất hiện dấu hiệu xuất huyết dưới da, hãy đến ngay cơ sở y tế gần nhất để được thăm khám.",
                    bgDich, bdDich, fgDich, LucideIconKind.TriangleAlert,
                    UuTienCao: true, ChuaDoc: true, LaQuanTrong: true),
                1 => new DuLieuThongBaoHeThong(
                    $"bt-live-{buoc}", LoaiThongBaoHeThong.BaoTri, "Bảo trì",
                    $"Bảo trì khẩn cấp máy chủ dữ liệu lúc 23:30 tối nay{lanStr} (dự kiến 15 phút, dữ liệu bảo toàn).",
                    now, gioStr,
                    "Thông báo bảo trì toàn hệ thống từ Quản trị viên:\n\nHệ thống sẽ sao lưu và tối ưu máy chủ CSDL lúc 23:30 – 23:45 tối nay.\n• Trong ít phút bảo trì, tốc độ phản hồi có thể chậm nhẹ.\n• Mọi thông báo và hồ sơ tra cứu của người dùng được lưu trữ an toàn đầy đủ.",
                    bgBao, bdBao, fgBao, LucideIconKind.Settings,
                    UuTienCao: true, ChuaDoc: true, LaQuanTrong: true),
                2 => new DuLieuThongBaoHeThong(
                    $"yt-live-{buoc}", LoaiThongBaoHeThong.Thuoc, "Cảnh báo y tế",
                    $"Cảnh báo khẩn cập nhật dữ liệu tương tác thuốc chống đông & NSAID{lanStr}.",
                    now, gioStr,
                    "Cập nhật dữ liệu y tế quan trọng từ Quản trị viên:\n\nĐã bổ sung cảnh báo tương tác xuất huyết tiêu hóa khi phối hợp Aspirin / NSAID cùng thuốc chống đông trong chi tiết thuốc.\nVui lòng kiểm tra mục Đối chiếu với Hồ sơ sức khỏe trước khi tham khảo thuốc.",
                    bgThuoc, bdThuoc, fgThuoc, LucideIconKind.Pill,
                    UuTienCao: true, ChuaDoc: true, LaQuanTrong: true),
                _ => new DuLieuThongBaoHeThong(
                    $"bs-live-{buoc}", LoaiThongBaoHeThong.BacSi, "Bác sĩ",
                    $"Cập nhật lịch trực bác sĩ tư vấn & tiếp nhận phiếu khảo sát{lanStr}.",
                    now, gioStr,
                    "Thông báo lịch trực bác sĩ từ Quản trị viên:\n\nĐã cập nhật trạng thái Rảnh / Bận theo thời gian thực cho các bác sĩ tư vấn trực tuyến chuyên khoa Hô hấp, Tiêu hóa, Tim mạch, Da liễu, Thần kinh – Đột quỵ và Cơ xương khớp.",
                    bgBs, bdBs, fgBs, LucideIconKind.Stethoscope,
                    UuTienCao: true, ChuaDoc: true, LaQuanTrong: true)
            };

            ThemThongBaoMoi(tin);
            return tin;
        }

        public void NapTuServer(IEnumerable<HealthShared.BroadcastItemDto> ds)
        {
            var converted = ds
                .Select(ChuyenTuDto)
                .Where(x => !_removedIds.Contains(x.Id))
                .ToList();
            CapNhatDanhSach(converted);
        }

        public void ThemTuServerPush(HealthShared.BroadcastItemDto dto)
        {
            string key = $"srv-{dto.ThongBaoId}";
            if (_removedIds.Contains(key)) return;
            DateTime tgDto = HealthClient.Services.UserProfileHistoryService.ChuanHoaGioDiaPhuong(dto.ThoiGianPhat);
            if (_ds.Any(x => x.Id == key ||
                (!x.DaBiGo && x.TieuDe == dto.TieuDe && x.NoiDungChiTiet == dto.NoiDung &&
                 Math.Abs((x.ThoiGianPhat - tgDto).TotalSeconds) < 3)))
                return;
            ThemThongBaoMoi(ChuyenTuDto(dto));
        }

        public bool LaDaBiGo(string? id) => !string.IsNullOrWhiteSpace(id) && _removedIds.Contains(id);
        public bool DaKhoaClick(string? id) => !string.IsNullOrWhiteSpace(id) && _lockedClickIds.Contains(id);
        public void KhoaClickSauCanhBao(string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            if (_lockedClickIds.Add(id))
                ThayDoi?.Invoke();
        }

        public void DanhDauDaBiGo(string id, string? tieuDeDuPhong = null)
        {
            if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(tieuDeDuPhong))
                return;

            bool changed = false;
            if (!string.IsNullOrWhiteSpace(id))
                _removedIds.Add(id);

            for (int i = 0; i < _ds.Count; i++)
            {
                bool match = (!string.IsNullOrWhiteSpace(id) && string.Equals(_ds[i].Id, id, StringComparison.Ordinal))
                          || (!string.IsNullOrWhiteSpace(tieuDeDuPhong) && string.Equals(_ds[i].TieuDe, tieuDeDuPhong.Trim(), StringComparison.OrdinalIgnoreCase));
                if (match)
                {
                    _removedIds.Add(_ds[i].Id);
                    if (!_ds[i].DaBiGo)
                    {
                        _ds[i] = _ds[i] with { DaBiGo = true, ChuaDoc = false, LaQuanTrong = false };
                        changed = true;
                    }
                }
            }

            if (changed || !string.IsNullOrWhiteSpace(id))
            {
                if (!string.IsNullOrWhiteSpace(id)) ThongBaoBiGo?.Invoke(id);
                ThayDoi?.Invoke();
            }
        }

        public void DanhDauDaBiGoTheoTieuDe(string tieuDe)
        {
            if (string.IsNullOrWhiteSpace(tieuDe)) return;
            DanhDauDaBiGo(string.Empty, tieuDe);
        }

        public void XoaHoanToan(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            _removedIds.Add(id);
            _lockedClickIds.Add(id);
            if (_ds.RemoveAll(x => string.Equals(x.Id, id, StringComparison.Ordinal)) > 0)
                ThayDoi?.Invoke();
        }

        private static DuLieuThongBaoHeThong ChuyenTuDto(HealthShared.BroadcastItemDto dto)
        {
            var loai = dto.Loai.Trim().ToLowerInvariant() switch
            {
                "dichbenh" or "dịch bệnh" => LoaiThongBaoHeThong.DichBenh,
                "thuoc" or "thuốc" => LoaiThongBaoHeThong.Thuoc,
                "bacsi" or "bác sĩ" => LoaiThongBaoHeThong.BacSi,
                _ => LoaiThongBaoHeThong.BaoTri
            };

            var (nhan, bg, bd, fg, ic) = loai switch
            {
                LoaiThongBaoHeThong.DichBenh => ("Dịch bệnh", Color.FromArgb(254, 226, 226), Color.FromArgb(220, 38, 38), Color.FromArgb(185, 28, 28), LucideIconKind.TriangleAlert),
                LoaiThongBaoHeThong.Thuoc => ("Cảnh báo y tế", Color.FromArgb(255, 247, 237), Color.FromArgb(217, 119, 6), Color.FromArgb(217, 119, 6), LucideIconKind.Pill),
                LoaiThongBaoHeThong.BacSi => ("Bác sĩ", Color.FromArgb(240, 253, 250), Color.FromArgb(15, 118, 110), Color.FromArgb(15, 118, 110), LucideIconKind.Stethoscope),
                _ => ("Bảo trì", Color.FromArgb(255, 247, 237), Color.FromArgb(217, 119, 6), Color.FromArgb(217, 119, 6), LucideIconKind.Settings)
            };

            DateTime local = HealthClient.Services.UserProfileHistoryService.ChuanHoaGioDiaPhuong(dto.ThoiGianPhat);
            return new DuLieuThongBaoHeThong(
                $"srv-{dto.ThongBaoId}",
                loai,
                nhan,
                dto.TieuDe,
                local,
                local.ToString("dd/MM/yyyy · HH:mm:ss"),
                dto.NoiDung,
                bg, bd, fg, ic,
                UuTienCao: dto.UuTienCao,
                ChuaDoc: true,
                LaQuanTrong: true);
        }

        public void DanhDauDaDoc(string id)
        {
            int idx = _ds.FindIndex(x => x.Id == id);
            if (idx >= 0 && _ds[idx].ChuaDoc)
            {
                _ds[idx] = _ds[idx] with { ChuaDoc = false };
                ThayDoi?.Invoke();
            }
        }

        public void DanhDauTatCaDaDoc()
        {
            bool changed = false;
            for (int i = 0; i < _ds.Count; i++)
            {
                if (_ds[i].ChuaDoc)
                {
                    _ds[i] = _ds[i] with { ChuaDoc = false };
                    changed = true;
                }
            }
            if (changed) ThayDoi?.Invoke();
        }

        // Khoi tao chi gom 3 thong bao THUONG (nam trong Chuong); CHUA co thong bao quan trong nao
        // cho den khi Admin phat tin that hoac luong demo phat thong bao hieu ung theo thoi gian thuc.
        private static DuLieuThongBaoHeThong[] TaoDuLieuMauDemo()
        {
            Color bgThuoc = Color.FromArgb(230, 247, 239), bdThuoc = Color.FromArgb(5, 150, 105), fgThuoc = Color.FromArgb(4, 120, 87);
            Color bgBao = Color.FromArgb(238, 240, 255), bdBao = Color.FromArgb(79, 70, 229), fgBao = Color.FromArgb(55, 48, 163);
            Color bgBs = Color.FromArgb(254, 243, 199), bdBs = Color.FromArgb(217, 119, 6), fgBs = Color.FromArgb(180, 83, 9);

            return new[]
            {
                new DuLieuThongBaoHeThong("tb-thuong-01", LoaiThongBaoHeThong.Thuoc, "Thuốc",
                    "Cập nhật dữ liệu thuốc thông dụng",
                    new DateTime(2026, 11, 27, 9, 15, 0), "27/11/2026 · 09:15",
                    "Bổ sung lưu ý liều dùng và tương tác cơ bản cho nhóm thuốc giảm đau, hạ sốt và thuốc tiêu hóa thông dụng.",
                    bgThuoc, bdThuoc, fgThuoc, LucideIconKind.Pill, UuTienCao: false, ChuaDoc: true, LaQuanTrong: false),

                new DuLieuThongBaoHeThong("tb-thuong-02", LoaiThongBaoHeThong.BaoTri, "Hệ thống",
                    "Hoàn thiện giao diện Trang chủ mới",
                    new DateTime(2026, 11, 26, 18, 40, 0), "26/11/2026 · 18:40",
                    "Sắp xếp gọn khu vực tra cứu nhanh, mở rộng 7 chuyên khoa và tiện ích cá nhân ngay sau khi đăng nhập.",
                    bgBao, bdBao, fgBao, LucideIconKind.Settings, UuTienCao: false, ChuaDoc: true, LaQuanTrong: false),

                new DuLieuThongBaoHeThong("tb-thuong-03", LoaiThongBaoHeThong.BacSi, "Bảo mật",
                    "Nhắc bảo vệ thông tin tài khoản",
                    new DateTime(2026, 11, 25, 10, 5, 0), "25/11/2026 · 10:05",
                    "Luôn đăng xuất sau khi sử dụng trên máy dùng chung để bảo mật lịch sử tra cứu và hồ sơ sức khỏe cá nhân.",
                    bgBs, bdBs, fgBs, LucideIconKind.ShieldCheck, UuTienCao: false, ChuaDoc: false, LaQuanTrong: false)
            };
        }
    }

    /// <summary>
    /// Thanh thong bao he thong tu Admin (Man 16): tuong phan cao cho nguoi lon tuoi va tre nho,
    /// moi loai chi hien 1 tin moi nhat theo thoi gian thuc, tin moi den xep len dau.
    /// </summary>
    internal sealed class ThanhThongBaoHeThong : Control
    {
        // [LUU Y QUAN TRONG KHI TICH HOP BAN GOC]:
        // Khi ghep vao do an chinh co Server TCP, doi CheDoDuLieuMauDemo = false.
        // Khi chua co thong bao nao tu Admin, danh sach rong => Visible = false
        // (TUYET DOI KHONG in gi ra man hinh), chi hien khi Admin phat thong bao that.
        public static bool CheDoDuLieuMauDemo { get; set; } = false;

        private static readonly Font FontBadge = new("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font FontMoi = new("Segoe UI", 8.25F, FontStyle.Bold);
        private static readonly Font FontNoiDung = AppTheme.ChuDam; // Segoe UI Semibold 10.5pt de doc
        private static readonly Font FontDem = new("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font FontNut = new("Segoe UI", 9.5F, FontStyle.Bold);

        private readonly KhoThongBaoHeThong _kho;
        private readonly string? _tenDangNhap;
        private readonly List<DuLieuThongBaoHeThong> _dsHienThi = new();
        private readonly bool _choPhepXemChiTiet;
        private readonly System.Windows.Forms.Timer _nhipDen = new() { Interval = 16 };
        private readonly Stopwatch _swDen = new();
        private float _animT = 1f;
        private bool _nhayVeTinMoiTrenDongBo;
        private int _chiSo;
        private int _vungHover; // 0: none, 1: prev, 2: next, 3: detail, 4: close
        private Rectangle _rPrev, _rNext, _rChiTiet, _rDong;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool CheDoCaptureKhongHoatAnh { get; set; }
        public bool NenHienThi => _dsHienThi.Count > 0 && !_kho.BannerDangAn;

        public Action<Graphics, Rectangle>? VeNenCha;
        public event Action? DaDong;
        public event Action? TrangThaiHienThiThayDoi;
        public event Action<string>? YeuCauDangNhapDeXemTin;
        public event Action<string>? YeuCauMoManThongBao;

        public ThanhThongBaoHeThong(bool choPhepXemChiTiet, KhoThongBaoHeThong? kho = null, string? tenDangNhap = null)
        {
            _choPhepXemChiTiet = choPhepXemChiTiet;
            _kho = kho ?? new KhoThongBaoHeThong(CheDoDuLieuMauDemo);
            _tenDangNhap = tenDangNhap;

            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;

            _nhipDen.Tick += (_, _) =>
            {
                if (IsDisposed) { _nhipDen.Stop(); return; }
                float raw = Math.Clamp(_swDen.ElapsedMilliseconds / 360f, 0f, 1f);
                _animT = raw;
                if (raw >= 1f)
                {
                    _animT = 1f;
                    _nhipDen.Stop();
                }
                Invalidate();
            };

            _kho.ThayDoi += OnKhoThayDoi;
            _kho.CoTinMoi += OnCoTinMoi;
            HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi += OnKhoThayDoi;
            HealthClient.Services.CauHinhCucBo.ThongBaoAnThayDoi += OnKhoThayDoi;
            DongBoTuKho(giuViTriHienTai: false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _nhipDen.Stop();
                _nhipDen.Dispose();
                _kho.ThayDoi -= OnKhoThayDoi;
                _kho.CoTinMoi -= OnCoTinMoi;
                HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi -= OnKhoThayDoi;
                HealthClient.Services.CauHinhCucBo.ThongBaoAnThayDoi -= OnKhoThayDoi;
            }
            base.Dispose(disposing);
        }

        private void OnKhoThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(OnKhoThayDoi)); } catch { }
                return;
            }
            DongBoTuKho(giuViTriHienTai: true);
        }

        private void OnCoTinMoi(DuLieuThongBaoHeThong tin)
        {
            if (!tin.LaQuanTrong) return;
            _nhayVeTinMoiTrenDongBo = true;
            _chiSo = 0;
            if (!CheDoCaptureKhongHoatAnh && Visible && IsHandleCreated && SystemInformation.UIEffectsEnabled)
            {
                _animT = 0f;
                _swDen.Restart();
                _nhipDen.Start();
            }
            else if (!CheDoCaptureKhongHoatAnh && IsHandleCreated && SystemInformation.UIEffectsEnabled)
            {
                _animT = 0f;
                _swDen.Restart();
                _nhipDen.Start();
            }
            else
            {
                _nhipDen.Stop();
                _animT = 1f;
            }
        }

        private void DongBoTuKho(bool giuViTriHienTai)
        {
            string? idCu = giuViTriHienTai ? HienTai?.Id : null;
            _dsHienThi.Clear();
            _dsHienThi.AddRange(_kho.LayThongBaoQuanTrongHienThi()
                .Where(x => !HealthClient.Services.CauHinhCucBo.DaAnThongBaoHeThong(_tenDangNhap, x.Id) &&
                            HealthClient.Services.CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString())));

            if (!giuViTriHienTai || idCu == null || _nhayVeTinMoiTrenDongBo)
            {
                _nhayVeTinMoiTrenDongBo = false;
                _chiSo = 0;
            }
            else
            {
                int idx = _dsHienThi.FindIndex(x => x.Id == idCu);
                _chiSo = idx >= 0 ? idx : 0;
            }

            bool coTin = NenHienThi;
            if (Visible != coTin)
            {
                Visible = coTin;
                if (coTin && !CheDoCaptureKhongHoatAnh && IsHandleCreated && SystemInformation.UIEffectsEnabled && !_nhipDen.Enabled)
                {
                    _animT = 0f;
                    _swDen.Restart();
                    _nhipDen.Start();
                }
                TrangThaiHienThiThayDoi?.Invoke();
            }
            Invalidate();
        }

        public void CapNhatDanhSachThongBao(IEnumerable<DuLieuThongBaoHeThong>? danhSach)
        {
            _kho.CapNhatDanhSach(danhSach);
        }

        internal void ChonLoaiChoCapture(int loaiHoacChiSo)
        {
            if (_dsHienThi.Count == 0) return;
            int idx = _dsHienThi.FindIndex(x => (int)x.Loai == loaiHoacChiSo);
            _chiSo = idx >= 0 ? idx : Math.Clamp(loaiHoacChiSo, 0, _dsHienThi.Count - 1);
            Invalidate();
        }

        private DuLieuThongBaoHeThong? HienTai =>
            _dsHienThi.Count == 0 ? null : _dsHienThi[Math.Clamp(_chiSo, 0, _dsHienThi.Count - 1)];

        private void ChuyenTin(int buoc)
        {
            if (_dsHienThi.Count <= 1) return;
            _chiSo = (_chiSo + buoc + _dsHienThi.Count) % _dsHienThi.Count;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = (_dsHienThi.Count > 1 && _rPrev.Contains(e.Location)) ? 1
                : (_dsHienThi.Count > 1 && _rNext.Contains(e.Location)) ? 2
                : _rChiTiet.Contains(e.Location) ? 3
                : _rDong.Contains(e.Location) ? 4
                : 0;

            if (hit != _vungHover)
            {
                _vungHover = hit;
                Cursor = hit != 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_vungHover != 0)
            {
                _vungHover = 0;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_dsHienThi.Count > 1 && _rPrev.Contains(e.Location))
            {
                ChuyenTin(-1);
                return;
            }
            if (_dsHienThi.Count > 1 && _rNext.Contains(e.Location))
            {
                ChuyenTin(1);
                return;
            }
            if (_rDong.Contains(e.Location))
            {
                _kho.BannerDangAn = true;
                Visible = false;
                DaDong?.Invoke();
                TrangThaiHienThiThayDoi?.Invoke();
                return;
            }
            if (_rChiTiet.Contains(e.Location))
            {
                var tb = HienTai;
                if (tb == null) return;

                if (tb.DaBiGo || _kho.LaDaBiGo(tb.Id))
                {
                    DongBoTuKho(false);
                    HopThoaiThongBao.HienCanhBao(
                        FindForm(),
                        "Thông báo đã bị gỡ",
                        "Thông báo này đã bị quản trị viên gỡ bỏ khỏi hệ thống và không còn khả dụng.");
                    return;
                }

                if (!_choPhepXemChiTiet)
                {
                    YeuCauDangNhapDeXemTin?.Invoke(tb.Id);
                    return;
                }

                YeuCauMoManThongBao?.Invoke(tb.Id);
            }
        }

        private static (Color Fill, Color Border, string TieuDeMuc) LayBangMauBanner(DuLieuThongBaoHeThong tb) =>
            tb.Loai switch
            {
                LoaiThongBaoHeThong.DichBenh => (Color.FromArgb(220, 38, 38), Color.FromArgb(185, 28, 28), "CẢNH BÁO DỊCH BỆNH TOÀN HỆ THỐNG"),
                LoaiThongBaoHeThong.Thuoc => (Color.FromArgb(217, 119, 6), Color.FromArgb(180, 83, 9), "CẢNH BÁO THUỐC & TƯƠNG TÁC Y TẾ"),
                LoaiThongBaoHeThong.BacSi => (Color.FromArgb(13, 148, 136), Color.FromArgb(15, 118, 110), "THÔNG BÁO BÁC SĨ & LỊCH TRỰC"),
                _ => (Color.FromArgb(55, 48, 163), Color.FromArgb(49, 46, 129), "THÔNG BÁO BẢO TRÌ HỆ THỐNG")
            };

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color nenNgoai = Parent?.BackColor ?? AppTheme.Nen;
            if (VeNenCha != null)
                VeNenCha(g, Bounds);
            else
                g.Clear(nenNgoai);

            DuLieuThongBaoHeThong? tb = HienTai;
            if (tb == null || Width < this.Px(140) || Height < this.Px(26)) return;

            float kFade = _animT >= 1f ? 1f : AppTheme.EaseOutCubic(_animT);
            float yBounce = _animT >= 1f ? 0f : (1f - EaseOutBack(_animT)) * -this.Px(8);
            var state = g.Save();
            if (MathF.Abs(yBounce) > 0.2f)
                g.TranslateTransform(0f, yBounce);

            var (mauFillGoc, mauVienGoc, tieuDeMuc) = LayBangMauBanner(tb);
            Color cFill = kFade >= 0.99f ? mauFillGoc : AppTheme.Tron(nenNgoai, mauFillGoc, kFade);
            Color cBorder = kFade >= 0.99f ? mauVienGoc : AppTheme.Tron(nenNgoai, mauVienGoc, kFade);
            Color cWhite = kFade >= 0.99f ? Color.White : AppTheme.Tron(nenNgoai, Color.White, kFade);
            Color cSubWhite = kFade >= 0.99f ? Color.FromArgb(245, 250, 255) : AppTheme.Tron(nenNgoai, Color.FromArgb(245, 250, 255), kFade);

            var rect = new RectangleF(0.8f, 0.8f, Width - 2f, Height - 2f);
            using (var path = AppTheme.DuongBoGoc(rect, this.Px(10)))
            {
                using (var b = new SolidBrush(cFill))
                    g.FillPath(b, path);
                using (var p = new Pen(cBorder, 1.4f))
                    g.DrawPath(p, path);
            }

            int padR = this.Px(12);
            int xRight = Width - padR;

            int szClose = this.Px(28);
            _rDong = new Rectangle(xRight - szClose, (Height - szClose) / 2, szClose, szClose);
            if (_vungHover == 4)
            {
                using var pCl = AppTheme.DuongBoGoc(_rDong, this.Px(6));
                using var bCl = new SolidBrush(Color.FromArgb(52, Color.White));
                g.FillPath(bCl, pCl);
            }
            int szX = this.Px(13);
            LucideIcons.Draw(g, LucideIconKind.Close,
                new RectangleF(_rDong.X + (szClose - szX) / 2f, _rDong.Y + (szClose - szX) / 2f, szX, szX),
                cWhite, 2.1f);
            xRight = _rDong.Left - this.Px(8);

            int hBtn = Math.Min(this.Px(32), Math.Max(this.Px(26), Height - this.Px(20)));
            int yBtn = (Height - hBtn) / 2;

            // Nut [Xem chi tiet ->] tuong phan trang-tren-mau giong the canh bao do anh 3
            string chuChiTiet = "Xem chi tiết";
            int szArrow = this.Px(14);
            int wTextBtn = TextRenderer.MeasureText(g, chuChiTiet, FontNut, Size.Empty, TextFormatFlags.NoPrefix).Width;
            int wBtn = wTextBtn + this.Px(10) + szArrow + this.Px(18);
            _rChiTiet = new Rectangle(xRight - wBtn, yBtn, wBtn, hBtn);

            Color btnBg = _vungHover == 3 ? cWhite : Color.FromArgb(36, Color.White);
            Color btnFg = _vungHover == 3 ? cFill : cWhite;
            using (var pBtn = AppTheme.DuongBoGoc(_rChiTiet, this.Px(6)))
            {
                using (var bBtn = new SolidBrush(btnBg))
                    g.FillPath(bBtn, pBtn);
                using (var penBtn = new Pen(Color.FromArgb(215, Color.White), 1.4f))
                    g.DrawPath(penBtn, pBtn);
            }

            int xBtnText = _rChiTiet.X + (_rChiTiet.Width - (wTextBtn + this.Px(5) + szArrow)) / 2;
            TextRenderer.DrawText(g, chuChiTiet, FontNut,
                new Rectangle(xBtnText, _rChiTiet.Y, wTextBtn + this.Px(4), hBtn), btnFg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            LucideIcons.Draw(g, LucideIconKind.ArrowRight,
                new RectangleF(xBtnText + wTextBtn + this.Px(5), _rChiTiet.Y + (hBtn - szArrow) / 2f, szArrow, szArrow),
                btnFg, 2.1f);
            xRight = _rChiTiet.Left - this.Px(10);

            // Bo chuyen nhanh giua N tin quan trong moi nhat (< 1/N >)
            if (_dsHienThi.Count > 1)
            {
                int szNav = this.Px(24);
                int yNav = (Height - szNav) / 2;
                _rNext = new Rectangle(xRight - szNav, yNav, szNav, szNav);
                string dem = $"{_chiSo + 1}/{_dsHienThi.Count}";
                int wDem = TextRenderer.MeasureText(g, dem, FontDem, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(8);
                var rDem = new Rectangle(_rNext.Left - wDem, yNav, wDem, szNav);
                _rPrev = new Rectangle(rDem.Left - szNav, yNav, szNav, szNav);

                VeNutChuyen(g, _rPrev, LucideIconKind.ChevronLeft, _vungHover == 1, cWhite);
                TextRenderer.DrawText(g, dem, FontDem, rDem, cWhite,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                VeNutChuyen(g, _rNext, LucideIconKind.ChevronRight, _vungHover == 2, cWhite);
                xRight = _rPrev.Left - this.Px(10);
            }
            else
            {
                _rPrev = Rectangle.Empty;
                _rNext = Rectangle.Empty;
            }

            // Ben trai: Vong tron mo + Icon trang noi bat + Tieu de chuyen muc + Pill [MOI] + Noi dung trang
            int xLeft = this.Px(14);
            int szHalo = this.Px(34);
            var rHalo = new RectangleF(xLeft, (Height - szHalo) / 2f, szHalo, szHalo);
            using (var bHalo = new SolidBrush(Color.FromArgb(42, Color.White)))
                g.FillEllipse(bHalo, rHalo);
            int szIc = this.Px(19);
            LucideIcons.Draw(g, tb.Icon, new RectangleF(rHalo.X + (szHalo - szIc) / 2f, rHalo.Y + (szHalo - szIc) / 2f, szIc, szIc), cWhite, 2.2f);
            xLeft += szHalo + this.Px(12);

            int wText = Math.Max(60, xRight - xLeft);
            if (Height >= this.Px(50))
            {
                int yRow1 = this.Px(6);
                int hRow1 = this.Px(21);
                int xHead = xLeft;

                string headTxt = $"{tieuDeMuc} · {tb.NhanLoai.ToUpperInvariant()}";
                int wHead = TextRenderer.MeasureText(g, headTxt, FontBadge, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                int wMoi = tb.ChuaDoc ? TextRenderer.MeasureText(g, "MỚI", FontMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(12) : 0;
                int wHeadMax = Math.Max(40, wText - (tb.ChuaDoc ? wMoi + this.Px(10) : 0));
                int wHeadDraw = Math.Min(wHead, wHeadMax);

                TextRenderer.DrawText(g, headTxt, FontBadge,
                    new Rectangle(xHead, yRow1, wHeadDraw, hRow1), cWhite,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                xHead += wHeadDraw + this.Px(6);

                if (tb.ChuaDoc && xHead + wMoi <= xRight)
                {
                    var rMoi = new Rectangle(xHead, yRow1 + this.Px(1), wMoi, this.Px(18));
                    using (var pMoi = AppTheme.DuongBoGoc(rMoi, this.Px(4)))
                    using (var bMoi = new SolidBrush(cWhite))
                        g.FillPath(bMoi, pMoi);
                    TextRenderer.DrawText(g, "MỚI", FontMoi, rMoi, cFill,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                int yRow2 = yRow1 + hRow1 + this.Px(1);
                int hRow2 = Math.Max(this.Px(20), Height - yRow2 - this.Px(5));
                TextRenderer.DrawText(g, tb.TieuDe, FontNoiDung,
                    new Rectangle(xLeft, yRow2, wText, hRow2), cSubWhite,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                int wBadge = TextRenderer.MeasureText(g, tb.NhanLoai, FontBadge, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                int hBadge = this.Px(22);
                var rBadge = new Rectangle(xLeft, (Height - hBadge) / 2, wBadge, hBadge);
                using (var pBd = AppTheme.DuongBoGoc(rBadge, this.Px(5)))
                using (var bBd = new SolidBrush(Color.FromArgb(46, Color.White)))
                    g.FillPath(bBd, pBd);
                TextRenderer.DrawText(g, tb.NhanLoai, FontBadge, rBadge, cWhite,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                xLeft = rBadge.Right + this.Px(8);
                int wTextSmall = Math.Max(40, xRight - xLeft);
                TextRenderer.DrawText(g, tb.TieuDe, FontNoiDung,
                    new Rectangle(xLeft, 0, wTextSmall, Height), cWhite,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            g.Restore(state);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private void VeNutChuyen(Graphics g, Rectangle r, LucideIconKind ic, bool hover, Color mauTrang)
        {
            if (hover)
            {
                using var p = AppTheme.DuongBoGoc(r, this.Px(5));
                using var b = new SolidBrush(Color.FromArgb(52, Color.White));
                g.FillPath(b, p);
            }
            int sz = this.Px(14);
            LucideIcons.Draw(g, ic, new RectangleF(r.X + (r.Width - sz) / 2f, r.Y + (r.Height - sz) / 2f, sz, sz),
                mauTrang, 2.2f);
        }
    }

    /// <summary>
    /// Noi dung Tab Trang chu khi da dang nhap thanh cong (nam ngay trong TrangKhoiDau / FrmVo).
    /// Toan bo nut/the chuc nang khac duoc tam khoa cho den khi xay dung tung chuc nang.
    /// </summary>
    internal sealed class TrangChuSauDangNhapView : Panel
    {
        private static readonly Color VienTheRo = Color.FromArgb(216, 230, 248);     // #D8E6F8
        private static readonly Color VienKhungRo = Color.FromArgb(153, 177, 204);   // #99B1CC

        private readonly HealthClient.Services.KhoThongBaoCaNhan? _khoCaNhan;
        private readonly HealthClient.Services.KhoNhacTaiKham? _khoNhac;
        private readonly HealthClient.Services.KhoGocSucKhoe? _khoGocSucKhoe;
        private readonly string? _tenDangNhap;
        private readonly KhoThongBaoHeThong _khoThongBao;
        private readonly string _hoTen;
        private readonly HeroPanel _hero;
        private readonly Panel _thanNoiDung = new();
        private readonly Panel _bannerCaNhan = new();
        private readonly FlatButton _btnCaNhanDaKham = new();
        private readonly FlatButton _btnCaNhanDaXem = new();
        private HealthClient.Services.ThongBaoCaNhanItem? _tinCaNhanHienTai;
        private readonly ThanhThongBaoHeThong _bannerHeThong;
        private readonly MucTieuDe _mucDichVu = new("Dịch vụ tra cứu", AppTheme.Chinh);
        private readonly MucTieuDe _mucTienIch = new("Tiện ích của bạn", AppTheme.Phu);
        private readonly MucTieuDe _mucGocSucKhoe = new("Góc sức khỏe mới nhất", Color.FromArgb(15, 118, 110));
        private readonly FlatButton _btnTaoBaiGoc = new();
        private readonly FlatButton _btnXemTatCaGoc = new();
        private readonly List<TheChucNangKhoa> _theDichVu = new();
        private readonly List<TheChucNangKhoa> _theTienIch = new();
        private readonly List<TheTinGocSucKhoeNgang> _theGocSucKhoe = new();
        private bool _dangBoTri;

        public event Action<string>? YeuCauTinhNangKhoa;
        public event Action<string?, string?>? YeuCauMoTraCuu;
        public event Action? YeuCauMoKhaoSat;
        public event Action<string>? YeuCauMoManThongBao;
        public event Action? YeuCauMoKhanCap115;
        public event Action? YeuCauMoBacSi;
        public event Action<long?>? YeuCauMoGocSucKhoe;
        public event Action? YeuCauTaoBaiGocSucKhoe;
        public event Action? YeuCauMoHoSoQr;
        public event Action? YeuCauMoLichSu;
        public event Action? YeuCauMoBaoLoi;
        public event Action? YeuCauQuanTriNoiDung;
        public event Action? YeuCauThongBaoHeThong;
        public event Action? YeuCauPhienToanHeThong;
        public event Action? YeuCauTram115;
        public event Action? YeuCauKhoaManHinh;
        public event Action? YeuCauTuKhoaPin;
        public event Action? YeuCauGiaoDien;
        public event Action? YeuCauBaoMat;
        public event Action<bool>? YeuCauDoiTrangThaiBacSi;
        public event Action<long>? YeuCauDanhDauDaKham;

        private readonly bool _laQuanTri;

        public IButtonControl? NutMacDinh => _laQuanTri ? null : _hero.NutTim;
        internal ThanhThongBaoHeThong BannerHeThong => _bannerHeThong;

        public void DatTrangThaiRanhBacSi(bool ranh) => _hero.DatTrangThaiRanh(ranh);

        public TrangChuSauDangNhapView(
            string hoTen,
            KhoThongBaoHeThong? khoThongBao = null,
            string vaiTro = "User",
            bool trangThaiRanhBacSi = true,
            HealthClient.Services.KhoThongBaoCaNhan? khoCaNhan = null,
            HealthClient.Services.KhoNhacTaiKham? khoNhac = null,
            string? tenDangNhap = null,
            HealthClient.Services.KhoGocSucKhoe? khoGocSucKhoe = null)
        {
            _hoTen = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            _khoThongBao = khoThongBao ?? new KhoThongBaoHeThong(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
            _khoCaNhan = khoCaNhan;
            _khoNhac = khoNhac;
            _khoGocSucKhoe = khoGocSucKhoe;
            _tenDangNhap = tenDangNhap;
            _bannerHeThong = new ThanhThongBaoHeThong(choPhepXemChiTiet: true, _khoThongBao, _tenDangNhap);
            _laQuanTri = string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            AutoScroll = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _hero = new HeroPanel(
                _hoTen,
                vaiTro,
                trangThaiRanhBacSi,
                onDoiRanh: ranh => YeuCauDoiTrangThaiBacSi?.Invoke(ranh),
                onKhoaManHinh: () => YeuCauKhoaManHinh?.Invoke());
            _hero.YeuCauMoTraCuu += (tuKhoa, nhom) => YeuCauMoTraCuu?.Invoke(tuKhoa, nhom);

            _thanNoiDung.BackColor = AppTheme.Nen;
            _bannerHeThong.DaDong += BoTri;
            _bannerHeThong.TrangThaiHienThiThayDoi += BoTri;
            _bannerHeThong.YeuCauMoManThongBao += id => YeuCauMoManThongBao?.Invoke(id);

            TaoBannerNhacCaNhan();
            if (_khoCaNhan != null && !_laQuanTri)
                _khoCaNhan.ThayDoi += OnKhoCaNhanThayDoi;
            HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi += OnKhoCaNhanThayDoi;

            _theDichVu.Add(TaoThe(
                LucideIconKind.Search,
                AppTheme.Chinh,
                AppTheme.ChipXanh,
                "Tra cứu bệnh lý",
                "Triệu chứng, bệnh lý, thuốc & khảo sát nhanh",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoTraCuu?.Invoke(null, null)));

            _theDichVu.Add(TaoThe(
                LucideIconKind.Bell,
                AppTheme.Phu,
                AppTheme.ChipMint,
                "Thông báo y tế",
                "Cảnh báo dịch bệnh, cập nhật thuốc & lịch bác sĩ",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoManThongBao?.Invoke(string.Empty)));

            _theDichVu.Add(TaoThe(
                LucideIconKind.Stethoscope,
                AppTheme.ChinhSang,
                Color.FromArgb(232, 241, 253),
                "Bác sĩ & Tư vấn",
                "Hồ sơ chuyên khoa, đặt khám và nhắn tin",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoBacSi?.Invoke()));

            _theDichVu.Add(TaoThe(
                LucideIconKind.ClipboardList,
                Color.FromArgb(3, 105, 161),
                Color.FromArgb(227, 242, 253),
                "Thông tin sức khỏe",
                "Khảo sát sức khỏe nhanh và gợi ý tham khảo",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoKhaoSat?.Invoke()));

            _theTienIch.Add(TaoThe(
                LucideIconKind.QrCode,
                AppTheme.Chinh,
                AppTheme.ChipXanh,
                "Hồ sơ sức khỏe & QR",
                "Nhóm máu, dị ứng, nhắc tái khám, mã QR",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoHoSoQr?.Invoke()));

            _theTienIch.Add(TaoThe(
                LucideIconKind.Clock,
                Color.FromArgb(51, 65, 85),
                Color.FromArgb(236, 241, 247),
                "Lịch sử tra cứu",
                "Xem lại các lần tra cứu bệnh, thuốc gần đây",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoLichSu?.Invoke()));

            _theTienIch.Add(TaoThe(
                LucideIconKind.Siren,
                Color.FromArgb(220, 38, 38),
                Color.FromArgb(254, 226, 226),
                "Hỗ trợ khẩn cấp 115",
                "Hướng dẫn sơ cứu, mã QR 4 mục và gọi 115",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoKhanCap115?.Invoke()));

            _theTienIch.Add(TaoThe(
                LucideIconKind.MessageSquare,
                AppTheme.CamDam,
                AppTheme.ChipCam,
                "Báo lỗi & Góp ý",
                "Gửi phản hồi kèm ảnh hoặc PDF tới quản trị",
                daMoKhoa: true,
                onClickMo: () => YeuCauMoBaoLoi?.Invoke()));

            if (string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase))
            {
                _mucDichVu.Text = "Quản trị & Vận hành hệ thống";
                _mucTienIch.Text = "Phiên cá nhân & Hệ thống";
                _theDichVu.Clear();
                _theTienIch.Clear();

                _theDichVu.Add(TaoThe(
                    LucideIconKind.Siren, Color.FromArgb(220, 38, 38), Color.FromArgb(254, 226, 226),
                    "Trạm trực 115 & Hỗ trợ",
                    "Theo dõi ca 115, người thân & báo lỗi",
                    daMoKhoa: true, onClickMo: () => YeuCauTram115?.Invoke()));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.UserCog, Color.FromArgb(37, 99, 235), Color.FromArgb(219, 234, 254),
                    "Phiên toàn hệ thống",
                    "Quản lý thiết bị, lịch sử & Nhật ký thao tác",
                    daMoKhoa: true, onClickMo: () => YeuCauPhienToanHeThong?.Invoke()));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.ListChecks, Color.FromArgb(13, 148, 136), Color.FromArgb(204, 251, 241),
                    "Quản trị nội dung",
                    "Bệnh, Triệu chứng, Thuốc, Bác sĩ, FAQ",
                    daMoKhoa: true, onClickMo: () => YeuCauQuanTriNoiDung?.Invoke()));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.Bell, Color.FromArgb(234, 88, 12), Color.FromArgb(255, 237, 213),
                    "Thông báo hệ thống",
                    "Soạn và phát tin tức thời toàn hệ thống",
                    daMoKhoa: true, onClickMo: () => YeuCauThongBaoHeThong?.Invoke()));

                _theTienIch.Add(TaoThe(
                    LucideIconKind.Monitor, Color.FromArgb(37, 99, 235), Color.FromArgb(219, 234, 254),
                    "Thiết bị & Phiên",
                    "Quản lý thiết bị & lịch sử đăng nhập",
                    daMoKhoa: true, onClickMo: () => YeuCauMoLichSu?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.KeyRound, Color.FromArgb(29, 78, 216), Color.FromArgb(219, 234, 254),
                    "Tự khóa & Mã PIN",
                    "Cài đặt khóa màn hình 6 số & thời gian chờ",
                    daMoKhoa: true, onClickMo: () => YeuCauTuKhoaPin?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.Palette, Color.FromArgb(79, 70, 229), Color.FromArgb(224, 231, 255),
                    "Giao diện & Hiển thị",
                    "Màu sắc, cỡ chữ và âm thanh thông báo",
                    daMoKhoa: true, onClickMo: () => YeuCauGiaoDien?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.ShieldCheck, Color.FromArgb(13, 148, 136), Color.FromArgb(204, 251, 241),
                    "Bảo mật & Dữ liệu",
                    "Chế độ phiên, mật khẩu & đồng bộ dữ liệu",
                    daMoKhoa: true, onClickMo: () => YeuCauBaoMat?.Invoke()));
            }
            else if (string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase))
            {
                _mucDichVu.Text = "Công việc chuyên môn";
                _mucTienIch.Text = "Phiên làm việc & Bảo mật";
                _theDichVu.Clear();
                _theTienIch.Clear();

                _theDichVu.Add(TaoThe(
                    LucideIconKind.ListChecks, Color.FromArgb(37, 99, 235), Color.FromArgb(219, 234, 254),
                    "Quản trị nội dung",
                    "Bệnh, Triệu chứng, Thuốc",
                    daMoKhoa: true, onClickMo: () => YeuCauQuanTriNoiDung?.Invoke()));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.MessageSquare, Color.FromArgb(13, 148, 136), Color.FromArgb(204, 251, 241),
                    "Hộp thư tư vấn",
                    "Xem phiếu 6 phần và trả lời người dùng",
                    daMoKhoa: true, onClickMo: () => YeuCauMoBacSi?.Invoke()));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.BookOpen, Color.FromArgb(29, 78, 216), Color.FromArgb(219, 234, 254),
                    "Xem trước y khoa",
                    "Kiểm tra hiển thị bệnh lý & thuốc",
                    daMoKhoa: true, onClickMo: () => YeuCauMoTraCuu?.Invoke(null, null)));
                _theDichVu.Add(TaoThe(
                    LucideIconKind.Bell, Color.FromArgb(234, 88, 12), Color.FromArgb(255, 237, 213),
                    "Thông báo y tế",
                    "Soạn cảnh báo dịch bệnh, thuốc, bác sĩ",
                    daMoKhoa: true, onClickMo: () => YeuCauThongBaoHeThong?.Invoke()));

                _theTienIch.Add(TaoThe(
                    LucideIconKind.Monitor, Color.FromArgb(37, 99, 235), Color.FromArgb(219, 234, 254),
                    "Thiết bị & Phiên",
                    "Quản lý thiết bị & lịch sử đăng nhập",
                    daMoKhoa: true, onClickMo: () => YeuCauMoLichSu?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.KeyRound, Color.FromArgb(15, 118, 110), Color.FromArgb(204, 251, 241),
                    "Tự khóa & Mã PIN",
                    "Cài đặt khóa màn hình 6 số & thời gian chờ",
                    daMoKhoa: true, onClickMo: () => YeuCauTuKhoaPin?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.Palette, Color.FromArgb(79, 70, 229), Color.FromArgb(224, 231, 255),
                    "Giao diện & Hiển thị",
                    "Màu sắc, cỡ chữ và âm thanh thông báo",
                    daMoKhoa: true, onClickMo: () => YeuCauGiaoDien?.Invoke()));
                _theTienIch.Add(TaoThe(
                    LucideIconKind.ShieldCheck, Color.FromArgb(13, 148, 136), Color.FromArgb(204, 251, 241),
                    "Bảo mật & Dữ liệu",
                    "Chế độ phiên, mật khẩu & đồng bộ dữ liệu",
                    daMoKhoa: true, onClickMo: () => YeuCauBaoMat?.Invoke()));
            }

            _btnTaoBaiGoc.Text = "Tạo bài viết";
            _btnTaoBaiGoc.Kieu = KieuNut.Chinh;
            _btnTaoBaiGoc.MauNenTuyChinh = Color.FromArgb(15, 118, 110);
            _btnTaoBaiGoc.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
            _btnTaoBaiGoc.BanKinhBo = 6;
            _btnTaoBaiGoc.LucideIcon = LucideIconKind.Plus;
            _btnTaoBaiGoc.Font = AppTheme.ChuNhoDam;
            _btnTaoBaiGoc.Visible = _laQuanTri;
            _btnTaoBaiGoc.Click += (_, _) => YeuCauTaoBaiGocSucKhoe?.Invoke();

            _btnXemTatCaGoc.Text = "Xem tất cả →";
            _btnXemTatCaGoc.Kieu = KieuNut.Chu;
            _btnXemTatCaGoc.MauChuTuyChinh = AppTheme.Chinh;
            _btnXemTatCaGoc.Font = AppTheme.ChuNhoDam;
            _btnXemTatCaGoc.Click += (_, _) => YeuCauMoGocSucKhoe?.Invoke(null);

            _thanNoiDung.Controls.Add(_bannerCaNhan);
            _thanNoiDung.Controls.Add(_bannerHeThong);
            _thanNoiDung.Controls.Add(_mucDichVu);
            _thanNoiDung.Controls.AddRange(_theDichVu.ToArray());
            _thanNoiDung.Controls.Add(_mucTienIch);
            _thanNoiDung.Controls.AddRange(_theTienIch.ToArray());
            _thanNoiDung.Controls.Add(_mucGocSucKhoe);
            _thanNoiDung.Controls.Add(_btnTaoBaiGoc);
            _thanNoiDung.Controls.Add(_btnXemTatCaGoc);

            if (_khoGocSucKhoe != null)
                _khoGocSucKhoe.ThayDoi += OnKhoGocSucKhoeThayDoi;

            Controls.Add(_thanNoiDung);
            Controls.Add(_hero);

            Resize += (_, _) => BoTri();
            CapNhatBannerNhacCaNhan();
            CapNhatSpotlightGocSucKhoe();
            BoTri();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_khoCaNhan != null)
                    _khoCaNhan.ThayDoi -= OnKhoCaNhanThayDoi;
                if (_khoGocSucKhoe != null)
                    _khoGocSucKhoe.ThayDoi -= OnKhoGocSucKhoeThayDoi;
                HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi -= OnKhoCaNhanThayDoi;
            }
            base.Dispose(disposing);
        }

        private void OnKhoGocSucKhoeThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(CapNhatSpotlightGocSucKhoe); } catch { }
                return;
            }
            CapNhatSpotlightGocSucKhoe();
            BoTri();
        }

        private void CapNhatSpotlightGocSucKhoe()
        {
            foreach (var card in _theGocSucKhoe)
            {
                _thanNoiDung.Controls.Remove(card);
                card.Dispose();
            }
            _theGocSucKhoe.Clear();

            var ds = (_khoGocSucKhoe != null
                ? _khoGocSucKhoe.LayTheoTrangThai(HealthClient.Services.HealthCornerStatus.Published)
                : new List<HealthClient.Services.HealthCornerArticle>())
                .Take(2)
                .ToList();

            foreach (var bai in ds)
            {
                var card = new TheTinGocSucKhoeNgang(bai, () => YeuCauMoGocSucKhoe?.Invoke(bai.ArticleId));
                _theGocSucKhoe.Add(card);
                _thanNoiDung.Controls.Add(card);
            }
        }

        private void OnKhoCaNhanThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(OnKhoCaNhanThayDoi)); } catch { }
                return;
            }
            CapNhatBannerNhacCaNhan();
            BoTri();
        }

        private void TaoBannerNhacCaNhan()
        {
            _bannerCaNhan.BackColor = AppTheme.Nen;
            _bannerCaNhan.Visible = false;
            _bannerCaNhan.Paint += (_, e) =>
            {
                if (_tinCaNhanHienTai == null) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool quaGio = _tinCaNhanHienTai.QuaGioHen;
                Color bgBanner = quaGio ? Color.FromArgb(255, 247, 237) : Color.FromArgb(239, 246, 255);
                Color bdBanner = quaGio ? Color.FromArgb(234, 88, 12) : Color.FromArgb(37, 99, 235);
                Color fgBanner = quaGio ? Color.FromArgb(194, 65, 12) : Color.FromArgb(30, 64, 175);

                var r = new RectangleF(0.8f, 0.8f, _bannerCaNhan.Width - 2f, _bannerCaNhan.Height - 2f);
                using var p = AppTheme.DuongBoGoc(r, this.Px(10));
                using (var b = new SolidBrush(bgBanner)) g.FillPath(b, p);
                using (var pen = new Pen(bdBanner, 1.3f)) g.DrawPath(pen, p);

                int szIc = this.Px(20);
                LucideIcons.Draw(g, LucideIconKind.Calendar,
                    new RectangleF(this.Px(14), (_bannerCaNhan.Height - szIc) / 2f, szIc, szIc),
                    fgBanner, 2.0f);

                int xLeft = this.Px(44);
                int xRight = _btnCaNhanDaKham.Visible ? _btnCaNhanDaKham.Left - this.Px(10) : _btnCaNhanDaXem.Left - this.Px(10);
                int wTxt = Math.Max(100, xRight - xLeft);
                string title = _tinCaNhanHienTai.TieuDe;
                if (quaGio && !title.Contains("Quá giờ", StringComparison.OrdinalIgnoreCase))
                    title = $"[Quá giờ hẹn] {title}";
                TextRenderer.DrawText(g, title, AppTheme.ChuDam,
                    new Rectangle(xLeft, this.Px(7), wTxt, this.Px(22)),
                    fgBanner, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _tinCaNhanHienTai.NoiDung, AppTheme.ChuNho,
                    new Rectangle(xLeft, this.Px(28), wTxt, this.Px(20)),
                    fgBanner, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };

            _btnCaNhanDaKham.Text = "Đã khám";
            _btnCaNhanDaKham.Kieu = KieuNut.Chinh;
            _btnCaNhanDaKham.BanKinhBo = 6;
            _btnCaNhanDaKham.Font = AppTheme.ChuNhoDam;
            _btnCaNhanDaKham.Click += (_, _) =>
            {
                var tin = _tinCaNhanHienTai;
                if (tin == null) return;
                if (tin.ReminderId.HasValue)
                {
                    long rid = tin.ReminderId.Value;
                    _khoNhac?.DanhDauDaKham(rid);
                    YeuCauDanhDauDaKham?.Invoke(rid);
                    _khoCaNhan?.DanhDauDaDocTheoReminder(rid);
                }
                _khoCaNhan?.DanhDauDaDoc(tin.Id);
            };

            _btnCaNhanDaXem.Text = "Đóng";
            _btnCaNhanDaXem.Kieu = KieuNut.Vien;
            _btnCaNhanDaXem.BanKinhBo = 6;
            _btnCaNhanDaXem.Font = AppTheme.ChuNhoDam;
            _btnCaNhanDaXem.Click += (_, _) =>
            {
                var tin = _tinCaNhanHienTai;
                if (tin != null)
                    _khoCaNhan?.DanhDauDaDoc(tin.Id);
            };

            _bannerCaNhan.Controls.AddRange(new Control[] { _btnCaNhanDaKham, _btnCaNhanDaXem });
            _bannerCaNhan.Resize += (_, _) =>
            {
                int hBtn = this.Px(32);
                int yB = (_bannerCaNhan.Height - hBtn) / 2;
                int wXem = this.Px(82);
                int wKham = this.Px(92);
                _btnCaNhanDaXem.Bounds = new Rectangle(_bannerCaNhan.Width - this.Px(12) - wXem, yB, wXem, hBtn);
                _btnCaNhanDaKham.Bounds = new Rectangle(_btnCaNhanDaXem.Left - this.Px(8) - wKham, yB, wKham, hBtn);
            };
        }

        private void CapNhatBannerNhacCaNhan()
        {
            if (_laQuanTri || _khoCaNhan == null || !HealthClient.Services.CauHinhCucBo.DocTuyChonThongBao(_tenDangNhap).NhacTaiKham)
            {
                _tinCaNhanHienTai = null;
                _bannerCaNhan.Visible = false;
                return;
            }
            _tinCaNhanHienTai = _khoCaNhan.LayNhacDenGioChuaXem(_tenDangNhap).FirstOrDefault();
            _bannerCaNhan.Visible = _tinCaNhanHienTai != null;
            _btnCaNhanDaKham.Visible = _tinCaNhanHienTai?.ReminderId.HasValue == true;
            _bannerCaNhan.Invalidate();
        }

        private TheChucNangKhoa TaoThe(
            LucideIconKind icon,
            Color mauIcon,
            Color nenIcon,
            string tieuDe,
            string moTa,
            bool daMoKhoa = false,
            Action? onClickMo = null)
        {
            var the = new TheChucNangKhoa(icon, mauIcon, nenIcon, tieuDe, moTa, daMoKhoa);
            the.Click += (_, _) =>
            {
                if (daMoKhoa && onClickMo != null)
                    onClickMo();
                else
                    YeuCauTinhNangKhoa?.Invoke(tieuDe);
            };
            return the;
        }

        protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;

        private void BoTri()
        {
            if (_dangBoTri) return;
            _dangBoTri = true;
            try
            {
                for (int luot = 0; luot < 2; luot++)
                {
                    int wClientTruoc = ClientSize.Width;
                    int wTong = Math.Max(this.Px(760), wClientTruoc);
                    int padNgang = this.Px(24);
                    int wNoiDung = Math.Clamp(wTong - padNgang * 2, this.Px(740), this.Px(1112));
                    int xNoiDung = (wTong - wNoiDung) / 2;

                    bool coBannerCaNhan = _bannerCaNhan.Visible;
                    bool coBanner = _bannerHeThong.NenHienThi;
                    bool bonCot = wNoiDung >= this.Px(960);

                    int hHeroBase = _laQuanTri ? this.Px(218) : this.Px(236);
                    int gapAfterHeroBase = this.Px(14);
                    int hBannerCaNhan = coBannerCaNhan ? this.Px(58) : 0;
                    int gapBannerCaNhan = coBannerCaNhan ? this.Px(12) : 0;
                    int hBanner = coBanner ? this.Px(58) : 0;
                    int gapAfterBannerBase = coBanner ? this.Px(14) : 0;
                    int hMuc = this.Px(24);
                    int gapTitleBase = this.Px(8);
                    int hThe1Base = this.Px(84);
                    int gapMidBase = this.Px(10);
                    int hThe2Base = this.Px(84);
                    int padBotBase = this.Px(10);

                    int extraH = 0;
                    if (bonCot)
                    {
                        int baseTotal = hHeroBase + gapAfterHeroBase + hBannerCaNhan + gapBannerCaNhan + hBanner + gapAfterBannerBase
                            + hMuc + gapTitleBase + hThe1Base + gapMidBase
                            + hMuc + gapTitleBase + hThe2Base + padBotBase;
                        extraH = Math.Max(0, ClientSize.Height - baseTotal);
                    }

                    int addHero = Math.Min(this.Px(48), (int)(extraH * 0.34f));
                    int addThe = Math.Min(this.Px(26), (int)(extraH * 0.24f));
                    int rem = Math.Max(0, extraH - addHero - addThe * 2);

                    int hHero = hHeroBase + addHero;
                    int soCot = bonCot ? 4 : 2;
                    int gap = this.Px(12);
                    int wThe = (wNoiDung - gap * (soCot - 1)) / soCot;
                    int hThe1 = hThe1Base + addThe;
                    int hThe2 = hThe2Base + addThe;

                    int g1 = Math.Min(this.Px(10), rem / 6);
                    int g2 = Math.Min(this.Px(10), rem / 6);
                    int g3 = Math.Min(this.Px(6), rem / 8);
                    int g4 = Math.Min(this.Px(14), rem / 5);
                    int g5 = Math.Min(this.Px(6), rem / 8);
                    int g6 = Math.Min(this.Px(12), rem / 6);

                    int y = gapAfterHeroBase + g1;
                    if (coBannerCaNhan)
                    {
                        _bannerCaNhan.Bounds = new Rectangle(xNoiDung, y, wNoiDung, hBannerCaNhan);
                        y = _bannerCaNhan.Bottom + gapBannerCaNhan;
                    }
                    if (coBanner)
                    {
                        _bannerHeThong.Bounds = new Rectangle(xNoiDung, y, wNoiDung, hBanner);
                        y = _bannerHeThong.Bottom + gapAfterBannerBase + g2;
                    }

                    _mucDichVu.Bounds = new Rectangle(xNoiDung, y, this.Px(340), hMuc);

                    int yHang1 = _mucDichVu.Bottom + gapTitleBase + g3;
                    int bottom1 = BoTriLuoi(_theDichVu, xNoiDung, yHang1, wNoiDung, soCot, wThe, hThe1, gap);

                    int yMuc2 = bottom1 + gapMidBase + g4;
                    _mucTienIch.Bounds = new Rectangle(xNoiDung, yMuc2, this.Px(340), hMuc);

                    int yHang2 = _mucTienIch.Bottom + gapTitleBase + g5;
                    int bottom2 = BoTriLuoi(_theTienIch, xNoiDung, yHang2, wNoiDung, soCot, wThe, hThe2, gap);

                    bool hienGoc = _theGocSucKhoe.Count > 0 || _laQuanTri;
                    _mucGocSucKhoe.Visible = hienGoc;
                    _btnXemTatCaGoc.Visible = hienGoc;
                    _btnTaoBaiGoc.Visible = _laQuanTri;

                    int bottom3 = bottom2;
                    if (hienGoc)
                    {
                        int yMuc3 = bottom2 + gapMidBase + g4 + this.Px(4);
                        int hBtnHeader = this.Px(28);
                        int wXem = TextRenderer.MeasureText(_btnXemTatCaGoc.Text, _btnXemTatCaGoc.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
                        int yBtnHeader = yMuc3 - (hBtnHeader - hMuc) / 2;
                        _btnXemTatCaGoc.Bounds = new Rectangle(xNoiDung + wNoiDung - wXem, yBtnHeader, wXem, hBtnHeader);

                        int xLeftLimit = _btnXemTatCaGoc.Left - this.Px(8);
                        if (_btnTaoBaiGoc.Visible)
                        {
                            int wTao = this.Px(124);
                            _btnTaoBaiGoc.Bounds = new Rectangle(_btnXemTatCaGoc.Left - this.Px(10) - wTao, yBtnHeader, wTao, hBtnHeader);
                            xLeftLimit = _btnTaoBaiGoc.Left - this.Px(8);
                        }

                        _mucGocSucKhoe.Bounds = new Rectangle(xNoiDung, yMuc3, Math.Max(this.Px(180), xLeftLimit - xNoiDung), hMuc);

                        int yHang3 = _mucGocSucKhoe.Bottom + gapTitleBase + g5;
                        if (_theGocSucKhoe.Count > 0)
                        {
                            bool haiCotGoc = wNoiDung >= this.Px(760);
                            int hTheGoc = haiCotGoc ? this.Px(124) : this.Px(118);
                            if (haiCotGoc)
                            {
                                int wTheGoc = (wNoiDung - gap) / 2;
                                for (int i = 0; i < _theGocSucKhoe.Count; i++)
                                {
                                    int col = i % 2;
                                    int row = i / 2;
                                    int x = xNoiDung + col * (wTheGoc + gap);
                                    int yG = yHang3 + row * (hTheGoc + gap);
                                    int wCurr = col == 1 ? (xNoiDung + wNoiDung - x) : wTheGoc;
                                    _theGocSucKhoe[i].Bounds = new Rectangle(x, yG, wCurr, hTheGoc);
                                    if (yG + hTheGoc > bottom3) bottom3 = yG + hTheGoc;
                                }
                            }
                            else
                            {
                                int yG = yHang3;
                                for (int i = 0; i < _theGocSucKhoe.Count; i++)
                                {
                                    _theGocSucKhoe[i].Bounds = new Rectangle(xNoiDung, yG, wNoiDung, hTheGoc);
                                    bottom3 = yG + hTheGoc;
                                    yG = bottom3 + gap;
                                }
                            }
                        }
                        else
                        {
                            bottom3 = _mucGocSucKhoe.Bottom;
                        }
                    }

                    int hThan = bottom3 + padBotBase + g6;
                    int tongCao = hHero + hThan;

                    if (tongCao <= ClientSize.Height + 2)
                    {
                        _hero.SetBounds(0, 0, wTong, hHero);
                        _hero.CapNhatNoiDung(xNoiDung, wNoiDung);
                        _thanNoiDung.SetBounds(0, hHero, wTong, hThan);

                        AutoScrollMinSize = Size.Empty;
                        AutoScrollPosition = Point.Empty;
                        if (AutoScroll)
                            AutoScroll = false;
                    }
                    else
                    {
                        if (!AutoScroll)
                            AutoScroll = true;
                        AutoScrollMinSize = new Size(0, tongCao);
                        int yGoc = AutoScrollPosition.Y;
                        _hero.SetBounds(0, yGoc, wTong, hHero);
                        _hero.CapNhatNoiDung(xNoiDung, wNoiDung);
                        _thanNoiDung.SetBounds(0, yGoc + hHero, wTong, hThan);
                    }

                    if (ClientSize.Width == wClientTruoc)
                        break;
                }
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private static int BoTriLuoi(
            List<TheChucNangKhoa> ds, int x0, int y0, int wTong, int soCot, int wThe, int hThe, int gap)
        {
            int maxY = y0;
            for (int i = 0; i < ds.Count; i++)
            {
                int col = i % soCot;
                int row = i / soCot;
                int x = x0 + col * (wThe + gap);
                int y = y0 + row * (hThe + gap);
                int wCurr = (col == soCot - 1) ? (x0 + wTong - x) : wThe;
                ds[i].Bounds = new Rectangle(x, y, wCurr, hThe);
                if (y + hThe > maxY) maxY = y + hThe;
            }
            return maxY;
        }

        private sealed class MucTieuDe : Control
        {
            private readonly Color _mauThanh;

            public MucTieuDe(string text, Color mauThanh)
            {
                _mauThanh = mauThanh;
                Text = text;
                Font = AppTheme.ChuMucLon;
                ForeColor = AppTheme.TieuDeMau;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BackColor);

                int wBar = this.Px(3);
                int hBar = this.Px(18);
                int yBar = (Height - hBar) / 2;
                using (var b = new SolidBrush(_mauThanh))
                    g.FillRectangle(b, 0, yBar, wBar, hBar);

                TextRenderer.DrawText(
                    g, Text, Font,
                    new Rectangle(wBar + this.Px(10), 0, Math.Max(20, Width - wBar - this.Px(10)), Height),
                    ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TheTinGocSucKhoeNgang : Control
        {
            private static readonly Font FontTag = new("Segoe UI", 8.0F, FontStyle.Bold);
            private static readonly Font FontTieuDe = new("Segoe UI", 10.5F, FontStyle.Bold);

            private readonly HealthClient.Services.HealthCornerArticle _bai;
            private readonly Action _onClick;
            private readonly bool _soHuuAnh;
            private readonly int _soAnh;
            private Image? _anh;
            private bool _hover;

            public TheTinGocSucKhoeNgang(HealthClient.Services.HealthCornerArticle bai, Action onClick)
            {
                _bai = bai;
                _onClick = onClick;
                (_anh, _soHuuAnh) = TrangGocSucKhoe.TaiAnhBaiViet(bai);
                _soAnh = Math.Max(
                    bai.ImageBytesList?.Count ?? 0,
                    Math.Max(bai.ImagePaths?.Count ?? 0,
                    (bai.ImageBytes != null || !string.IsNullOrWhiteSpace(bai.ImagePath)) ? 1 : 0));

                BackColor = AppTheme.Nen;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && _soHuuAnh && _anh != null)
                {
                    _anh.Dispose();
                    _anh = null;
                }
                base.Dispose(disposing);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnClick(EventArgs e)
            {
                base.OnClick(e);
                _onClick();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                var rCard = new RectangleF(1.0f, 1.0f, Width - 2.5f, Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(rCard, this.Px(12));
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, path);
                using (var pen = new Pen(_hover ? AppTheme.ChinhSang : VienTheRo, _hover ? 1.5f : 1.15f))
                    g.DrawPath(pen, path);

                int pad = this.Px(12);
                int hThumb = Math.Max(this.Px(68), Height - pad * 2);
                int wThumb = (int)(hThumb * 1.24f);
                var rThumb = new Rectangle(pad, pad, wThumb, hThumb);

                using (var pThumb = AppTheme.DuongBoGoc(rThumb, this.Px(8)))
                {
                    if (_anh != null)
                    {
                        var oldClip = g.Clip;
                        var oldInterp = g.InterpolationMode;
                        g.SetClip(pThumb);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                        float scale = Math.Max((float)rThumb.Width / _anh.Width, (float)rThumb.Height / _anh.Height);
                        float drawW = _anh.Width * scale;
                        float drawH = _anh.Height * scale;
                        g.DrawImage(
                            _anh,
                            rThumb.X + (rThumb.Width - drawW) / 2f,
                            rThumb.Y + (rThumb.Height - drawH) / 2f,
                            drawW,
                            drawH);

                        g.InterpolationMode = oldInterp;
                        g.Clip = oldClip;

                        if (_soAnh > 1)
                        {
                            string badge = $"{_soAnh} ảnh";
                            int wBd = TextRenderer.MeasureText(g, badge, FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                            var rBd = new Rectangle(rThumb.Right - this.Px(6) - wBd, rThumb.Top + this.Px(6), wBd, this.Px(18));
                            using var pBd = AppTheme.DuongBoGoc(rBd, this.Px(5));
                            using var bBd = new SolidBrush(Color.FromArgb(185, 15, 23, 42));
                            g.FillPath(bBd, pBd);
                            TextRenderer.DrawText(g, badge, FontTag, rBd, Color.White,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                        }
                    }
                    else
                    {
                        using (var bBg = new SolidBrush(AppTheme.ChipXanh))
                            g.FillPath(bBg, pThumb);
                        using (var pBd = new Pen(AppTheme.Vien, 1f))
                            g.DrawPath(pBd, pThumb);

                        int szIc = this.Px(26);
                        LucideIcons.Draw(
                            g,
                            LucideIconKind.BookOpen,
                            new RectangleF(rThumb.X + (rThumb.Width - szIc) / 2f, rThumb.Y + (rThumb.Height - szIc) / 2f, szIc, szIc),
                            AppTheme.Chinh,
                            1.8f);
                    }
                }

                int xTxt = rThumb.Right + this.Px(14);
                int wTxt = Math.Max(this.Px(90), Width - pad - xTxt);

                bool laCanhBao = _bai.Category.Contains("Cảnh báo", StringComparison.OrdinalIgnoreCase);
                bool laNgoc = _bai.Category.Contains("Phòng bệnh", StringComparison.OrdinalIgnoreCase)
                              || _bai.Category.Contains("Kiến thức", StringComparison.OrdinalIgnoreCase);
                Color catBg = laCanhBao ? Color.FromArgb(254, 242, 242) : (laNgoc ? AppTheme.ChipMint : AppTheme.ChipXanh);
                Color catFg = laCanhBao ? Color.FromArgb(185, 28, 28) : (laNgoc ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh);

                int wCat = Math.Min(wTxt, TextRenderer.MeasureText(g, _bai.Category, FontTag, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14));
                var rCat = new Rectangle(xTxt, pad, wCat, this.Px(20));
                using (var pCat = AppTheme.DuongBoGoc(rCat, this.Px(5)))
                using (var bCat = new SolidBrush(catBg))
                    g.FillPath(bCat, pCat);
                TextRenderer.DrawText(g, _bai.Category, FontTag, rCat, catFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xMeta = rCat.Right + this.Px(8);
                int wMeta = Width - pad - xMeta;
                if (wMeta > this.Px(40))
                {
                    string meta = _bai.PublishedAt.HasValue
                        ? $"{_bai.PublishedAt.Value:dd/MM/yyyy} · {_bai.AuthorName}"
                        : _bai.AuthorName;
                    TextRenderer.DrawText(g, meta, AppTheme.ChuNho,
                        new Rectangle(xMeta, pad, wMeta, this.Px(20)),
                        AppTheme.ChuMo,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                int yTitle = pad + this.Px(24);
                int yBot = Height - pad - this.Px(20);
                int hTitle = Math.Min(this.Px(40), Math.Max(this.Px(24), yBot - yTitle - this.Px(4)));
                TextRenderer.DrawText(g, _bai.Title, FontTieuDe,
                    new Rectangle(xTxt, yTitle, wTxt, hTitle),
                    _hover ? AppTheme.Chinh : AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);

                const string cta = "Đọc bài →";
                int wCta = TextRenderer.MeasureText(g, cta, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                int wSum = Math.Max(0, wTxt - wCta - this.Px(8));
                if (wSum > this.Px(40))
                {
                    string rawSum = (string.IsNullOrWhiteSpace(_bai.Summary) ? _bai.Content : _bai.Summary)
                        .Replace("\r\n", " ").Replace("\n", " ").Trim();
                    TextRenderer.DrawText(g, rawSum, AppTheme.ChuNho,
                        new Rectangle(xTxt, yBot, wSum, this.Px(20)),
                        AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                TextRenderer.DrawText(g, cta, AppTheme.ChuNhoDam,
                    new Rectangle(Width - pad - wCta, yBot, wCta, this.Px(20)),
                    _hover ? AppTheme.Chinh : AppTheme.ChinhSang,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class HeroPanel : Panel, INenChoCon
        {
            private readonly string _hoTen;
            private readonly TransparentLabel _lblChao;
            private readonly TransparentLabel _lblTieuDe;
            private readonly TransparentLabel _lblMoTa;
            private readonly ThanhTimKiemHopNhat _thanhTim;
            private readonly TransparentLabel _lblGoiY;
            private readonly ChipNhomKhoa[] _chips;
            private readonly FlatButton _btnHeroAction = new();
            private readonly bool _laQuanTri;
            private readonly bool _laSys;
            private readonly bool _laBs;
            private bool _dangRanh;
            private string _badgeVaiTro = string.Empty;
            private Color _badgeBg = Color.Empty;
            private Color _badgeBorder = Color.Empty;
            private Color _badgeFg = Color.White;
            private readonly Dictionary<string, Bitmap> _cacheBgs = new();
            private Size _cachedBgSize;

            public event Action<string?, string?>? YeuCauMoTraCuu;
            public IButtonControl? NutTim => _thanhTim.NutTim;

            public HeroPanel(
                string hoTen,
                string vaiTro = "User",
                bool trangThaiRanhBacSi = true,
                Action<bool>? onDoiRanh = null,
                Action? onKhoaManHinh = null)
            {
                _hoTen = hoTen;
                _laSys = string.Equals(vaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
                _laBs = string.Equals(vaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
                _laQuanTri = _laSys || _laBs;
                _dangRanh = trangThaiRanhBacSi;

                BackColor = _laSys ? Color.FromArgb(242, 248, 255)
                    : _laBs ? Color.FromArgb(236, 247, 249)
                    : Color.FromArgb(239, 246, 254);
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                if (_laSys)
                {
                    _badgeVaiTro = "Quản trị hệ thống · Vận hành 115";
                    _badgeBg = AppTheme.ChipXanh;
                    _badgeBorder = AppTheme.ChinhNhat;
                    _badgeFg = AppTheme.Chinh;
                }
                else if (_laBs)
                {
                    _badgeVaiTro = "Bác sĩ · Biên tập Y khoa";
                    _badgeBg = Color.FromArgb(15, 118, 110);
                    _badgeBorder = Color.Empty;
                    _badgeFg = Color.White;
                }

                _lblChao = new TransparentLabel
                {
                    Text = $"Xin chào, {_hoTen}!",
                    Font = AppTheme.ChuMucLon,
                    ForeColor = _laBs ? Color.FromArgb(15, 118, 110) : AppTheme.Chinh,
                    VeNen = VeNenChoCon
                };
                _lblTieuDe = new TransparentLabel
                {
                    Text = _laSys
                        ? "Cổng Quản trị Hệ thống"
                        : _laBs
                            ? "Cổng Bác sĩ & Biên tập Y khoa"
                            : "Chăm sóc sức khỏe chủ động mỗi ngày",
                    Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                    ForeColor = AppTheme.TieuDeMau,
                    VeNen = VeNenChoCon
                };
                _lblMoTa = new TransparentLabel
                {
                    Text = _laSys
                        ? "Vận hành trạm trực 115, giám sát phiên đăng nhập, phân quyền và thông báo toàn hệ thống."
                        : _laBs
                            ? "Quản lý 3 danh mục y khoa (Bệnh, Triệu chứng, Thuốc), trả lời hộp thư tư vấn và phát thông báo y tế."
                            : "Tra cứu thông tin y tế nhanh chóng, chính xác và đáng tin cậy.",
                    Font = AppTheme.ChuThuong,
                    ForeColor = AppTheme.ChuPhu,
                    VeNen = VeNenChoCon
                };

                _thanhTim = new ThanhTimKiemHopNhat { VeNen = VeNenChoCon };
                _thanhTim.GuiTimKiem += tuKhoa => YeuCauMoTraCuu?.Invoke(tuKhoa, null);
                _thanhTim.Visible = !_laQuanTri;

                _lblGoiY = new TransparentLabel
                {
                    Text = "Gợi ý nhanh:",
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.ChuPhu,
                    VeNen = VeNenChoCon,
                    Visible = !_laQuanTri
                };

                string[] nhom = { "Hô hấp", "Tiêu hóa", "Tim mạch", "Thần kinh" };
                _chips = new ChipNhomKhoa[nhom.Length];
                for (int i = 0; i < nhom.Length; i++)
                {
                    string tenNhom = nhom[i];
                    var chip = new ChipNhomKhoa(tenNhom) { VeNen = VeNenChoCon, Visible = !_laQuanTri };
                    chip.Click += (_, _) => YeuCauMoTraCuu?.Invoke(null, tenNhom);
                    _chips[i] = chip;
                }

                if (_laBs)
                {
                    CapNhatNutRanh();
                    _btnHeroAction.BanKinhBo = 10;
                    _btnHeroAction.Font = AppTheme.ChuNut;
                    _btnHeroAction.Visible = true;
                    _btnHeroAction.Click += (_, _) =>
                    {
                        _dangRanh = !_dangRanh;
                        CapNhatNutRanh();
                        Invalidate();
                        _lblChao.Invalidate();
                        _lblTieuDe.Invalidate();
                        _lblMoTa.Invalidate();
                        onDoiRanh?.Invoke(_dangRanh);
                    };
                }
                else if (_laSys)
                {
                    _btnHeroAction.Text = "Khóa màn hình quản trị ngay";
                    _btnHeroAction.Kieu = KieuNut.Chinh;
                    _btnHeroAction.MauNenTuyChinh = null;
                    _btnHeroAction.MauNenGradCuoiTuyChinh = null;
                    _btnHeroAction.MauNenHoverTuyChinh = null;
                    _btnHeroAction.BanKinhBo = 10;
                    _btnHeroAction.LucideIcon = LucideIconKind.Lock;
                    _btnHeroAction.Font = AppTheme.ChuNut;
                    _btnHeroAction.Visible = true;
                    _btnHeroAction.Click += (_, _) => onKhoaManHinh?.Invoke();
                }
                else
                {
                    _btnHeroAction.Visible = false;
                }

                AppTheme.GiaoDienThayDoi += OnThemeChanged;
                Controls.AddRange(new Control[] { _lblChao, _lblTieuDe, _lblMoTa, _thanhTim, _lblGoiY, _btnHeroAction });
                Controls.AddRange(_chips);
            }

            private void XoaCacheNen()
            {
                foreach (var bmp in _cacheBgs.Values)
                    bmp.Dispose();
                _cacheBgs.Clear();
            }

            private void OnThemeChanged()
            {
                XoaCacheNen();
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    AppTheme.GiaoDienThayDoi -= OnThemeChanged;
                    XoaCacheNen();
                    _lblTieuDe.Font.Dispose();
                }
                base.Dispose(disposing);
            }

            private void CapNhatNutRanh()
            {
                if (_dangRanh)
                {
                    _btnHeroAction.Text = "Đang Rảnh — Tiếp nhận tư vấn (Bấm để đổi)";
                    _btnHeroAction.Kieu = KieuNut.Chinh;
                    _btnHeroAction.MauNenTuyChinh = Color.FromArgb(15, 118, 110);         // #0F766E
                    _btnHeroAction.MauNenGradCuoiTuyChinh = null;
                    _btnHeroAction.MauNenHoverTuyChinh = Color.FromArgb(17, 94, 89);
                    _btnHeroAction.MauVienTuyChinh = null;
                    _btnHeroAction.MauChuTuyChinh = Color.White;
                    _btnHeroAction.MauChamTrangThai = Color.FromArgb(74, 222, 128);       // #4ADE80
                }
                else
                {
                    _btnHeroAction.Text = "Đang Bận — Nhận tin nhắn chờ (Bấm để đổi)";
                    _btnHeroAction.Kieu = KieuNut.Chinh;
                    _btnHeroAction.MauNenTuyChinh = Color.FromArgb(217, 119, 6);          // #D97706
                    _btnHeroAction.MauNenGradCuoiTuyChinh = null;
                    _btnHeroAction.MauNenHoverTuyChinh = Color.FromArgb(180, 83, 9);      // #B45309
                    _btnHeroAction.MauVienTuyChinh = null;
                    _btnHeroAction.MauChuTuyChinh = Color.White;
                    _btnHeroAction.MauChamTrangThai = Color.FromArgb(253, 230, 138);      // #FDE68A
                }
                _btnHeroAction.Invalidate();
            }

            public void DatTrangThaiRanh(bool ranh)
            {
                if (_dangRanh == ranh) return;
                _dangRanh = ranh;
                CapNhatNutRanh();
                Invalidate();
                _lblChao.Invalidate();
                _lblTieuDe.Invalidate();
                _lblMoTa.Invalidate();
            }

            public void CapNhatNoiDung(int xNoiDung, int wNoiDung)
            {
                int wLeft = Math.Min(this.Px(_laQuanTri ? 620 : 540), Math.Max(this.Px(410), wNoiDung - this.Px(420)));
                int extra = Math.Max(0, Height - this.Px(190));
                int gText = this.Px(5) + Math.Min(this.Px(3), extra / 14);
                int gSearch = this.Px(10) + Math.Min(this.Px(4), extra / 10);
                int gChip = this.Px(9) + Math.Min(this.Px(3), extra / 12);

                int hChao = this.Px(28);
                int hTieuDe = this.Px(34);
                int hMoTa = this.Px(24);
                int hTim = this.Px(44);
                int hChip = this.Px(28);

                if (_laQuanTri)
                {
                    int hAct = this.Px(38);
                    int hBadge = this.Px(28);
                    int hContent = hBadge + this.Px(8) + hChao + gText + hTieuDe + gText + hMoTa + gSearch + hAct;
                    int yTop = Math.Max(this.Px(8), (Height - hContent) / 2);

                    int yChao = yTop + hBadge + this.Px(8);
                    _lblChao.Bounds = new Rectangle(xNoiDung, yChao, wLeft + this.Px(40), hChao);
                    _lblTieuDe.Bounds = new Rectangle(xNoiDung, _lblChao.Bottom + gText, wLeft + this.Px(40), hTieuDe);
                    _lblMoTa.Bounds = new Rectangle(xNoiDung, _lblTieuDe.Bottom + gText, wLeft + this.Px(40), hMoTa);
                    _btnHeroAction.Bounds = new Rectangle(xNoiDung, _lblMoTa.Bottom + gSearch, this.Px(_laBs ? 380 : 286), hAct);
                    return;
                }

                int hContentUser = hChao + gText + hTieuDe + gText + hMoTa + gSearch + hTim + gChip + hChip;
                int yTopUser = Math.Max(this.Px(6), (Height - hContentUser) / 2);

                _lblChao.Bounds = new Rectangle(xNoiDung, yTopUser, wLeft + this.Px(40), hChao);
                _lblTieuDe.Bounds = new Rectangle(xNoiDung, _lblChao.Bottom + gText, wLeft + this.Px(40), hTieuDe);
                _lblMoTa.Bounds = new Rectangle(xNoiDung, _lblTieuDe.Bottom + gText, wLeft + this.Px(40), hMoTa);

                _thanhTim.Bounds = new Rectangle(xNoiDung, _lblMoTa.Bottom + gSearch, wLeft, hTim);
                _thanhTim.BoTriLai();

                int yChip = _thanhTim.Bottom + gChip;
                int wNhan = TextRenderer.MeasureText(_lblGoiY.Text, _lblGoiY.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                _lblGoiY.Bounds = new Rectangle(xNoiDung, yChip, wNhan, hChip);

                int x = _lblGoiY.Right + this.Px(8);
                foreach (var chip in _chips)
                {
                    int wc = chip.DoRongLyTuong();
                    chip.Bounds = new Rectangle(x, yChip, wc, hChip);
                    x += wc + this.Px(8);
                }
            }

            private Bitmap? LayHoacTaoNenCached()
            {
                if (Width < 4 || Height < 4) return null;
                if (_cachedBgSize != ClientSize)
                {
                    XoaCacheNen();
                    _cachedBgSize = ClientSize;
                }

                string key = $"{_laSys}|{_laBs}|{_dangRanh}|{AppTheme.Nen.ToArgb()}|{AppTheme.Chinh.ToArgb()}|{_lblChao.Left}";
                if (_cacheBgs.TryGetValue(key, out Bitmap? cached))
                    return cached;

                var bmp = new Bitmap(Width, Height);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color leftC = _laSys ? Color.FromArgb(242, 248, 255)    // #F2F8FF
                        : _laBs ? Color.FromArgb(236, 247, 249)            // #ECF7F9
                        : Color.FromArgb(239, 246, 254);
                    Color rightC = _laSys ? Color.FromArgb(220, 238, 255)   // #DCEEFF
                        : _laBs ? Color.FromArgb(215, 238, 243)            // #D7EEF3
                        : Color.FromArgb(220, 236, 251);

                    LinearGradientMode gradMode = _laQuanTri ? LinearGradientMode.Horizontal : LinearGradientMode.Vertical;
                    using (var bg = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), leftC, rightC, gradMode))
                        g.FillRectangle(bg, 0, 0, Width, Height);

                    string assetName = _laSys ? "hero_sysadmin_hd.png"
                        : _laBs ? (_dangRanh ? "hero_doctor_hd.png" : "hero_doctor_busy_hd.png")
                        : "hero_postlogin_hd.png";
                    Image? img = TaiNguyenAnh.Lay(assetName);
                    if (img != null)
                    {
                        if (_laQuanTri)
                        {
                            int padV = this.Px(8);
                            int hAvail = Math.Max(this.Px(80), Height - padV * 2);
                            float scale = hAvail / (float)img.Height;
                            int destW = Math.Min((int)(Width * 0.42f), (int)MathF.Ceiling(img.Width * scale));
                            int destH = (int)MathF.Ceiling(destW / (img.Width / (float)img.Height));
                            int destX = Width - destW - this.Px(22);
                            int destY = Math.Max(padV, (Height - destH) / 2);

                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(img, new Rectangle(destX, destY, destW, destH),
                                new Rectangle(0, 0, img.Width, img.Height), GraphicsUnit.Pixel);
                        }
                        else
                        {
                            // Cat bo 4px bien trai nguon + TileFlipXY de khu 100% duong ke trang doc do noi suy GDI+
                            int srcCrop = 4;
                            int srcW = Math.Max(10, img.Width - srcCrop);
                            float scale = Height / (float)img.Height;
                            int destWInt = (int)MathF.Ceiling(srcW * scale);
                            int destXInt = Width - destWInt;

                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            using (var ia = new ImageAttributes())
                            {
                                ia.SetWrapMode(WrapMode.TileFlipXY);
                                g.DrawImage(
                                    img,
                                    new Rectangle(destXInt, 0, destWInt, Height),
                                    srcCrop, 0, srcW, img.Height,
                                    GraphicsUnit.Pixel,
                                    ia);
                            }

                            if (destXInt > 0)
                            {
                                int wFeather = Math.Min(this.Px(26), destWInt / 4);
                                if (wFeather > 2)
                                {
                                    using var bF = new LinearGradientBrush(
                                        new Rectangle(destXInt - 1, 0, wFeather + 1, Height),
                                        Color.FromArgb(255, 232, 243, 253),
                                        Color.FromArgb(0, 232, 243, 253),
                                        LinearGradientMode.Horizontal);
                                    g.FillRectangle(bF, destXInt - 1, 0, wFeather + 1, Height);
                                }
                            }
                        }
                    }

                    int hBlend = Math.Min(Height, this.Px(14));
                    using (var bBot = new LinearGradientBrush(
                               new Rectangle(0, Height - hBlend, Width, hBlend),
                               Color.FromArgb(0, AppTheme.Nen),
                               AppTheme.Nen,
                               LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(bBot, 0, Height - hBlend, Width, hBlend);
                    }
                }

                _cacheBgs[key] = bmp;
                return bmp;
            }

            public void VeNenChoCon(Graphics g, Rectangle vungCon)
            {
                Bitmap? bmp = LayHoacTaoNenCached();
                if (bmp != null)
                {
                    var clip = Rectangle.Intersect(new Rectangle(0, 0, Width, Height), vungCon);
                    if (!clip.IsEmpty)
                        g.DrawImage(bmp, clip.X - vungCon.X, clip.Y - vungCon.Y, clip, GraphicsUnit.Pixel);
                    return;
                }
                g.Clear(BackColor);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Bitmap? bmp = LayHoacTaoNenCached();
                if (bmp != null)
                    e.Graphics.DrawImageUnscaled(bmp, 0, 0);
                else
                    e.Graphics.Clear(BackColor);

                if (_laQuanTri && !string.IsNullOrEmpty(_badgeVaiTro))
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int xB = _lblChao.Left > 0 ? _lblChao.Left : this.Px(24);
                    int hBadge = this.Px(28);
                    int yB = Math.Max(this.Px(8), _lblChao.Top - hBadge - this.Px(8));
                    string textBadge = _badgeVaiTro.TrimStart();
                    Size szB = TextRenderer.MeasureText(g, textBadge, AppTheme.ChuNhan, Size.Empty,
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    var rB = new RectangleF(xB, yB, szB.Width + this.Px(42), hBadge);
                    using var pB = AppTheme.DuongBoGoc(rB, hBadge / 2f);
                    using (var bB = new SolidBrush(_badgeBg)) g.FillPath(bB, pB);
                    if (!_badgeBorder.IsEmpty)
                    {
                        using var penB = new Pen(_badgeBorder, 1.15f);
                        g.DrawPath(penB, pB);
                    }
                    int szIc = this.Px(14);
                    LucideIcons.Draw(g, _laSys ? LucideIconKind.ShieldCheck : LucideIconKind.Stethoscope,
                        new RectangleF(rB.X + this.Px(11), rB.Y + (rB.Height - szIc) / 2f, szIc, szIc), _badgeFg, 2.0f);
                    TextRenderer.DrawText(g, textBadge, AppTheme.ChuNhan,
                        new Rectangle((int)rB.X + this.Px(30), (int)rB.Y, (int)rB.Width - this.Px(36), (int)rB.Height),
                        _badgeFg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
            }
        }

        private sealed class TransparentLabel : Control
        {
            public Action<Graphics, Rectangle>? VeNen;

            public TransparentLabel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                VeNen?.Invoke(e.Graphics, Bounds);
                TextRenderer.DrawText(
                    e.Graphics, Text, Font, ClientRectangle, ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class ChipNhomKhoa : Control
        {
            private bool _hover;
            public Action<Graphics, Rectangle>? VeNen;

            public ChipNhomKhoa(string text)
            {
                Text = text;
                Font = AppTheme.ChuNho;
                ForeColor = AppTheme.Chu;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            public int DoRongLyTuong() =>
                TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(20);

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                VeNen?.Invoke(g, Bounds);

                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
                using (var b = new SolidBrush(_hover ? AppTheme.ChipXanh : Color.FromArgb(248, 255, 255, 255)))
                    g.FillPath(b, path);
                using (var p = new Pen(_hover ? AppTheme.ChinhSang : VienKhungRo, _hover ? 1.5f : 1.3f))
                    g.DrawPath(p, path);

                TextRenderer.DrawText(
                    g, Text, Font, ClientRectangle, _hover ? AppTheme.Chinh : ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class ThanhTimKiemHopNhat : Control
        {
            private readonly TextBox _txt = new();
            private readonly NutTraCuuNoi _nut;
            private bool _focus;

            public Action<Graphics, Rectangle>? VeNen;
            public event Action<string>? GuiTimKiem;
            public IButtonControl NutTim => _nut;

            public ThanhTimKiemHopNhat()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                // Tat AutoSize de khung EDIT cao hon du cho duoi chu g, y, p, q tieng Viet
                _txt.AutoSize = false;
                _txt.BorderStyle = BorderStyle.None;
                _txt.BackColor = AppTheme.NenTrang;
                _txt.ForeColor = AppTheme.Chu;
                _txt.Font = AppTheme.ChuNhap;
                _txt.PlaceholderText = "Nhập triệu chứng, bệnh lý hoặc tên thuốc...";
                _txt.GotFocus += (_, _) => { _focus = true; Invalidate(); };
                _txt.LostFocus += (_, _) => { _focus = false; Invalidate(); };
                _txt.KeyDown += (_, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        GuiTimKiem?.Invoke(_txt.Text.Trim());
                    }
                };

                _nut = new NutTraCuuNoi { Text = "Tra cứu ngay" };
                _nut.Click += (_, _) => GuiTimKiem?.Invoke(_txt.Text.Trim());

                Controls.Add(_txt);
                Controls.Add(_nut);
            }

            public void BoTriLai()
            {
                int wNut = this.Px(124);
                int padNut = this.Px(3);
                _nut.Bounds = new Rectangle(Math.Max(0, Width - wNut - padNut), padNut, wNut, Math.Max(10, Height - padNut * 2));

                int xTxt = this.Px(38);
                int wTxt = Math.Max(40, _nut.Left - xTxt - this.Px(10));
                int hTxt = Math.Min(Math.Max(this.Px(22), Height - this.Px(8)), _txt.PreferredHeight + this.Px(8));
                int yTxt = Math.Max(this.Px(3), (Height - hTxt) / 2 + this.Px(1));
                _txt.Bounds = new Rectangle(xTxt, yTxt, wTxt, hTxt);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                BoTriLai();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.X < _nut.Left)
                    _txt.Focus();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                VeNen?.Invoke(g, Bounds);

                var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
                using (var b = new SolidBrush(AppTheme.NenTrang))
                    g.FillPath(b, path);
                using (var p = new Pen(_focus ? AppTheme.ChinhSang : VienKhungRo, _focus ? 1.85f : 1.45f))
                    g.DrawPath(p, path);

                int szIc = this.Px(16);
                LucideIcons.Draw(
                    g, LucideIconKind.Search,
                    new RectangleF(this.Px(13), (Height - szIc) / 2f, szIc, szIc),
                    _focus ? AppTheme.Chinh : AppTheme.ChuPhu, 1.85f);
            }

            private sealed class NutTraCuuNoi : Button
            {
                private bool _hover, _down;

                public NutTraCuuNoi()
                {
                    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                             ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                    FlatStyle = FlatStyle.Flat;
                    FlatAppearance.BorderSize = 0;
                    UseVisualStyleBackColor = false;
                    UseMnemonic = false;
                    Cursor = Cursors.Hand;
                    Font = AppTheme.ChuNut;
                }

                protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
                protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
                protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
                protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(AppTheme.NenTrang);

                    Color nen = _down ? AppTheme.ChinhDam : _hover ? AppTheme.ChinhSang : AppTheme.Chinh;
                    var rect = new RectangleF(0.2f, 0.2f, Width - 0.8f, Height - 0.8f);
                    using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc - 1));
                    using (var b = new SolidBrush(nen))
                        g.FillPath(b, path);

                    TextRenderer.DrawText(
                        g, Text, Font, ClientRectangle, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
            }
        }

        private sealed class TheChucNangKhoa : Control
        {
            private static readonly Font FontTieuDe = AppTheme.ChuNhan;
            private static readonly Font FontMoTa = new("Segoe UI", 9F);

            private readonly LucideIconKind _icon;
            private readonly Color _mauIcon;
            private readonly Color _nenIcon;
            private readonly string _tieuDe;
            private readonly string _moTa;
            private readonly bool _daMoKhoa;

            private bool _hover;
            private float _hoverT, _tuHover;
            private readonly Stopwatch _sw = new();
            private System.Windows.Forms.Timer? _nhip;

            public TheChucNangKhoa(
                LucideIconKind icon,
                Color mauIcon,
                Color nenIcon,
                string tieuDe,
                string moTa,
                bool daMoKhoa = false)
            {
                _icon = icon;
                _mauIcon = mauIcon;
                _nenIcon = nenIcon;
                _tieuDe = tieuDe;
                _moTa = moTa;
                _daMoKhoa = daMoKhoa;

                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            private void NhipTick(object? s, EventArgs e)
            {
                if (IsDisposed) { _nhip?.Stop(); return; }
                float t = Math.Clamp(_sw.ElapsedMilliseconds / 110f, 0f, 1f);
                float k = AppTheme.EaseOutCubic(t);
                float dich = _hover ? 1f : 0f;
                _hoverT = _tuHover + (dich - _tuHover) * k;
                if (t >= 1f)
                {
                    _hoverT = dich;
                    _nhip?.Stop();
                }
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && _nhip != null)
                {
                    _nhip.Stop();
                    _nhip.Dispose();
                    _nhip = null;
                }
                base.Dispose(disposing);
            }

            private void BatHover(bool hover)
            {
                _hover = hover;
                if (!Visible || !IsHandleCreated || !SystemInformation.UIEffectsEnabled || AppTheme.GiamChuyenDong)
                {
                    _nhip?.Stop();
                    _hoverT = hover ? 1f : 0f;
                    Invalidate();
                    return;
                }
                _tuHover = _hoverT;
                _sw.Restart();
                if (_nhip == null)
                {
                    _nhip = new System.Windows.Forms.Timer { Interval = 16 };
                    _nhip.Tick += NhipTick;
                }
                _nhip.Start();
            }

            protected override void OnMouseEnter(EventArgs e) { BatHover(true); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { BatHover(false); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.Nen);

                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                Color nenThe = AppTheme.Tron(AppTheme.NenTrang, Color.FromArgb(248, 251, 255), _hoverT);
                Color vienThe = AppTheme.Tron(VienTheRo, AppTheme.ChinhSang, _hoverT);
                float doDayVien = 1.35f + 0.25f * _hoverT;

                using (var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGocThe)))
                {
                    using (var b = new SolidBrush(nenThe))
                        g.FillPath(b, path);
                    using (var p = new Pen(vienThe, doDayVien))
                        g.DrawPath(p, path);
                }

                int padL = this.Px(12);
                int dTron = this.Px(40);
                int yTron = (Height - dTron) / 2;
                var rTron = new RectangleF(padL, yTron, dTron, dTron);

                Color nenTron = AppTheme.Tron(_nenIcon, AppTheme.Tron(_nenIcon, _mauIcon, 0.08f), _hoverT);
                using (var bTron = new SolidBrush(nenTron))
                    g.FillEllipse(bTron, rTron);
                using (var pTron = new Pen(Color.FromArgb(75, _mauIcon), 1.2f))
                    g.DrawEllipse(pTron, rTron);

                int szIc = this.Px(19);
                LucideIcons.Draw(
                    g, _icon,
                    new RectangleF(rTron.X + (dTron - szIc) / 2f, rTron.Y + (dTron - szIc) / 2f, szIc, szIc),
                    _mauIcon, 1.9f);

                int xSep = padL + dTron + this.Px(10);
                int ySep = this.Px(18);
                using (var pSep = new Pen(Color.FromArgb(218, 228, 240), 1.1f))
                    g.DrawLine(pSep, xSep, ySep, xSep, Height - ySep);

                int szLockBox = this.Px(24);
                int xLock = Width - this.Px(10) - szLockBox;
                int yLock = (Height - szLockBox) / 2;
                var rLockBox = new RectangleF(xLock, yLock, szLockBox, szLockBox);
                using (var pathLock = AppTheme.DuongBoGoc(rLockBox, this.Px(AppTheme.BoGoc)))
                {
                    Color nenBadge = _daMoKhoa
                        ? (_hover ? AppTheme.Chinh : AppTheme.ChipXanh)
                        : (_hover ? AppTheme.ChipXanh : Color.FromArgb(241, 245, 249));
                    Color vienBadge = _daMoKhoa
                        ? (_hover ? AppTheme.Chinh : AppTheme.ChinhNhat)
                        : (_hover ? AppTheme.ChinhSang : Color.FromArgb(182, 198, 218));
                    using (var bL = new SolidBrush(nenBadge))
                        g.FillPath(bL, pathLock);
                    using (var pL = new Pen(vienBadge, 1.15f))
                        g.DrawPath(pL, pathLock);
                }
                int szLockIc = this.Px(_daMoKhoa ? 13 : 12);
                LucideIcons.Draw(
                    g, _daMoKhoa ? LucideIconKind.ArrowRight : LucideIconKind.Lock,
                    new RectangleF(xLock + (szLockBox - szLockIc) / 2f, yLock + (szLockBox - szLockIc) / 2f, szLockIc, szLockIc),
                    _daMoKhoa ? (_hover ? Color.White : AppTheme.Chinh) : (_hover ? AppTheme.Chinh : AppTheme.ChuPhu), 1.9f);

                int xText = xSep + this.Px(10);
                int wText = Math.Max(60, xLock - xText - this.Px(6));

                int gianDong = this.Px(4);
                int gapChu = this.Px(5);
                int hTd = TextRenderer.MeasureText(g, "Ag", FontTieuDe, Size.Empty, TextFormatFlags.NoPrefix).Height + this.Px(2);
                int hMt = ChuThoang.DoCao(_moTa, FontMoTa, wText, gianDong, 0);

                int tongChu = hTd + gapChu + hMt;
                int yText = Math.Max(this.Px(7), (Height - tongChu) / 2);

                TextRenderer.DrawText(
                    g, _tieuDe, FontTieuDe,
                    new Rectangle(xText, yText, wText, hTd + this.Px(2)),
                    _hover ? AppTheme.Chinh : AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                ChuThoang.Ve(
                    g, _moTa, FontMoTa,
                    new Rectangle(xText, yText + hTd + gapChu, wText, Math.Max(this.Px(24), Height - (yText + hTd + gapChu) - this.Px(5))),
                    AppTheme.ChuPhu, gianDong, 0);
            }
        }
    }

    /// <summary>
    /// Bang thong bao truot xuong duoi nut chuong: thong bao rieng cua nguoi dung/he thong,
    /// tach biet han voi dai thong bao broadcast toan server, giu bo goc 6px khop vien.
    /// </summary>
    internal sealed class BangThongBaoTruot : Panel, INenChoCon
    {
        private static readonly Font FontTieuDeHop = AppTheme.ChuMuc;            // 11.5pt Semibold
        private static readonly Font FontTieuDeTin = new("Segoe UI", 10.25F, FontStyle.Bold);
        private static readonly Font FontNoiDungTin = AppTheme.ChuThuong;       // 10pt Regular
        private static readonly Font FontNgayGio = new("Segoe UI", 9.0F, FontStyle.Bold);
        private static readonly Font FontNhanMoi = new("Segoe UI", 8.25F, FontStyle.Bold);

        private readonly KhoThongBaoHeThong _kho;
        private readonly HealthClient.Services.KhoThongBaoCaNhan? _khoCaNhan;
        private readonly string? _tenDangNhap;
        private readonly bool _coTabCaNhan;
        private readonly List<DuLieuThongBaoHeThong> _ds = new();
        private readonly List<HealthClient.Services.ThongBaoCaNhanItem> _dsCaNhan = new();
        private readonly bool _hienNutXemTatCa;
        private readonly TabSwitch _tabsLoai = new("Thông báo cá nhân", "Thông báo hệ thống");
        private readonly FlatButton _nutDaDoc = new();
        private readonly FlatButton _nutXoaTatCa = new();
        private readonly FlatButton _nutThuTinAdmin = new();
        private readonly FlatButton? _nutXemTatCa;
        private readonly Panel _scrollKhung = new();
        private readonly Control _canvasDanhSach = new();
        private readonly System.Windows.Forms.Timer _nhip = new() { Interval = 16 };
        private readonly Stopwatch _sw = new();
        private readonly int _wCoDinh;
        private readonly int _hHeader;
        private readonly int _yTopList;
        private readonly int _hItem;
        private int _tabHienTai;
        private int _hoverDeleteIdx = -1;
        private int _caoKhungList;
        private int _caoMucTieu;
        private int _tuCao;
        private int _denCao;
        private bool _dangMo;

        public bool DangMo => _dangMo;
        public event Action? YeuCauXemTatCa;
        public event Action<int>? YeuCauXemTatCaTab;
        public event Action<string>? YeuCauThucHienHanhDongCaNhan;
        public event Action? YeuCauThuPhatTinAdmin;
        public event Action? TrangThaiDocThayDoi;

        private Rectangle LayVungNutXoa(int idx)
        {
            int sz = this.Px(22);
            return new Rectangle(_canvasDanhSach.Width - this.Px(28), idx * _hItem + this.Px(8), sz, sz);
        }

        private static (string? Text, Color Bg, Color Fg) LayThongTinNutHanhDong(string? maHanhDong)
        {
            if (string.IsNullOrWhiteSpace(maHanhDong)) return (null, Color.Empty, Color.Empty);
            if (string.Equals(maHanhDong, "TAO_MA_PIN", StringComparison.OrdinalIgnoreCase))
                return ("Tạo mã PIN →", AppTheme.ChipXanh, Color.FromArgb(29, 78, 216));
            if (string.Equals(maHanhDong, "CAP_NHAT_HO_SO", StringComparison.OrdinalIgnoreCase))
                return ("Cập nhật hồ sơ →", AppTheme.ChipMint, Color.FromArgb(15, 118, 110));
            if (string.Equals(maHanhDong, "MO_TRAM_115", StringComparison.OrdinalIgnoreCase))
                return ("Mở trạm 115 →", Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));
            if (string.Equals(maHanhDong, "MO_HO_TRO", StringComparison.OrdinalIgnoreCase))
                return ("Xem hỗ trợ →", Color.FromArgb(239, 246, 255), Color.FromArgb(29, 78, 216));
            if (maHanhDong.StartsWith("MO_CHAT:", StringComparison.OrdinalIgnoreCase) ||
                maHanhDong.StartsWith("MO_CHAT_USER:", StringComparison.OrdinalIgnoreCase))
                return ("Mở hội thoại →", AppTheme.ChipMint, Color.FromArgb(15, 118, 110));
            return (null, Color.Empty, Color.Empty);
        }

        private Rectangle LayVungNutHanhDong(int idx, string text)
        {
            int wBtn = TextRenderer.MeasureText(text, FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
            return new Rectangle(
                Math.Max(this.Px(120), _canvasDanhSach.Width - this.Px(12) - wBtn),
                idx * _hItem + this.Px(71),
                wBtn,
                this.Px(21));
        }

        public BangThongBaoTruot(
            KhoThongBaoHeThong? kho = null,
            bool hienNutXemTatCa = false,
            HealthClient.Services.KhoThongBaoCaNhan? khoCaNhan = null,
            string? tenDangNhap = null,
            bool chiHeThong = false)
        {
            _kho = kho ?? new KhoThongBaoHeThong(ThanhThongBaoHeThong.CheDoDuLieuMauDemo);
            _khoCaNhan = khoCaNhan;
            _tenDangNhap = tenDangNhap;
            _coTabCaNhan = _khoCaNhan != null && !chiHeThong;
            _tabHienTai = _coTabCaNhan ? 0 : 1;
            _hienNutXemTatCa = hienNutXemTatCa;

            BackColor = AppTheme.NenTrang;
            Visible = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _wCoDinh = this.Px(436);
            _hHeader = this.Px(46);
            _yTopList = _coTabCaNhan ? _hHeader + this.Px(38) : _hHeader + 1;
            _hItem = this.Px(98);

            _nutXoaTatCa.Kieu = KieuNut.Chu;
            _nutXoaTatCa.BackColor = Color.FromArgb(238, 244, 251);
            _nutXoaTatCa.Text = "Xóa tất cả";
            _nutXoaTatCa.Font = AppTheme.ChuNhoDam;
            _nutXoaTatCa.MauChuTuyChinh = Color.FromArgb(185, 28, 28);
            int wXoaAll = TextRenderer.MeasureText(_nutXoaTatCa.Text, _nutXoaTatCa.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
            _nutXoaTatCa.Bounds = new Rectangle(_wCoDinh - this.Px(10) - wXoaAll, this.Px(7), wXoaAll, this.Px(32));
            _nutXoaTatCa.Click += (_, _) =>
            {
                bool dangCaNhan = _coTabCaNhan && _tabHienTai == 0;
                if (dangCaNhan)
                {
                    if (_dsCaNhan.Count == 0 || _khoCaNhan == null) return;
                    if (!HopThoaiThongBao.HoiXacNhan(
                        FindForm(),
                        "Xóa tất cả thông báo cá nhân?",
                        $"Bạn có chắc muốn xóa toàn bộ {_dsCaNhan.Count} thông báo cá nhân đang có? Thao tác này không thể hoàn tác.",
                        "Xóa tất cả",
                        "Hủy",
                        LucideIconKind.Trash2,
                        AppTheme.Loi,
                        Color.FromArgb(254, 226, 226),
                        KieuNut.DoSang))
                    {
                        return;
                    }
                    _khoCaNhan.XoaTatCaTheoUser(_tenDangNhap);
                }
                else
                {
                    if (_ds.Count == 0) return;
                    if (!HopThoaiThongBao.HoiXacNhan(
                        FindForm(),
                        "Xóa tất cả thông báo hệ thống?",
                        $"Toàn bộ {_ds.Count} thông báo hệ thống hiện tại sẽ được ẩn khỏi tài khoản của bạn (không ảnh hưởng người dùng khác).",
                        "Xóa tất cả",
                        "Hủy",
                        LucideIconKind.Trash2,
                        AppTheme.Loi,
                        Color.FromArgb(254, 226, 226),
                        KieuNut.DoSang))
                    {
                        return;
                    }
                    HealthClient.Services.CauHinhCucBo.AnTatCaThongBaoHeThong(_tenDangNhap, _ds.Select(x => x.Id));
                }
            };
            Controls.Add(_nutXoaTatCa);

            _nutDaDoc.Kieu = KieuNut.Chu;
            _nutDaDoc.BackColor = Color.FromArgb(238, 244, 251);
            _nutDaDoc.Text = "Đánh dấu đã đọc";
            _nutDaDoc.Font = AppTheme.ChuNhoDam;
            int wDaDoc = TextRenderer.MeasureText(_nutDaDoc.Text, _nutDaDoc.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(14);
            _nutDaDoc.Bounds = new Rectangle(_nutXoaTatCa.Left - this.Px(4) - wDaDoc, this.Px(7), wDaDoc, this.Px(32));
            _nutDaDoc.Click += (_, _) =>
            {
                if (_coTabCaNhan && _tabHienTai == 0 && _khoCaNhan != null)
                    _khoCaNhan.DanhDauTatCaDaDoc(_tenDangNhap);
                else
                    _kho.DanhDauTatCaDaDoc();
            };
            Controls.Add(_nutDaDoc);

            if (_coTabCaNhan)
            {
                _tabsLoai.CanGiuaTheoChu = false;
                _tabsLoai.VeDuongKeDay = true;
                _tabsLoai.DatChiSoKhongTruot(0);
                _tabsLoai.Bounds = new Rectangle(this.Px(10), _hHeader, _wCoDinh - this.Px(20), this.Px(37));
                _tabsLoai.DuocChon += idx =>
                {
                    _tabHienTai = idx;
                    _hoverDeleteIdx = -1;
                    _scrollKhung.AutoScrollPosition = Point.Empty;
                    NapDanhSachTuKho();
                };
                Controls.Add(_tabsLoai);
            }

            _scrollKhung.AutoScroll = true;
            _scrollKhung.BackColor = AppTheme.NenTrang;
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(_scrollKhung, true);

            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(_canvasDanhSach, true);
            _canvasDanhSach.BackColor = AppTheme.NenTrang;
            _canvasDanhSach.Cursor = Cursors.Hand;
            _canvasDanhSach.Paint += (_, e) => VeDanhSachTrongCanvas(e.Graphics);
            _canvasDanhSach.MouseMove += (_, e) =>
            {
                int idx = e.Y / _hItem;
                int count = (_coTabCaNhan && _tabHienTai == 0) ? _dsCaNhan.Count : _ds.Count;
                bool isLockedRemoved = !(_coTabCaNhan && _tabHienTai == 0)
                    && idx >= 0 && idx < _ds.Count
                    && _ds[idx].DaBiGo && _kho.DaKhoaClick(_ds[idx].Id);
                bool hitDelete = idx >= 0 && idx < count && LayVungNutXoa(idx).Contains(e.Location);
                _canvasDanhSach.Cursor = (isLockedRemoved && !hitDelete) ? Cursors.Default : Cursors.Hand;
                int next = hitDelete ? idx : -1;
                if (next != _hoverDeleteIdx)
                {
                    _hoverDeleteIdx = next;
                    _canvasDanhSach.Invalidate();
                }
            };
            _canvasDanhSach.MouseLeave += (_, _) =>
            {
                if (_hoverDeleteIdx != -1)
                {
                    _hoverDeleteIdx = -1;
                    _canvasDanhSach.Invalidate();
                }
            };
            _canvasDanhSach.MouseClick += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                int idx = e.Y / _hItem;
                if (_coTabCaNhan && _tabHienTai == 0)
                {
                    if (idx >= 0 && idx < _dsCaNhan.Count)
                    {
                        if (LayVungNutXoa(idx).Contains(e.Location))
                        {
                            _khoCaNhan?.Xoa(_dsCaNhan[idx].Id);
                            return;
                        }
                        var act = LayThongTinNutHanhDong(_dsCaNhan[idx].MaHanhDong);
                        if (act.Text != null && LayVungNutHanhDong(idx, act.Text).Contains(e.Location))
                        {
                            _khoCaNhan?.DanhDauDaDoc(_dsCaNhan[idx].Id);
                            Dong(ngayLapTuc: true);
                            YeuCauThucHienHanhDongCaNhan?.Invoke(_dsCaNhan[idx].MaHanhDong!);
                            return;
                        }
                        _khoCaNhan?.DanhDauDaDoc(_dsCaNhan[idx].Id);
                    }
                }
                else
                {
                    if (idx >= 0 && idx < _ds.Count)
                    {
                        var clicked = _ds[idx];
                        if (LayVungNutXoa(idx).Contains(e.Location))
                        {
                            HealthClient.Services.CauHinhCucBo.AnThongBaoHeThong(_tenDangNhap, clicked.Id);
                            return;
                        }
                        if (clicked.DaBiGo || _kho.LaDaBiGo(clicked.Id))
                        {
                            if (_kho.DaKhoaClick(clicked.Id))
                                return;
                            _kho.KhoaClickSauCanhBao(clicked.Id);
                            HopThoaiThongBao.HienCanhBao(
                                FindForm(),
                                "Thông báo đã bị gỡ",
                                "Thông báo này đã bị quản trị viên gỡ bỏ khỏi hệ thống và không còn khả dụng.");
                            _canvasDanhSach.Invalidate();
                            return;
                        }
                        _kho.DanhDauDaDoc(clicked.Id);
                    }
                }
            };
            _scrollKhung.Controls.Add(_canvasDanhSach);
            Controls.Add(_scrollKhung);

            _nutThuTinAdmin.Text = "+ Thử tin Admin";
            _nutThuTinAdmin.Kieu = KieuNut.Vien;
            _nutThuTinAdmin.BanKinhBo = 6;
            _nutThuTinAdmin.Font = AppTheme.ChuNhoDam;
            Controls.Add(_nutThuTinAdmin);
            _nutThuTinAdmin.Click += (_, _) => YeuCauThuPhatTinAdmin?.Invoke();

            if (_hienNutXemTatCa)
            {
                _nutXemTatCa = new FlatButton
                {
                    Text = "Xem tất cả →",
                    Kieu = KieuNut.Chu,
                    Font = AppTheme.ChuNut,
                    BackColor = Color.FromArgb(245, 249, 255)
                };
                _nutXemTatCa.Click += (_, _) =>
                {
                    Dong(ngayLapTuc: true);
                    YeuCauXemTatCaTab?.Invoke(_tabHienTai);
                    YeuCauXemTatCa?.Invoke();
                };
                Controls.Add(_nutXemTatCa);
            }

            Width = _wCoDinh;
            _kho.ThayDoi += OnKhoThayDoi;
            if (_khoCaNhan != null)
                _khoCaNhan.ThayDoi += OnKhoThayDoi;
            HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi += OnKhoThayDoi;
            HealthClient.Services.CauHinhCucBo.ThongBaoAnThayDoi += OnKhoThayDoi;
            NapDanhSachTuKho();

            _nhip.Tick += (_, _) =>
            {
                if (IsDisposed) { _nhip.Stop(); return; }
                float t = Math.Clamp(_sw.ElapsedMilliseconds / 155f, 0f, 1f);
                float k = AppTheme.EaseOutCubic(t);
                Height = _tuCao + (int)MathF.Round((_denCao - _tuCao) * k);
                if (t >= 1f)
                {
                    Height = _denCao;
                    _nhip.Stop();
                    if (!_dangMo) Visible = false;
                }
            };
        }

        private void OnKhoThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(OnKhoThayDoi)); } catch { }
                return;
            }
            NapDanhSachTuKho();
            TrangThaiDocThayDoi?.Invoke();
        }

        private void NapDanhSachTuKho()
        {
            _ds.Clear();
            _ds.AddRange(_kho.LayTatCaChoChuong()
                .Where(x => !HealthClient.Services.CauHinhCucBo.DaAnThongBaoHeThong(_tenDangNhap, x.Id) &&
                            HealthClient.Services.CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString())));
            _dsCaNhan.Clear();
            if (_coTabCaNhan && _khoCaNhan != null)
                _dsCaNhan.AddRange(_khoCaNhan.LayTheoUser(_tenDangNhap)
                    .Where(x => HealthClient.Services.CauHinhCucBo.ChoPhepThongBaoLoai(_tenDangNhap, x.Loai.ToString())));

            _hoverDeleteIdx = -1;
            bool dangCaNhan = _coTabCaNhan && _tabHienTai == 0;
            int soMuc = dangCaNhan ? _dsCaNhan.Count : _ds.Count;
            _nutDaDoc.Enabled = dangCaNhan
                ? _dsCaNhan.Any(x => x.ChuaDoc)
                : _ds.Any(x => x.ChuaDoc);
            _nutXoaTatCa.Enabled = soMuc > 0;

            int visibleItems = Math.Clamp(soMuc, 1, 4);
            _caoKhungList = visibleItems * _hItem;
            _scrollKhung.Bounds = new Rectangle(3, _yTopList, _wCoDinh - 6, _caoKhungList);

            int totalH = Math.Max(_caoKhungList, soMuc * _hItem);
            int wCanvas = Math.Max(120, _scrollKhung.Width - (soMuc > 4 ? SystemInformation.VerticalScrollBarWidth + 4 : 2));
            _canvasDanhSach.Bounds = new Rectangle(0, 0, wCanvas, totalH);
            _scrollKhung.AutoScrollMinSize = new Size(0, soMuc * _hItem);
            _scrollKhung.HorizontalScroll.Maximum = 0;
            _scrollKhung.HorizontalScroll.Visible = false;
            _canvasDanhSach.Invalidate();

            bool choPhepDemoAdmin = ThanhThongBaoHeThong.CheDoDuLieuMauDemo && !dangCaNhan;
            _nutThuTinAdmin.Visible = choPhepDemoAdmin;

            int yFoot = _yTopList + _caoKhungList + 1;
            if (_nutXemTatCa != null)
            {
                if (choPhepDemoAdmin)
                {
                    _nutThuTinAdmin.Bounds = new Rectangle(this.Px(10), yFoot + this.Px(6), this.Px(142), this.Px(30));
                    _nutXemTatCa.Bounds = new Rectangle(this.Px(158), yFoot + this.Px(5), _wCoDinh - this.Px(168), this.Px(32));
                }
                else
                {
                    _nutXemTatCa.Bounds = new Rectangle(this.Px(10), yFoot + this.Px(5), _wCoDinh - this.Px(20), this.Px(32));
                }
                _caoMucTieu = yFoot + this.Px(42);
            }
            else if (choPhepDemoAdmin)
            {
                _nutThuTinAdmin.Bounds = new Rectangle(this.Px(10), yFoot + this.Px(6), _wCoDinh - this.Px(20), this.Px(30));
                _caoMucTieu = yFoot + this.Px(42);
            }
            else
            {
                _caoMucTieu = yFoot + this.Px(4);
            }
            if (_dangMo && !_nhip.Enabled)
            {
                Height = _caoMucTieu;
            }
            Invalidate();
        }

        public int SoChuaDoc => _ds.Count(x => x.ChuaDoc) + (_coTabCaNhan ? _dsCaNhan.Count(x => x.ChuaDoc) : 0);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _kho.ThayDoi -= OnKhoThayDoi;
                if (_khoCaNhan != null)
                    _khoCaNhan.ThayDoi -= OnKhoThayDoi;
                HealthClient.Services.CauHinhCucBo.TuyChonThongBaoThayDoi -= OnKhoThayDoi;
                HealthClient.Services.CauHinhCucBo.ThongBaoAnThayDoi -= OnKhoThayDoi;
                _nhip.Stop();
                _nhip.Dispose();
                Region?.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            BoGocHelper.CapNhatRegionBoGoc(this, this.Px(AppTheme.BoGoc));
        }

        public void VeNenChoCon(Graphics g, Rectangle vung)
        {
            g.Clear(vung.Top < _hHeader ? Color.FromArgb(238, 244, 251) : AppTheme.NenTrang);
        }

        public void Mo(Point viTri)
        {
            NapDanhSachTuKho();
            Location = viTri;
            _dangMo = true;
            Visible = true;
            BringToFront();
            _tuCao = 0;
            _denCao = _caoMucTieu;
            Height = 0;
            _sw.Restart();
            _nhip.Start();
        }

        public void MoNgayChoCapture(Point viTri)
        {
            NapDanhSachTuKho();
            _nhip.Stop();
            Location = viTri;
            _dangMo = true;
            Height = _caoMucTieu;
            Visible = true;
            BringToFront();
        }

        public void Dong(bool ngayLapTuc = false)
        {
            _dangMo = false;
            if (ngayLapTuc || !Visible)
            {
                _nhip.Stop();
                Height = 0;
                Visible = false;
                return;
            }
            _tuCao = Height;
            _denCao = 0;
            _sw.Restart();
            _nhip.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);
            if (Width < 12 || Height < 12) return;

            var rectVien = new RectangleF(1.0f, 1.0f, Width - 2.5f, Math.Max(2f, Height - 2.5f));
            using var pathVien = AppTheme.DuongBoGoc(rectVien, this.Px(AppTheme.BoGoc));

            GraphicsState st = g.Save();
            g.SetClip(pathVien, CombineMode.Intersect);

            // Dai tieu de nen xanh nhat phan tach ro rang (duoc cat gọn ben trong duong vien bo goc)
            using (var bHead = new SolidBrush(Color.FromArgb(238, 244, 251)))
                g.FillRectangle(bHead, 0, 0, Width, _hHeader);

            using (var pHeadSep = new Pen(Color.FromArgb(184, 203, 224), 1.2f))
                g.DrawLine(pHeadSep, 1, _hHeader, Width - 1, _hHeader);

            if (_nutXemTatCa != null || (ThanhThongBaoHeThong.CheDoDuLieuMauDemo && !(_coTabCaNhan && _tabHienTai == 0)))
            {
                int yFootLine = _yTopList + _caoKhungList;
                if (yFootLine < Height)
                {
                    using var penFoot = new Pen(Color.FromArgb(196, 212, 230), 1.2f);
                    g.DrawLine(penFoot, 1, yFootLine, Width - 1, yFootLine);
                }
            }

            g.Restore(st);

            int tongHien = (_coTabCaNhan && _tabHienTai == 0) ? _dsCaNhan.Count : _ds.Count;
            TextRenderer.DrawText(g, $"Thông báo ({tongHien})", FontTieuDeHop,
                new Rectangle(this.Px(14), 0, Math.Max(60, _nutDaDoc.Left - this.Px(18)), _hHeader),
                AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Vien bo goc 6px ve sau cung de du 4 canh va 4 goc tron
            using var penVien = new Pen(Color.FromArgb(123, 149, 180), 1.6f);
            g.DrawPath(penVien, pathVien);
        }

        private void VeNutXoaTrongCanvas(Graphics g, int idx)
        {
            var rX = LayVungNutXoa(idx);
            bool hover = idx == _hoverDeleteIdx;
            if (hover)
            {
                using var pBg = AppTheme.DuongBoGoc(rX, this.Px(4));
                using var bBg = new SolidBrush(Color.FromArgb(254, 226, 226));
                g.FillPath(bBg, pBg);
            }
            float padX = this.Px(6);
            using var penX = new Pen(hover ? Color.FromArgb(220, 38, 38) : Color.FromArgb(148, 163, 184), 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(penX, rX.Left + padX, rX.Top + padX, rX.Right - padX, rX.Bottom - padX);
            g.DrawLine(penX, rX.Right - padX, rX.Top + padX, rX.Left + padX, rX.Bottom - padX);
        }

        private void VeDanhSachTrongCanvas(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);
            int wRow = Math.Max(40, _canvasDanhSach.Width);

            if (_coTabCaNhan && _tabHienTai == 0)
            {
                if (_dsCaNhan.Count == 0)
                {
                    TextRenderer.DrawText(g, "Chưa có thông báo cá nhân nào.", FontNoiDungTin,
                        new Rectangle(this.Px(16), 0, Math.Max(40, wRow - this.Px(32)), Math.Max(40, _canvasDanhSach.Height)),
                        AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    return;
                }

                int yCn = 0;
                for (int i = 0; i < _dsCaNhan.Count; i++)
                {
                    var item = _dsCaNhan[i];
                    var (bg, bd, fg, nhanLoai) = item.Loai switch
                    {
                        HealthClient.Services.LoaiThongBaoCaNhan.LichNhacMoi => (Color.FromArgb(238, 242, 255), Color.FromArgb(129, 140, 248), Color.FromArgb(55, 48, 163), "Lịch hẹn mới"),
                        HealthClient.Services.LoaiThongBaoCaNhan.DenGioTaiKham => (Color.FromArgb(239, 246, 255), Color.FromArgb(37, 99, 235), Color.FromArgb(30, 64, 175), "Đến giờ khám"),
                        HealthClient.Services.LoaiThongBaoCaNhan.HoSoSucKhoe => (Color.FromArgb(240, 253, 250), Color.FromArgb(45, 212, 191), Color.FromArgb(15, 118, 110), "Hồ sơ y tế"),
                        HealthClient.Services.LoaiThongBaoCaNhan.BaoLoiHoTro => (Color.FromArgb(239, 246, 255), Color.FromArgb(59, 130, 246), Color.FromArgb(29, 78, 216), "Hỗ trợ"),
                        HealthClient.Services.LoaiThongBaoCaNhan.TinNhanTuVan => (Color.FromArgb(240, 253, 250), Color.FromArgb(20, 184, 166), Color.FromArgb(15, 118, 110), "Tư vấn"),
                        HealthClient.Services.LoaiThongBaoCaNhan.KhanCap115 => (Color.FromArgb(254, 226, 226), Color.FromArgb(220, 38, 38), Color.FromArgb(185, 28, 28), "Khẩn cấp 115"),
                        _ => (Color.FromArgb(255, 251, 235), Color.FromArgb(245, 158, 11), Color.FromArgb(146, 64, 14), "Bảo mật")
                    };
                    var rRow = new Rectangle(0, yCn, wRow, _hItem);
                    using (var bRow = new SolidBrush(item.ChuaDoc ? bg : AppTheme.NenTrang))
                        g.FillRectangle(bRow, rRow);

                    int px = this.Px(12);
                    if (item.ChuaDoc)
                    {
                        int d = this.Px(8);
                        using var bDot = new SolidBrush(fg);
                        g.FillEllipse(bDot, px, yCn + this.Px(16), d, d);
                    }

                    int xNd = px + this.Px(14);
                    int wTieuDe = Math.Max(40, wRow - xNd - this.Px(36));
                    int wNd = Math.Max(40, wRow - xNd - this.Px(12));
                    TextRenderer.DrawText(g, item.TieuDe, FontTieuDeTin,
                        new Rectangle(xNd, yCn + this.Px(9), wTieuDe, this.Px(22)),
                        fg, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    VeNutXoaTrongCanvas(g, i);

                    ChuThoang.Ve(g, item.NoiDung.Replace("\n", " "), FontNoiDungTin,
                        new Rectangle(xNd, yCn + this.Px(33), wNd, this.Px(38)),
                        Color.FromArgb(51, 65, 85), this.Px(2), 0);

                    int yTime = yCn + this.Px(73);
                    string tg = item.ThoiGian.ToString("dd/MM/yyyy · HH:mm");
                    int wTime = TextRenderer.MeasureText(g, tg, FontNgayGio, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                    TextRenderer.DrawText(g, tg, FontNgayGio,
                        new Rectangle(xNd, yTime, wTime, this.Px(18)),
                        fg, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                    int xTag = xNd + wTime + this.Px(4);
                    int wTag = TextRenderer.MeasureText(g, nhanLoai, FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                    var rTag = new Rectangle(xTag, yTime, wTag, this.Px(18));
                    using (var pTag = AppTheme.DuongBoGoc(rTag, this.Px(4)))
                    using (var bTag = new SolidBrush(bg))
                        g.FillPath(bTag, pTag);
                    TextRenderer.DrawText(g, nhanLoai, FontNhanMoi, rTag, fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    xTag = rTag.Right + this.Px(4);

                    if (!string.IsNullOrWhiteSpace(item.TenBacSi))
                    {
                        string bsTag = "Do BS đặt";
                        int wBs = TextRenderer.MeasureText(g, bsTag, FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                        var rBs = new Rectangle(xTag, yTime, wBs, this.Px(18));
                        using (var pBs = AppTheme.DuongBoGoc(rBs, this.Px(4)))
                        using (var bBs = new SolidBrush(AppTheme.ChipMint))
                            g.FillPath(bBs, pBs);
                        TextRenderer.DrawText(g, bsTag, FontNhanMoi, rBs, Color.FromArgb(15, 118, 110),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }

                    var actInfo = LayThongTinNutHanhDong(item.MaHanhDong);
                    if (actInfo.Text != null)
                    {
                        var rAct = LayVungNutHanhDong(i, actInfo.Text);
                        using (var pAct = AppTheme.DuongBoGoc(rAct, this.Px(5)))
                        {
                            using var bAct = new SolidBrush(actInfo.Bg);
                            g.FillPath(bAct, pAct);
                            using var penAct = new Pen(Color.FromArgb(120, actInfo.Fg), 1f);
                            g.DrawPath(penAct, pAct);
                        }
                        TextRenderer.DrawText(g, actInfo.Text, FontNhanMoi, rAct, actInfo.Fg,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }

                    if (i < _dsCaNhan.Count - 1)
                    {
                        using var penSep = new Pen(Color.FromArgb(196, 212, 230), 1.2f);
                        g.DrawLine(penSep, this.Px(12), yCn + _hItem - 1, wRow - this.Px(12), yCn + _hItem - 1);
                    }
                    yCn += _hItem;
                }
                return;
            }

            if (_ds.Count == 0)
            {
                TextRenderer.DrawText(g, "Chưa có thông báo hệ thống nào.", FontNoiDungTin,
                    new Rectangle(this.Px(16), 0, Math.Max(40, wRow - this.Px(32)), Math.Max(40, _canvasDanhSach.Height)),
                    AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                return;
            }

            int y = 0;
            for (int i = 0; i < _ds.Count; i++)
            {
                var item = _ds[i];
                bool biGo = item.DaBiGo || _kho.LaDaBiGo(item.Id);
                Color bgRowCol = biGo
                    ? Color.FromArgb(245, 247, 250)
                    : (item.LaQuanTrong && item.ChuaDoc
                        ? Color.FromArgb(254, 244, 244)
                        : (item.ChuaDoc ? Color.FromArgb(242, 247, 255) : AppTheme.NenTrang));
                var rRow = new Rectangle(0, y, wRow, _hItem);
                using (var bRow = new SolidBrush(bgRowCol))
                    g.FillRectangle(bRow, rRow);

                int px = this.Px(12);
                if (item.ChuaDoc && !biGo)
                {
                    int d = this.Px(8);
                    using var bDot = new SolidBrush(item.LaQuanTrong ? item.MauNhan : Color.FromArgb(220, 38, 38));
                    g.FillEllipse(bDot, px, y + this.Px(16), d, d);
                }

                int xNoiDung = px + this.Px(14);
                int wTieuDe = Math.Max(40, wRow - xNoiDung - this.Px(36));
                int wNoiDung = Math.Max(40, wRow - xNoiDung - this.Px(12));

                TextRenderer.DrawText(g, item.TieuDe, FontTieuDeTin,
                    new Rectangle(xNoiDung, y + this.Px(9), wTieuDe, this.Px(22)),
                    biGo ? AppTheme.ChuPhu : Color.FromArgb(15, 23, 42),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                VeNutXoaTrongCanvas(g, i);

                string moTaHien = biGo ? "Thông báo này đã bị quản trị viên gỡ bỏ khỏi hệ thống." : item.NoiDungChiTiet.Replace("\n", " ");
                ChuThoang.Ve(g, moTaHien, FontNoiDungTin,
                    new Rectangle(xNoiDung, y + this.Px(33), wNoiDung, this.Px(38)),
                    biGo ? Color.FromArgb(148, 163, 184) : Color.FromArgb(51, 65, 85), this.Px(2), 0);

                int yTime = y + this.Px(73);
                int wTime = TextRenderer.MeasureText(g, item.ThoiGian, FontNgayGio, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(4);
                TextRenderer.DrawText(g, item.ThoiGian, FontNgayGio,
                    new Rectangle(xNoiDung, yTime, wTime, this.Px(18)),
                    biGo ? AppTheme.ChuPhu : AppTheme.Chinh, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int xTag = xNoiDung + wTime + this.Px(4);
                if (biGo)
                {
                    const string lblGo = "Đã bị gỡ";
                    int wGo = TextRenderer.MeasureText(g, lblGo, FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                    var rGo = new Rectangle(xTag, yTime, wGo, this.Px(18));
                    using var pGo = AppTheme.DuongBoGoc(rGo, this.Px(4));
                    using (var bGo = new SolidBrush(Color.FromArgb(241, 245, 249))) g.FillPath(bGo, pGo);
                    TextRenderer.DrawText(g, lblGo, FontNhanMoi, rGo, Color.FromArgb(100, 116, 139),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
                else
                {
                    if (item.LaQuanTrong)
                    {
                        string lblQt = item.NhanLoai;
                        int wQt = TextRenderer.MeasureText(g, lblQt, FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                        var rQt = new Rectangle(xTag, yTime, wQt, this.Px(18));
                        using var pQt = AppTheme.DuongBoGoc(rQt, this.Px(4));
                        using (var bQt = new SolidBrush(item.MauNen)) g.FillPath(bQt, pQt);
                        TextRenderer.DrawText(g, lblQt, FontNhanMoi, rQt, item.MauNhan,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                        xTag = rQt.Right + this.Px(4);
                    }

                    if (item.ChuaDoc)
                    {
                        int wMoi = TextRenderer.MeasureText(g, "Mới", FontNhanMoi, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(10);
                        var rMoi = new Rectangle(xTag, yTime, wMoi, this.Px(18));
                        using var pMoi = AppTheme.DuongBoGoc(rMoi, this.Px(4));
                        using (var bMoi = new SolidBrush(Color.FromArgb(254, 226, 226)))
                            g.FillPath(bMoi, pMoi);
                        TextRenderer.DrawText(g, "Mới", FontNhanMoi, rMoi, Color.FromArgb(185, 28, 28),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }
                }

                if (i < _ds.Count - 1)
                {
                    using var penSep = new Pen(Color.FromArgb(196, 212, 230), 1.2f);
                    g.DrawLine(penSep, this.Px(12), y + _hItem - 1, wRow - this.Px(12), y + _hItem - 1);
                }

                y += _hItem;
            }
        }
    }

    /// <summary>
    /// Menu tai khoan truot xuong: nhom rieng cac muc quan ly ca nhan cua User + 1 nut Dang xuat mau do sang duy nhat.
    /// </summary>
    internal sealed class BangTaiKhoanTruot : Panel
    {
        private readonly FlatButton _nutDangXuat = new();
        private readonly System.Windows.Forms.Timer _nhip = new() { Interval = 16 };
        private readonly Stopwatch _sw = new();
        private readonly string _hoTen;
        private readonly string _tenDangNhap;
        private readonly int _hHeader;
        private readonly int _padHeader;
        private readonly int _ySepMid;
        private readonly int _yLine;
        private readonly bool _hienNutDangXuat;
        private int _caoMucTieu;
        private int _tuCao;
        private int _denCao;
        private bool _dangMo;

        public bool DangMo => _dangMo;
        public event Action<string>? YeuCauTinhNangKhoa;
        public event Action? DangXuatClick;

        public BangTaiKhoanTruot(string hoTen, string? tenDangNhap, bool hienNutDangXuat = true, bool laQuanTri = false, bool laSystemAdmin = false)
        {
            _hoTen = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            _tenDangNhap = string.IsNullOrWhiteSpace(tenDangNhap) ? _hoTen : tenDangNhap.Trim();
            _hienNutDangXuat = hienNutDangXuat;

            BackColor = AppTheme.NenTrang;
            Visible = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            int w = this.Px(314);
            _padHeader = this.Px(14);
            _hHeader = this.Px(64);

            int y = _hHeader + this.Px(8);
            if (!laQuanTri)
            {
                y = ThemNhomMuc(w, y, "HỒ SƠ & SỔ CÁ NHÂN", new[]
                {
                    (LucideIconKind.User, "Hồ sơ sức khỏe cá nhân"),
                    (LucideIconKind.QrCode, "Thẻ QR y tế cá nhân"),
                    (LucideIconKind.Calendar, "Lịch nhắc tái khám"),
                    (LucideIconKind.Clock, "Lịch sử tra cứu & phiên đăng nhập")
                });

                _ySepMid = y + this.Px(4);
                y = _ySepMid + this.Px(6);
            }
            else
            {
                _ySepMid = 0;
            }

            var mucTaiKhoan = new List<(LucideIconKind, string)>();
            mucTaiKhoan.Add((LucideIconKind.Monitor, laQuanTri ? "Thiết bị & Phiên đăng nhập" : "Thiết bị đang đăng nhập"));
            mucTaiKhoan.Add((LucideIconKind.KeyRound, "Tự khóa & Mã PIN"));
            mucTaiKhoan.Add((LucideIconKind.Palette, "Giao diện & Âm thanh"));
            mucTaiKhoan.Add((LucideIconKind.ShieldCheck, "Bảo mật & Dữ liệu"));
            if (laSystemAdmin)
                mucTaiKhoan.Add((LucideIconKind.Lock, "Khóa màn hình quản trị ngay"));
            else if (laQuanTri)
                mucTaiKhoan.Add((LucideIconKind.MessageSquare, "Báo lỗi / Góp ý cho quản trị"));

            y = ThemNhomMuc(w, y, "TÀI KHOẢN & BẢO MẬT", mucTaiKhoan.ToArray());

            _yLine = y + this.Px(4);

            if (hienNutDangXuat)
            {
                _nutDangXuat.Text = "Đăng xuất";
                _nutDangXuat.Kieu = KieuNut.DoSang;
                _nutDangXuat.BanKinhBo = AppTheme.BoGoc;
                _nutDangXuat.LucideIcon = LucideIconKind.LogOut;
                _nutDangXuat.Font = AppTheme.ChuNut;
                _nutDangXuat.Bounds = new Rectangle(this.Px(12), _yLine + this.Px(9), w - this.Px(24), this.Px(38));
                _nutDangXuat.Click += (_, _) =>
                {
                    Dong(ngayLapTuc: true);
                    DangXuatClick?.Invoke();
                };
                Controls.Add(_nutDangXuat);
            }

            Width = w;
            _caoMucTieu = hienNutDangXuat ? _nutDangXuat.Bottom + this.Px(12) : y + this.Px(10);

            _nhip.Tick += (_, _) =>
            {
                if (IsDisposed) { _nhip.Stop(); return; }
                float t = AppTheme.GiamChuyenDong ? 1f : Math.Clamp(_sw.ElapsedMilliseconds / 150f, 0f, 1f);
                float k = AppTheme.EaseOutCubic(t);
                Height = _tuCao + (int)MathF.Round((_denCao - _tuCao) * k);
                if (t >= 1f)
                {
                    Height = _denCao;
                    _nhip.Stop();
                    if (!_dangMo) Visible = false;
                }
            };
        }

        private int ThemNhomMuc(int w, int y, string tieuDeNhom, (LucideIconKind Ic, string Ten)[] muc)
        {
            var lblNhom = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = tieuDeNhom,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = AppTheme.NenTrang,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(this.Px(14), y, w - this.Px(28), this.Px(20))
            };
            Controls.Add(lblNhom);
            y += this.Px(22);

            int hRow = this.Px(35);
            for (int i = 0; i < muc.Length; i++)
            {
                var item = muc[i];
                var row = new MucMenuKhoa(item.Ic, item.Ten)
                {
                    Bounds = new Rectangle(this.Px(8), y, w - this.Px(16), hRow)
                };
                row.Click += (_, _) =>
                {
                    Dong(ngayLapTuc: true);
                    YeuCauTinhNangKhoa?.Invoke(item.Ten);
                };
                Controls.Add(row);
                y += hRow + this.Px(2);
            }
            return y;
        }

        internal static string LayChuDau(string hoTen)
        {
            var parts = hoTen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "U";
            if (parts.Length == 1) return char.ToUpperInvariant(parts[0][0]).ToString();
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _nhip.Stop();
                _nhip.Dispose();
                Region?.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            BoGocHelper.CapNhatRegionBoGoc(this, this.Px(AppTheme.BoGoc));
        }

        public void Mo(Point viTri)
        {
            Location = viTri;
            _dangMo = true;
            Visible = true;
            BringToFront();
            _tuCao = 0;
            _denCao = _caoMucTieu;
            Height = 0;
            _sw.Restart();
            _nhip.Start();
        }

        public void MoNgayChoCapture(Point viTri)
        {
            _nhip.Stop();
            Location = viTri;
            _dangMo = true;
            Height = _caoMucTieu;
            Visible = true;
            BringToFront();
        }

        public void Dong(bool ngayLapTuc = false)
        {
            _dangMo = false;
            if (ngayLapTuc || !Visible)
            {
                _nhip.Stop();
                Height = 0;
                Visible = false;
                return;
            }
            _tuCao = Height;
            _denCao = 0;
            _sw.Restart();
            _nhip.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);
            if (Width < 12 || Height < 12) return;

            var rectVien = new RectangleF(1.0f, 1.0f, Width - 2.5f, Math.Max(2f, Height - 2.5f));
            using var pathVien = AppTheme.DuongBoGoc(rectVien, this.Px(AppTheme.BoGoc));

            GraphicsState st = g.Save();
            g.SetClip(pathVien, CombineMode.Intersect);

            using (var bHead = new SolidBrush(Color.FromArgb(247, 250, 255)))
                g.FillRectangle(bHead, 0, 0, Width, _hHeader);

            using (var penHead = new Pen(Color.FromArgb(210, 222, 236), 1.15f))
            {
                g.DrawLine(penHead, 1, _hHeader, Width - 1, _hHeader);
                if (_ySepMid > 0)
                    g.DrawLine(penHead, this.Px(12), _ySepMid, Width - this.Px(12), _ySepMid);
                if (_hienNutDangXuat)
                    g.DrawLine(penHead, this.Px(12), _yLine, Width - this.Px(12), _yLine);
            }

            int dAv = this.Px(36);
            var rAv = new Rectangle(_padHeader, (_hHeader - dAv) / 2, dAv, dAv);
            using (var bAv = new SolidBrush(AppTheme.Chinh))
                g.FillEllipse(bAv, rAv);
            TextRenderer.DrawText(g, LayChuDau(_hoTen), AppTheme.ChuDam, rAv, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int xInfo = rAv.Right + this.Px(12);
            int wInfo = Math.Max(40, Width - xInfo - _padHeader);
            TextRenderer.DrawText(g, _hoTen, AppTheme.ChuDam,
                new Rectangle(xInfo, this.Px(11), wInfo, this.Px(22)),
                AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, $"@{_tenDangNhap}", AppTheme.ChuNho,
                new Rectangle(xInfo, this.Px(33), wInfo, this.Px(20)),
                AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            g.Restore(st);

            // Ve vien bo goc sau cung de khong bao gio bi khuyet 2 goc tren
            using var vien = new Pen(Color.FromArgb(123, 149, 180), 1.6f);
            g.DrawPath(vien, pathVien);
        }

        private sealed class MucMenuKhoa : Control
        {
            private readonly LucideIconKind _icon;
            private bool _hover;

            public MucMenuKhoa(LucideIconKind icon, string text)
            {
                _icon = icon;
                Text = text;
                Font = AppTheme.ChuThuong;
                ForeColor = AppTheme.Chu;
                BackColor = AppTheme.NenTrang;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                if (_hover)
                {
                    using var p = AppTheme.DuongBoGoc(new RectangleF(1f, 1f, Width - 2f, Height - 2f), this.Px(AppTheme.BoGoc));
                    using (var b = new SolidBrush(AppTheme.ChipXanh))
                        g.FillPath(b, p);
                    using (var penHover = new Pen(AppTheme.VienO, 1f))
                        g.DrawPath(penHover, p);
                }

                int szIc = this.Px(15);
                LucideIcons.Draw(g, _icon, new RectangleF(this.Px(10), (Height - szIc) / 2f, szIc, szIc),
                    _hover ? AppTheme.Chinh : AppTheme.ChuPhu, 1.85f);

                int szMui = this.Px(13);
                int xMui = Width - this.Px(10) - szMui;
                LucideIcons.Draw(g, LucideIconKind.ChevronRight, new RectangleF(xMui, (Height - szMui) / 2f, szMui, szMui),
                    _hover ? AppTheme.Chinh : Color.FromArgb(148, 163, 184), 1.8f);

                int xText = this.Px(33);
                TextRenderer.DrawText(g, Text, Font,
                    new Rectangle(xText, 0, Math.Max(20, xMui - xText - this.Px(6)), Height),
                    _hover ? AppTheme.Chinh : ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }
}
