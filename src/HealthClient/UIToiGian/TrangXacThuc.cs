using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    // Khung chung cho Dang nhap va Dang ky Ban 6:
    //  - Nen gradient xanh sang dong nhat lan rong ca 2 ben (khong chia doi che man hinh)
    //  - Cot form ben phai nam trong khung the trang mem (the noi nhe), bo goc 14px, padding thoang
    //  - TaoTieuDe cao 48px, TaoMoTa cao 34px de khong bao gio bi che khuat dau tieng Viet.
    internal abstract class TrangXacThuc : UserControl, ITrang
    {
        protected readonly FrmVo Shell;
        protected readonly BrandPanel Trai = new();
        protected readonly PanelCuonNenCoDinh Phai = new();
        protected readonly Panel TheForm = new();
        protected readonly Panel Cot = new();
        protected readonly TabSwitch Tab = new("Đăng nhập", "Đăng ký");
        private readonly TheGoiYNoi _goiYNoi = new();
        private readonly int _chiSoTab;
        private int _tabTruoc;
        private bool _dangBoTri;
        private Bitmap? _cachedBg;
        private Size _cachedBgSize;
        private string _cachedBgKey = string.Empty;

        protected bool CheDoNenQuanTri { get; set; }
        protected virtual bool ChoPhepCuonPhai => true;
        protected virtual void OnSauKhiResize() { }
        protected void AnGoiYNoi() => _goiYNoi.An();

        protected void CapNhatNenXacThuc()
        {
            _cachedBgKey = string.Empty;
            Trai.Invalidate();
            Phai.Invalidate();
            TheForm.Invalidate();
        }

        public virtual IButtonControl? NutMacDinh => null;
        public virtual FormField? OBatDau => null;

        private static void BatDoubleBuffer(Control c) =>
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(c, true);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cachedBg?.Dispose();
                _cachedBg = null;
            }
            base.Dispose(disposing);
        }

        private Bitmap? LayHoacVeNenCached(int wTong, int hTong)
        {
            if (wTong < 4 || hTong < 4) return null;
            string key = $"{CheDoNenQuanTri}|{AppTheme.NenGradTren.ToArgb()}|{AppTheme.NenGradDuoi.ToArgb()}|{AppTheme.Chinh.ToArgb()}";
            if (_cachedBg != null && _cachedBgSize.Width == wTong && _cachedBgSize.Height == hTong && _cachedBgKey == key)
                return _cachedBg;

            _cachedBg?.Dispose();
            using (var bmp = new Bitmap(wTong, hTong))
            using (var gb = Graphics.FromImage(bmp))
            {
                gb.SmoothingMode = SmoothingMode.AntiAlias;
                Color cTren = CheDoNenQuanTri ? Color.FromArgb(247, 251, 255) : AppTheme.NenGradTren;
                Color cDuoi = CheDoNenQuanTri ? Color.FromArgb(234, 244, 255) : AppTheme.NenGradDuoi;
                using (var bg = new LinearGradientBrush(new Point(0, 0), new Point(wTong, hTong), cTren, cDuoi))
                    gb.FillRectangle(bg, 0, 0, wTong, hTong);

                Color w1 = CheDoNenQuanTri ? Color.FromArgb(215, 227, 240, 255) : Color.FromArgb(46, 198, 222, 250);
                Color w2 = CheDoNenQuanTri ? Color.FromArgb(145, 214, 234, 255) : Color.FromArgb(36, 180, 212, 248);
                using (var bWave1 = new SolidBrush(w1))
                    gb.FillEllipse(bWave1, -wTong * 0.10f, hTong * 0.62f, wTong * 0.72f, hTong * 0.66f);
                using (var bWave2 = new SolidBrush(w2))
                    gb.FillEllipse(bWave2, wTong * 0.56f, -hTong * 0.16f, wTong * 0.62f, hTong * 0.68f);
                _cachedBg = (Bitmap)bmp.Clone();
            }
            _cachedBgSize = new Size(wTong, hTong);
            _cachedBgKey = key;
            return _cachedBg;
        }

        private void VeNenToanManXacThuc(Graphics g, Control ctrl)
        {
            int wTong = Math.Max(1, Width);
            int hTong = Math.Max(1, Height);
            Point pt = PointToClient(ctrl.PointToScreen(Point.Empty));
            Bitmap? cached = LayHoacVeNenCached(wTong, hTong);
            if (cached != null)
            {
                g.DrawImageUnscaled(cached, -pt.X, -pt.Y);
                return;
            }

            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(-pt.X, -pt.Y);
            using (var bg = new LinearGradientBrush(
                       new Point(0, 0), new Point(wTong, hTong),
                       AppTheme.NenGradTren, AppTheme.NenGradDuoi))
                g.FillRectangle(bg, 0, 0, wTong, hTong);
            g.Restore(st);
        }

        protected TrangXacThuc(FrmVo shell, int chiSoTab, int tabTruoc = -1, int chieuRongCot = 440)
        {
            Shell = shell;
            _chiSoTab = chiSoTab;
            _tabTruoc = tabTruoc;

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;

            Trai.Dock = DockStyle.Left;
            int wShell = Math.Max(shell.ClientSize.Width, this.Px(900));
            Trai.Width = Math.Max(this.Px(340), Math.Min(this.Px(500), (int)(wShell * 0.44)));
            Trai.VeNenChung = VeNenToanManXacThuc;
            Trai.QuayVeClick += (_, _) => Shell.HienKhoiDau();

            Phai.Dock = DockStyle.Fill;
            Phai.BackColor = AppTheme.Nen;
            Phai.AutoScroll = true;
            Phai.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                VeNenToanManXacThuc(g, Phai);

                int wV = Math.Max(1, Phai.ClientSize.Width);
                int hV = Math.Max(1, Phai.ClientSize.Height);
                Rectangle vungTheCam = TheForm.Bounds;
                vungTheCam.Inflate(this.Px(12), this.Px(12));
                if (CheDoNenQuanTri)
                    HoaTietYTeNen.VeNenQuanTriPhai(g, wV, hV, Phai.DpiScale(), vungTheCam);
                else
                    HoaTietYTeNen.VeNenXacThucPhai(g, wV, hV, Phai.DpiScale(), vungTheCam);
            };

            TheForm.BackColor = AppTheme.NenTrang;
            BatDoubleBuffer(TheForm);
            TheForm.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                VeNenToanManXacThuc(g, TheForm);
                if (CheDoNenQuanTri)
                {
                    var rSh = new RectangleF(2.5f, 3.5f, TheForm.Width - 5f, TheForm.Height - 5f);
                    using var pSh = AppTheme.DuongBoGoc(rSh, this.Px(16));
                    using var bSh = new SolidBrush(Color.FromArgb(16, 37, 99, 235));
                    g.FillPath(bSh, pSh);
                }
                var r = new RectangleF(1.0f, 1.0f, TheForm.Width - 2.5f, TheForm.Height - 2.5f);
                using var path = AppTheme.DuongBoGoc(r, this.Px(CheDoNenQuanTri ? 16 : 14));
                using var bg = new SolidBrush(AppTheme.NenTrang);
                Color cBorder = CheDoNenQuanTri ? Color.FromArgb(216, 230, 248) : Color.FromArgb(190, AppTheme.Vien);
                using var pen = new Pen(cBorder, CheDoNenQuanTri ? 1.35f : 1.2f);
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
            };

            Cot.BackColor = AppTheme.NenTrang;
            Cot.Width = this.Px(chieuRongCot);

            Tab.DatChiSoKhongTruot((tabTruoc >= 0 && tabTruoc != chiSoTab) ? tabTruoc : chiSoTab);
            Tab.Bounds = new Rectangle(0, 0, Cot.Width, this.Px(46));
            Tab.DuocChon += i => { if (i == 0) Shell.HienDangNhap(); else Shell.HienDangKy(); };
            Cot.Controls.Add(Tab);

            TheForm.Controls.Add(Cot);
            Phai.Controls.Add(TheForm);
            Phai.Controls.Add(_goiYNoi);
            Phai.Resize += (_, _) =>
            {
                if (_dangBoTri) return;
                _goiYNoi.An();
                OnSauKhiResize();
                CanGiua();
            };
            Phai.MouseDown += (_, _) => _goiYNoi.An();
            TheForm.MouseDown += (_, _) => _goiYNoi.An();
            Cot.MouseDown += (_, _) => _goiYNoi.An();
            Phai.Scroll += (_, _) => { _goiYNoi.An(); Phai.Invalidate(false); };

            Controls.Add(Phai);
            Controls.Add(Trai);

            Resize += (_, _) =>
            {
                if (_dangBoTri) return;
                _dangBoTri = true;
                bool doiRongTrai = false;
                SuspendLayout();
                try
                {
                    int wTraiMoi = Math.Max(this.Px(340), Math.Min(this.Px(500), (int)(Width * 0.44)));
                    if (Trai.Width != wTraiMoi)
                    {
                        Trai.Width = wTraiMoi;
                        doiRongTrai = true;
                    }
                }
                finally
                {
                    ResumeLayout(true);
                    _dangBoTri = false;
                }
                PerformLayout();
                _goiYNoi.An();
                OnSauKhiResize();
                CanGiua();
                if (doiRongTrai)
                {
                    Trai.Invalidate();
                    Phai.Invalidate();
                }
            };
        }

        public void HoanTatChuyenMan()
        {
            if (IsDisposed) return;
            if (_tabTruoc >= 0 && _tabTruoc != _chiSoTab)
            {
                if (Visible && IsHandleCreated)
                    Tab.TruotTu(_tabTruoc, _chiSoTab);
                else
                    Tab.DatChiSoKhongTruot(_chiSoTab);
                _tabTruoc = -1;
            }
            else
            {
                Tab.DatChiSoKhongTruot(_chiSoTab);
            }
        }

        protected void CanGiua()
        {
            int padTheX = this.Px(28);
            int padTheY = this.Px(12);
            Size targetFormSize = new(Cot.Width + padTheX * 2, Cot.Height + padTheY * 2);
            Point targetCotLoc = new(padTheX, padTheY);

            int leDoc = this.Px(10);
            int wCan = targetFormSize.Width + this.Px(28);
            bool canDoc = ChoPhepCuonPhai && (targetFormSize.Height + leDoc * 2 > Phai.ClientSize.Height + 2);
            bool canNgang = ChoPhepCuonPhai && (wCan > Phai.ClientSize.Width + 2);
            bool muonCuon = canDoc || canNgang;
            Size targetMinScroll = muonCuon
                ? new Size(canNgang ? wCan : 0, canDoc ? (targetFormSize.Height + leDoc * 2) : 0)
                : Size.Empty;

            if (Phai.AutoScroll != muonCuon) Phai.AutoScroll = muonCuon;
            if (Phai.AutoScrollMinSize != targetMinScroll) Phai.AutoScrollMinSize = targetMinScroll;

            int left = Math.Max(this.Px(14), (Phai.ClientSize.Width - targetFormSize.Width) / 2) + (muonCuon ? Phai.AutoScrollPosition.X : 0);
            int top = Math.Max(leDoc, (Phai.ClientSize.Height - targetFormSize.Height) / 2) + (muonCuon ? Phai.AutoScrollPosition.Y : 0);
            Rectangle newFormBounds = new(new Point(left, top), targetFormSize);

            bool changed = TheForm.Bounds != newFormBounds;
            if (Cot.Location != targetCotLoc) Cot.Location = targetCotLoc;
            if (changed)
            {
                TheForm.Bounds = newFormBounds;
                Phai.Invalidate(false);
            }
        }

        protected void GanGoiY(FormField o, string tieuDe, params string[] dong)
        {
            o.TieuDeGoiY = tieuDe;
            o.NoiDungGoiY = dong;

            Rectangle VungIconTrongPhai()
            {
                Rectangle ic = o.LayVungIconGoiY();
                int ox = ic.Left;
                int oy = ic.Top;
                for (Control? p = o; p != null && p != Phai; p = p.Parent)
                {
                    ox += p.Left;
                    oy += p.Top;
                }
                return new Rectangle(ox, oy, ic.Width, ic.Height);
            }

            o.GoiYHoverChanged += (_, dangHover) =>
            {
                if (dangHover)
                {
                    if (!_goiYNoi.DangGhim)
                        _goiYNoi.HienTai(Phai, VungIconTrongPhai(), tieuDe, dong, ghim: false);
                }
                else
                {
                    _goiYNoi.HenAnNeuKhongGhim();
                }
            };

            o.GoiYClicked += (_, _) =>
            {
                if (_goiYNoi.Visible && _goiYNoi.DangGhim)
                    _goiYNoi.An();
                else
                    _goiYNoi.HienTai(Phai, VungIconTrongPhai(), tieuDe, dong, ghim: true);
            };

            o.Enter += (_, _) =>
            {
                if (_goiYNoi.DangGhim) _goiYNoi.An();
            };
        }

        protected Label TaoTieuDe(string chu, int y) => new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Font = AppTheme.TieuDe,
            ForeColor = AppTheme.TieuDeMau,
            Text = chu,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(0, y, Cot.Width, this.Px(46))
        };

        protected Label TaoMoTa(string chu, int y, int cao = 34) => new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Font = AppTheme.ChuThuong,
            ForeColor = AppTheme.ChuPhu,
            Text = chu,
            TextAlign = ContentAlignment.TopLeft,
            Bounds = new Rectangle(0, y, Cot.Width, this.Px(cao))
        };

        protected void ThemDongLienKet(string chu, string lienKet, int y, Action khiBam)
        {
            var dong = new DongLienKet(chu, lienKet, khiBam)
            {
                Bounds = new Rectangle(0, y, Cot.Width, this.Px(28)),
                BackColor = AppTheme.NenTrang
            };
            Cot.Controls.Add(dong);
        }

        private sealed class DongLienKet : Control
        {
            private readonly string _chu;
            private readonly string _lienKet;
            private readonly Action _khiBam;
            private Rectangle _vungLink;
            private bool _hoverLink;

            public DongLienKet(string chu, string lienKet, Action khiBam)
            {
                _chu = chu;
                _lienKet = lienKet;
                _khiBam = khiBam;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            private void TinhVung(Graphics g, out int xChu, out int wChu, out int xLink, out int wLink)
            {
                const TextFormatFlags co = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
                wChu = TextRenderer.MeasureText(g, _chu, AppTheme.ChuThuong, Size.Empty, co).Width;
                wLink = TextRenderer.MeasureText(g, _lienKet, AppTheme.ChuDam, Size.Empty, co).Width;
                int gap = this.Px(6);
                int tong = wChu + gap + wLink;
                xChu = Math.Max(0, (Width - tong) / 2);
                xLink = xChu + wChu + gap;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool tren = _vungLink.Contains(e.Location);
                if (tren != _hoverLink)
                {
                    _hoverLink = tren;
                    Cursor = tren ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoverLink)
                {
                    _hoverLink = false;
                    Cursor = Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (_vungLink.Contains(e.Location))
                    _khiBam();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

                TinhVung(g, out int xChu, out int wChu, out int xLink, out int wLink);

                const TextFormatFlags co = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                           TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

                TextRenderer.DrawText(g, _chu, AppTheme.ChuThuong,
                    new Rectangle(xChu, 0, wChu + this.Px(2), Height), AppTheme.ChuPhu, co);

                Color mauLink = _hoverLink ? AppTheme.ChinhSang : AppTheme.Chinh;
                TextRenderer.DrawText(g, _lienKet, AppTheme.ChuDam,
                    new Rectangle(xLink, 0, wLink + this.Px(2), Height), mauLink, co);

                int hLink = TextRenderer.MeasureText(g, _lienKet, AppTheme.ChuDam, Size.Empty, TextFormatFlags.NoPadding).Height;
                _vungLink = new Rectangle(xLink - this.Px(2), 0, wLink + this.Px(6), Height);

                if (_hoverLink)
                {
                    float yGach = (Height + hLink) / 2f + this.Px(1);
                    using var p = new Pen(mauLink, 1.4f);
                    g.DrawLine(p, xLink, yGach, xLink + wLink, yGach);
                }
            }
        }

        internal void CuonFormPhaiChoCapture(int yOffset)
        {
            Phai.PerformLayout();
            Application.DoEvents();
            Phai.AutoScrollPosition = new Point(0, Math.Max(0, yOffset));
            Phai.Invalidate();
            Application.DoEvents();
        }

        // Panel cuon vo hieu hoa lem nen bit-blit cua Windows khi cuon: luon ve lai nen gradient/hoa tiet theo viewport.
        protected sealed class PanelCuonNenCoDinh : Panel
        {
            private const int WM_HSCROLL = 0x0114;
            private const int WM_VSCROLL = 0x0115;
            private const int WM_MOUSEWHEEL = 0x020A;

            public PanelCuonNenCoDinh()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnScroll(ScrollEventArgs se)
            {
                base.OnScroll(se);
                Invalidate(false);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                Invalidate(false);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_VSCROLL || m.Msg == WM_HSCROLL || m.Msg == WM_MOUSEWHEEL)
                    Invalidate(false);
            }
        }
    }
}
