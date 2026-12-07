using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    internal enum KieuNut
    {
        Chinh,
        Vien,
        Nhat,
        Chu,
        DoSang
    }

    // Nut Ban 8:
    //  - Them TextFormatFlags.NoPrefix de ky tu '&' khong bao gio bi bien thanh gach chan '_'
    //  - Ho tro MauChuTuyChinh (vd nut "Trang chu" mau den than dam)
    //  - Ho tro BanKinhBo tuy chinh va hover 100ms nhanh gon.
    internal class FlatButton : Button
    {
        private const int ThoiGianHoverMs = 75;

        private bool _hover, _down, _dangXuLy;
        private float _goc, _hoverT, _tuHover;
        private readonly Stopwatch _dongHoHover = new();
        private System.Windows.Forms.Timer? _nhipHover;
        private System.Windows.Forms.Timer? _dongHo;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public KieuNut Kieu { get; set; } = KieuNut.Chinh;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int BanKinhBo { get; set; } = -1;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauChuTuyChinh { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauNenTuyChinh { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauNenGradCuoiTuyChinh { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauNenHoverTuyChinh { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauVienTuyChinh { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color? MauChamTrangThai { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanTrai { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanPhai { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string KyHieu { get; set; } = string.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Icon { get; set; } = string.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LucideIconKind LucideIcon { get; set; } = LucideIconKind.None;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool MuiTen { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool DangXuLy
        {
            get => _dangXuLy;
            set
            {
                if (_dangXuLy == value) return;
                _dangXuLy = value;
                if (value && Visible)
                {
                    _dongHo ??= new System.Windows.Forms.Timer { Interval = 40 };
                    _dongHo.Tick -= DongHoTick;
                    _dongHo.Tick += DongHoTick;
                    _dongHo.Start();
                }
                else
                {
                    _dongHo?.Stop();
                }
                Invalidate();
            }
        }

        public FlatButton()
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

        private void NhipHoverTick(object? s, EventArgs e)
        {
            if (IsDisposed) { _nhipHover?.Stop(); return; }
            float t = Math.Clamp(_dongHoHover.ElapsedMilliseconds / (float)ThoiGianHoverMs, 0f, 1f);
            float k = AppTheme.EaseOutCubic(t);
            float dich = _hover ? 1f : 0f;
            _hoverT = _tuHover + (dich - _tuHover) * k;
            if (t >= 1f)
            {
                _hoverT = dich;
                _nhipHover?.Stop();
            }
            Invalidate();
        }

        private void DongHoTick(object? s, EventArgs e)
        {
            _goc = (_goc + 28f) % 360f;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_nhipHover != null)
                {
                    _nhipHover.Stop();
                    _nhipHover.Dispose();
                    _nhipHover = null;
                }
                if (_dongHo != null)
                {
                    _dongHo.Stop();
                    _dongHo.Dispose();
                    _dongHo = null;
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _nhipHover?.Stop();
                _dongHo?.Stop();
                _hoverT = _hover ? 1f : 0f;
            }
            else if (_dangXuLy)
            {
                _dongHo?.Start();
            }
        }

        private void BatHover(bool hover)
        {
            _hover = hover;
            if (!Visible || !IsHandleCreated || !SystemInformation.UIEffectsEnabled || AppTheme.GiamChuyenDong)
            {
                _nhipHover?.Stop();
                _hoverT = hover ? 1f : 0f;
                Invalidate();
                return;
            }
            _tuHover = _hoverT;
            _dongHoHover.Restart();
            if (_nhipHover == null)
            {
                _nhipHover = new System.Windows.Forms.Timer { Interval = 16 };
                _nhipHover.Tick += NhipHoverTick;
            }
            _nhipHover.Start();
        }

        protected override void OnMouseEnter(EventArgs e) { BatHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _down = false; BatHover(false); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; _nhipHover?.Stop(); _hoverT = 1f; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Color nenCha = Parent?.BackColor ?? AppTheme.Nen;
            if (Parent is HealthClient.UI.INenChoCon nenHost)
                nenHost.VeNenChoCon(g, Bounds);
            else
                g.Clear(nenCha);
            if (Width < 4 || Height < 4) return;

            bool anXuong = _down && Enabled;
            float coLai = (anXuong && Kieu != KieuNut.Chu) ? Math.Min(1.5f, Math.Min(Width, Height) * 0.02f) : 0f;
            float ht = Enabled ? _hoverT : 0f;

            Color nen, vien, chu;
            Color? nenEnd = null;
            float vienDay = 1.25f;
            switch (Kieu)
            {
                case KieuNut.Chinh:
                    if (MauNenTuyChinh.HasValue)
                    {
                        Color baseC = MauNenTuyChinh.Value;
                        Color hovC = MauNenHoverTuyChinh ?? AppTheme.Tron(baseC, Color.White, 0.14f);
                        Color darkC = AppTheme.Tron(baseC, Color.Black, 0.16f);
                        Color disC = AppTheme.Tron(baseC, Color.White, 0.45f);
                        nen = !Enabled && !_dangXuLy ? disC
                            : anXuong ? darkC
                            : AppTheme.Tron(baseC, hovC, ht);
                        if (MauNenGradCuoiTuyChinh.HasValue)
                        {
                            Color endC = MauNenGradCuoiTuyChinh.Value;
                            Color hovEnd = MauNenHoverTuyChinh ?? AppTheme.Tron(endC, Color.White, 0.14f);
                            Color darkEnd = AppTheme.Tron(endC, Color.Black, 0.16f);
                            nenEnd = !Enabled && !_dangXuLy ? disC
                                : anXuong ? darkEnd
                                : AppTheme.Tron(endC, hovEnd, ht);
                        }
                    }
                    else
                    {
                        nen = !Enabled && !_dangXuLy ? AppTheme.ChinhNhat
                            : anXuong ? AppTheme.ChinhDam
                            : AppTheme.Tron(AppTheme.Chinh, AppTheme.ChinhSang, ht);
                    }
                    vien = MauVienTuyChinh ?? nen;
                    Color chuChinh = MauChuTuyChinh ?? Color.White;
                    chu = _dangXuLy ? Color.FromArgb(217, chuChinh) : chuChinh;
                    vienDay = 1.2f;
                    break;
                case KieuNut.Vien:
                    {
                        Color restBg = MauNenTuyChinh ?? AppTheme.NenTrang;
                        Color hovBg = MauNenHoverTuyChinh ?? AppTheme.NenHover;
                        Color pressBg = MauNenHoverTuyChinh ?? AppTheme.NenChipHover;
                        nen = !Enabled ? AppTheme.Nen
                            : anXuong ? pressBg
                            : AppTheme.Tron(restBg, hovBg, ht);
                        vien = !Enabled ? AppTheme.Vien : (MauVienTuyChinh ?? AppTheme.Tron(AppTheme.VienO, AppTheme.Chinh, ht));
                        Color restChu = MauChuTuyChinh ?? AppTheme.Chu;
                        Color hovChu = MauChuTuyChinh ?? AppTheme.Chinh;
                        chu = Enabled ? AppTheme.Tron(restChu, hovChu, ht) : AppTheme.VienDam;
                        vienDay = MauVienTuyChinh.HasValue ? 1.4f : 1.25f;
                    }
                    break;
                case KieuNut.Nhat:
                    nen = anXuong ? AppTheme.NenChipHover
                        : AppTheme.Tron(AppTheme.NenChip, AppTheme.NenChipHover, ht);
                    vien = (anXuong || ht > 0.2f) && Enabled ? AppTheme.ChinhSang : AppTheme.Vien;
                    chu = Enabled ? AppTheme.TieuDeMau : AppTheme.VienDam;
                    vienDay = 1.15f;
                    break;
                case KieuNut.DoSang:
                    {
                        Color doGoc = Color.FromArgb(239, 68, 68);
                        Color doHover = Color.FromArgb(220, 38, 38);
                        Color doNhan = Color.FromArgb(185, 28, 28);
                        nen = !Enabled ? Color.FromArgb(248, 165, 165)
                            : anXuong ? doNhan
                            : AppTheme.Tron(doGoc, doHover, ht);
                        vien = nen;
                        chu = Color.White;
                        vienDay = 1.2f;
                    }
                    break;
                default:
                    nen = nenCha;
                    vien = nenCha;
                    Color gocChu = MauChuTuyChinh ?? AppTheme.Chinh;
                    chu = !Enabled ? AppTheme.VienDam
                        : anXuong ? AppTheme.ChinhDam
                        : AppTheme.Tron(gocChu, AppTheme.ChinhSang, ht);
                    break;
            }

            if (Kieu != KieuNut.Chu)
            {
                float inset = 1.25f + coLai;
                var rect = new RectangleF(inset, inset, Math.Max(4f, Width - inset * 2f), Math.Max(4f, Height - inset * 2f));
                int boGoc = BanKinhBo >= 0 ? BanKinhBo : AppTheme.BoGoc;
                int bo = boGoc == 0 ? 0 : boGoc + AppTheme.BoGocNutTangThem;
                float rBo = bo == 0 ? 0f : Math.Min(this.Px(bo), Math.Max(2f, rect.Height / 2f - 1f));
                float borderW = MauVienTuyChinh.HasValue ? vienDay : Math.Min(vienDay, 1.15f);
                bool veVien = Kieu == KieuNut.Vien || Kieu == KieuNut.Nhat || MauVienTuyChinh.HasValue;

                if (rBo <= 0.5f)
                {
                    if (nenEnd.HasValue)
                    {
                        using var coNen = new LinearGradientBrush(rect, nen, nenEnd.Value, LinearGradientMode.Horizontal);
                        g.FillRectangle(coNen, rect);
                    }
                    else
                    {
                        using var coNen = new SolidBrush(nen);
                        g.FillRectangle(coNen, rect);
                    }
                    if (veVien)
                    {
                        using var but = new Pen(vien, borderW) { Alignment = PenAlignment.Center };
                        g.DrawRectangle(but, rect.X, rect.Y, rect.Width, rect.Height);
                    }
                }
                else
                {
                    using var path = AppTheme.DuongBoGoc(rect, rBo);
                    if (nenEnd.HasValue)
                    {
                        using var coNen = new LinearGradientBrush(rect, nen, nenEnd.Value, LinearGradientMode.Horizontal);
                        g.FillPath(coNen, path);
                    }
                    else
                    {
                        using var coNen = new SolidBrush(nen);
                        g.FillPath(coNen, path);
                    }
                    if (veVien)
                    {
                        using var but = new Pen(vien, borderW) { Alignment = PenAlignment.Center };
                        g.DrawPath(but, path);
                    }
                }
            }

            bool coLucide = LucideIcon != LucideIconKind.None;
            bool coGlyph = !coLucide && AppTheme.CoFontIcon && Icon.Length > 0 && AppTheme.FontIconNho != null;
            bool coIcon = coLucide || coGlyph;
            bool coCham = MauChamTrangThai.HasValue;
            bool coDuoi = Kieu != KieuNut.Chu && (MuiTen || _dangXuLy);
            int gap = this.Px(8);
            int gs = this.Px(16);
            int dCham = this.Px(9);

            const TextFormatFlags coDo = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Size szIcon = coLucide ? new Size(gs, gs)
                : coGlyph ? TextRenderer.MeasureText(g, Icon, AppTheme.FontIconNho!, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix)
                : Size.Empty;
            Size szChu = TextRenderer.MeasureText(g, Text, Font, Size.Empty, coDo);

            int tong = (coIcon ? szIcon.Width + gap : 0) + (coCham ? dCham + gap : 0) + szChu.Width + (coDuoi ? gap + gs : 0);
            int x0 = CanTrai ? this.Px(2)
                : CanPhai ? Math.Max(0, Width - tong - this.Px(1))
                : Math.Max(this.Px(8), (Width - tong) / 2);
            int x = x0;
            int dy = anXuong && Kieu == KieuNut.Chu ? 1 : 0;

            if (coLucide)
            {
                var rIc = new RectangleF(x, (Height - gs) / 2f + dy, gs, gs);
                LucideIcons.Draw(g, LucideIcon, rIc, chu, 1.9f);
                x += gs + gap;
            }
            else if (coGlyph)
            {
                TextRenderer.DrawText(g, Icon, AppTheme.FontIconNho!,
                    new Rectangle(x, dy, szIcon.Width + this.Px(2), Height), chu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                x += szIcon.Width + gap;
            }

            if (coCham)
            {
                using var bCham = new SolidBrush(MauChamTrangThai!.Value);
                g.FillEllipse(bCham, x, (Height - dCham) / 2f + dy, dCham, dCham);
                x += dCham + gap;
            }

            int wChuToiDa = Math.Max(10, Width - x - (CanPhai ? 0 : this.Px(4)) - (coDuoi ? gap + gs : 0));
            int wChu = Math.Min(szChu.Width + this.Px(4), wChuToiDa);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, dy, wChu, Height), chu,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Kieu == KieuNut.Chu && ht > 0.05f && Enabled)
            {
                float yGach = (Height + szChu.Height) / 2f + this.Px(2) + dy;
                using var pGach = new Pen(Color.FromArgb((int)(255 * ht), chu), 1.4f);
                g.DrawLine(pGach, x, yGach, x + Math.Min(szChu.Width, wChu), yGach);
            }

            x += wChu;

            if (coDuoi)
            {
                float lechPhai = (!_dangXuLy && MuiTen) ? this.Px(3) * ht : 0f;
                var vungDuoi = new RectangleF(x + gap + lechPhai, (Height - gs) / 2f + dy, gs, gs);
                if (_dangXuLy)
                {
                    using var butVong = new Pen(chu, Math.Max(1.8f, this.Px(2)))
                    { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    g.DrawArc(butVong, vungDuoi.X + 1, vungDuoi.Y + 1, vungDuoi.Width - 2, vungDuoi.Height - 2, _goc, 270);
                }
                else
                {
                    LucideIcons.Draw(g, LucideIconKind.ArrowRight, vungDuoi, chu, 1.9f);
                }
            }

            if (KyHieu.Length > 0)
            {
                int xKh = this.Px(14);
                int d = this.Px(20);
                int yKh = (Height - d) / 2 + dy;
                var vung = new Rectangle(xKh, yKh, d, d);
                using var nenKh = new SolidBrush(AppTheme.NenTrang);
                using var vienKh = new Pen(AppTheme.VienDam, 1f);
                g.FillEllipse(nenKh, vung);
                g.DrawEllipse(vienKh, vung);
                TextRenderer.DrawText(g, KyHieu, AppTheme.ChuNhoDam, vung, AppTheme.Chinh,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }
}
