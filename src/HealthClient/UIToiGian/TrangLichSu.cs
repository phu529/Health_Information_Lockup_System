using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 5: Lich su tra cuu (5a) va Lich su phien dang nhap (5b).
    /// Noi truc tiep GET_HISTORY / CLEAR_HISTORY va LIST_SESSIONS qua TCP;
    /// hien thi sach se theo kieu the mo lai gan day.
    /// </summary>
    internal sealed class TrangLichSu : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly NutChuyenCheDo _btnTabTraCuu = new("Lịch sử tra cứu");
        private readonly NutChuyenCheDo _btnTabPhien = new("Lịch sử phiên đăng nhập");
        private readonly OChonBoGoc _cboMocThoiGian = new();
        private readonly OChonNgayBoGoc _dtTuNgay = new();
        private readonly Label _lblDenNgay = new();
        private readonly OChonNgayBoGoc _dtDenNgay = new();
        private readonly OChonTimKiem _oTim = new();
        private readonly FlatButton _btnLamMoi = new();
        private readonly FlatButton _btnXoaTatCa = new();
        private readonly Label _lblTrangThai = new();
        private readonly TheBoGocPanel _cardDanhSach = new();

        private int _tabHienTai;
        private bool _dangTai;
        private bool _dangBoTri;
        private List<MucLichSuTraCuuHienThi> _dsTraCuu = new();
        private List<LichSuPhienItem> _dsPhien = new();

        private sealed record MucLichSuTraCuuHienThi(
            DateTime ThoiGian,
            string TuKhoa,
            string Loai,
            string MoTaPhu);

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;

        public TrangLichSu(FrmVo shell, int tabMacDinh = 0)
        {
            _shell = shell;
            bool laQuanTri = _shell.CoQuyenQuanTri;
            _tabHienTai = laQuanTri ? 1 : Math.Clamp(tabMacDinh, 0, 1);

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.LichSu);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();

            _vungNoiDung.Controls.Add(_cuon);
            Controls.Add(_khung);

            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();
            _cuon.CanBoTriLai += () => { if (!IsDisposed) BoTri(); };

            NapDuLieuBanDau();
            BoTri();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonTabChoCapture(int tab)
        {
            ChonTab(tab);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
                _ = TaiDuLieuTuServerAsync();
        }

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;

            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);

            bool laQuanTri = _shell.CoQuyenQuanTri;
            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = laQuanTri ? "Lịch sử phiên đăng nhập" : "Lịch sử cá nhân";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Text = laQuanTri
                ? "Theo dõi các phiên đăng nhập và thiết bị của tài khoản quản trị."
                : "Mỗi tài khoản chỉ xem và quản lý lịch sử tra cứu cùng các phiên đăng nhập của chính mình.";
            _lblMoTa.Font = AppTheme.ChuPhuRo;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;

            _btnTabTraCuu.Visible = !laQuanTri;
            _btnTabTraCuu.DangChon = _tabHienTai == 0;
            _btnTabTraCuu.Click += (_, _) => ChonTab(0);

            _btnTabPhien.Visible = !laQuanTri;
            _btnTabPhien.DangChon = _tabHienTai == 1;
            _btnTabPhien.Click += (_, _) => ChonTab(1);

            _oTim.PlaceholderText = laQuanTri
                ? "Lọc theo tên máy, địa chỉ IP hoặc trạng thái..."
                : "Lọc theo từ khóa, bệnh hoặc tên máy...";
            _oTim.BanKinhBo = 8;
            _oTim.TextChanged += (_, _) => DungDanhSachHienThi();

            _cboMocThoiGian.DatDanhSach(new[]
            {
                "Tất cả thời gian",
                "Hôm nay",
                "Hôm qua",
                "7 ngày qua",
                "30 ngày qua",
                "Tùy chọn khoảng ngày"
            }, 0);
            _cboMocThoiGian.SelectedIndexChanged += (_, _) =>
            {
                DungDanhSachHienThi();
                BoTri();
            };

            _dtTuNgay.Value = DateTime.Today.AddDays(-6);
            _dtDenNgay.Value = DateTime.Today;
            _dtTuNgay.Font = AppTheme.ChuNhap;
            _dtDenNgay.Font = AppTheme.ChuNhap;
            _dtTuNgay.ValueChanged += (_, _) => DungDanhSachHienThi();
            _dtDenNgay.ValueChanged += (_, _) => DungDanhSachHienThi();

            _lblDenNgay.AutoSize = false;
            _lblDenNgay.UseMnemonic = false;
            _lblDenNgay.Text = "→";
            _lblDenNgay.Font = AppTheme.ChuDam;
            _lblDenNgay.ForeColor = AppTheme.ChuPhu;
            _lblDenNgay.BackColor = AppTheme.Nen;
            _lblDenNgay.TextAlign = ContentAlignment.MiddleCenter;

            _btnLamMoi.Text = "Làm mới";
            _btnLamMoi.Kieu = KieuNut.Vien;
            _btnLamMoi.BanKinhBo = 8;
            _btnLamMoi.Font = AppTheme.ChuNhoDam;
            _btnLamMoi.Click += async (_, _) => await TaiDuLieuTuServerAsync();

            _btnXoaTatCa.Text = "Xóa lịch sử tra cứu";
            _btnXoaTatCa.Kieu = KieuNut.DoSang;
            _btnXoaTatCa.BanKinhBo = 8;
            _btnXoaTatCa.LucideIcon = LucideIconKind.Trash2;
            _btnXoaTatCa.Font = AppTheme.ChuNhoDam;
            _btnXoaTatCa.Click += async (_, _) => await XoaTatCaTraCuuAsync();

            _lblTrangThai.AutoSize = false;
            _lblTrangThai.UseMnemonic = false;
            _lblTrangThai.Font = AppTheme.ChuNho;
            _lblTrangThai.ForeColor = AppTheme.ChuPhu;

            _cardDanhSach.BackColor = AppTheme.NenTrang;
            _cardDanhSach.BanKinh = 12;

            _noiDungCuon.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa, _btnTabTraCuu, _btnTabPhien,
                _cboMocThoiGian, _dtTuNgay, _lblDenNgay, _dtDenNgay,
                _oTim, _btnLamMoi, _btnXoaTatCa, _lblTrangThai, _cardDanhSach
            });
        }

        private void ChonTab(int tab)
        {
            _tabHienTai = _shell.CoQuyenQuanTri ? 1 : Math.Clamp(tab, 0, 1);
            _btnTabTraCuu.DangChon = _tabHienTai == 0;
            _btnTabPhien.DangChon = _tabHienTai == 1;
            _btnXoaTatCa.Visible = !_shell.CoQuyenQuanTri && _tabHienTai == 0;
            DungDanhSachHienThi();
        }

        private void NapDuLieuBanDau()
        {
            var cucBo = _shell.TraCuuService.LayLichSuCucBo()
                .Select(x => new MucLichSuTraCuuHienThi(x.ThoiGian, x.TuKhoa, x.Loai, x.MoTaPhu))
                .ToList();

            if (ThanhThongBaoHeThong.CheDoDuLieuMauDemo || _shell.CheDoCapture || !TcpClientHelper.Shared.DangNoi)
            {
                _dsTraCuu = new List<MucLichSuTraCuuHienThi>(cucBo);
                if (!TcpClientHelper.Shared.DangNoi && (ThanhThongBaoHeThong.CheDoDuLieuMauDemo || _shell.CheDoCapture))
                {
                    _dsTraCuu.AddRange(new MucLichSuTraCuuHienThi[]
                    {
                        new(DateTime.Now.AddMinutes(-35), "Cảm cúm", "Bệnh", "Gợi ý tham khảo hô hấp trên · 3 kết quả"),
                        new(DateTime.Now.AddHours(-3), "Paracetamol", "Thuốc", "Hoạt chất Acetaminophen · Thuốc hạ sốt"),
                        new(DateTime.Now.AddDays(-1).AddHours(-2), "Ho, Sốt, Đau họng", "Triệu chứng", "Nhóm Hô hấp · 4 bệnh gợi ý tham khảo")
                    });
                    _dsPhien = new List<LichSuPhienItem>
                    {
                        new("s-now", DateTime.Now.AddMinutes(-45), Environment.MachineName, SessionClientService.ChuanHoaOs(Environment.OSVersion.ToString()), "192.168.1.20", "Đang hoạt động", true),
                        new("s-old1", DateTime.Now.AddDays(-1).AddHours(-1), "PC-TRAM-02", "Windows 10", "192.168.1.35", "Bị đăng xuất", false),
                        new("s-old2", DateTime.Now.AddDays(-2).AddHours(-3), "LAPTOP-PHU", "Windows 11", "192.168.1.41", "Đã thoát", false)
                    };
                }
                else
                {
                    _dsPhien = new List<LichSuPhienItem>
                    {
                        new("s-now", DateTime.Now, Environment.MachineName, SessionClientService.ChuanHoaOs(Environment.OSVersion.ToString()), "127.0.0.1", "Đang hoạt động", true)
                    };
                }
                _lblTrangThai.Text = TcpClientHelper.Shared.DangNoi
                    ? "Đang đồng bộ từ máy chủ..."
                    : $"Hiển thị {_dsTraCuu.Count} mục lịch sử trên thiết bị (giờ địa phương).";
            }
            else
            {
                _dsTraCuu = cucBo;
                _lblTrangThai.Text = "Đang tải lịch sử từ máy chủ...";
            }

            _btnXoaTatCa.Visible = _tabHienTai == 0;
            DungDanhSachHienThi();
        }

        private async Task TaiDuLieuTuServerAsync()
        {
            if (_dangTai) return;
            _dangTai = true;
            _lblTrangThai.Text = "Đang tải dữ liệu mới nhất...";

            try
            {
                int toiDaThietBi = _shell.CoQuyenQuanTri ? 2 : 5;
                if (_shell.CheDoCapture || !TcpClientHelper.Shared.DangNoi)
                {
                    _dsPhien = await _shell.SessionService.LayLichSuPhienAsync(_shell.CheDoCapture, toiDaThietBi);
                    _lblTrangThai.Text = "Đã cập nhật danh sách cục bộ (giờ địa phương).";
                    DungDanhSachHienThi();
                    return;
                }

                if (_shell.CoQuyenQuanTri)
                {
                    _dsPhien = await _shell.SessionService.LayLichSuPhienAsync(_shell.CheDoCapture, toiDaThietBi);
                    if (IsDisposed) return;
                    _lblTrangThai.Text = $"Hiển thị {_dsPhien.Count} phiên đăng nhập gần đây (giờ địa phương).";
                    return;
                }

                var lsTask = _shell.ProfileHistoryService.LayLichSuAsync(50);
                var phienTask = _shell.SessionService.LayLichSuPhienAsync(_shell.CheDoCapture, toiDaThietBi);
                await Task.WhenAll(lsTask, phienTask);

                if (IsDisposed) return;

                var kqLs = await lsTask;
                _dsPhien = await phienTask;

                if (kqLs.ThanhCong && kqLs.DuLieu != null)
                {
                    var tuServer = kqLs.DuLieu.Select(item =>
                    {
                        DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(item.ThoiGianTim);
                        string loai = XacDinhLoaiTraCuu(item.TuKhoa, item.TenBenh);
                        string moTa = item.DiseaseId.HasValue && !string.IsNullOrWhiteSpace(item.TenBenh)
                            ? $"Bệnh xem gần nhất: {item.TenBenh} · {item.SoKetQua} kết quả"
                            : $"{item.SoKetQua} kết quả gợi ý tham khảo";
                        return new MucLichSuTraCuuHienThi(local, item.TuKhoa, loai, moTa);
                    }).ToList();

                    // Giu cac muc cuc bo moi ghi trong 30 giay neu server chua kip dong bo hoac dang bo sung
                    var merged = new List<MucLichSuTraCuuHienThi>(tuServer);
                    foreach (var loc in _shell.TraCuuService.LayLichSuCucBo())
                    {
                        bool daCo = tuServer.Any(s =>
                            string.Equals(s.TuKhoa, loc.TuKhoa, StringComparison.OrdinalIgnoreCase) &&
                            Math.Abs((s.ThoiGian - loc.ThoiGian).TotalMinutes) < 2);
                        if (!daCo)
                            merged.Add(new MucLichSuTraCuuHienThi(loc.ThoiGian, loc.TuKhoa, loc.Loai, loc.MoTaPhu));
                    }

                    _dsTraCuu = merged.OrderByDescending(x => x.ThoiGian).ToList();
                    _lblTrangThai.Text = $"Đã đồng bộ {_dsTraCuu.Count} lượt tra cứu và {_dsPhien.Count} phiên đăng nhập từ máy chủ (giờ địa phương).";
                }
                else
                {
                    _lblTrangThai.Text = "Hiển thị dữ liệu gần nhất trên thiết bị (giờ địa phương).";
                }
            }
            catch
            {
                if (!IsDisposed)
                    _lblTrangThai.Text = "Không tải được lịch sử từ máy chủ.";
            }
            finally
            {
                _dangTai = false;
                if (!IsDisposed) DungDanhSachHienThi();
            }
        }

        private async Task XoaTatCaTraCuuAsync()
        {
            if (!HopThoaiThongBao.HoiXacNhan(
                FindForm(),
                "Xác nhận xóa lịch sử tra cứu",
                "Bạn có chắc chắn muốn xóa toàn bộ lịch sử tra cứu trên tài khoản này không? Thao tác không thể hoàn tác.",
                "Xóa tất cả",
                "Hủy",
                LucideIconKind.Trash2,
                AppTheme.Loi,
                Color.FromArgb(254, 226, 226),
                KieuNut.DoSang))
            {
                return;
            }

            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var kq = await _shell.ProfileHistoryService.XoaTatCaLichSuAsync();
                if (IsDisposed) return;
                if (!kq.ThanhCong)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể xóa lịch sử", kq.ThongBao);
                    return;
                }
            }

            _shell.TraCuuService.XoaLichSuCucBo();
            _dsTraCuu.Clear();
            _lblTrangThai.Text = "Đã xóa toàn bộ lịch sử tra cứu.";
            DungDanhSachHienThi();
        }

        private static string XacDinhLoaiTraCuu(string tuKhoa, string? tenBenh)
        {
            string s = tuKhoa.Trim();
            if (s.StartsWith("[Khảo sát nhanh]", StringComparison.OrdinalIgnoreCase))
                return "Khảo sát nhanh";
            if (s.StartsWith("Lọc:", StringComparison.OrdinalIgnoreCase))
                return "Bộ lọc";
            if (s.Contains(',', StringComparison.Ordinal))
                return "Triệu chứng";
            if (!string.IsNullOrWhiteSpace(tenBenh) &&
                s.Equals(tenBenh.Trim(), StringComparison.OrdinalIgnoreCase))
                return "Bệnh";
            if (s.Contains("paracetamol", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("ibuprofen", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("omeprazol", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("augmentin", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("aspirin", StringComparison.OrdinalIgnoreCase))
                return "Thuốc";
            return string.IsNullOrWhiteSpace(tenBenh) ? "Triệu chứng" : "Bệnh";
        }

        private void MoLaiTuLichSu(MucLichSuTraCuuHienThi item)
        {
            string kw = item.TuKhoa.Trim();
            if (kw.StartsWith("[Khảo sát nhanh]", StringComparison.OrdinalIgnoreCase))
            {
                string body = kw["[Khảo sát nhanh]".Length..].Trim();
                int colon = body.IndexOf(':');
                if (colon >= 0)
                {
                    string groupPart = body[..colon].Replace("Nhóm", "", StringComparison.OrdinalIgnoreCase).Trim();
                    string symptomsPart = body[(colon + 1)..].Trim();
                    string? maNhom = _shell.TraCuuService.TimNhomTheoTenHoacMa(groupPart)?.Ma;
                    _shell.MoTrangTraCuu(symptomsPart == "Phiếu 6 phần A–F" ? null : symptomsPart, maNhom);
                    return;
                }
                _shell.MoTrangTraCuu(body);
                return;
            }
            if (kw.StartsWith("Lọc:", StringComparison.OrdinalIgnoreCase))
            {
                string body = kw["Lọc:".Length..].Trim();
                foreach (var part in body.Split('·', StringSplitOptions.TrimEntries))
                {
                    string cleanGroup = part.Replace("Nhóm", "", StringComparison.OrdinalIgnoreCase).Trim();
                    var nhom = _shell.TraCuuService.TimNhomTheoTenHoacMa(cleanGroup);
                    if (nhom != null)
                    {
                        _shell.MoTrangTraCuu(null, nhom.Ma);
                        return;
                    }
                }
                _shell.MoTrangTraCuu();
                return;
            }
            _shell.MoTrangTraCuu(kw);
        }

        private void DungDanhSachHienThi()
        {
            _cardDanhSach.SuspendLayout();
            try
            {
                foreach (Control old in _cardDanhSach.Controls) old.Dispose();
                _cardDanhSach.Controls.Clear();

                string filter = _oTim.Text.Trim();
                (DateTime? tuNgay, DateTime? denNgay) = LayKhoangThoiGianLoc();
                if (_tabHienTai == 0)
                {
                    var ds = _dsTraCuu.Where(x =>
                        (!tuNgay.HasValue || x.ThoiGian >= tuNgay.Value) &&
                        (!denNgay.HasValue || x.ThoiGian <= denNgay.Value) &&
                        (string.IsNullOrWhiteSpace(filter) ||
                         x.TuKhoa.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                         x.Loai.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                         x.MoTaPhu.Contains(filter, StringComparison.OrdinalIgnoreCase))).ToList();

                    if (ds.Count == 0)
                    {
                        _cardDanhSach.Controls.Add(TaoTrangThaiTrong(
                            "Chưa có lịch sử tra cứu phù hợp",
                            "Khi bạn tra cứu bệnh lý, triệu chứng, bộ lọc hoặc hoàn tất Khảo sát nhanh, các mục gần đây sẽ xuất hiện tại đây để mở lại nhanh."));
                    }
                    else
                    {
                        _cardDanhSach.Controls.Add(TaoHeaderBang(new[] { "Thời gian", "Nội dung tra cứu", "Loại", "Thao tác" }));
                        for (int i = 0; i < ds.Count; i++)
                        {
                            var item = ds[i];
                            var row = new DongLichSuTraCuu(item, i == ds.Count - 1, () => MoLaiTuLichSu(item));
                            _cardDanhSach.Controls.Add(row);
                        }
                    }
                }
                else
                {
                    var ds = _dsPhien.Where(x =>
                        (!tuNgay.HasValue || UserProfileHistoryService.ChuanHoaGioDiaPhuong(x.ThoiGianDangNhap) >= tuNgay.Value) &&
                        (!denNgay.HasValue || UserProfileHistoryService.ChuanHoaGioDiaPhuong(x.ThoiGianDangNhap) <= denNgay.Value) &&
                        (string.IsNullOrWhiteSpace(filter) ||
                         x.TenMay.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                         x.DiaChiIP.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                         x.TrangThai.Contains(filter, StringComparison.OrdinalIgnoreCase))).ToList();

                    if (ds.Count == 0)
                    {
                        _cardDanhSach.Controls.Add(TaoTrangThaiTrong(
                            "Không tìm thấy phiên đăng nhập nào",
                            "Danh sách các phiên đăng nhập của tài khoản sẽ được ghi nhận tại đây."));
                    }
                    else
                    {
                        _cardDanhSach.Controls.Add(TaoHeaderBang(new[] { "Thời gian đăng nhập", "Tên máy & Hệ điều hành", "Địa chỉ IP", "Trạng thái" }));
                        for (int i = 0; i < ds.Count; i++)
                        {
                            var item = ds[i];
                            var row = new DongLichSuPhien(item, i == ds.Count - 1);
                            _cardDanhSach.Controls.Add(row);
                        }
                    }
                }
            }
            finally
            {
                _cardDanhSach.ResumeLayout(false);
            }

            BoTri();
        }

        private Panel TaoHeaderBang(string[] cols)
        {
            var p = new Panel
            {
                BackColor = AppTheme.Nen,
                Tag = "HEADER"
            };
            p.Paint += (_, e) =>
            {
                using var pen = new Pen(AppTheme.Vien, 1f);
                e.Graphics.DrawLine(pen, 0, p.Height - 1, p.Width, p.Height - 1);

                int w = p.Width;
                int x1 = this.Px(16);
                int w1 = this.Px(168);
                int x2 = x1 + w1 + this.Px(12);
                int w4 = this.Px(134);
                int w3 = this.Px(128);
                int x4 = w - this.Px(16) - w4;
                int x3 = x4 - this.Px(12) - w3;
                int w2 = Math.Max(120, x3 - x2 - this.Px(12));

                var rects = new[]
                {
                    new Rectangle(x1, 0, w1, p.Height),
                    new Rectangle(x2, 0, w2, p.Height),
                    new Rectangle(x3, 0, w3, p.Height),
                    new Rectangle(x4, 0, w4, p.Height)
                };
                for (int i = 0; i < Math.Min(cols.Length, rects.Length); i++)
                {
                    var flags = (i == 3 ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left) |
                                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                    TextRenderer.DrawText(e.Graphics, cols[i], AppTheme.ChuNhoDam, rects[i], AppTheme.ChuPhu, flags);
                }
            };
            return p;
        }

        private Control TaoTrangThaiTrong(string tieuDe, string moTa)
        {
            var panel = new Panel { BackColor = AppTheme.NenTrang, Tag = "EMPTY" };
            panel.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int dIc = this.Px(46);
                float cx = panel.Width / 2f;
                float cy = this.Px(44);
                using (var b = new SolidBrush(AppTheme.ChipXanh))
                    g.FillEllipse(b, cx - dIc / 2f, cy - dIc / 2f, dIc, dIc);
                int szIc = this.Px(22);
                LucideIcons.Draw(g, LucideIconKind.Clock,
                    new RectangleF(cx - szIc / 2f, cy - szIc / 2f, szIc, szIc), AppTheme.Chinh, 2.0f);

                TextRenderer.DrawText(g, tieuDe, AppTheme.ChuMuc,
                    new Rectangle(this.Px(24), this.Px(78), Math.Max(100, panel.Width - this.Px(48)), this.Px(28)),
                    AppTheme.TieuDeMau, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, moTa, AppTheme.ChuThuong,
                    new Rectangle(this.Px(40), this.Px(110), Math.Max(120, panel.Width - this.Px(80)), this.Px(46)),
                    AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            };
            return panel;
        }

        private (DateTime? Tu, DateTime? Den) LayKhoangThoiGianLoc()
        {
            switch (_cboMocThoiGian.SelectedIndex)
            {
                case 1:
                    return (DateTime.Today, DateTime.Today.AddDays(1).AddTicks(-1));
                case 2:
                    return (DateTime.Today.AddDays(-1), DateTime.Today.AddTicks(-1));
                case 3:
                    return (DateTime.Today.AddDays(-6), DateTime.Today.AddDays(1).AddTicks(-1));
                case 4:
                    return (DateTime.Today.AddDays(-29), DateTime.Today.AddDays(1).AddTicks(-1));
                case 5:
                    DateTime d1 = _dtTuNgay.Value.Date;
                    DateTime d2 = _dtDenNgay.Value.Date;
                    if (d1 > d2) (d1, d2) = (d2, d1);
                    return (d1, d2.AddDays(1).AddTicks(-1));
                default:
                    return (null, null);
            }
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wAvail = Math.Max(this.Px(600), _cuon.ClientSize.Width);
                int padX = this.Px(22);
                int wNoiDung = Math.Clamp(wAvail - padX * 2, this.Px(560), this.Px(1040));
                int xNoiDung = Math.Max(padX, (wAvail - wNoiDung) / 2);

                int y = this.Px(14);
                _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung, this.Px(34));
                y = _lblTieuDe.Bottom + this.Px(2);

                _lblMoTa.Bounds = new Rectangle(0, y, wNoiDung, this.Px(22));
                y = _lblMoTa.Bottom + this.Px(14);

                int hBtn = this.Px(38);
                int wLamMoi = this.Px(96);
                int wMoc = this.Px(204);
                bool tuyChon = _cboMocThoiGian.SelectedIndex == 5;
                _dtTuNgay.Visible = _lblDenNgay.Visible = _dtDenNgay.Visible = tuyChon;

                if (_shell.CoQuyenQuanTri)
                {
                    _cboMocThoiGian.Bounds = new Rectangle(0, y, wMoc, this.Px(40));
                    _btnLamMoi.Bounds = new Rectangle(wNoiDung - wLamMoi, y, wLamMoi, hBtn);
                    _oTim.Bounds = new Rectangle(_cboMocThoiGian.Right + this.Px(8), y, Math.Max(140, _btnLamMoi.Left - _cboMocThoiGian.Right - this.Px(16)), this.Px(40));
                    y = Math.Max(_btnLamMoi.Bottom, _oTim.Bottom) + this.Px(8);
                }
                else
                {
                    int wTab1 = this.Px(164);
                    int wTab2 = this.Px(214);
                    _btnTabTraCuu.Bounds = new Rectangle(0, y, wTab1, hBtn);
                    _btnTabPhien.Bounds = new Rectangle(_btnTabTraCuu.Right + this.Px(8), y, wTab2, hBtn);

                    int xPhai = wNoiDung;
                    if (_btnXoaTatCa.Visible)
                    {
                        int wXoa = this.Px(172);
                        _btnXoaTatCa.Bounds = new Rectangle(xPhai - wXoa, y, wXoa, hBtn);
                        xPhai = _btnXoaTatCa.Left - this.Px(8);
                    }

                    _btnLamMoi.Bounds = new Rectangle(xPhai - wLamMoi, y, wLamMoi, hBtn);
                    y = _btnTabTraCuu.Bottom + this.Px(12);

                    _cboMocThoiGian.Bounds = new Rectangle(0, y, wMoc, this.Px(40));
                    _oTim.Bounds = new Rectangle(_cboMocThoiGian.Right + this.Px(8), y, Math.Max(140, wNoiDung - _cboMocThoiGian.Right - this.Px(8)), this.Px(40));
                    y = _cboMocThoiGian.Bottom + this.Px(8);
                }

                if (tuyChon)
                {
                    int wDt = this.Px(162);
                    int hDt = this.Px(38);
                    _dtTuNgay.Bounds = new Rectangle(0, y, wDt, hDt);
                    _lblDenNgay.Bounds = new Rectangle(_dtTuNgay.Right + this.Px(6), y, this.Px(28), hDt);
                    _dtDenNgay.Bounds = new Rectangle(_lblDenNgay.Right + this.Px(6), y, wDt, hDt);
                    y = _dtTuNgay.Bottom + this.Px(8);
                }

                _lblTrangThai.TextAlign = ContentAlignment.TopLeft;
                _lblTrangThai.Bounds = new Rectangle(0, y, wNoiDung, this.Px(34));
                y = _lblTrangThai.Bottom + this.Px(8);

                int yCard = 0;
                foreach (Control c in _cardDanhSach.Controls)
                {
                    string tag = c.Tag as string ?? string.Empty;
                    if (tag == "HEADER")
                    {
                        c.Bounds = new Rectangle(1, 1, wNoiDung - 2, this.Px(42));
                        yCard = c.Bottom;
                    }
                    else if (tag == "EMPTY")
                    {
                        c.Bounds = new Rectangle(1, 1, wNoiDung - 2, this.Px(180));
                        yCard = c.Bottom + 2;
                    }
                    else
                    {
                        int hRow = this.Px(68);
                        c.Bounds = new Rectangle(1, yCard, wNoiDung - 2, hRow);
                        yCard = c.Bottom;
                    }
                }

                int hCard = Math.Max(this.Px(180), yCard + this.Px(4));
                _cardDanhSach.Bounds = new Rectangle(0, y, wNoiDung, hCard);

                int hTong = _cardDanhSach.Bottom + this.Px(26);
                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private sealed class NutChuyenCheDo : Control
        {
            private bool _hover;
            private bool _dangChon;

            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
            public bool DangChon
            {
                get => _dangChon;
                set { _dangChon = value; Invalidate(); }
            }

            public NutChuyenCheDo(string text)
            {
                Text = text;
                Cursor = Cursors.Hand;
                BackColor = AppTheme.Nen;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.Nen);

                Color nen = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.NenHover : AppTheme.NenTrang);
                Color vien = _dangChon ? AppTheme.Chinh : (_hover ? AppTheme.Chinh : AppTheme.VienO);
                Color chu = _dangChon ? Color.White : AppTheme.Chu;

                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using var p = AppTheme.DuongBoGoc(rect, this.Px(8));
                using (var b = new SolidBrush(nen)) g.FillPath(b, p);
                using (var pen = new Pen(vien, 1.3f)) g.DrawPath(pen, p);

                TextRenderer.DrawText(g, Text, _dangChon ? AppTheme.ChuDam : AppTheme.ChuNut,
                    ClientRectangle, chu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class DongLichSuTraCuu : Panel, HealthClient.UI.INenChoCon
        {
            private readonly MucLichSuTraCuuHienThi _item;
            private readonly bool _laCuoi;
            private readonly FlatButton _btnTraLai = new();
            private bool _hover;

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(_hover ? AppTheme.Nen : AppTheme.NenTrang);

            public DongLichSuTraCuu(MucLichSuTraCuuHienThi item, bool laCuoi, Action onTraLai)
            {
                _item = item;
                _laCuoi = laCuoi;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnTraLai.Text = "Tra lại";
                _btnTraLai.Kieu = KieuNut.Vien;
                _btnTraLai.BanKinhBo = 6;
                _btnTraLai.Font = AppTheme.ChuNhoDam;
                _btnTraLai.Click += (_, _) => onTraLai();
                Controls.Add(_btnTraLai);

                MouseEnter += (_, _) => { _hover = true; Invalidate(); _btnTraLai.Invalidate(); };
                MouseLeave += (_, _) => { _hover = false; Invalidate(); _btnTraLai.Invalidate(); };
                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            private void BoTriNut()
            {
                int wBtn = this.Px(96);
                int hBtn = this.Px(32);
                _btnTraLai.Bounds = new Rectangle(
                    Width - this.Px(16) - this.Px(134) / 2 - wBtn / 2,
                    (Height - hBtn) / 2,
                    wBtn,
                    hBtn);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(_hover ? AppTheme.Nen : AppTheme.NenTrang);

                if (!_laCuoi)
                {
                    using var pen = new Pen(Color.FromArgb(238, 242, 247), 1f);
                    g.DrawLine(pen, this.Px(16), Height - 1, Width - this.Px(16), Height - 1);
                }

                int x1 = this.Px(16);
                int w1 = this.Px(168);
                int x2 = x1 + w1 + this.Px(12);
                int w4 = this.Px(134);
                int w3 = this.Px(128);
                int x4 = Width - this.Px(16) - w4;
                int x3 = x4 - this.Px(12) - w3;
                int w2 = Math.Max(120, x3 - x2 - this.Px(12));

                TextRenderer.DrawText(g, _item.ThoiGian.ToString("dd/MM/yyyy HH:mm"), AppTheme.ChuNho,
                    new Rectangle(x1, 0, w1, Height), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.TuKhoa, AppTheme.ChuDam,
                    new Rectangle(x2, this.Px(10), w2, this.Px(24)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.MoTaPhu, AppTheme.ChuNho,
                    new Rectangle(x2, this.Px(35), w2, this.Px(22)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                (Color bg, Color fg) = _item.Loai switch
                {
                    "Thuốc" => (AppTheme.ChipMint, AppTheme.PhuDam),
                    "Triệu chứng" => (Color.FromArgb(255, 247, 237), AppTheme.CamDam),
                    "Khảo sát nhanh" => (Color.FromArgb(209, 250, 229), Color.FromArgb(6, 95, 70)),
                    "Bộ lọc" => (Color.FromArgb(238, 242, 255), Color.FromArgb(67, 56, 202)),
                    _ => (AppTheme.ChipXanh, AppTheme.Chinh)
                };

                int wBadge = this.Px(122);
                int hBadge = this.Px(26);
                var rBadge = new RectangleF(x3, (Height - hBadge) / 2f, wBadge, hBadge);
                using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                using (var bB = new SolidBrush(bg)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, _item.Loai, AppTheme.ChuNhoDam,
                    Rectangle.Round(rBadge), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class DongLichSuPhien : Panel
        {
            private readonly LichSuPhienItem _item;
            private readonly bool _laCuoi;

            public DongLichSuPhien(LichSuPhienItem item, bool laCuoi)
            {
                _item = item;
                _laCuoi = laCuoi;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                if (!_laCuoi)
                {
                    using var pen = new Pen(Color.FromArgb(238, 242, 247), 1f);
                    g.DrawLine(pen, this.Px(16), Height - 1, Width - this.Px(16), Height - 1);
                }

                int x1 = this.Px(16);
                int w1 = this.Px(168);
                int x2 = x1 + w1 + this.Px(12);
                int w4 = this.Px(134);
                int w3 = this.Px(128);
                int x4 = Width - this.Px(16) - w4;
                int x3 = x4 - this.Px(12) - w3;
                int w2 = Math.Max(120, x3 - x2 - this.Px(12));

                TextRenderer.DrawText(g, _item.ThoiGianDangNhap.ToString("dd/MM/yyyy HH:mm"), AppTheme.ChuNho,
                    new Rectangle(x1, 0, w1, Height), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.TenMay, AppTheme.ChuDam,
                    new Rectangle(x2, this.Px(10), w2, this.Px(24)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.HeDieuHanh, AppTheme.ChuNho,
                    new Rectangle(x2, this.Px(35), w2, this.Px(22)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _item.DiaChiIP, AppTheme.ChuNho,
                    new Rectangle(x3, 0, w3, Height), AppTheme.Chu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                (Color bg, Color fg) = _item.TrangThai switch
                {
                    "Đang hoạt động" => (Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61)),
                    "Bị đăng xuất" => (Color.FromArgb(254, 226, 226), AppTheme.Loi),
                    _ => (AppTheme.NenHover, AppTheme.ChuPhu)
                };

                int wBadge = this.Px(120);
                int hBadge = this.Px(28);
                var rBadge = new RectangleF(x4 + (w4 - wBadge) / 2f, (Height - hBadge) / 2f, wBadge, hBadge);
                using var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6));
                using (var bB = new SolidBrush(bg)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, _item.TrangThai, AppTheme.ChuNhoDam,
                    Rectangle.Round(rBadge), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }
}
