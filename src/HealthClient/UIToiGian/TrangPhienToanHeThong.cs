using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;
using HealthShared;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 4: Quan ly phien dang nhap toan he thong (chi SystemAdmin).
    /// - Tab 0: Bo cuc 2 cot Master-Detail trang trong (Danh sach tai khoan | Chi tiet thiet bi & Lich su phien cua tai khoan).
    /// - Tab 1: Nhat ky thao tac (Audit Log) co bo loc theo moc thoi gian & tu khoa va xuat file (.csv / .txt).
    /// </summary>
    internal sealed class TrangPhienToanHeThong : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly Label _lblTieuDe = new();
        private readonly TabSwitch _tabs = new("Danh sách tài khoản & Phiên", "Nhật ký thao tác (Audit Log)");

        // Toolbar Tab 0
        private readonly OChonTimKiem _oTim = new();
        private readonly FlatButton _btnTim = new();
        private readonly FlatButton _btnLamMoi = new();
        private readonly FlatButton _btnCapTaiKhoanAdmin = new();

        // Cot trai Master: Danh sach tai khoan
        private readonly TheBoGocPanel _cardTaiKhoan = new();
        private readonly KhungCuonMuot _cuonTk = new();
        private readonly PanelMuot _noiDungTk = new();

        // Cot phai Detail: Chi tiet tai khoan + sub-tab Thiet bi hoat dong / Lich su phien (30) / Ho so khan cap
        private readonly TheBoGocPanel _cardChiTiet = new();
        private readonly Panel _pnlHeaderChiTiet = new();
        private readonly FlatButton _btnGanChuyenKhoa = new();
        private readonly FlatButton _btnDoiVaiTro = new();
        private readonly FlatButton _btnCuongBucTatCa = new();
        private readonly TabSwitch _subTabsPhien = new("Thiết bị hoạt động", "Lịch sử phiên (30)", "Liên hệ khẩn cấp");
        private readonly TabSwitch _subTabsPhienAdmin = new("Thiết bị hoạt động", "Lịch sử phiên (30)");
        private readonly KhungCuonMuot _cuonChiTiet = new();
        private readonly PanelMuot _pnlDsPhien = new();

        // Tab 1: Audit Log + Bo loc thoi gian + Xuat file
        private readonly OChonBoGoc _cboMocThoiGian = new();
        private readonly OChonNgayBoGoc _dtTuNgay = new();
        private readonly Label _lblDenNgay = new();
        private readonly OChonNgayBoGoc _dtDenNgay = new();
        private readonly OChonTimKiem _oTimAudit = new();
        private readonly FlatButton _btnXuatAudit = new();
        private readonly TheBoGocPanel _cardAudit = new();
        private readonly KhungCuonMuot _cuonAudit = new();
        private readonly PanelMuot _noiDungAudit = new();

        private List<TaiKhoanPhienAdminItem> _dsTaiKhoan = new();
        private readonly Dictionary<int, List<LichSuPhienItem>> _cacheLichSuUser = new();
        private readonly Dictionary<int, DateTime> _hanMoHoSoKhanCap = new();
        private readonly HashSet<int> _xacNhanKhanCapCucBo = new();
        private readonly System.Windows.Forms.Timer _timerTuCheKhanCap = new() { Interval = 1000 };
        private int _selectedUserId = 10;
        private int _tabHienTai;
        private int _subTabChiTiet;
        private int _trangAudit = 1;
        private int _tongAuditDaLoc;
        private const int SoDongAuditMoiTrang = 15;
        private bool _dangBoTri;

        private readonly ThanhPhanTrang _phanTrangAudit = new() { Visible = false };

        public IButtonControl? NutMacDinh => _tabHienTai == 0 ? _btnTim : null;
        public FormField? OBatDau => null;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_tabHienTai == 1 && FindForm()?.ActiveControl is not TextBoxBase && _phanTrangAudit.XuLyPhimDieuHuong(keyData))
                return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public TrangPhienToanHeThong(FrmVo shell, int tabMacDinh = 0, int subTabChiTietMacDinh = 0)
        {
            _shell = shell;
            _tabHienTai = Math.Clamp(tabMacDinh, 0, 1);
            _subTabChiTiet = Math.Clamp(subTabChiTietMacDinh, 0, 2);

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.PhienToanHeThong);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();
            Controls.Add(_khung);

            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuonTk.Resize += (_, _) => BoTriBangTaiKhoan();
            _cuonChiTiet.Resize += (_, _) => BoTriChiTietPhien();
            _cuonAudit.Resize += (_, _) => BoTriBangAudit();
            _timerTuCheKhanCap.Tick += (_, _) => CapNhatDemNguocHoSoKhanCap();

            _ = TaiDuLieuAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timerTuCheKhanCap.Stop();
                _timerTuCheKhanCap.Dispose();
                _hanMoHoSoKhanCap.Clear();
                _xacNhanKhanCapCucBo.Clear();
            }
            base.Dispose(disposing);
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonTabChoCapture(int tab)
        {
            _tabHienTai = Math.Clamp(tab, 0, 1);
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            BoTri();
        }

        private void TaoGiaoDien()
        {
            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Quản lý phiên đăng nhập toàn hệ thống";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _tabs.CanGiuaTheoChu = false;
            _tabs.VeDuongKeDay = true;
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            _tabs.DuocChon += idx =>
            {
                if (_tabHienTai == idx) return;
                _tabHienTai = idx;
                if (_tabHienTai != 0)
                    KhoaLaiHoSoKhanCap();
                _cuonTk.HuyCuonMuot();
                _cuonChiTiet.HuyCuonMuot();
                _cuonAudit.HuyCuonMuot();
                _cuonTk.AutoScrollPosition = Point.Empty;
                _cuonChiTiet.AutoScrollPosition = Point.Empty;
                _cuonAudit.AutoScrollPosition = Point.Empty;

                _vungNoiDung.SuspendLayout();
                try
                {
                    if (_tabHienTai == 1)
                    {
                        DungBangAudit();
                        BoTri();
                    }
                    else
                    {
                        BoTri();
                    }
                }
                finally
                {
                    _vungNoiDung.ResumeLayout(true);
                }
                if (_tabHienTai == 1)
                {
                    _cardAudit.Invalidate(true);
                    _ = NapAuditLogTuServerAsync();
                }
                else
                {
                    _cardTaiKhoan.Invalidate(true);
                    _cardChiTiet.Invalidate(true);
                }
            };

            _oTim.PlaceholderText = "Tìm theo tên tài khoản hoặc họ tên...";
            _oTim.BanKinhBo = 8;
            _oTim.TextChanged += (_, _) => DungBangTaiKhoan();

            _btnTim.Text = "Tìm kiếm";
            _btnTim.Kieu = KieuNut.Chinh;
            _btnTim.BanKinhBo = 8;
            _btnTim.Click += (_, _) => DungBangTaiKhoan();

            _btnLamMoi.Text = "Làm mới";
            _btnLamMoi.Kieu = KieuNut.Vien;
            _btnLamMoi.BanKinhBo = 8;
            _btnLamMoi.Click += async (_, _) => await TaiDuLieuAsync();

            _btnCapTaiKhoanAdmin.Text = "+ Cấp tài khoản nội bộ";
            _btnCapTaiKhoanAdmin.Kieu = KieuNut.Chinh;
            _btnCapTaiKhoanAdmin.BanKinhBo = 8;
            _btnCapTaiKhoanAdmin.LucideIcon = LucideIconKind.UserCog;
            _btnCapTaiKhoanAdmin.Font = AppTheme.ChuNhoDam;
            _btnCapTaiKhoanAdmin.Click += (_, _) => _ = MoCapTaiKhoanAdminAsync();

            // Master Left Card
            _cardTaiKhoan.BackColor = AppTheme.NenTrang;
            _cardTaiKhoan.BanKinh = 12;
            _cardTaiKhoan.Paint += (_, e) =>
            {
                TextRenderer.DrawText(e.Graphics, $"Tài khoản hệ thống ({_dsTaiKhoan.Count})", AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(16), this.Px(14), _cardTaiKhoan.Width - this.Px(32), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            _cuonTk.BackColor = AppTheme.NenTrang;
            _noiDungTk.BackColor = AppTheme.NenTrang;
            _cuonTk.Controls.Add(_noiDungTk);
            _cardTaiKhoan.Controls.Add(_cuonTk);

            // Detail Right Card
            _cardChiTiet.BackColor = AppTheme.NenTrang;
            _cardChiTiet.BanKinh = 12;

            _pnlHeaderChiTiet.BackColor = AppTheme.NenTrang;
            _pnlHeaderChiTiet.Paint += (_, e) => VeHeaderChiTiet(e.Graphics);

            _btnGanChuyenKhoa.Text = "Gán chuyên khoa";
            _btnGanChuyenKhoa.Kieu = KieuNut.Vien;
            _btnGanChuyenKhoa.BanKinhBo = 8;
            _btnGanChuyenKhoa.Font = AppTheme.ChuNhoDam;
            _btnGanChuyenKhoa.Visible = false;
            _btnGanChuyenKhoa.Click += (_, _) =>
            {
                var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
                if (tk != null) _ = GanChuyenKhoaChoBacSiAsync(tk);
            };

            _btnDoiVaiTro.Kieu = KieuNut.Vien;
            _btnDoiVaiTro.BanKinhBo = 8;
            _btnDoiVaiTro.Font = AppTheme.ChuNhoDam;
            _btnDoiVaiTro.Click += (_, _) =>
            {
                var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
                if (tk != null) _ = CapThuHoiQuyenAsync(tk);
            };

            _btnCuongBucTatCa.Text = "Đăng xuất tất cả";
            _btnCuongBucTatCa.Kieu = KieuNut.DoSang;
            _btnCuongBucTatCa.BanKinhBo = 8;
            _btnCuongBucTatCa.Font = AppTheme.ChuNhoDam;
            _btnCuongBucTatCa.Click += (_, _) =>
            {
                var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
                if (tk != null) _ = CuongBucTaiKhoanAsync(tk);
            };

            _pnlHeaderChiTiet.Controls.AddRange(new Control[] { _btnGanChuyenKhoa, _btnDoiVaiTro, _btnCuongBucTatCa });
            _pnlHeaderChiTiet.Resize += (_, _) => BoTriHeaderChiTiet();

            _subTabsPhien.CanGiuaTheoChu = false;
            _subTabsPhien.VeDuongKeDay = true;
            _subTabsPhien.DatChiSoKhongTruot(_subTabChiTiet);
            _subTabsPhien.DuocChon += async idx =>
            {
                _subTabChiTiet = idx;
                _cuonChiTiet.HuyCuonMuot();
                _cuonChiTiet.AutoScrollPosition = Point.Empty;
                if (_subTabChiTiet != 2)
                    KhoaLaiHoSoKhanCap();
                if (_subTabChiTiet == 1)
                    await NapLichSuChiTietNeuCanAsync();
                else
                    HieuUngChuyen.KhoaVe(_cuonChiTiet, () => DungChiTietPhien());
            };

            _subTabsPhienAdmin.CanGiuaTheoChu = false;
            _subTabsPhienAdmin.VeDuongKeDay = true;
            _subTabsPhienAdmin.Visible = false;
            _subTabsPhienAdmin.DatChiSoKhongTruot(Math.Clamp(_subTabChiTiet, 0, 1));
            _subTabsPhienAdmin.DuocChon += async idx =>
            {
                _subTabChiTiet = idx;
                _cuonChiTiet.HuyCuonMuot();
                _cuonChiTiet.AutoScrollPosition = Point.Empty;
                KhoaLaiHoSoKhanCap();
                if (_subTabChiTiet == 1)
                    await NapLichSuChiTietNeuCanAsync();
                else
                    HieuUngChuyen.KhoaVe(_cuonChiTiet, () => DungChiTietPhien());
            };

            _cuonChiTiet.BackColor = AppTheme.NenTrang;
            _pnlDsPhien.BackColor = AppTheme.NenTrang;
            _cuonChiTiet.Controls.Add(_pnlDsPhien);
            _cardChiTiet.Controls.AddRange(new Control[] { _pnlHeaderChiTiet, _subTabsPhien, _subTabsPhienAdmin, _cuonChiTiet });

            // Tab 1: Audit Log controls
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
                DungBangAudit();
                BoTri();
            };

            _dtTuNgay.Value = DateTime.Today.AddDays(-6);
            _dtDenNgay.Value = DateTime.Today;
            _dtTuNgay.Font = AppTheme.ChuNhap;
            _dtDenNgay.Font = AppTheme.ChuNhap;
            _dtTuNgay.ValueChanged += (_, _) => DungBangAudit();
            _dtDenNgay.ValueChanged += (_, _) => DungBangAudit();

            _lblDenNgay.AutoSize = false;
            _lblDenNgay.UseMnemonic = false;
            _lblDenNgay.Text = "→";
            _lblDenNgay.Font = AppTheme.ChuDam;
            _lblDenNgay.ForeColor = AppTheme.ChuPhu;
            _lblDenNgay.BackColor = AppTheme.Nen;
            _lblDenNgay.TextAlign = ContentAlignment.MiddleCenter;

            _oTimAudit.PlaceholderText = "Lọc theo tài khoản thực hiện, hành động hoặc đối tượng...";
            _oTimAudit.BanKinhBo = 8;
            _oTimAudit.TextChanged += (_, _) => DungBangAudit();

            _btnXuatAudit.Text = "Xuất file (.csv)";
            _btnXuatAudit.Kieu = KieuNut.Chinh;
            _btnXuatAudit.BanKinhBo = 8;
            _btnXuatAudit.LucideIcon = LucideIconKind.FileText;
            _btnXuatAudit.Font = AppTheme.ChuNhoDam;
            _btnXuatAudit.Click += (_, _) => XuatAuditLogRaFile();

            _cardAudit.BackColor = AppTheme.NenTrang;
            _cardAudit.BanKinh = 12;
            _cardAudit.Paint += (_, e) =>
            {
                string moc = _cboMocThoiGian.SelectedText;
                string head = $"Nhật ký thao tác (Audit Log) · {_tongAuditDaLoc} bản ghi · {moc}";
                TextRenderer.DrawText(e.Graphics, head, AppTheme.ChuTieuDeThe,
                    new Rectangle(this.Px(16), this.Px(14), _cardAudit.Width - this.Px(32), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            _cuonAudit.BackColor = AppTheme.NenTrang;
            _noiDungAudit.BackColor = AppTheme.NenTrang;
            _cuonAudit.Controls.Add(_noiDungAudit);
            _phanTrangAudit.TrangThayDoi += p =>
            {
                _trangAudit = p;
                _cuonAudit.AutoScrollPosition = Point.Empty;
                DungBangAudit();
            };
            _cardAudit.Controls.AddRange(new Control[] { _cuonAudit, _phanTrangAudit });

            _vungNoiDung.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _tabs,
                _oTim, _btnTim, _btnLamMoi, _btnCapTaiKhoanAdmin,
                _cardTaiKhoan, _cardChiTiet,
                _cboMocThoiGian, _dtTuNgay, _lblDenNgay, _dtDenNgay, _oTimAudit, _btnXuatAudit, _cardAudit
            });
        }

        private async Task TaiDuLieuAsync()
        {
            List<TaiKhoanPhienAdminItem>? dsTaiKhoanServer = null;
            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var (tuServer, dsServerTaiKhoan) = await _shell.SessionService.LayDanhSachTaiKhoanVaPhienServerAsync();
                if (IsDisposed) return;
                if (tuServer)
                {
                    dsTaiKhoanServer = dsServerTaiKhoan;
                    await _shell.SessionService.LayAuditLogServerAsync();
                    if (IsDisposed) return;
                    await _shell.SupportAdminService.DongBoTramTruc115Async(_shell.KhoTramTruc115);
                    if (IsDisposed) return;
                }
            }

            if (dsTaiKhoanServer != null)
            {
                _cacheLichSuUser.Clear();
                _dsTaiKhoan = dsTaiKhoanServer;
            }
            else
            {
                // Quản lý phiên: nạp danh sách thiết bị đang online của toàn hệ thống cho giao diện giám sát Admin.
                var (_, _, dsServer) = await _shell.SessionService.LayDanhSachPhienAsync(0, _shell.CheDoCapture);
                if (IsDisposed) return;

                _cacheLichSuUser.Clear();
                _dsTaiKhoan = _shell.SessionService.LayDanhSachTaiKhoanAdmin(
                    dsServer,
                    _shell.TenDangNhapHienTai,
                    _shell.HoTenHienTai,
                    _shell.VaiTroHienTai,
                    _shell.UserIdHienTai);
            }
            if (_dsTaiKhoan.Count > 0 && !_dsTaiKhoan.Any(x => x.UserId == _selectedUserId))
                _selectedUserId = _dsTaiKhoan[0].UserId;

            CapNhatSubTabsTheoVaiTro(_dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId));
            DungBangTaiKhoan();
            if (_subTabChiTiet == 1)
                await NapLichSuChiTietNeuCanAsync();
            else
                DungChiTietPhien();
            DungBangAudit();
            BoTri();
        }

        private async Task MoCapTaiKhoanAdminAsync()
        {
            string actor = _shell.TenDangNhapHienTai ?? "admin01";
            using var dlg = new HopThoaiCapTaiKhoanAdmin(
                tuCongDangNhap: false,
                nguoiCap: actor,
                kiemTraMatKhau: _shell.KiemTraMatKhauHienTai);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.TaiKhoanMoi == null)
                return;

            var tkMoi = dlg.TaiKhoanMoi;
            string? thongBaoTuServer = null;
            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi && !string.IsNullOrWhiteSpace(dlg.MatKhauVuaTao))
            {
                var (okCreate, msgCreate, newId) = await _shell.SessionService.TaoTaiKhoanNoiBoServerAsync(
                    tkMoi.TenDangNhap,
                    tkMoi.HoTen,
                    tkMoi.Email,
                    tkMoi.VaiTro,
                    dlg.MatKhauVuaTao,
                    dlg.LyDoAudit,
                    dlg.ChuyenKhoaChon);
                if (IsDisposed) return;
                if (!okCreate)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không cấp được tài khoản nội bộ", msgCreate);
                    return;
                }
                if (newId > 0)
                    tkMoi = tkMoi with { UserId = newId };
                thongBaoTuServer = msgCreate;
            }

            _shell.SessionService.ThemTaiKhoanAdminLocal(tkMoi, actor, dlg.LyDoAudit);
            _selectedUserId = tkMoi.UserId;
            await TaiDuLieuAsync();
            if (IsDisposed) return;
            string vaiTroHienThi = string.Equals(tkMoi.VaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                ? "Quản trị viên hệ thống"
                : "Bác sĩ / Biên tập y khoa";
            string noiDungThanhCong = !string.IsNullOrWhiteSpace(thongBaoTuServer)
                ? $"{thongBaoTuServer}\nTài khoản sẽ nhận mã xác thực OTP qua email đã cấp khi đăng nhập."
                : $"Tài khoản {tkMoi.TenDangNhap} ({vaiTroHienThi}) đã được thêm với email {tkMoi.Email} và sẽ nhận mã xác thực OTP qua email đã cấp khi đăng nhập.";
            HopThoaiThongBao.HienThanhCong(
                FindForm(),
                "Cấp tài khoản nội bộ thành công",
                noiDungThanhCong);
        }

        private void VeHeaderChiTiet(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);
            using (var pen = new Pen(AppTheme.Vien, 1f))
                g.DrawLine(pen, 0, _pnlHeaderChiTiet.Height - 1, _pnlHeaderChiTiet.Width, _pnlHeaderChiTiet.Height - 1);

            var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
            int pad = this.Px(16);
            if (tk == null)
            {
                TextRenderer.DrawText(eOrFallback(g), "Chọn một tài khoản ở danh sách bên trái", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, 0, _pnlHeaderChiTiet.Width - pad * 2, _pnlHeaderChiTiet.Height),
                    AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int xRight = _btnGanChuyenKhoa.Visible
                ? _btnGanChuyenKhoa.Left - this.Px(10)
                : (_btnDoiVaiTro.Visible ? _btnDoiVaiTro.Left - this.Px(10) : (_btnCuongBucTatCa.Visible ? _btnCuongBucTatCa.Left - this.Px(10) : _pnlHeaderChiTiet.Width - pad));
            int wTitle = Math.Max(120, xRight - pad);
            int wFull = Math.Max(160, _pnlHeaderChiTiet.Width - pad * 2);

            string title = $"{tk.HoTen} (@{tk.TenDangNhap})";
            TextRenderer.DrawText(g, title, AppTheme.ChuTieuDeThe,
                new Rectangle(pad, this.Px(10), wTitle, this.Px(34)), AppTheme.TieuDeMau,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string onlineTxt = tk.PhienOnline.Count > 0 ? $"{tk.PhienOnline.Count} thiết bị trực tuyến" : "Đang offline";
            string sub = $"Vai trò: {tk.VaiTro} · {onlineTxt} · Hoạt động: {tk.HoatDongGanNhat:dd/MM HH:mm}";
            TextRenderer.DrawText(g, sub, AppTheme.ChuNho,
                new Rectangle(pad, this.Px(48), wFull, this.Px(26)), AppTheme.ChuPhu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            static Graphics eOrFallback(Graphics graphics) => graphics;
        }

        private void CapNhatSubTabsTheoVaiTro(TaiKhoanPhienAdminItem? tk)
        {
            bool laUserThuong = tk != null && string.Equals(tk.VaiTro, "User", StringComparison.OrdinalIgnoreCase);
            _subTabsPhien.Visible = laUserThuong;
            _subTabsPhienAdmin.Visible = !laUserThuong;
            if (!laUserThuong && _subTabChiTiet == 2)
            {
                _subTabChiTiet = 0;
                KhoaLaiHoSoKhanCap();
            }
            _subTabsPhien.DatChiSoKhongTruot(Math.Clamp(_subTabChiTiet, 0, 2));
            _subTabsPhienAdmin.DatChiSoKhongTruot(Math.Clamp(_subTabChiTiet, 0, 1));
        }

        private void BoTriHeaderChiTiet()
        {
            int pad = this.Px(16);
            int h = this.Px(34);
            int y = this.Px(10);
            int xRight = _pnlHeaderChiTiet.Width - pad;

            var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
            bool coTk = tk != null;
            bool laSys = coTk && string.Equals(tk!.VaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
            bool laContent = coTk && string.Equals(tk!.VaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);

            _btnCuongBucTatCa.Visible = coTk;
            _btnCuongBucTatCa.Enabled = coTk && tk!.PhienOnline.Any(p => !LaPhienThietBiNay(tk, p));
            if (_btnCuongBucTatCa.Visible)
            {
                int wF = this.Px(136);
                _btnCuongBucTatCa.Bounds = new Rectangle(xRight - wF, y, wF, h);
                xRight = _btnCuongBucTatCa.Left - this.Px(8);
            }

            _btnDoiVaiTro.Visible = coTk && !laSys;
            if (_btnDoiVaiTro.Visible)
            {
                _btnDoiVaiTro.Text = laContent ? "Hạ → User" : "+ ContentAdmin";
                int wR = this.Px(116);
                _btnDoiVaiTro.Bounds = new Rectangle(xRight - wR, y, wR, h);
                xRight = _btnDoiVaiTro.Left - this.Px(8);
            }

            _btnGanChuyenKhoa.Visible = coTk && laContent;
            if (_btnGanChuyenKhoa.Visible)
            {
                int wG = this.Px(132);
                _btnGanChuyenKhoa.Bounds = new Rectangle(xRight - wG, y, wG, h);
            }
            _pnlHeaderChiTiet.Invalidate();
        }

        private void DungBangTaiKhoan()
        {
            _noiDungTk.SuspendLayout();
            try
            {
                foreach (Control old in _noiDungTk.Controls) old.Dispose();
                _noiDungTk.Controls.Clear();

                string q = _oTim.Text.Trim();
                var ds = string.IsNullOrEmpty(q)
                    ? _dsTaiKhoan
                    : _dsTaiKhoan.Where(x =>
                        x.TenDangNhap.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        x.HoTen.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        x.VaiTro.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

                foreach (var tk in ds)
                {
                    var tkCopy = tk;
                    var row = new DongTaiKhoanMasterCard(
                        tkCopy,
                        tkCopy.UserId == _selectedUserId,
                        onSelect: async () =>
                        {
                            if (_selectedUserId == tkCopy.UserId) return;
                            KhoaLaiHoSoKhanCap();
                            _selectedUserId = tkCopy.UserId;
                            foreach (Control c in _noiDungTk.Controls)
                                if (c is DongTaiKhoanMasterCard card)
                                    card.DatChon(card.UserId == _selectedUserId);
                            CapNhatSubTabsTheoVaiTro(tkCopy);
                            BoTriHeaderChiTiet();
                            if (_subTabChiTiet == 1)
                                await NapLichSuChiTietNeuCanAsync();
                            else
                                DungChiTietPhien();
                        });
                    _noiDungTk.Controls.Add(row);
                }
            }
            finally
            {
                _noiDungTk.ResumeLayout(false);
            }
            _cardTaiKhoan.Invalidate();
            BoTriHeaderChiTiet();
            _pnlHeaderChiTiet.Invalidate();
            BoTriBangTaiKhoan();
        }

        private async Task NapLichSuChiTietNeuCanAsync()
        {
            if (!_shell.LaSystemAdmin) return;
            var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
            if (tk == null)
            {
                DungChiTietPhien();
                return;
            }

            if (!_cacheLichSuUser.ContainsKey(tk.UserId))
            {
                var dsLichSu = await _shell.SessionService.LayLichSuPhienCuaUserAsync(
                    tk.UserId, tk.TenDangNhap, tk.PhienOnline, 30);
                if (IsDisposed) return;

                _cacheLichSuUser[tk.UserId] = dsLichSu;
                _shell.SessionService.ThemAuditLogLocal(
                    _shell.TenDangNhapHienTai ?? "SystemAdmin",
                    "Tra cứu lịch sử phiên",
                    $"{tk.TenDangNhap} (TOP {dsLichSu.Count})");
                if (_tabHienTai == 1) DungBangAudit();
            }

            DungChiTietPhien();
        }

        private async Task CapThuHoiQuyenAsync(TaiKhoanPhienAdminItem tk)
        {
            if (string.Equals(tk.VaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)) return;

            bool seCapQuyen = !string.Equals(tk.VaiTro, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
            string vaiTroMoi = seCapQuyen ? "ContentAdmin" : "User";
            string tieuDe = seCapQuyen
                ? $"Cấp quyền ContentAdmin cho {tk.TenDangNhap}?"
                : $"Thu hồi quyền ContentAdmin của {tk.TenDangNhap}?";
            string moTa = seCapQuyen
                ? "Tài khoản sẽ có quyền Quản trị nội dung y khoa, phát thông báo y tế và trả lời hộp thư tư vấn (vai Bác sĩ)."
                : "Tài khoản sẽ bị hạ về quyền User thông thường, nhận thông báo hạ cấp theo thời gian thực và bị đẩy ra màn hình đăng nhập lại.";

            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(), _shell.TenDangNhapHienTai, tieuDe, moTa, out string lyDo, _shell.CheDoCapture, _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            string? thongBaoKq = null;
            if (!_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var (okRole, msgRole) = await _shell.SessionService.DoiVaiTroServerAsync(
                    tk.UserId, tk.TenDangNhap, vaiTroMoi, lyDo);
                if (IsDisposed) return;
                if (!okRole)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không cập nhật được phân quyền", msgRole);
                    return;
                }
                thongBaoKq = msgRole;
                await TaiDuLieuAsync();
                if (IsDisposed) return;
            }

            string actor = _shell.TenDangNhapHienTai ?? "admin01";
            _shell.SessionService.DoiVaiTroContentAdminLocal(tk.UserId, vaiTroMoi, actor, lyDo);
            int idx = _dsTaiKhoan.FindIndex(x => x.UserId == tk.UserId);
            if (idx >= 0)
                _dsTaiKhoan[idx] = _dsTaiKhoan[idx] with { VaiTro = vaiTroMoi };

            CapNhatSubTabsTheoVaiTro(idx >= 0 ? _dsTaiKhoan[idx] : null);
            DungBangTaiKhoan();
            BoTriHeaderChiTiet();
            _pnlHeaderChiTiet.Invalidate();
            DungChiTietPhien();
            DungBangAudit();
            if (!seCapQuyen && !string.IsNullOrWhiteSpace(thongBaoKq))
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã hạ cấp tài khoản", thongBaoKq);
        }

        private sealed class TuyChonChuyenKhoaBacSi
        {
            public int BacSiId { get; }
            public string NhanHienThi { get; }

            public TuyChonChuyenKhoaBacSi(int bacSiId, string nhanHienThi)
            {
                BacSiId = bacSiId;
                NhanHienThi = nhanHienThi;
            }

            public override string ToString() => NhanHienThi;
        }

        private async Task GanChuyenKhoaChoBacSiAsync(TaiKhoanPhienAdminItem tk)
        {
            if (_shell.CheDoCapture || _shell.LaCheDoGiaoDienThuan)
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Chế độ xem trước",
                    "Chức năng Gán chuyên khoa hoạt động khi kết nối tới HealthServer.");
                return;
            }

            var dsSlot = await _shell.SupportAdminService.LayDanhSachSlotBacSiAdminAsync();
            if (IsDisposed) return;

            var tuyChon = new List<TuyChonChuyenKhoaBacSi>
            {
                new(0, "Bác sĩ tổng (Tư vấn chung)")
            };
            int selectedIndex = 0;

            foreach (var s in dsSlot)
            {
                if (string.Equals(s.ChuyenKhoa?.Trim(), "Tư vấn chung", StringComparison.OrdinalIgnoreCase))
                {
                    if (s.AssignedUserId == tk.UserId)
                        selectedIndex = 0;
                    continue;
                }

                string ganTag = s.AssignedUserId.HasValue
                    ? $"Đang gán: @{s.AssignedUsername}"
                    : "Chưa gán";
                tuyChon.Add(new TuyChonChuyenKhoaBacSi(s.BacSiId, $"{s.ChuyenKhoa} — {s.HoTen} ({ganTag})"));
                if (s.AssignedUserId == tk.UserId)
                    selectedIndex = tuyChon.Count - 1;
            }

            int? chonBacSiId = null;
            using (var dlg = new Form())
            {
                dlg.Text = "Gán chuyên khoa phụ trách";
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MinimizeBox = false;
                dlg.MaximizeBox = false;
                dlg.ShowInTaskbar = false;
                dlg.BackColor = AppTheme.NenTrang;
                dlg.Font = AppTheme.ChuThuong;
                dlg.ClientSize = new Size(this.Px(560), this.Px(310));

                var pnlHeader = new Panel
                {
                    Bounds = new Rectangle(0, 0, dlg.ClientSize.Width, this.Px(66)),
                    BackColor = AppTheme.Chinh
                };
                pnlHeader.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int szIc = this.Px(24);
                    LucideIcons.Draw(g, LucideIconKind.UserCog,
                        new RectangleF(this.Px(22), (pnlHeader.Height - szIc) / 2f, szIc, szIc),
                        Color.FromArgb(207, 232, 255), 2.1f);
                    TextRenderer.DrawText(g, "Gán chuyên khoa phụ trách", AppTheme.ChuTieuDeThe,
                        new Rectangle(this.Px(56), this.Px(12), pnlHeader.Width - this.Px(76), this.Px(24)),
                        Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, $"Tài khoản bác sĩ: {tk.HoTen} (@{tk.TenDangNhap})", AppTheme.ChuNho,
                        new Rectangle(this.Px(56), this.Px(36), pnlHeader.Width - this.Px(76), this.Px(20)),
                        Color.FromArgb(219, 234, 254), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };

                int pad = this.Px(24);
                int w = dlg.ClientSize.Width - pad * 2;
                int yLbl = pnlHeader.Bottom + this.Px(16);

                var lblInfo = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Chuyên khoa phụ trách *",
                    Font = AppTheme.ChuNhoDam,
                    ForeColor = AppTheme.TieuDeMau,
                    Bounds = new Rectangle(pad, yLbl, w, this.Px(22))
                };

                var cbo = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = AppTheme.ChuNhap,
                    BackColor = AppTheme.NenTrang,
                    ForeColor = AppTheme.TieuDeMau,
                    DropDownWidth = w,
                    Bounds = new Rectangle(pad, lblInfo.Bottom + this.Px(6), w, this.Px(34))
                };
                foreach (var item in tuyChon)
                    cbo.Items.Add(item);
                if (cbo.Items.Count > 0)
                    cbo.SelectedIndex = Math.Clamp(selectedIndex, 0, cbo.Items.Count - 1);

                var pnlLuuY = new Panel
                {
                    Bounds = new Rectangle(pad, cbo.Bottom + this.Px(14), w, this.Px(62)),
                    BackColor = AppTheme.ChipXanh
                };
                var lblLuuY = new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Lưu ý: Khi chuyển sang chuyên khoa mới, trạng thái thẻ sẽ đặt về Bận để bác sĩ tự bật Rảnh khi trực. Các chuyên khoa khả dụng lấy từ danh mục Bác sĩ trên máy chủ.",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = Color.Transparent,
                    Bounds = new Rectangle(this.Px(12), this.Px(8), w - this.Px(24), this.Px(46))
                };
                pnlLuuY.Controls.Add(lblLuuY);

                int yFoot = dlg.ClientSize.Height - this.Px(56);
                var btnHuy = new FlatButton
                {
                    Text = "Hủy",
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 8,
                    Font = AppTheme.ChuNhoDam,
                    Bounds = new Rectangle(dlg.ClientSize.Width - pad - this.Px(104) - this.Px(12) - this.Px(156), yFoot, this.Px(104), this.Px(40))
                };
                btnHuy.Click += (_, _) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };

                var btnLuu = new FlatButton
                {
                    Text = "Lưu phân công",
                    Kieu = KieuNut.Chinh,
                    BanKinhBo = 8,
                    Font = AppTheme.ChuNhoDam,
                    LucideIcon = LucideIconKind.Check,
                    Bounds = new Rectangle(dlg.ClientSize.Width - pad - this.Px(156), yFoot, this.Px(156), this.Px(40))
                };
                btnLuu.Click += (_, _) =>
                {
                    if (cbo.SelectedItem is TuyChonChuyenKhoaBacSi chon)
                        chonBacSiId = chon.BacSiId;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { pnlHeader, lblInfo, cbo, pnlLuuY, btnHuy, btnLuu });
                dlg.AcceptButton = btnLuu;
                dlg.CancelButton = btnHuy;

                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || chonBacSiId is not int idChon)
                    return;

                var (ok, msg) = await _shell.SupportAdminService.GanChuyenKhoaBacSiAdminAsync(tk.UserId, idChon);
                if (IsDisposed) return;
                if (!ok)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không gán được chuyên khoa", msg);
                    return;
                }

                await TaiDuLieuAsync();
                if (IsDisposed) return;
                HopThoaiThongBao.HienThanhCong(FindForm(), "Đã gán chuyên khoa", msg);
            }
        }

        private void DungChiTietPhien()
        {
            _pnlDsPhien.SuspendLayout();
            try
            {
                foreach (Control old in _pnlDsPhien.Controls) old.Dispose();
                _pnlDsPhien.Controls.Clear();

                var tk = _dsTaiKhoan.FirstOrDefault(x => x.UserId == _selectedUserId);
                if (tk == null)
                    return;

                CapNhatSubTabsTheoVaiTro(tk);
                if (_subTabChiTiet == 2 && !string.Equals(tk.VaiTro, "User", StringComparison.OrdinalIgnoreCase))
                    _subTabChiTiet = 0;

                if (_subTabChiTiet == 0)
                {
                    if (tk.PhienOnline.Count == 0)
                    {
                        _pnlDsPhien.Controls.Add(new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Text = "Tài khoản hiện không có thiết bị nào đang trực tuyến.\nChuyển sang tab \"Lịch sử phiên & Thiết bị (30)\" để xem lịch sử các lần đăng nhập trước.",
                            Font = AppTheme.ChuNho,
                            ForeColor = AppTheme.ChuPhu,
                            BackColor = AppTheme.NenTrang,
                            TextAlign = ContentAlignment.MiddleCenter
                        });
                    }
                    else
                    {
                        foreach (var p in tk.PhienOnline)
                        {
                            var pCopy = p;
                            bool laThietBiNay = LaPhienThietBiNay(tk, pCopy);
                            var row = new DongPhienChiTietAdmin(pCopy, laThietBiNay, () => _ = CuongBucMotPhienAsync(tk, pCopy));
                            _pnlDsPhien.Controls.Add(row);
                        }
                    }
                }
                else if (_subTabChiTiet == 1)
                {
                    if (!_cacheLichSuUser.TryGetValue(tk.UserId, out var dsLs) || dsLs.Count == 0)
                    {
                        _pnlDsPhien.Controls.Add(new Label
                        {
                            AutoSize = false,
                            UseMnemonic = false,
                            Text = "Đang tải lịch sử phiên đăng nhập & thiết bị...",
                            Font = AppTheme.ChuNho,
                            ForeColor = AppTheme.ChuPhu,
                            BackColor = AppTheme.NenTrang,
                            TextAlign = ContentAlignment.MiddleCenter
                        });
                    }
                    else
                    {
                        foreach (var item in dsLs)
                            _pnlDsPhien.Controls.Add(new DongLichSuPhienChiTiet(item));
                    }
                }
                else
                {
                    var hoSo = KhoHoSoKhanCapUser.LayHoSo(tk.TenDangNhap);
                    var ca115MoiNhat = _shell.KhoTramTruc115.DanhSach
                        .FirstOrDefault(x => x.UserId == tk.UserId ||
                            string.Equals(x.TenDangNhap, tk.TenDangNhap, StringComparison.OrdinalIgnoreCase));
                    if (!KhoHoSoKhanCapUser.CoThongTinLienHe(hoSo) && ca115MoiNhat != null)
                    {
                        var tu115 = new HoSoKhanCapUserItem(
                            tk.TenDangNhap,
                            tk.HoTen,
                            ca115MoiNhat.NhomMau,
                            ca115MoiNhat.DiUng,
                            ca115MoiNhat.BenhNen,
                            ca115MoiNhat.ThuocDangDung,
                            ca115MoiNhat.SoDienThoaiNguoiThan,
                            ca115MoiNhat.LienHeKhanCap,
                            ca115MoiNhat.DiaChiHienTai,
                            ca115MoiNhat.ThoiGian);
                        if (KhoHoSoKhanCapUser.CoThongTinLienHe(tu115))
                        {
                            KhoHoSoKhanCapUser.LuuHoSo(tu115);
                            hoSo = tu115;
                        }
                    }
                    bool coThongTin = KhoHoSoKhanCapUser.CoThongTinLienHe(hoSo);
                    bool daMo = _hanMoHoSoKhanCap.TryGetValue(tk.UserId, out DateTime han) && han > DateTime.Now;
                    int giayCon = daMo ? Math.Max(1, (int)Math.Ceiling((han - DateTime.Now).TotalSeconds)) : 0;
                    bool coCa115 = _shell.KhoTramTruc115.CoBaoDongDangMoCuaUser(tk.UserId, tk.TenDangNhap);
                    bool daTickTest = _xacNhanKhanCapCucBo.Contains(tk.UserId);
                    var cardKc = new CardHoSoKhanCapAdmin(
                        tk,
                        hoSo,
                        coThongTin,
                        daMo,
                        giayCon,
                        coCa115,
                        daTickTest,
                        onToggleTestKhanCap: tick =>
                        {
                            if (tick) _xacNhanKhanCapCucBo.Add(tk.UserId);
                            else _xacNhanKhanCapCucBo.Remove(tk.UserId);
                            DungChiTietPhien();
                        },
                        onMoKhoa: () => MoKhoaHoSoKhanCap(tk),
                        onCopy: (tenTruong, giaTri) =>
                        {
                            try { Clipboard.SetText(giaTri); } catch { }
                            _ = _shell.SessionService.GhiAuditLogAsync(
                                _shell.TenDangNhapHienTai ?? "SystemAdmin",
                                "Sao chép thông tin khẩn cấp User",
                                "HealthProfiles",
                                tk.UserId.ToString(),
                                $"{tk.TenDangNhap} · {tenTruong}");
                            HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), $"Đã sao chép {tenTruong}", giaTri);
                        });
                    _pnlDsPhien.Controls.Add(cardKc);
                }
            }
            finally
            {
                _pnlDsPhien.ResumeLayout(false);
            }
            BoTriHeaderChiTiet();
            _pnlHeaderChiTiet.Invalidate();
            BoTriChiTietPhien();
        }

        private void KhoaLaiHoSoKhanCap()
        {
            _hanMoHoSoKhanCap.Clear();
            _xacNhanKhanCapCucBo.Clear();
            _timerTuCheKhanCap.Stop();
        }

        private void CapNhatDemNguocHoSoKhanCap()
        {
            if (IsDisposed || _hanMoHoSoKhanCap.Count == 0)
            {
                _timerTuCheKhanCap.Stop();
                return;
            }
            DateTime now = DateTime.Now;
            var hetHan = _hanMoHoSoKhanCap.Where(kv => kv.Value <= now).Select(kv => kv.Key).ToList();
            foreach (int id in hetHan)
                _hanMoHoSoKhanCap.Remove(id);

            if (hetHan.Count > 0)
            {
                if (_hanMoHoSoKhanCap.Count == 0)
                    _timerTuCheKhanCap.Stop();
                if (_subTabChiTiet == 2)
                    DungChiTietPhien();
                return;
            }

            if (_tabHienTai == 0 && _subTabChiTiet == 2 && _hanMoHoSoKhanCap.TryGetValue(_selectedUserId, out DateTime han))
            {
                int sec = Math.Max(1, (int)Math.Ceiling((han - now).TotalSeconds));
                foreach (Control c in _pnlDsPhien.Controls)
                {
                    if (c is CardHoSoKhanCapAdmin kc)
                        kc.CapNhatDemNguoc(sec);
                }
            }
        }

        private async void MoKhoaHoSoKhanCap(TaiKhoanPhienAdminItem tk)
        {
            if (!_shell.LaCheDoGiaoDienThuan && SupportAdminClientService.DaBietChuaHoTro("EMERGENCY_LIST"))
            {
                HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                    SupportAdminClientService.ThongBaoChoHoanThienServer("Mở khóa hồ sơ khẩn cấp người dùng"),
                    LucideIconKind.Info, "Đã hiểu");
                return;
            }

            bool coCa115 = _shell.KhoTramTruc115.CoBaoDongDangMoCuaUser(tk.UserId, tk.TenDangNhap);
            bool daTickTest = _xacNhanKhanCapCucBo.Contains(tk.UserId);
            if (!coCa115 && !daTickTest)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa đủ điều kiện khẩn cấp",
                    "Chỉ được phép xem khi người dùng phát tín hiệu khẩn cấp 115.");
                return;
            }

            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(),
                _shell.TenDangNhapHienTai,
                $"Xem liên hệ khẩn cấp của {tk.HoTen} (@{tk.TenDangNhap})",
                "SĐT người thân, liên hệ khẩn cấp và địa chỉ là thông tin bảo mật cao. Cần xác thực PIN 6 số + lý do; hệ thống sẽ tự che lại sau 60 giây và ghi Audit Log.",
                out string lyDo,
                _shell.CheDoCapture,
                _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            if (!_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture && TcpClientHelper.Shared.DangNoi)
            {
                var (okView, msgView, hsServer) = await _shell.SupportAdminService.LayHoSoKhanCapTuServerAsync(
                    tk.UserId, tk.TenDangNhap, tk.HoTen);
                if (IsDisposed) return;
                if (!okView)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không mở khóa được hồ sơ khẩn cấp", msgView);
                    return;
                }
                if (!KhoHoSoKhanCapUser.CoThongTinLienHe(hsServer) &&
                    !KhoHoSoKhanCapUser.CoThongTinLienHe(KhoHoSoKhanCapUser.LayHoSo(tk.TenDangNhap)))
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa có dữ liệu khẩn cấp",
                        "Người dùng chưa cập nhật thông tin liên hệ khẩn cấp.");
                    return;
                }
            }
            else if (!KhoHoSoKhanCapUser.CoThongTinLienHe(KhoHoSoKhanCapUser.LayHoSo(tk.TenDangNhap)))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa có dữ liệu khẩn cấp",
                    "Người dùng chưa cập nhật thông tin liên hệ khẩn cấp.");
                return;
            }

            _hanMoHoSoKhanCap[tk.UserId] = DateTime.Now.AddSeconds(60);
            _timerTuCheKhanCap.Start();
            _ = _shell.SessionService.GhiAuditLogAsync(
                _shell.TenDangNhapHienTai ?? "SystemAdmin",
                "Mở khóa liên hệ khẩn cấp",
                "HealthProfiles",
                tk.UserId.ToString(),
                $"@{tk.TenDangNhap} · Lý do: {lyDo}");
            DungChiTietPhien();
        }

        private async Task NapAuditLogTuServerAsync()
        {
            if (_shell.CheDoCapture || !TcpClientHelper.Shared.DangNoi) return;
            await _shell.SessionService.LayAuditLogServerAsync();
            if (!IsDisposed && _tabHienTai == 1)
                DungBangAudit();
        }

        private List<AuditLogClientItem> LayDanhSachAuditDaLoc()
        {
            var all = _shell.SessionService.LayAuditLogs();
            DateTime? tu = null;
            DateTime? den = null;

            switch (_cboMocThoiGian.SelectedIndex)
            {
                case 1: // Hom nay
                    tu = DateTime.Today;
                    den = DateTime.Today.AddDays(1).AddTicks(-1);
                    break;
                case 2: // Hom qua
                    tu = DateTime.Today.AddDays(-1);
                    den = DateTime.Today.AddTicks(-1);
                    break;
                case 3: // 7 ngay qua
                    tu = DateTime.Today.AddDays(-6);
                    den = DateTime.Today.AddDays(1).AddTicks(-1);
                    break;
                case 4: // 30 ngay qua
                    tu = DateTime.Today.AddDays(-29);
                    den = DateTime.Today.AddDays(1).AddTicks(-1);
                    break;
                case 5: // Tuy chon khoang ngay
                    DateTime d1 = _dtTuNgay.Value.Date;
                    DateTime d2 = _dtDenNgay.Value.Date;
                    if (d1 > d2) (d1, d2) = (d2, d1);
                    tu = d1;
                    den = d2.AddDays(1).AddTicks(-1);
                    break;
            }

            string q = _oTimAudit.Text.Trim();
            return all.Where(a =>
            {
                if (tu.HasValue && a.ThoiGian < tu.Value) return false;
                if (den.HasValue && a.ThoiGian > den.Value) return false;
                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = a.NguoiThucHien.Contains(q, StringComparison.OrdinalIgnoreCase)
                               || a.HanhDong.Contains(q, StringComparison.OrdinalIgnoreCase)
                               || a.DoiTuong.Contains(q, StringComparison.OrdinalIgnoreCase);
                    if (!hit) return false;
                }
                return true;
            }).ToList();
        }

        private void DungBangAudit()
        {
            _noiDungAudit.SuspendLayout();
            try
            {
                foreach (Control old in _noiDungAudit.Controls) old.Dispose();
                _noiDungAudit.Controls.Clear();

                var ds = LayDanhSachAuditDaLoc();
                _tongAuditDaLoc = ds.Count;
                int tongTrang = Math.Max(1, (int)Math.Ceiling(ds.Count / (double)SoDongAuditMoiTrang));
                _trangAudit = Math.Clamp(_trangAudit, 1, tongTrang);
                _phanTrangAudit.CapNhatTrang(_trangAudit, tongTrang);

                if (ds.Count == 0)
                {
                    _noiDungAudit.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Text = "Không có bản ghi Audit Log nào trong mốc thời gian / bộ lọc đã chọn.",
                        Font = AppTheme.ChuNho,
                        ForeColor = AppTheme.ChuPhu,
                        BackColor = AppTheme.NenTrang,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Tag = "EMPTY"
                    });
                }
                else
                {
                    foreach (var a in ds.Skip((_trangAudit - 1) * SoDongAuditMoiTrang).Take(SoDongAuditMoiTrang))
                        _noiDungAudit.Controls.Add(new DongAuditLog(a));
                }
            }
            finally
            {
                _noiDungAudit.ResumeLayout(false);
            }
            CapNhatVungCuonAudit();
            _cardAudit.Invalidate();
            BoTriBangAudit();
        }

        private void XuatAuditLogRaFile()
        {
            var ds = LayDanhSachAuditDaLoc();
            bool coLoc = _cboMocThoiGian.SelectedIndex > 0 || !string.IsNullOrWhiteSpace(_oTimAudit.Text);
            string suffix = _cboMocThoiGian.SelectedIndex switch
            {
                1 => DateTime.Today.ToString("yyyyMMdd"),
                2 => "hom_qua_" + DateTime.Today.AddDays(-1).ToString("yyyyMMdd"),
                3 => "7ngay_" + DateTime.Today.ToString("yyyyMMdd"),
                4 => "30ngay_" + DateTime.Today.ToString("yyyyMMdd"),
                5 => $"{_dtTuNgay.Value:yyyyMMdd}_{_dtDenNgay.Value:yyyyMMdd}",
                _ => "tat_ca_" + DateTime.Today.ToString("yyyyMMdd")
            };

            using var sfd = new SaveFileDialog
            {
                Title = "Xuất nhật ký thao tác (Audit Log)",
                Filter = "Tệp CSV (Excel UTF-8) (*.csv)|*.csv|Tệp văn bản (*.txt)|*.txt",
                FileName = $"audit_log_{suffix}.csv",
                DefaultExt = "csv"
            };
            if (sfd.ShowDialog(FindForm()) != DialogResult.OK) return;

            bool isTxt = string.Equals(Path.GetExtension(sfd.FileName), ".txt", StringComparison.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            if (isTxt)
            {
                sb.AppendLine("NHẬT KÝ THAO TÁC HỆ THỐNG (AUDIT LOG)");
                sb.AppendLine($"Phạm vi: {(coLoc ? _cboMocThoiGian.SelectedText : "Tất cả bản ghi")} | Số lượng: {ds.Count} | Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
                if (_cboMocThoiGian.SelectedIndex == 5)
                    sb.AppendLine($"Khoảng ngày: {_dtTuNgay.Value:dd/MM/yyyy} - {_dtDenNgay.Value:dd/MM/yyyy}");
                sb.AppendLine(new string('-', 88));
                foreach (var a in ds)
                {
                    string tt = a.ThanhCong ? "Thành công" : "Thất bại";
                    sb.AppendLine($"{a.ThoiGian:dd/MM/yyyy HH:mm:ss}\t{a.NguoiThucHien}\t{a.HanhDong}\t{a.DoiTuong}\t{tt}");
                }
            }
            else
            {
                static string Csv(string? v) => $"\"{(v ?? string.Empty).Replace("\"", "\"\"")}\"";
                if (coLoc)
                {
                    string rangeInfo = _cboMocThoiGian.SelectedIndex == 5
                        ? $"{_dtTuNgay.Value:dd/MM/yyyy} - {_dtDenNgay.Value:dd/MM/yyyy}"
                        : _cboMocThoiGian.SelectedText;
                    sb.AppendLine($"{Csv("Phạm vi lọc")},{Csv(rangeInfo)},{Csv("Số bản ghi")},{Csv(ds.Count.ToString())},{Csv(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"))}");
                }
                sb.AppendLine("ThoiGian,NguoiThucHien,HanhDong,DoiTuong,KetQua");
                foreach (var a in ds)
                {
                    string tt = a.ThanhCong ? "Thanh cong" : "That bai";
                    sb.AppendLine($"{Csv(a.ThoiGian.ToString("dd/MM/yyyy HH:mm:ss"))},{Csv(a.NguoiThucHien)},{Csv(a.HanhDong)},{Csv(a.DoiTuong)},{Csv(tt)}");
                }
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            _shell.SessionService.ThemAuditLogLocal(
                _shell.TenDangNhapHienTai ?? "SystemAdmin",
                "Xuất file Audit Log",
                $"{Path.GetFileName(sfd.FileName)} ({ds.Count} dòng · {_cboMocThoiGian.SelectedText})");
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã xuất nhật ký thao tác",
                $"Đã lưu {ds.Count} bản ghi theo bộ lọc \"{_cboMocThoiGian.SelectedText}\" vào:\n{sfd.FileName}");
        }

        private async Task CuongBucMotPhienAsync(TaiKhoanPhienAdminItem tk, SessionInfoPayload phien)
        {
            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(),
                _shell.TenDangNhapHienTai,
                $"Đăng xuất cưỡng bức {phien.TenMay}?",
                $"Thiết bị {phien.TenMay} của tài khoản {tk.TenDangNhap} sẽ bị chấm dứt phiên ngay lập tức.",
                out string lyDo,
                _shell.CheDoCapture,
                _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            var (ok, msg) = await _shell.SessionService.DangXuatPhienAsync(
                phien.SessionId, $"SystemAdmin cưỡng bức: {lyDo}", _shell.CheDoCapture, laThaoTacAdmin: true);
            if (IsDisposed) return;

            if (!ok)
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể đăng xuất cưỡng bức", msg);
                return;
            }

            tk.PhienOnline.RemoveAll(x => x.SessionId == phien.SessionId);
            _cacheLichSuUser.Remove(tk.UserId);
            _shell.SessionService.ThemAuditLogLocal(_shell.TenDangNhapHienTai ?? "admin01", "Đăng xuất cưỡng bức", $"{tk.TenDangNhap} - {phien.TenMay} · {lyDo}");
            DungBangTaiKhoan();
            DungChiTietPhien();
        }

        private bool LaPhienThietBiNay(TaiKhoanPhienAdminItem tk, SessionInfoPayload p) =>
            p.LaThietBiNay ||
            (string.Equals(tk.TenDangNhap, _shell.TenDangNhapHienTai, StringComparison.OrdinalIgnoreCase) &&
             string.Equals(p.TenMay, Environment.MachineName, StringComparison.OrdinalIgnoreCase));

        private async Task CuongBucTaiKhoanAsync(TaiKhoanPhienAdminItem tk)
        {
            var danhSachKhac = tk.PhienOnline.Where(p => !LaPhienThietBiNay(tk, p)).ToList();
            if (danhSachKhac.Count == 0) return;
            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(),
                _shell.TenDangNhapHienTai,
                $"Đăng xuất cưỡng bức toàn bộ phiên của {tk.TenDangNhap}?",
                $"Toàn bộ {danhSachKhac.Count} thiết bị khác đang hoạt động của {tk.TenDangNhap} sẽ bị đăng xuất ngay.",
                out string lyDo,
                _shell.CheDoCapture,
                _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            var daXoaIds = new HashSet<string>(StringComparer.Ordinal);
            string? firstErr = null;
            foreach (var p in danhSachKhac)
            {
                var (ok, msg) = await _shell.SessionService.DangXuatPhienAsync(
                    p.SessionId, $"SystemAdmin cưỡng bức: {lyDo}", _shell.CheDoCapture, laThaoTacAdmin: true);
                if (ok) daXoaIds.Add(p.SessionId);
                else firstErr ??= msg;
            }
            if (IsDisposed) return;

            if (daXoaIds.Count == 0 && !string.IsNullOrEmpty(firstErr))
            {
                HopThoaiThongBao.HienCanhBao(FindForm(), "Không thể đăng xuất cưỡng bức", firstErr);
                return;
            }

            tk.PhienOnline.RemoveAll(x => daXoaIds.Contains(x.SessionId));
            _cacheLichSuUser.Remove(tk.UserId);
            _shell.SessionService.ThemAuditLogLocal(_shell.TenDangNhapHienTai ?? "admin01", "Đăng xuất cưỡng bức", $"{tk.TenDangNhap} - Tất cả · {lyDo}");
            DungBangTaiKhoan();
            DungChiTietPhien();
        }

        private void BoTri()
        {
            if (IsDisposed || _dangBoTri || _vungNoiDung.Width < 140) return;
            _dangBoTri = true;
            try
            {
                int pad = this.Px(20);
                int w = Math.Max(this.Px(540), _vungNoiDung.Width - pad * 2);
                int h = Math.Max(this.Px(420), _vungNoiDung.Height - this.Px(16));

                _lblTieuDe.Bounds = new Rectangle(pad, this.Px(12), w, this.Px(32));
                _tabs.Bounds = new Rectangle(pad, _lblTieuDe.Bottom + this.Px(4), w, this.Px(42));

                int yRow = _tabs.Bottom + this.Px(10);

                if (_tabHienTai == 1)
                {
                    _oTim.Visible = _btnTim.Visible = _btnLamMoi.Visible = _btnCapTaiKhoanAdmin.Visible = false;
                    _cardTaiKhoan.Visible = _cardChiTiet.Visible = false;

                    _cboMocThoiGian.Visible = _oTimAudit.Visible = _btnXuatAudit.Visible = _cardAudit.Visible = true;
                    bool tuyChon = _cboMocThoiGian.SelectedIndex == 5;
                    _dtTuNgay.Visible = _lblDenNgay.Visible = _dtDenNgay.Visible = tuyChon;

                    int wXuat = this.Px(156);
                    int wMoc = this.Px(212);
                    _cboMocThoiGian.Bounds = new Rectangle(pad, yRow, wMoc, this.Px(40));
                    _btnXuatAudit.Bounds = new Rectangle(pad + w - wXuat, yRow, wXuat, this.Px(40));
                    _oTimAudit.Bounds = new Rectangle(_cboMocThoiGian.Right + this.Px(8), yRow,
                        Math.Max(140, _btnXuatAudit.Left - _cboMocThoiGian.Right - this.Px(16)), this.Px(40));

                    int yCardA = _cboMocThoiGian.Bottom + this.Px(10);
                    if (tuyChon)
                    {
                        int wDt = this.Px(162);
                        int hDt = this.Px(38);
                        _dtTuNgay.Bounds = new Rectangle(pad, yCardA, wDt, hDt);
                        _lblDenNgay.Bounds = new Rectangle(_dtTuNgay.Right + this.Px(6), yCardA, this.Px(28), hDt);
                        _dtDenNgay.Bounds = new Rectangle(_lblDenNgay.Right + this.Px(6), yCardA, wDt, hDt);
                        yCardA = _dtTuNgay.Bottom + this.Px(10);
                    }

                    _cardAudit.Bounds = new Rectangle(pad, yCardA, w, Math.Max(this.Px(220), h - yCardA));
                    CapNhatVungCuonAudit();
                    BoTriBangAudit();
                }
                else
                {
                    _cboMocThoiGian.Visible = _dtTuNgay.Visible = _lblDenNgay.Visible = _dtDenNgay.Visible =
                        _oTimAudit.Visible = _btnXuatAudit.Visible = _cardAudit.Visible = false;

                    _oTim.Visible = _btnTim.Visible = _btnLamMoi.Visible = _btnCapTaiKhoanAdmin.Visible = true;
                    _cardTaiKhoan.Visible = _cardChiTiet.Visible = true;

                    _btnCapTaiKhoanAdmin.Bounds = new Rectangle(pad + w - this.Px(218), yRow, this.Px(218), this.Px(40));
                    _btnLamMoi.Bounds = new Rectangle(_btnCapTaiKhoanAdmin.Left - this.Px(8) - this.Px(92), yRow, this.Px(92), this.Px(40));
                    _btnTim.Bounds = new Rectangle(_btnLamMoi.Left - this.Px(8) - this.Px(100), yRow, this.Px(100), this.Px(40));
                    _oTim.Bounds = new Rectangle(pad, yRow, Math.Max(140, _btnTim.Left - pad - this.Px(8)), this.Px(40));

                    int ySplit = _oTim.Bottom + this.Px(12);
                    int hSplit = Math.Max(this.Px(260), h - ySplit);
                    int gap = this.Px(14);
                    int wL = Math.Clamp((int)(w * 0.40), this.Px(260), this.Px(420));
                    int wR = Math.Max(this.Px(320), w - gap - wL);

                    _cardTaiKhoan.Bounds = new Rectangle(pad, ySplit, wL, hSplit);
                    _cuonTk.Bounds = new Rectangle(this.Px(8), this.Px(44), wL - this.Px(16), Math.Max(60, hSplit - this.Px(52)));

                    _cardChiTiet.Bounds = new Rectangle(pad + wL + gap, ySplit, wR, hSplit);
                    _pnlHeaderChiTiet.Bounds = new Rectangle(this.Px(4), this.Px(4), wR - this.Px(8), this.Px(84));
                    var rSubTabs = new Rectangle(this.Px(14), _pnlHeaderChiTiet.Bottom + this.Px(2), wR - this.Px(28), this.Px(40));
                    _subTabsPhien.Bounds = rSubTabs;
                    _subTabsPhienAdmin.Bounds = rSubTabs;
                    int yList = rSubTabs.Bottom + this.Px(8);
                    _cuonChiTiet.Bounds = new Rectangle(this.Px(10), yList, wR - this.Px(20), Math.Max(60, hSplit - yList - this.Px(10)));

                    BoTriHeaderChiTiet();
                    BoTriBangTaiKhoan();
                    BoTriChiTietPhien();
                }
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private void BoTriChiTietPhien()
        {
            if (_cuonChiTiet.Width < 60) return;
            int wIn = Math.Max(160, _cuonChiTiet.Width - SystemInformation.VerticalScrollBarWidth - this.Px(12));
            int yRow = this.Px(4);
            foreach (Control c in _pnlDsPhien.Controls)
            {
                if (c is Label lbl)
                {
                    lbl.Bounds = new Rectangle(this.Px(8), this.Px(16), Math.Max(120, wIn - this.Px(16)), this.Px(64));
                    yRow = Math.Max(yRow, lbl.Bottom + this.Px(8));
                    continue;
                }
                int hCard = c is CardHoSoKhanCapAdmin kc
                    ? this.Px(kc.ChieuCaoLyTuongDp)
                    : this.Px(58);
                c.Bounds = new Rectangle(0, yRow, wIn, hCard);
                yRow += hCard + this.Px(6);
            }
            _cuonChiTiet.CapNhatKhungCuon(_pnlDsPhien, this.Px(5), wIn, yRow + this.Px(6));
        }

        private void BoTriBangTaiKhoan()
        {
            if (_cuonTk.Width < 60) return;
            int wIn = Math.Max(160, _cuonTk.Width - SystemInformation.VerticalScrollBarWidth - this.Px(10));
            int y = this.Px(2);
            foreach (Control c in _noiDungTk.Controls)
            {
                int hCard = this.Px(64);
                c.Bounds = new Rectangle(0, y, wIn, hCard);
                y += hCard + this.Px(6);
            }
            _cuonTk.CapNhatKhungCuon(_noiDungTk, this.Px(4), wIn, y + this.Px(4));
        }

        private void CapNhatVungCuonAudit()
        {
            if (_cardAudit.Width < 60) return;
            bool coPhanTrang = _phanTrangAudit.TongTrang > 1;
            _phanTrangAudit.Visible = coPhanTrang;
            int hFooter = coPhanTrang ? this.Px(46) : 0;
            _cuonAudit.Bounds = new Rectangle(
                this.Px(10),
                this.Px(44),
                Math.Max(60, _cardAudit.Width - this.Px(20)),
                Math.Max(40, _cardAudit.Height - this.Px(52) - hFooter));
            if (coPhanTrang)
            {
                _phanTrangAudit.Bounds = new Rectangle(
                    this.Px(12),
                    _cuonAudit.Bottom + this.Px(4),
                    Math.Max(120, _cardAudit.Width - this.Px(24)),
                    this.Px(38));
            }
        }

        private void BoTriBangAudit()
        {
            if (_cuonAudit.Width < 60) return;
            int wIn = Math.Max(160, _cuonAudit.Width - SystemInformation.VerticalScrollBarWidth - this.Px(12));
            int y = this.Px(4);
            foreach (Control c in _noiDungAudit.Controls)
            {
                if (c.Tag as string == "EMPTY")
                {
                    c.Bounds = new Rectangle(0, this.Px(16), wIn, this.Px(48));
                    y = c.Bottom + this.Px(8);
                    continue;
                }
                c.Bounds = new Rectangle(0, y, wIn, this.Px(46));
                y += this.Px(48);
            }
            _cuonAudit.CapNhatKhungCuon(_noiDungAudit, this.Px(5), wIn, y + this.Px(4));
        }

        private sealed class DongTaiKhoanMasterCard : Control
        {
            private readonly TaiKhoanPhienAdminItem _tk;
            private bool _selected;
            private bool _hover;

            public int UserId => _tk.UserId;

            public void DatChon(bool selected)
            {
                if (_selected == selected) return;
                _selected = selected;
                Invalidate();
            }

            public DongTaiKhoanMasterCard(TaiKhoanPhienAdminItem tk, bool selected, Action onSelect)
            {
                _tk = tk;
                _selected = selected;
                BackColor = AppTheme.NenTrang;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Click += (_, _) => onSelect();
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(9));
                Color bg = _selected ? AppTheme.ChipXanh : (_hover ? AppTheme.NenHover : AppTheme.Nen);
                Color bd = _selected ? AppTheme.Chinh : AppTheme.Vien;
                using (var br = new SolidBrush(bg)) g.FillPath(br, path);
                using (var pen = new Pen(bd, _selected ? 1.5f : 1f)) g.DrawPath(pen, path);

                int dAv = this.Px(34);
                var rAv = new Rectangle(this.Px(12), (Height - dAv) / 2, dAv, dAv);
                using (var bAv = new SolidBrush(_selected ? AppTheme.Chinh : Color.FromArgb(100, 116, 139)))
                    g.FillEllipse(bAv, rAv);
                string init = _tk.TenDangNhap.Length >= 2 ? _tk.TenDangNhap[..2].ToUpperInvariant() : "U";
                TextRenderer.DrawText(g, init, AppTheme.ChuNhoDam, rAv, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int xText = rAv.Right + this.Px(10);
                int wBadge = this.Px(82);
                int wTxt = Math.Max(80, Width - xText - wBadge - this.Px(14));

                TextRenderer.DrawText(g, _tk.TenDangNhap, AppTheme.ChuDam,
                    new Rectangle(xText, this.Px(9), wTxt, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, $"{_tk.HoTen} · {_tk.VaiTro}", AppTheme.ChuNho,
                    new Rectangle(xText, this.Px(32), wTxt, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int count = _tk.PhienOnline.Count;
                string st = count > 0 ? $"{count} thiết bị" : "Offline";
                var rB = new RectangleF(Width - wBadge - this.Px(10), (Height - this.Px(24)) / 2f, wBadge, this.Px(24));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                using (var bB = new SolidBrush(count > 0 ? Color.FromArgb(220, 252, 231) : AppTheme.NenTrang))
                    g.FillPath(bB, pB);
                TextRenderer.DrawText(g, st, AppTheme.ChuNhoDam, Rectangle.Round(rB),
                    count > 0 ? Color.FromArgb(21, 128, 61) : AppTheme.ChuPhu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class DongLichSuPhienChiTiet : Control
        {
            private readonly LichSuPhienItem _item;

            public DongLichSuPhienChiTiet(LichSuPhienItem item)
            {
                _item = item;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);
                using var p = AppTheme.DuongBoGoc(new RectangleF(1f, 1f, Width - 3f, Height - 3f), this.Px(8));
                bool active = _item.TrangThai.Contains("Đang", StringComparison.OrdinalIgnoreCase);
                using (var br = new SolidBrush(active ? Color.FromArgb(245, 250, 255) : AppTheme.Nen))
                    g.FillPath(br, p);
                using (var pen = new Pen(AppTheme.Vien, 1f))
                    g.DrawPath(pen, p);

                int wSt = this.Px(168);
                int wLeft = Math.Max(120, Width - wSt - this.Px(24));
                TextRenderer.DrawText(g, $"{_item.TenMay} · {_item.HeDieuHanh}", AppTheme.ChuDam,
                    new Rectangle(this.Px(12), this.Px(7), wLeft, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                TextRenderer.DrawText(g, $"{_item.ThoiGianDangNhap:dd/MM/yyyy HH:mm:ss} · IP: {_item.DiaChiIP}", AppTheme.ChuNho,
                    new Rectangle(this.Px(12), this.Px(30), wLeft, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

                Color fg = _item.TrangThai.Contains("cưỡng", StringComparison.OrdinalIgnoreCase)
                    ? AppTheme.Loi
                    : active ? AppTheme.ThanhCong : AppTheme.ChuPhu;
                TextRenderer.DrawText(g, _item.TrangThai, AppTheme.ChuNhoDam,
                    new Rectangle(Width - wSt - this.Px(10), this.Px(8), wSt, Height - this.Px(16)), fg,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private sealed class DongPhienChiTietAdmin : Panel, HealthClient.UI.INenChoCon
        {
            private readonly SessionInfoPayload _p;
            private readonly bool _laThietBiNay;
            private readonly FlatButton _btnForce = new();

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public DongPhienChiTietAdmin(SessionInfoPayload p, bool laThietBiNay, Action onForce)
            {
                _p = p;
                _laThietBiNay = laThietBiNay;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnForce.Text = "Đăng xuất cưỡng bức";
                _btnForce.Kieu = KieuNut.DoSang;
                _btnForce.BanKinhBo = 6;
                _btnForce.Font = AppTheme.ChuNhoDam;
                _btnForce.Visible = !laThietBiNay;
                _btnForce.Click += (_, _) => onForce();
                Controls.Add(_btnForce);

                Resize += (_, _) => _btnForce.Bounds = new Rectangle(Width - this.Px(162), (Height - this.Px(32)) / 2, this.Px(154), this.Px(32));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);
                using (var p = AppTheme.DuongBoGoc(new RectangleF(1f, 1f, Width - 3f, Height - 3f), this.Px(8)))
                {
                    using (var br = new SolidBrush(Color.FromArgb(248, 250, 252))) g.FillPath(br, p);
                    using (var pen = new Pen(AppTheme.Vien, 1f)) g.DrawPath(pen, p);
                }

                int wBadge = this.Px(104);
                if (_laThietBiNay)
                {
                    var rBadge = new Rectangle(Width - wBadge - this.Px(12), (Height - this.Px(26)) / 2, wBadge, this.Px(26));
                    using (var pB = AppTheme.DuongBoGoc(rBadge, this.Px(6)))
                    using (var bB = new SolidBrush(Color.FromArgb(220, 252, 231))) g.FillPath(bB, pB);
                    TextRenderer.DrawText(g, "Thiết bị này", AppTheme.ChuNhoDam, rBadge, Color.FromArgb(21, 128, 61),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                int rightLimit = _laThietBiNay ? Width - wBadge - this.Px(22) : _btnForce.Left;
                int wTxt = Math.Max(80, rightLimit - this.Px(20));
                TextRenderer.DrawText(g, $"{_p.TenMay} · {SessionClientService.ChuanHoaOs(_p.HeDieuHanh)}", AppTheme.ChuDam,
                    new Rectangle(this.Px(12), this.Px(7), wTxt, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, $"IP: {_p.DiaChiIP} · Đăng nhập: {_p.ThoiGianDangNhap:dd/MM HH:mm}", AppTheme.ChuNho,
                    new Rectangle(this.Px(12), this.Px(30), wTxt, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private sealed class DongAuditLog : Control
        {
            private readonly AuditLogClientItem _item;

            public DongAuditLog(AuditLogClientItem item)
            {
                _item = item;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(AppTheme.NenTrang);
                using (var pen = new Pen(Color.FromArgb(238, 242, 247), 1f))
                    g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

                TextRenderer.DrawText(g, _item.ThoiGian.ToString("dd/MM/yyyy HH:mm"), AppTheme.ChuNho,
                    new Rectangle(this.Px(4), 0, this.Px(122), Height), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _item.NguoiThucHien, AppTheme.ChuNhoDam,
                    new Rectangle(this.Px(130), 0, this.Px(110), Height), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, $"{_item.HanhDong} · {_item.DoiTuong}", AppTheme.ChuNho,
                    new Rectangle(this.Px(246), 0, Math.Max(60, Width - this.Px(254)), Height), AppTheme.Chu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class CardHoSoKhanCapAdmin : Panel, HealthClient.UI.INenChoCon
        {
            private readonly TaiKhoanPhienAdminItem _tk;
            private readonly HoSoKhanCapUserItem? _hoSo;
            private readonly bool _coThongTin;
            private readonly bool _daMoKhoa;
            private readonly bool _coCa115;
            private readonly FlatButton _btnMoKhoa = new();
            private readonly OTich _chkTestKhanCap = new();
            private readonly FlatButton _btnCopyThan = new();
            private readonly FlatButton _btnCopyKc = new();
            private readonly FlatButton _btnCopyDiaChi = new();

            public int ChieuCaoLyTuongDp => !_coThongTin ? 176 : ((!_daMoKhoa && !_coCa115) ? 454 : 376);

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(Color.FromArgb(255, 252, 240));

            public CardHoSoKhanCapAdmin(
                TaiKhoanPhienAdminItem tk,
                HoSoKhanCapUserItem? hoSo,
                bool coThongTin,
                bool daMoKhoa,
                int giayCon,
                bool coCa115,
                bool daTickTest,
                Action<bool> onToggleTestKhanCap,
                Action onMoKhoa,
                Action<string, string> onCopy)
            {
                _tk = tk;
                _hoSo = hoSo;
                _coThongTin = coThongTin;
                _daMoKhoa = daMoKhoa;
                _coCa115 = coCa115;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnMoKhoa.Text = daMoKhoa
                    ? $"Tự che lại sau {Math.Max(1, giayCon)}s"
                    : "Mở khóa thông tin cứu hộ";
                _btnMoKhoa.Kieu = daMoKhoa ? KieuNut.Vien : KieuNut.Chinh;
                _btnMoKhoa.Enabled = !daMoKhoa && ((coThongTin && (coCa115 || daTickTest)) || coCa115);
                _btnMoKhoa.BanKinhBo = 8;
                _btnMoKhoa.LucideIcon = daMoKhoa ? LucideIconKind.ShieldCheck : LucideIconKind.Lock;
                _btnMoKhoa.Font = AppTheme.ChuNhoDam;
                _btnMoKhoa.Click += (_, _) => onMoKhoa();

                _chkTestKhanCap.Text = "Xác nhận đang xử lý tình huống khẩn cấp và đồng ý ghi nhật ký truy cập";
                _chkTestKhanCap.Font = AppTheme.ChuNho;
                _chkTestKhanCap.ForeColor = AppTheme.DemoChu;
                _chkTestKhanCap.BackColor = Color.FromArgb(254, 243, 199);
                _chkTestKhanCap.Checked = daTickTest;
                _chkTestKhanCap.Visible = coThongTin && !daMoKhoa && !coCa115;
                _chkTestKhanCap.CheckedChanged += (_, _) => onToggleTestKhanCap(_chkTestKhanCap.Checked);

                bool coSdtThan = daMoKhoa && !string.IsNullOrWhiteSpace(hoSo?.SoDienThoaiNguoiThan);
                bool coSdtKc = daMoKhoa && !string.IsNullOrWhiteSpace(hoSo?.LienHeKhanCap);
                bool coDiaChi = daMoKhoa && !string.IsNullOrWhiteSpace(hoSo?.DiaChiHienTai);

                _btnCopyThan.Text = "Sao chép số";
                _btnCopyThan.Kieu = KieuNut.Vien;
                _btnCopyThan.BanKinhBo = 6;
                _btnCopyThan.Font = AppTheme.ChuNhoDam;
                _btnCopyThan.Visible = coSdtThan;
                _btnCopyThan.Click += (_, _) => onCopy("SĐT người thân", hoSo!.SoDienThoaiNguoiThan!);

                _btnCopyKc.Text = "Sao chép số";
                _btnCopyKc.Kieu = KieuNut.Vien;
                _btnCopyKc.BanKinhBo = 6;
                _btnCopyKc.Font = AppTheme.ChuNhoDam;
                _btnCopyKc.Visible = coSdtKc;
                _btnCopyKc.Click += (_, _) => onCopy("Liên hệ khẩn cấp", hoSo!.LienHeKhanCap!);

                _btnCopyDiaChi.Text = "Sao chép";
                _btnCopyDiaChi.Kieu = KieuNut.Vien;
                _btnCopyDiaChi.BanKinhBo = 6;
                _btnCopyDiaChi.Font = AppTheme.ChuNhoDam;
                _btnCopyDiaChi.Visible = coDiaChi;
                _btnCopyDiaChi.Click += (_, _) => onCopy("Địa chỉ hiện tại", hoSo!.DiaChiHienTai!);

                Controls.AddRange(new Control[] { _btnMoKhoa, _chkTestKhanCap, _btnCopyThan, _btnCopyKc, _btnCopyDiaChi });
                Resize += (_, _) => BoTriNut();
                BoTriNut();
            }

            public void CapNhatDemNguoc(int giayCon)
            {
                if (_daMoKhoa && !IsDisposed)
                    _btnMoKhoa.Text = $"Tự che lại sau {Math.Max(1, giayCon)}s";
            }

            private void BoTriNut()
            {
                int pad = this.Px(16);
                _btnMoKhoa.Bounds = new Rectangle(Math.Max(pad, Width - pad - this.Px(224)), this.Px(14), this.Px(224), this.Px(34));

                bool hienCanhBao = _coThongTin && !_daMoKhoa && !_coCa115;
                int offset = hienCanhBao ? this.Px(74) : 0;
                if (hienCanhBao)
                    _chkTestKhanCap.Bounds = new Rectangle(pad + this.Px(10), this.Px(96), Math.Max(180, Width - pad * 2 - this.Px(20)), this.Px(26));

                int xBtnCopy = Math.Max(pad, Width - pad - this.Px(106));
                int wBtnCopy = this.Px(102);
                int hBtnCopy = this.Px(28);
                _btnCopyThan.Bounds = new Rectangle(xBtnCopy, this.Px(220) + offset, wBtnCopy, hBtnCopy);
                _btnCopyKc.Bounds = new Rectangle(xBtnCopy, this.Px(260) + offset, wBtnCopy, hBtnCopy);
                _btnCopyDiaChi.Bounds = new Rectangle(xBtnCopy, this.Px(300) + offset, wBtnCopy, hBtnCopy);
            }

            private string LayGiaTri(string? val, bool nhayCam, bool laSdt)
            {
                if (string.IsNullOrWhiteSpace(val))
                    return "Chưa có dữ liệu";
                if (!_daMoKhoa)
                    return nhayCam ? KhoHoSoKhanCapUser.CheThongTin(val, laSdt) : "***";
                return val.Trim();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                var r = new RectangleF(1f, 1f, Math.Max(8f, Width - 3f), Math.Max(8f, Height - 3f));
                using (var p = AppTheme.DuongBoGoc(r, this.Px(10)))
                {
                    using (var b = new SolidBrush(Color.FromArgb(255, 252, 240)))
                        g.FillPath(b, p);
                    using (var pen = new Pen(_daMoKhoa ? AppTheme.Chinh : Color.FromArgb(245, 158, 11), 1.3f))
                        g.DrawPath(pen, p);
                }

                int pad = this.Px(16);
                int wHead = Math.Max(120, _btnMoKhoa.Left - pad - this.Px(10));
                TextRenderer.DrawText(g, "Liên hệ khẩn cấp & Hồ sơ cứu hộ", AppTheme.ChuDam,
                    new Rectangle(pad, this.Px(10), wHead, this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                string subHead = !_coThongTin
                    ? $"@{_tk.TenDangNhap} · Chưa khai báo liên hệ khẩn cấp"
                    : $"@{_tk.TenDangNhap} · Cập nhật: {_hoSo!.CapNhatLanCuoi:dd/MM/yyyy HH:mm}";
                TextRenderer.DrawText(g, subHead, AppTheme.ChuNho,
                    new Rectangle(pad, this.Px(32), wHead, this.Px(20)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                using (var pSep = new Pen(Color.FromArgb(240, 224, 180), 1f))
                    g.DrawLine(pSep, pad, this.Px(58), Width - pad, this.Px(58));

                if (!_coThongTin)
                {
                    TextRenderer.DrawText(g, "Người dùng chưa cập nhật thông tin liên hệ khẩn cấp.", AppTheme.ChuThuong,
                        new Rectangle(pad, this.Px(74), Math.Max(140, Width - pad * 2), this.Px(74)), AppTheme.ChuPhu,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    return;
                }

                bool hienCanhBao = !_daMoKhoa && !_coCa115;
                int offset = hienCanhBao ? this.Px(74) : 0;
                if (hienCanhBao)
                {
                    var rWarn = new RectangleF(pad, this.Px(64), Math.Max(120, Width - pad * 2), this.Px(68));
                    using var pW = AppTheme.DuongBoGoc(rWarn, this.Px(8));
                    using (var bW = new SolidBrush(Color.FromArgb(254, 243, 199))) g.FillPath(bW, pW);
                    using (var penW = new Pen(Color.FromArgb(245, 158, 11), 1f)) g.DrawPath(penW, pW);
                    TextRenderer.DrawText(g, "Chỉ được phép xem khi người dùng phát tín hiệu khẩn cấp 115.", AppTheme.ChuNhoDam,
                        new Rectangle(pad + this.Px(10), this.Px(67), Math.Max(100, Width - pad * 2 - this.Px(20)), this.Px(22)),
                        Color.FromArgb(146, 64, 14), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                var dongYTe = new (string Nhan, string GiaTri)[]
                {
                    ("Nhóm máu:", LayGiaTri(_hoSo?.NhomMau, true, false)),
                    ("Dị ứng thuốc:", LayGiaTri(_hoSo?.DiUng, true, false)),
                    ("Bệnh nền:", LayGiaTri(_hoSo?.BenhNen, true, false)),
                    ("Thuốc đang dùng:", LayGiaTri(_hoSo?.ThuocDangDung, true, false))
                };

                int y = this.Px(68) + offset;
                int wLbl = this.Px(150);
                int wVal = Math.Max(100, Width - pad * 2 - wLbl);
                foreach (var (nhan, giaTri) in dongYTe)
                {
                    TextRenderer.DrawText(g, nhan, AppTheme.ChuNhoDam,
                        new Rectangle(pad, y, wLbl, this.Px(26)), AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, giaTri, AppTheme.ChuThuong,
                        new Rectangle(pad + wLbl, y, wVal, this.Px(26)), AppTheme.Chu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    y += this.Px(34);
                }

                using (var pSep2 = new Pen(Color.FromArgb(240, 224, 180), 1f))
                    g.DrawLine(pSep2, pad, this.Px(208) + offset, Width - pad, this.Px(208) + offset);

                int wValKc = Math.Max(100, _btnCopyThan.Left - (pad + wLbl) - this.Px(8));
                var dongKhanCap = new (string Nhan, string GiaTri, int YRow)[]
                {
                    ("SĐT người thân:", LayGiaTri(_hoSo?.SoDienThoaiNguoiThan, true, true), this.Px(220) + offset),
                    ("Liên hệ khẩn cấp:", LayGiaTri(_hoSo?.LienHeKhanCap, true, true), this.Px(260) + offset),
                    ("Địa chỉ hiện tại:", LayGiaTri(_hoSo?.DiaChiHienTai, true, false), this.Px(300) + offset)
                };

                foreach (var (nhan, giaTri, yR) in dongKhanCap)
                {
                    TextRenderer.DrawText(g, nhan, AppTheme.ChuNhoDam,
                        new Rectangle(pad, yR, wLbl, this.Px(28)), AppTheme.CamDam,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, giaTri, _daMoKhoa ? AppTheme.ChuDam : AppTheme.ChuNho,
                        new Rectangle(pad + wLbl, yR, wValKc, this.Px(28)),
                        _daMoKhoa ? AppTheme.TieuDeMau : AppTheme.ChuPhu,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
