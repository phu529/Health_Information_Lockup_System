using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    internal enum MucMenuTrai
    {
        TrangChu,
        TraCuu,
        KhaoSatNhanh,
        BacSiTuVan,
        LichSu,
        HoSoSucKhoe,
        CaiDat,
        TroGiupFaq
    }

    /// <summary>
    /// Khung giao dien ben trong chung (Header 60px + Menu ben trai dang Dashboard 246px + Vung noi dung ben phai).
    /// Tich hop dong bo nut Chuong (mo popup Thong bao nhanh tuc thi), nut Tai khoan (mo dropdown ho so/cai dat),
    /// va nut Dang xuat mau do noi bat giong man hinh Trang chu.
    /// </summary>
    internal sealed class KhungChucNangTrai : Panel
    {
        private readonly FrmVo _shell;
        private readonly MucMenuTrai _mucActive;

        private readonly Panel _dau = new();
        private readonly Logo _logo = new();
        private readonly Label _tenApp = new();
        private readonly NutChuongHeader _btnChuong = new();
        private readonly FlatButton _btnBaoLoi = new();
        private readonly NutTaiKhoanHeader _nutTaiKhoan;
        private readonly FlatButton _btnDangXuat = new();
        private readonly BangThongBaoTruot _bangThongBao;
        private readonly BangTaiKhoanTruot _bangTaiKhoan;
        private readonly Panel _pnlBannerHost = new();
        private readonly ThanhThongBaoHeThong _bannerQuanTrong;

        private readonly Panel _than = new();
        private readonly Panel _sidebarHost = new();
        private readonly Panel _cardMenu = new();
        private readonly List<ItemMenuTrai> _itemsMenu = new();
        private readonly NutKhanCap115Sidebar _btnKhanCap115 = new();

        public Panel NoiDung { get; } = new();

        public KhungChucNangTrai(FrmVo shell, MucMenuTrai mucActive)
        {
            _shell = shell;
            _mucActive = mucActive;

            string hoTen = string.IsNullOrWhiteSpace(_shell.HoTenHienTai) ? "Người dùng" : _shell.HoTenHienTai!;
            _nutTaiKhoan = new NutTaiKhoanHeader(hoTen);
            _bangThongBao = new BangThongBaoTruot(_shell.KhoThongBaoHeThong, hienNutXemTatCa: true);
            _bangTaiKhoan = new BangTaiKhoanTruot(hoTen, _shell.TenDangNhapHienTai, hienNutDangXuat: false);
            _bannerQuanTrong = new ThanhThongBaoHeThong(choPhepXemChiTiet: true, _shell.KhoThongBaoHeThong)
            {
                CheDoCaptureKhongHoatAnh = _shell.CheDoCapture
            };

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            TaoThanhDau();
            TaoBannerQuanTrong();
            TaoSidebarTrai();

            NoiDung.Dock = DockStyle.Fill;
            NoiDung.BackColor = AppTheme.Nen;

            _than.Dock = DockStyle.Fill;
            _than.BackColor = AppTheme.Nen;
            _than.Controls.Add(NoiDung);
            _than.Controls.Add(_sidebarHost);

            Controls.Add(_than);
            Controls.Add(_pnlBannerHost);
            Controls.Add(_dau);
            Controls.Add(_bangThongBao);
            Controls.Add(_bangTaiKhoan);

            GanDongMenu(_dau);
            GanDongMenu(_pnlBannerHost);
            GanDongMenu(_sidebarHost);
            _than.MouseDown += (_, _) => DongMenuNgay();
            NoiDung.MouseDown += (_, _) => DongMenuNgay();
            Resize += (_, _) => DongMenuNgay();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _shell.KhoThongBaoHeThong.ThayDoi -= OnKhoThongBaoThayDoi;
            base.Dispose(disposing);
        }

        private void OnKhoThongBaoThayDoi()
        {
            if (IsDisposed) return;
            _btnChuong.SoChuaDoc = _shell.KhoThongBaoHeThong.SoChuaDoc;
            bool coBanner = _bannerQuanTrong.NenHienThi;
            if (_pnlBannerHost.Visible != coBanner)
                _pnlBannerHost.Visible = coBanner;
        }

        private void TaoBannerQuanTrong()
        {
            _pnlBannerHost.Dock = DockStyle.Top;
            _pnlBannerHost.Height = this.Px(64);
            _pnlBannerHost.BackColor = AppTheme.Nen;
            _pnlBannerHost.Padding = new Padding(this.Px(16), this.Px(6), this.Px(16), this.Px(2));

            _bannerQuanTrong.Dock = DockStyle.Fill;
            _bannerQuanTrong.YeuCauMoManThongBao += id =>
            {
                DongMenuNgay();
                _shell.MoTrangThongBao(id);
            };
            _bannerQuanTrong.TrangThaiHienThiThayDoi += () =>
            {
                if (!IsDisposed)
                    _pnlBannerHost.Visible = _bannerQuanTrong.NenHienThi;
            };
            _bannerQuanTrong.DaDong += () =>
            {
                if (!IsDisposed)
                    _pnlBannerHost.Visible = false;
            };

            _pnlBannerHost.Controls.Add(_bannerQuanTrong);
            _pnlBannerHost.Visible = _bannerQuanTrong.NenHienThi;
        }

        private void GanDongMenu(Control root)
        {
            if (root == _btnChuong || root == _nutTaiKhoan || root == _bangThongBao || root == _bangTaiKhoan)
                return;
            root.MouseDown += (_, _) => DongMenuNgay();
            foreach (Control c in root.Controls)
                GanDongMenu(c);
        }

        public void DongMenuNgay()
        {
            if (IsDisposed) return;
            _bangThongBao.Dong(ngayLapTuc: true);
            _bangTaiKhoan.Dong(ngayLapTuc: true);
        }

        internal IEnumerable<Control> OverlayHienThi()
        {
            if (_bangThongBao.Visible) yield return _bangThongBao;
            if (_bangTaiKhoan.Visible) yield return _bangTaiKhoan;
        }

        internal void MoThongBaoNgayChoCapture()
        {
            _bangTaiKhoan.Dong(ngayLapTuc: true);
            _bangThongBao.MoNgayChoCapture(ViTriThongBao());
        }

        internal void MoTaiKhoanNgayChoCapture()
        {
            _bangThongBao.Dong(ngayLapTuc: true);
            _bangTaiKhoan.MoNgayChoCapture(ViTriTaiKhoan());
        }

        private Point ViTriThongBao()
        {
            int x = Math.Clamp(_btnChuong.Right - _bangThongBao.Width, this.Px(12), Math.Max(this.Px(12), Width - _bangThongBao.Width - this.Px(12)));
            return new Point(x, _dau.Bottom + this.Px(4));
        }

        private Point ViTriTaiKhoan()
        {
            int x = Math.Clamp(_nutTaiKhoan.Right - _bangTaiKhoan.Width, this.Px(12), Math.Max(this.Px(12), Width - _bangTaiKhoan.Width - this.Px(12)));
            return new Point(x, _dau.Bottom + this.Px(4));
        }

        private void ChuyenTrangThaiThongBao()
        {
            _bangTaiKhoan.Dong(ngayLapTuc: true);
            if (_bangThongBao.DangMo) _bangThongBao.Dong();
            else _bangThongBao.Mo(ViTriThongBao());
        }

        private void ChuyenTrangThaiTaiKhoan()
        {
            _bangThongBao.Dong(ngayLapTuc: true);
            if (_bangTaiKhoan.DangMo) _bangTaiKhoan.Dong();
            else _bangTaiKhoan.Mo(ViTriTaiKhoan());
        }

        private void TaoThanhDau()
        {
            _dau.Dock = DockStyle.Top;
            _dau.Height = this.Px(60);
            _dau.BackColor = AppTheme.NenTrang;
            _dau.Paint += (_, e) =>
            {
                using var pen = new Pen(AppTheme.Vien, 1f);
                e.Graphics.DrawLine(pen, 0, _dau.Height - 1, _dau.Width, _dau.Height - 1);
            };

            _logo.Size = new Size(this.Px(30), this.Px(30));
            _logo.Location = new Point(this.Px(22), this.Px(15));
            _logo.Click += (_, _) => _shell.HienKhoiDau(0);

            _tenApp.AutoSize = false;
            _tenApp.UseMnemonic = false;
            _tenApp.Text = "Hệ thống tra cứu sức khỏe";
            _tenApp.Font = AppTheme.ChuMuc;
            _tenApp.ForeColor = AppTheme.TieuDeMau;
            _tenApp.BackColor = AppTheme.NenTrang;
            _tenApp.TextAlign = ContentAlignment.MiddleLeft;
            _tenApp.Cursor = Cursors.Hand;
            _tenApp.Bounds = new Rectangle(this.Px(60), 0, this.Px(260), this.Px(58));
            _tenApp.Click += (_, _) => _shell.HienKhoiDau(0);

            _btnChuong.Size = new Size(this.Px(38), this.Px(38));
            _btnChuong.SoChuaDoc = _shell.KhoThongBaoHeThong.SoChuaDoc;
            _btnChuong.Click += (_, _) => ChuyenTrangThaiThongBao();

            _shell.KhoThongBaoHeThong.ThayDoi += OnKhoThongBaoThayDoi;
            _bangThongBao.TrangThaiDocThayDoi += () =>
            {
                if (!IsDisposed) _btnChuong.SoChuaDoc = _shell.KhoThongBaoHeThong.SoChuaDoc;
            };
            _bangThongBao.YeuCauThuPhatTinAdmin += () =>
            {
                DongMenuNgay();
                _shell.PhatTinAdminThuNghiem();
            };
            _bangThongBao.YeuCauXemTatCa += () =>
            {
                DongMenuNgay();
                _shell.MoTrangThongBao();
            };

            _btnBaoLoi.Text = "Báo lỗi";
            _btnBaoLoi.Kieu = KieuNut.Vien;
            _btnBaoLoi.BanKinhBo = 8;
            _btnBaoLoi.Font = AppTheme.ChuNhoDam;
            _btnBaoLoi.Size = new Size(this.Px(82), this.Px(36));
            _btnBaoLoi.Click += (_, _) =>
            {
                DongMenuNgay();
                HopThoaiThongBao.HienKhoaTinhNang(FindForm(), "Báo lỗi & Góp ý");
            };

            _nutTaiKhoan.Height = this.Px(38);
            _nutTaiKhoan.Click += (_, _) => ChuyenTrangThaiTaiKhoan();

            _bangTaiKhoan.YeuCauTinhNangKhoa += ten =>
            {
                DongMenuNgay();
                HopThoaiThongBao.HienKhoaTinhNang(FindForm(), ten);
            };
            _bangTaiKhoan.DangXuatClick += () => _shell.DangXuat();

            _btnDangXuat.Text = "Đăng xuất";
            _btnDangXuat.Kieu = KieuNut.DoSang;
            _btnDangXuat.BanKinhBo = 8;
            _btnDangXuat.LucideIcon = LucideIconKind.LogOut;
            _btnDangXuat.Font = AppTheme.ChuNhoDam;
            _btnDangXuat.Size = new Size(this.Px(116), this.Px(36));
            _btnDangXuat.Click += (_, _) =>
            {
                DongMenuNgay();
                _shell.DangXuat();
            };

            _dau.Controls.AddRange(new Control[] { _logo, _tenApp, _btnChuong, _btnBaoLoi, _nutTaiKhoan, _btnDangXuat });
            _dau.Resize += (_, _) => BoTriThanhDau();
            BoTriThanhDau();
        }

        private void BoTriThanhDau()
        {
            if (IsDisposed || _dau.Width < 200) return;

            int padR = this.Px(22);
            int gap = this.Px(8);
            int x = _dau.Width - padR;

            _btnDangXuat.Location = new Point(x - _btnDangXuat.Width, (_dau.Height - _btnDangXuat.Height) / 2);
            x = _btnDangXuat.Left - gap;

            int minW = this.Px(140);
            int maxW = Math.Max(minW, Math.Min(this.Px(240), _dau.Width - _tenApp.Right - this.Px(260)));
            int wTaiKhoan = Math.Clamp(_nutTaiKhoan.DoRongLyTuong(), minW, maxW);
            _nutTaiKhoan.Size = new Size(wTaiKhoan, this.Px(38));
            _nutTaiKhoan.Location = new Point(x - wTaiKhoan, (_dau.Height - _nutTaiKhoan.Height) / 2);
            x = _nutTaiKhoan.Left - gap;

            _btnBaoLoi.Location = new Point(x - _btnBaoLoi.Width, (_dau.Height - _btnBaoLoi.Height) / 2);
            x = _btnBaoLoi.Left - gap;

            _btnChuong.Location = new Point(x - _btnChuong.Width, (_dau.Height - _btnChuong.Height) / 2);
        }

        private void TaoSidebarTrai()
        {
            _sidebarHost.Dock = DockStyle.Left;
            _sidebarHost.Width = this.Px(246);
            _sidebarHost.BackColor = AppTheme.Nen;

            _cardMenu.BackColor = AppTheme.NenTrang;
            _cardMenu.Paint += (_, e) =>
            {
                if (_cardMenu.Width < 10 || _cardMenu.Height < 10) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.Nen);
                var rect = new RectangleF(1.0f, 1.0f, _cardMenu.Width - 2.5f, _cardMenu.Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(rect, this.Px(12));
                using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, path);
                using (var p = new Pen(Color.FromArgb(216, 226, 238), 1.3f)) g.DrawPath(p, path);
            };

            void ThemMuc(MucMenuTrai muc, LucideIconKind icon, string label, bool laMucCon, bool daKhoa, Action onClick, bool vachNganTren = false)
            {
                bool active = muc == _mucActive;
                Color accent = muc == MucMenuTrai.KhaoSatNhanh ? AppTheme.Phu : AppTheme.Chinh;
                Color accentBg = muc == MucMenuTrai.KhaoSatNhanh ? AppTheme.ChipMint : Color.FromArgb(230, 240, 253);

                var item = new ItemMenuTrai(icon, label, active, laMucCon, daKhoa, accent, accentBg, vachNganTren);
                item.Click += (_, _) =>
                {
                    DongMenuNgay();
                    onClick();
                };
                _itemsMenu.Add(item);
                _cardMenu.Controls.Add(item);
            }

            ThemMuc(MucMenuTrai.TrangChu, LucideIconKind.Home, "Trang chủ", false, false, () => _shell.HienKhoiDau(0));
            ThemMuc(MucMenuTrai.TraCuu, LucideIconKind.Search, "Tra cứu", false, false, () => _shell.MoTrangTraCuu());
            ThemMuc(MucMenuTrai.KhaoSatNhanh, LucideIconKind.ClipboardList, "Khảo sát nhanh", true, false, () => _shell.MoTrangKhaoSatNhanh());
            ThemMuc(MucMenuTrai.BacSiTuVan, LucideIconKind.Users, "Bác sĩ & Tư vấn", false, true, () => ThongBaoKhoa("Bác sĩ & Tư vấn"), vachNganTren: true);
            ThemMuc(MucMenuTrai.LichSu, LucideIconKind.Clock, "Lịch sử", false, true, () => ThongBaoKhoa("Lịch sử tra cứu"));
            ThemMuc(MucMenuTrai.HoSoSucKhoe, LucideIconKind.User, "Hồ sơ sức khỏe", false, true, () => ThongBaoKhoa("Hồ sơ sức khỏe & QR"));
            ThemMuc(MucMenuTrai.CaiDat, LucideIconKind.Settings, "Cài đặt", false, true, () => ThongBaoKhoa("Cài đặt thiết bị & tự đăng xuất"), vachNganTren: true);
            ThemMuc(MucMenuTrai.TroGiupFaq, LucideIconKind.HelpCircle, "Trợ giúp / FAQ", false, false, () => _shell.HienKhoiDau(2));

            _btnKhanCap115.Click += (_, _) =>
            {
                DongMenuNgay();
                _shell.MoHopThoaiKhanCap115();
            };
            _cardMenu.Controls.Add(_btnKhanCap115);

            _sidebarHost.Controls.Add(_cardMenu);
            _sidebarHost.Resize += (_, _) => BoTriSidebar();
            BoTriSidebar();
        }

        private void ThongBaoKhoa(string tenMuc)
        {
            HopThoaiThongBao.HienKhoaTinhNang(FindForm(), tenMuc);
        }

        private void BoTriSidebar()
        {
            if (IsDisposed || _sidebarHost.Width < 60 || _sidebarHost.Height < 60) return;

            int padL = this.Px(16);
            int padR = this.Px(6);
            int padY = this.Px(14);
            int wCard = Math.Max(140, _sidebarHost.Width - padL - padR);
            int wItem = Math.Max(100, wCard - this.Px(16));

            int y = this.Px(10);
            foreach (var it in _itemsMenu)
            {
                if (it.VachNganTren) y += this.Px(10);
                int hIt = it.LaMucCon ? this.Px(36) : this.Px(40);
                it.Bounds = new Rectangle(this.Px(8), y, wItem, hIt);
                y += hIt + this.Px(3);
            }

            int h115 = this.Px(58);
            int maxAvailH = Math.Max(y + this.Px(16) + h115, _sidebarHost.Height - padY * 2);
            int hCard = Math.Min(maxAvailH, Math.Max(y + this.Px(18) + h115, this.Px(486)));
            _cardMenu.Bounds = new Rectangle(padL, padY, wCard, hCard);

            int y115 = Math.Max(y + this.Px(10), hCard - h115 - this.Px(12));
            _btnKhanCap115.Bounds = new Rectangle(this.Px(10), y115, wCard - this.Px(20), h115);
        }

        private sealed class NutKhanCap115Sidebar : Control
        {
            private bool _hover;
            private bool _down;

            public NutKhanCap115Sidebar()
            {
                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                AccessibleName = "Khẩn cấp 115";
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 40 || Height < 24) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                // Vien ngoai mem nhe de nut Khan cap 115 tach biet va de nhin trong truong hop nguy hiem
                Color nen = _down ? Color.FromArgb(153, 27, 27)
                    : (_hover ? Color.FromArgb(185, 28, 28) : Color.FromArgb(220, 38, 38));
                var rOuter = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
                using (var pOut = AppTheme.DuongBoGoc(rOuter, this.Px(10)))
                {
                    using (var b = new SolidBrush(nen))
                        g.FillPath(b, pOut);
                    using (var pen = new Pen(Color.FromArgb(254, 202, 202), 1.6f))
                        g.DrawPath(pen, pOut);
                }

                int dIc = this.Px(34);
                int xIc = this.Px(11);
                var rIc = new RectangleF(xIc, (Height - dIc) / 2f, dIc, dIc);
                using (var bCircle = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
                    g.FillEllipse(bCircle, rIc);
                int szIc = this.Px(19);
                LucideIcons.Draw(g, LucideIconKind.Siren,
                    new RectangleF(rIc.X + (dIc - szIc) / 2f, rIc.Y + (dIc - szIc) / 2f, szIc, szIc),
                    Color.White, 2.15f);

                int xTxt = xIc + dIc + this.Px(10);
                int wTxt = Math.Max(40, Width - xTxt - this.Px(8));
                TextRenderer.DrawText(g, "KHẨN CẤP 115", AppTheme.ChuDam,
                    new Rectangle(xTxt, this.Px(8), wTxt, this.Px(22)),
                    Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "Sơ cứu & Thẻ QR y tế", AppTheme.ChuNho,
                    new Rectangle(xTxt, this.Px(31), wTxt, this.Px(19)),
                    Color.FromArgb(254, 226, 226),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class ItemMenuTrai : Control
        {
            private readonly LucideIconKind _icon;
            private readonly bool _active;
            private readonly bool _daKhoa;
            private readonly Color _accent;
            private readonly Color _accentBg;
            private bool _hover;
            private float _hoverT, _tuHover;
            private readonly Stopwatch _sw = new();
            private readonly System.Windows.Forms.Timer _nhip = new() { Interval = 16 };

            public bool LaMucCon { get; }
            public bool VachNganTren { get; }

            public ItemMenuTrai(
                LucideIconKind icon, string text, bool active, bool laMucCon, bool daKhoa,
                Color accent, Color accentBg, bool vachNganTren)
            {
                _icon = icon;
                Text = text;
                _active = active;
                LaMucCon = laMucCon;
                _daKhoa = daKhoa;
                _accent = accent;
                _accentBg = accentBg;
                VachNganTren = vachNganTren;

                Cursor = Cursors.Hand;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _nhip.Tick += (_, _) =>
                {
                    if (IsDisposed) { _nhip.Stop(); return; }
                    float t = Math.Clamp(_sw.ElapsedMilliseconds / 100f, 0f, 1f);
                    _hoverT = _tuHover + ((_hover ? 1f : 0f) - _tuHover) * AppTheme.EaseOutCubic(t);
                    if (t >= 1f) { _hoverT = _hover ? 1f : 0f; _nhip.Stop(); }
                    Invalidate();
                };
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { _nhip.Stop(); _nhip.Dispose(); }
                base.Dispose(disposing);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                _hover = true;
                if (Visible && IsHandleCreated && SystemInformation.UIEffectsEnabled)
                { _tuHover = _hoverT; _sw.Restart(); _nhip.Start(); }
                else { _hoverT = 1f; Invalidate(); }
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _hover = false;
                if (Visible && IsHandleCreated && SystemInformation.UIEffectsEnabled)
                { _tuHover = _hoverT; _sw.Restart(); _nhip.Start(); }
                else { _hoverT = 0f; Invalidate(); }
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 12 || Height < 12) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                if (VachNganTren)
                {
                    using var penSep = new Pen(AppTheme.Vien, 1f);
                    g.DrawLine(penSep, this.Px(6), 0, Width - this.Px(6), 0);
                }

                int xBox = LaMucCon ? this.Px(16) : 0;
                int wBox = Width - xBox;

                if (LaMucCon)
                {
                    using var pGuide = new Pen(_active ? _accent : AppTheme.VienO, 1.6f);
                    g.DrawLine(pGuide, this.Px(8), 0, this.Px(8), Height / 2);
                    g.DrawLine(pGuide, this.Px(8), Height / 2, xBox - this.Px(2), Height / 2);
                }

                Color nen = _active ? _accentBg : AppTheme.Tron(AppTheme.NenTrang, AppTheme.NenHover, _hoverT);
                var rect = new RectangleF(xBox + 1.0f, 1.5f, Math.Max(4f, wBox - 2.5f), Math.Max(4f, Height - 3.5f));
                using (var path = AppTheme.DuongBoGoc(rect, this.Px(8)))
                {
                    using (var b = new SolidBrush(nen)) g.FillPath(b, path);
                    if (_active)
                    {
                        using var penAct = new Pen(Color.FromArgb(90, _accent), 1.25f);
                        g.DrawPath(penAct, path);
                    }
                }

                if (_active)
                {
                    var rBar = new RectangleF(xBox + this.Px(2), this.Px(7), this.Px(4), Height - this.Px(14));
                    using var pBar = AppTheme.DuongBoGoc(rBar, this.Px(2));
                    using var bBar = new SolidBrush(_accent);
                    g.FillPath(bBar, pBar);
                }

                int szIc = this.Px(LaMucCon ? 16 : 18);
                int xIc = xBox + this.Px(12);
                Color mauIc = _active ? _accent : (_daKhoa ? AppTheme.ChuMo : AppTheme.ChuPhu);
                LucideIcons.Draw(g, _icon, new RectangleF(xIc, (Height - szIc) / 2f, szIc, szIc), mauIc, 1.9f);

                int wLock = _daKhoa ? this.Px(20) : 0;
                if (_daKhoa)
                {
                    int szLk = this.Px(12);
                    LucideIcons.Draw(g, LucideIconKind.Lock,
                        new RectangleF(Width - this.Px(18), (Height - szLk) / 2f, szLk, szLk),
                        AppTheme.ChuMo, 1.8f);
                }

                int xText = xIc + szIc + this.Px(10);
                Font fText = _active ? AppTheme.ChuDam : (LaMucCon ? AppTheme.ChuNhoDam : AppTheme.ChuThuong);
                Color mauText = _active ? _accent : (_daKhoa ? AppTheme.ChuPhu : AppTheme.TieuDeMau);
                TextRenderer.DrawText(g, Text, fText,
                    new Rectangle(xText, 0, Math.Max(30, Width - xText - wLock - this.Px(6)), Height),
                    mauText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
