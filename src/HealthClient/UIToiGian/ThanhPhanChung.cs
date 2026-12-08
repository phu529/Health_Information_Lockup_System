using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    internal interface ITrang
    {
        IButtonControl? NutMacDinh { get; }
        FormField? OBatDau { get; }
    }

    internal enum KieuMinhHoa
    {
        DangNhap,
        DangKy,
        QuanTri
    }

    internal static class TaiNguyenAnh
    {
        private static readonly Dictionary<string, Image?> CacheGoc = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<(string Ten, int BanKinh), Bitmap?> CacheMo = new();
        private static readonly Dictionary<(Image Anh, int W, int H, int Alpha), Bitmap> CacheHienThi = new();
        private static readonly Queue<(Image Anh, int W, int H, int Alpha)> ThuTuCache = new();

        public static Image? Lay(string tenFile)
        {
            if (CacheGoc.TryGetValue(tenFile, out Image? img)) return img;

            Assembly asm = typeof(TaiNguyenAnh).Assembly;
            string? res = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("." + tenFile, StringComparison.OrdinalIgnoreCase)
                                  || n.EndsWith(tenFile, StringComparison.OrdinalIgnoreCase));
            if (res != null)
            {
                using Stream? s = asm.GetManifestResourceStream(res);
                if (s != null)
                {
                    using var tmp = Image.FromStream(s);
                    img = new Bitmap(tmp);
                }
            }

            CacheGoc[tenFile] = img;
            return img;
        }

        public static void VeAnhMemCanh(Graphics g, Image anh, Rectangle vung, Color nenCha, int banKinhMo = 28) =>
            VeAnhMemCanh(g, null, anh, vung, banKinhMo);

        public static void VeAnhTrongSuot(Graphics g, Image anh, RectangleF vung, float alpha = 1f, bool fastResize = false)
        {
            if (vung.Width < 8 || vung.Height < 8) return;
            float tiLeAnh = anh.Width / (float)anh.Height;
            float tiLeKhung = vung.Width / vung.Height;
            float w, h;
            if (tiLeAnh > tiLeKhung) { w = vung.Width; h = w / tiLeAnh; }
            else { h = vung.Height; w = h * tiLeAnh; }
            var dest = new RectangleF(vung.X + (vung.Width - w) / 2f, vung.Y + (vung.Height - h) / 2f, w, h);

            int dw = Math.Max(1, (int)MathF.Round(dest.Width));
            int dh = Math.Max(1, (int)MathF.Round(dest.Height));
            int alphaByte = Math.Clamp((int)MathF.Round(alpha * 255f), 0, 255);

            if (fastResize)
            {
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.CompositingQuality = CompositingQuality.HighSpeed;
                if (alphaByte >= 253)
                {
                    g.DrawImage(anh, dest, new RectangleF(0, 0, anh.Width, anh.Height), GraphicsUnit.Pixel);
                }
                else
                {
                    using var iaFast = new ImageAttributes();
                    iaFast.SetColorMatrix(new ColorMatrix { Matrix33 = alphaByte / 255f }, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(anh, new[]
                    {
                        new PointF(dest.Left, dest.Top),
                        new PointF(dest.Right, dest.Top),
                        new PointF(dest.Left, dest.Bottom)
                    }, new RectangleF(0, 0, anh.Width, anh.Height), GraphicsUnit.Pixel, iaFast);
                }
                return;
            }

            var key = (anh, dw, dh, alphaByte);
            if (!CacheHienThi.TryGetValue(key, out Bitmap? cached))
            {
                cached = new Bitmap(dw, dh, PixelFormat.Format32bppArgb);
                using (var gc = Graphics.FromImage(cached))
                {
                    gc.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    gc.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    gc.CompositingQuality = CompositingQuality.HighQuality;
                    gc.SmoothingMode = SmoothingMode.AntiAlias;
                    if (alphaByte >= 253)
                    {
                        gc.DrawImage(anh, new Rectangle(0, 0, dw, dh), new Rectangle(0, 0, anh.Width, anh.Height), GraphicsUnit.Pixel);
                    }
                    else
                    {
                        using var ia = new ImageAttributes();
                        ia.SetColorMatrix(new ColorMatrix { Matrix33 = alphaByte / 255f }, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                        gc.DrawImage(anh, new Rectangle(0, 0, dw, dh), 0, 0, anh.Width, anh.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                CacheHienThi[key] = cached;
                ThuTuCache.Enqueue(key);
                if (ThuTuCache.Count > 28)
                {
                    var oldKey = ThuTuCache.Dequeue();
                    if (CacheHienThi.TryGetValue(oldKey, out Bitmap? oldBmp))
                    {
                        CacheHienThi.Remove(oldKey);
                        oldBmp.Dispose();
                    }
                }
            }

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(cached,
                new Rectangle((int)MathF.Round(dest.X), (int)MathF.Round(dest.Y), dw, dh),
                new Rectangle(0, 0, dw, dh),
                GraphicsUnit.Pixel);
        }

        public static void VeAnhMemCanh(Graphics g, string? tenCache, Image anh, Rectangle vung, int banKinhMo = 28)
        {
            if (vung.Width < 16 || vung.Height < 16) return;

            if (banKinhMo <= 0)
            {
                VeAnhTrongSuot(g, anh, vung, 1f);
                return;
            }

            float tiLeAnh = anh.Width / (float)anh.Height;
            float tiLeKhung = vung.Width / (float)vung.Height;
            float w, h;
            if (tiLeAnh > tiLeKhung)
            {
                w = vung.Width;
                h = w / tiLeAnh;
            }
            else
            {
                h = vung.Height;
                w = h * tiLeAnh;
            }
            var dest = new RectangleF(vung.X + (vung.Width - w) / 2f, vung.Y + (vung.Height - h) / 2f, w, h);

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int rSrc = (int)Math.Clamp(MathF.Round(banKinhMo * (anh.Width / Math.Max(1f, w))), 8f, Math.Min(anh.Width, anh.Height) * 0.12f);
            Image anhVe = anh;
            if (!string.IsNullOrEmpty(tenCache))
            {
                anhVe = LayHoacTaoMo(tenCache, anh, rSrc);
            }
            else
            {
                using var tam = TaoBanMo(anh, rSrc);
                using var ia = new ImageAttributes();
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(tam, new[]
                {
                    new PointF(dest.Left, dest.Top),
                    new PointF(dest.Right, dest.Top),
                    new PointF(dest.Left, dest.Bottom)
                }, new RectangleF(0, 0, tam.Width, tam.Height), GraphicsUnit.Pixel, ia);
                return;
            }

            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(anhVe, new[]
                {
                    new PointF(dest.Left, dest.Top),
                    new PointF(dest.Right, dest.Top),
                    new PointF(dest.Left, dest.Bottom)
                }, new RectangleF(0, 0, anhVe.Width, anhVe.Height), GraphicsUnit.Pixel, ia);
            }
        }

        private static Bitmap LayHoacTaoMo(string tenCache, Image goc, int rSrc)
        {
            var key = (tenCache, rSrc);
            if (CacheMo.TryGetValue(key, out Bitmap? bmp) && bmp != null)
                return bmp;

            bmp = TaoBanMo(goc, rSrc);
            CacheMo[key] = bmp;
            return bmp;
        }

        private static Bitmap TaoBanMo(Image goc, int rSrc)
        {
            int w = goc.Width;
            int h = goc.Height;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImage(goc, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);

            int r = Math.Clamp(rSrc, 8, Math.Min(w, h) / 4);
            var rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                int l = r;
                int rt = w - 1 - r;
                int t = r;
                int b = h - 1 - r;

                for (int y = 0; y < h; y++)
                {
                    int dy = y < t ? (t - y) : (y > b ? (y - b) : 0);
                    int row = y * stride;
                    bool trongDoc = dy == 0;

                    for (int x = 0; x < w; x++)
                    {
                        if (trongDoc && x == l)
                        {
                            x = rt;
                            continue;
                        }

                        int dx = x < l ? (l - x) : (x > rt ? (x - rt) : 0);
                        if (dx == 0 && dy == 0) continue;

                        float dist = (dx == 0) ? dy : (dy == 0) ? dx : MathF.Sqrt(dx * dx + dy * dy);
                        float u = Math.Clamp(1f - dist / r, 0f, 1f);
                        float k = 0.5f - 0.5f * MathF.Cos(u * MathF.PI);

                        int idx = row + x * 4 + 3;
                        buf[idx] = (byte)Math.Clamp((int)MathF.Round(buf[idx] * k), 0, 255);
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }
    }

    internal sealed class Logo : Control
    {
        public Logo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? AppTheme.NenTrang);

            float w = Width - 2f;
            float h = Height - 2f;
            float ox = 1f, oy = 1f;

            using var heart = TaoDuongTraiTim(ox, oy, w, h);
            using var co = new LinearGradientBrush(new RectangleF(ox, oy, Math.Max(1f, w), Math.Max(1f, h)),
                AppTheme.ChinhSang, AppTheme.Chinh, LinearGradientMode.ForwardDiagonal);
            g.FillPath(co, heart);

            float yMid = oy + h * 0.46f;
            var pts = new[]
            {
                new PointF(ox + w * 0.14f, yMid),
                new PointF(ox + w * 0.34f, yMid),
                new PointF(ox + w * 0.42f, yMid - h * 0.19f),
                new PointF(ox + w * 0.52f, yMid + h * 0.21f),
                new PointF(ox + w * 0.62f, yMid - h * 0.12f),
                new PointF(ox + w * 0.69f, yMid),
                new PointF(ox + w * 0.86f, yMid),
            };
            using var but = new Pen(Color.White, Math.Max(1.6f, w / 15f))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(but, pts);
        }

        internal static GraphicsPath TaoDuongTraiTim(float x, float y, float w, float h)
        {
            var p = new GraphicsPath();
            p.AddBezier(
                new PointF(x + w * 0.50f, y + h * 0.90f),
                new PointF(x + w * 0.05f, y + h * 0.62f),
                new PointF(x + w * 0.00f, y + h * 0.26f),
                new PointF(x + w * 0.27f, y + h * 0.14f));
            p.AddBezier(
                new PointF(x + w * 0.27f, y + h * 0.14f),
                new PointF(x + w * 0.40f, y + h * 0.09f),
                new PointF(x + w * 0.48f, y + h * 0.20f),
                new PointF(x + w * 0.50f, y + h * 0.26f));
            p.AddBezier(
                new PointF(x + w * 0.50f, y + h * 0.26f),
                new PointF(x + w * 0.52f, y + h * 0.20f),
                new PointF(x + w * 0.60f, y + h * 0.09f),
                new PointF(x + w * 0.73f, y + h * 0.14f));
            p.AddBezier(
                new PointF(x + w * 0.73f, y + h * 0.14f),
                new PointF(x + w * 1.00f, y + h * 0.26f),
                new PointF(x + w * 0.95f, y + h * 0.62f),
                new PointF(x + w * 0.50f, y + h * 0.90f));
            p.CloseFigure();
            return p;
        }
    }

    // Cot minh hoa ben trai cua Dang nhap & Dang ky Ban 10:
    //  - Ho tro nen lien mach dong bo cung ben phai (INenChoCon), nut Trang chu dang pill gon khong tao o trang lech
    //  - Dung anh vector trong suot do phan giai cao khong lam mo canh.
    internal sealed class BrandPanel : Panel, HealthClient.UI.INenChoCon
    {
        private const string CauBatBuoc = "Sức khỏe là tài sản quý giá nhất";

        private readonly FlatButton _nutVe = new();
        private KieuMinhHoa _cheDo = KieuMinhHoa.DangNhap;
        private (LucideIconKind Icon, Color Mau, Color Nen, string Chu)[] _danhSachY = Array.Empty<(LucideIconKind, Color, Color, string)>();
        private string? _khauHieuPhu;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Control>? VeNenChung { get; set; }

        public event EventHandler? QuayVeClick;

        public BrandPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Nen;

            _nutVe.Kieu = KieuNut.Vien;
            _nutVe.BanKinhBo = 8;
            _nutVe.LucideIcon = LucideIconKind.ArrowLeft;
            _nutVe.Text = "Trang chủ";
            _nutVe.Font = AppTheme.ChuNhoDam;
            _nutVe.MauChuTuyChinh = AppTheme.Chinh;
            _nutVe.Bounds = new Rectangle(this.Px(20), this.Px(14), this.Px(124), this.Px(34));
            _nutVe.Click += (_, e) => QuayVeClick?.Invoke(this, e);
            Controls.Add(_nutVe);
        }

        public void VeNenChoCon(Graphics g, Rectangle vungCon)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(-vungCon.X, -vungCon.Y);
            VeNenToanCot(g);
            g.Restore(st);
        }

        private void VeNenToanCot(Graphics g)
        {
            if (VeNenChung != null)
            {
                VeNenChung(g, this);
                return;
            }
            using var bg = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
                Color.FromArgb(247, 250, 254), Color.FromArgb(231, 241, 253), LinearGradientMode.Vertical);
            g.FillRectangle(bg, ClientRectangle);
        }

        public void DatCheDo(
            KieuMinhHoa cheDo,
            (LucideIconKind Icon, Color Mau, Color Nen, string Chu)[]? danhSachY = null,
            string? khauHieuPhu = null)
        {
            _cheDo = cheDo;
            _danhSachY = danhSachY ?? Array.Empty<(LucideIconKind, Color, Color, string)>();
            _khauHieuPhu = khauHieuPhu;
            bool laQuanTri = _cheDo == KieuMinhHoa.QuanTri;
            _nutVe.MauChuTuyChinh = AppTheme.Chinh;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            VeNenToanCot(g);

            int pad = this.Px(22);
            int wNoiDung = Math.Max(80, Width - pad * 2);

            int szTim = this.Px(18);
            int gapTim = this.Px(8);
            Size szCau = TextRenderer.MeasureText(g, CauBatBuoc, AppTheme.KhauHieuLon, Size.Empty, TextFormatFlags.NoPrefix);
            int hCau = Math.Max(this.Px(40), szCau.Height + this.Px(14));
            int yCau = Height - this.Px(16) - hCau;

            bool hienY = _danhSachY.Length > 0 && Height >= this.Px(480);
            int hDongY = this.Px(38);
            int khoiY = hienY ? (_danhSachY.Length * hDongY + this.Px(14)) : 0;

            bool hienPhu = !hienY && !string.IsNullOrEmpty(_khauHieuPhu) && Height >= this.Px(480);
            int hPhu = hienPhu ? this.Px(28) : 0;

            int topAnh = this.Px(58);
            int duoiAnh = yCau - khoiY - hPhu - this.Px(10);
            int hAnhMax = Math.Max(this.Px(160), duoiAnh - topAnh);

            bool laQuanTri = _cheDo == KieuMinhHoa.QuanTri;
            string tenAnh = _cheDo switch
            {
                KieuMinhHoa.QuanTri => "auth_admin_portal.png",
                KieuMinhHoa.DangKy => "auth_register.png",
                _ => "auth_login.png"
            };
            Image? anh = TaiNguyenAnh.Lay(tenAnh);
            if (anh != null)
            {
                // Can giua hoan hao trong cot ben trai, giu ty le can bang dong nhat
                int wKhungAnh = hienY
                    ? Math.Min(wNoiDung, this.Px(428))
                    : Math.Min(wNoiDung, this.Px(436));
                int hKhungAnh = hienY
                    ? Math.Min(hAnhMax, this.Px(330))
                    : Math.Min(hAnhMax, this.Px(420));

                float tiLeAnh = anh.Width / (float)anh.Height;
                float tiLeKhung = wKhungAnh / (float)Math.Max(1, hKhungAnh);
                int wAnhDraw, hAnhDraw;
                if (tiLeAnh > tiLeKhung)
                {
                    wAnhDraw = wKhungAnh;
                    hAnhDraw = (int)Math.Round(wAnhDraw / tiLeAnh);
                }
                else
                {
                    hAnhDraw = hKhungAnh;
                    wAnhDraw = (int)Math.Round(hAnhDraw * tiLeAnh);
                }

                // Can giua tuyet doi theo chieu ngang cua Panel ben trai (khong phai ca man hinh)
                int xAnhDraw = (Width - wAnhDraw) / 2;
                int yAnhDraw = topAnh + Math.Max(0, (hAnhMax - hAnhDraw) / 2);
                var vungAnh = new Rectangle(xAnhDraw, yAnhDraw, wAnhDraw, hAnhDraw);
                bool dangKeo = FindForm() is FrmVo fv && fv.DangKeoKichThuoc;
                TaiNguyenAnh.VeAnhTrongSuot(g, anh, vungAnh, 1f, fastResize: dangKeo);
            }
            else
            {
                using var p = AppTheme.DuongBoGoc(new Rectangle(pad, topAnh, wNoiDung, hAnhMax), this.Px(10));
                using var b = new SolidBrush(AppTheme.ChipXanh);
                g.FillPath(b, p);
            }

            int tongCau = Math.Min(wNoiDung, szTim + gapTim + szCau.Width);
            int xCau = pad + Math.Max(0, (wNoiDung - tongCau) / 2);
            var vungCauAnToan = new Rectangle(xCau - this.Px(8), yCau - this.Px(4), tongCau + this.Px(16), hCau + this.Px(10));
            if (laQuanTri)
                HoaTietYTeNen.VeNenQuanTriTrai(g, Width, Height, this.DpiScale(), vungCauAnToan);
            else
                HoaTietYTeNen.VeNenXacThucTrai(g, Width, Height, this.DpiScale(), vungCauAnToan);

            if (hienY)
            {
                int wMaxHang = 0;
                foreach (var it in _danhSachY)
                {
                    int wIt = TextRenderer.MeasureText(g, it.Chu, AppTheme.ChuMucLon, Size.Empty, TextFormatFlags.NoPrefix).Width;
                    if (wIt > wMaxHang) wMaxHang = wIt;
                }
                int szIc = this.Px(20);
                int gapIc = this.Px(12);
                int wKhoi = Math.Min(wNoiDung, szIc + gapIc + wMaxHang + this.Px(8));
                int xKhoi = pad + Math.Max(0, (wNoiDung - wKhoi) / 2);
                int y = duoiAnh + this.Px(4);

                foreach (var it in _danhSachY)
                {
                    LucideIcons.Draw(g, it.Icon,
                        new RectangleF(xKhoi, y + (hDongY - szIc) / 2f, szIc, szIc),
                        it.Mau, 1.85f);

                    TextRenderer.DrawText(g, it.Chu, AppTheme.ChuMucLon,
                        new Rectangle(xKhoi + szIc + gapIc, y, Math.Max(40, wKhoi - szIc - gapIc), hDongY),
                        AppTheme.TieuDeMau,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                    y += hDongY;
                }
            }
            else if (hienPhu && _khauHieuPhu != null)
            {
                TextRenderer.DrawText(g, _khauHieuPhu, AppTheme.ChuNhoDam,
                    new Rectangle(pad, duoiAnh + this.Px(4), wNoiDung, hPhu),
                    AppTheme.ChuPhu,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            Color mauCau = AppTheme.Chinh;
            LucideIcons.Draw(g, laQuanTri ? LucideIconKind.ShieldCheck : LucideIconKind.HeartPulse,
                new RectangleF(xCau, yCau + (hCau - szTim) / 2f, szTim, szTim), mauCau, 1.85f);
            TextRenderer.DrawText(g, CauBatBuoc, AppTheme.KhauHieuLon,
                new Rectangle(xCau + szTim + gapTim, yCau, Math.Max(40, wNoiDung - (szTim + gapTim)), hCau),
                mauCau,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    // =========================================================================
    //  ChuThoang & DoanChuThoang:
    //   - Tu dong ngat dong theo tu, khong dung NoPadding de ky tu thoang, khong dinh nhau
    //   - Ho tro gian dong (line-spacing) va gian doan (paragraph-spacing) ro rang cho nguoi lon tuoi
    // =========================================================================
    internal static class ChuThoang
    {
        private const TextFormatFlags CoDo = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        public static List<(string Dong, bool HetDoan)> TachDong(string? vanBan, Font font, int chieuRong)
        {
            var ketQua = new List<(string, bool)>();
            if (string.IsNullOrEmpty(vanBan)) return ketQua;

            int wMax = Math.Max(40, chieuRong);
            string[] cacDoan = vanBan.Replace("\r\n", "\n").Split('\n');

            for (int p = 0; p < cacDoan.Length; p++)
            {
                string doan = cacDoan[p];
                if (string.IsNullOrWhiteSpace(doan))
                {
                    ketQua.Add((string.Empty, true));
                    continue;
                }

                // Giu thut dau dong neu la gach dau dong "• "
                bool coCham = doan.StartsWith("• ");
                string[] tu = doan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string dongHienTai = string.Empty;

                for (int i = 0; i < tu.Length; i++)
                {
                    string thu = dongHienTai.Length == 0 ? tu[i] : dongHienTai + " " + tu[i];
                    int wThu = TextRenderer.MeasureText(thu, font, new Size(int.MaxValue, int.MaxValue), CoDo).Width;
                    if (wThu <= wMax || dongHienTai.Length == 0)
                    {
                        dongHienTai = thu;
                    }
                    else
                    {
                        ketQua.Add((dongHienTai, false));
                        dongHienTai = coCham ? "   " + tu[i] : tu[i];
                    }
                }

                if (dongHienTai.Length > 0)
                    ketQua.Add((dongHienTai, p < cacDoan.Length - 1));
            }
            return ketQua;
        }

        public static int DoCao(string? vanBan, Font font, int chieuRong, int gianDongPx, int gianDoanPx)
        {
            var cacDong = TachDong(vanBan, font, chieuRong);
            if (cacDong.Count == 0) return 0;

            int hMotDong = TextRenderer.MeasureText("Ag", font, new Size(int.MaxValue, int.MaxValue), CoDo).Height;
            int tong = 0;
            for (int i = 0; i < cacDong.Count; i++)
            {
                tong += hMotDong;
                if (i < cacDong.Count - 1)
                    tong += gianDongPx + (cacDong[i].HetDoan ? gianDoanPx : 0);
            }
            return tong + 6;
        }

        public static void Ve(Graphics g, string? vanBan, Font font, Rectangle vung, Color mau, int gianDongPx, int gianDoanPx)
        {
            var cacDong = TachDong(vanBan, font, vung.Width);
            if (cacDong.Count == 0) return;

            int hMotDong = TextRenderer.MeasureText(g, "Ag", font, new Size(int.MaxValue, int.MaxValue), CoDo).Height;
            int y = vung.Y;
            for (int i = 0; i < cacDong.Count; i++)
            {
                if (y > vung.Bottom) break;
                if (cacDong[i].Dong.Length > 0)
                {
                    TextRenderer.DrawText(g, cacDong[i].Dong, font,
                        new Rectangle(vung.X, y, vung.Width + 6, hMotDong + 4), mau, CoDo);
                }
                y += hMotDong + gianDongPx + (cacDong[i].HetDoan ? gianDoanPx : 0);
            }
        }
    }

    internal sealed class DoanChuThoang : Control
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int GianDongPx { get; set; } = 7;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int GianDoanPx { get; set; } = 10;

        public DoanChuThoang()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public int TinhChieuCao(int chieuRong) =>
            ChuThoang.DoCao(Text, Font, chieuRong, GianDongPx, GianDoanPx);

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            ChuThoang.Ve(e.Graphics, Text, Font, ClientRectangle, ForeColor, GianDongPx, GianDoanPx);
        }
    }

    /// <summary>
    /// Hoa tiet y te flat-vector (tu bo Assets do phan giai cao) troi lo lung o ria ngoai an toan,
    /// TUYET DOI KHONG nam sau chu hoac o nhap lieu.
    /// </summary>
    internal static class HoaTietYTeNen
    {
        private static Color Alpha(Color c, int a) => Color.FromArgb(Math.Clamp(a, 0, 255), c.R, c.G, c.B);

        private static void VeSpriteLoLung(Graphics g, string assetName, RectangleF rect, float alpha, params Rectangle[] vungCamDeLen)
        {
            if (rect.Width < 12 || rect.Height < 12) return;
            foreach (var cam in vungCamDeLen)
            {
                if (!cam.IsEmpty && cam.IntersectsWith(Rectangle.Ceiling(rect)))
                    return;
            }
            Image? img = TaiNguyenAnh.Lay(assetName);
            if (img != null)
                TaiNguyenAnh.VeAnhTrongSuot(g, img, rect, alpha);
        }

        public static void VeNenTrangChuTruocDangNhap(Graphics g, int w, int h, float s, params Rectangle[] vungCam)
        {
            if (w < 400 || h < 300) return;

            VeLuoiCham(g, 18 * s, 18 * s, 4, 3, 11 * s, 2.2f * s, Alpha(AppTheme.ChinhSang, 24));
            VeLuoiCham(g, w - 68 * s, h - 48 * s, 4, 3, 11 * s, 2.2f * s, Alpha(AppTheme.Phu, 24));

            // Cac vat lieu tach roi bay o ria ngoai rong (ngoai vung chu & hinh chinh)
            VeSpriteLoLung(g, "motif_heart.png", new RectangleF(14 * s, h - 66 * s, 46 * s, 40 * s), 0.36f, vungCam);
            VeSpriteLoLung(g, "motif_leaf.png", new RectangleF(18 * s, h * 0.44f, 38 * s, 38 * s), 0.32f, vungCam);
            VeSpriteLoLung(g, "motif_pills.png", new RectangleF(w - 64 * s, 16 * s, 46 * s, 54 * s), 0.38f, vungCam);
            VeSpriteLoLung(g, "motif_shield_ic.png", new RectangleF(w * 0.46f, 12 * s, 36 * s, 42 * s), 0.28f, vungCam);
            VeSpriteLoLung(g, "motif_book.png", new RectangleF(w - 72 * s, h * 0.48f, 52 * s, 38 * s), 0.30f, vungCam);
        }

        public static void VeNenXacThucTrai(Graphics g, int w, int h, float s, params Rectangle[] vungCam)
        {
            if (w < 220 || h < 260) return;
            VeLuoiCham(g, w - 58 * s, 22 * s, 3, 3, 10 * s, 2.0f * s, Alpha(AppTheme.ChinhSang, 26));
            VeSpriteLoLung(g, "motif_leaf.png", new RectangleF(16 * s, h - 62 * s, 34 * s, 34 * s), 0.30f, vungCam);
            VeSpriteLoLung(g, "motif_heart.png", new RectangleF(w - 72 * s, h - 62 * s, 36 * s, 30 * s), 0.32f, vungCam);
        }

        public static void VeNenXacThucPhai(Graphics g, int w, int h, float s, params Rectangle[] vungCam)
        {
            if (w < 280 || h < 260) return;
            VeLuoiCham(g, 18 * s, 20 * s, 3, 3, 10 * s, 2.0f * s, Alpha(AppTheme.ChinhSang, 24));
            VeLuoiCham(g, w - 58 * s, h - 46 * s, 3, 3, 10 * s, 2.0f * s, Alpha(AppTheme.Phu, 24));

            // Cac bieu tuong troi lo lung o cac goc ngoai TheForm — TUYET DOI tranh de sau chu
            VeSpriteLoLung(g, "motif_shield_ic.png", new RectangleF(w - 64 * s, 24 * s, 44 * s, 50 * s), 0.38f, vungCam);
            VeSpriteLoLung(g, "motif_steth.png", new RectangleF(w - 66 * s, h - 98 * s, 46 * s, 64 * s), 0.34f, vungCam);
            VeSpriteLoLung(g, "motif_pills.png", new RectangleF(18 * s, h - 84 * s, 44 * s, 56 * s), 0.36f, vungCam);
            VeSpriteLoLung(g, "motif_book.png", new RectangleF(18 * s, 24 * s, 52 * s, 40 * s), 0.32f, vungCam);
            VeSpriteLoLung(g, "motif_leaf.png", new RectangleF(w - 58 * s, h * 0.45f, 38 * s, 38 * s), 0.30f, vungCam);
            VeSpriteLoLung(g, "motif_firstaid.png", new RectangleF(18 * s, h * 0.44f, 48 * s, 36 * s), 0.28f, vungCam);
        }

        private static void VeVectorIconAnToan(Graphics g, LucideIconKind kind, RectangleF rect, Color lineColor, Color chipBg, params Rectangle[] vungCam)
        {
            if (rect.Width < 12 || rect.Height < 12) return;
            foreach (var cam in vungCam)
            {
                if (!cam.IsEmpty && cam.IntersectsWith(Rectangle.Ceiling(rect)))
                    return;
            }
            using var p = AppTheme.DuongBoGoc(rect, rect.Width * 0.28f);
            using (var b = new SolidBrush(chipBg)) g.FillPath(b, p);
            float pad = rect.Width * 0.22f;
            LucideIcons.Draw(g, kind, new RectangleF(rect.X + pad, rect.Y + pad, rect.Width - pad * 2f, rect.Height - pad * 2f), lineColor, 1.85f);
        }

        public static void VeNenQuanTriTrai(Graphics g, int w, int h, float s, params Rectangle[] vungCam)
        {
            if (w < 220 || h < 260) return;
            Color sky = Color.FromArgb(165, 196, 235);
            VeLuoiCham(g, w - 58 * s, 22 * s, 3, 3, 10 * s, 2.2f * s, Alpha(sky, 95));
            VeVectorIconAnToan(g, LucideIconKind.Lock, new RectangleF(18 * s, h - 60 * s, 34 * s, 34 * s), Alpha(sky, 165), Alpha(sky, 44), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.ShieldCheck, new RectangleF(w - 66 * s, h - 60 * s, 34 * s, 34 * s), Alpha(sky, 165), Alpha(sky, 44), vungCam);
        }

        public static void VeNenQuanTriPhai(Graphics g, int w, int h, float s, params Rectangle[] vungCam)
        {
            if (w < 280 || h < 260) return;
            Color sky = Color.FromArgb(165, 196, 235);
            Color skyBright = Color.FromArgb(130, 174, 230);
            VeLuoiCham(g, 18 * s, 20 * s, 4, 3, 10 * s, 2.2f * s, Alpha(sky, 95));
            VeLuoiCham(g, w - 66 * s, h - 46 * s, 4, 3, 10 * s, 2.2f * s, Alpha(skyBright, 95));

            VeVectorIconAnToan(g, LucideIconKind.ShieldCheck, new RectangleF(w - 64 * s, 26 * s, 40 * s, 40 * s), Alpha(skyBright, 175), Alpha(sky, 46), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.Database, new RectangleF(w - 64 * s, h - 94 * s, 40 * s, 40 * s), Alpha(skyBright, 165), Alpha(sky, 46), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.KeyRound, new RectangleF(20 * s, h - 86 * s, 40 * s, 40 * s), Alpha(skyBright, 165), Alpha(sky, 46), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.UserCog, new RectangleF(20 * s, 26 * s, 40 * s, 40 * s), Alpha(skyBright, 175), Alpha(sky, 46), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.Monitor, new RectangleF(w - 62 * s, h * 0.45f, 38 * s, 38 * s), Alpha(skyBright, 160), Alpha(sky, 42), vungCam);
            VeVectorIconAnToan(g, LucideIconKind.ClipboardList, new RectangleF(20 * s, h * 0.44f, 38 * s, 38 * s), Alpha(skyBright, 160), Alpha(sky, 42), vungCam);
        }

        private static void VeLuoiCham(Graphics g, float x0, float y0, int cols, int rows, float step, float d, Color c)
        {
            using var b = new SolidBrush(c);
            for (int r = 0; r < rows; r++)
                for (int col = 0; col < cols; col++)
                    g.FillEllipse(b, x0 + col * step, y0 + r * step, d, d);
        }

        private static void VeDauCongNho(Graphics g, float cx, float cy, float size, float stroke, Color c)
        {
            float half = size / 2f;
            using var p = new Pen(c, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(p, cx - half, cy, cx + half, cy);
            g.DrawLine(p, cx, cy - half, cx, cy + half);
        }

        private static void VeDauCongYTe(Graphics g, float x, float y, float sz, float stroke, Color c)
        {
            float r = sz * 0.24f;
            using var path = AppTheme.DuongBoGoc(new RectangleF(x, y, sz, sz), r);
            using var p = new Pen(c, stroke);
            g.DrawPath(p, path);

            float cx = x + sz / 2f, cy = y + sz / 2f, arm = sz * 0.26f;
            using var pCross = new Pen(c, stroke * 1.15f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pCross, cx - arm, cy, cx + arm, cy);
            g.DrawLine(pCross, cx, cy - arm, cx, cy + arm);
        }

        private static void VeKhienYTe(Graphics g, float x, float y, float sz, float stroke, Color lineC, Color fillC)
        {
            var pts = new[]
            {
                new PointF(x + sz * 0.50f, y),
                new PointF(x + sz * 0.92f, y + sz * 0.16f),
                new PointF(x + sz * 0.86f, y + sz * 0.62f),
                new PointF(x + sz * 0.50f, y + sz),
                new PointF(x + sz * 0.14f, y + sz * 0.62f),
                new PointF(x + sz * 0.08f, y + sz * 0.16f),
            };
            using var path = new GraphicsPath();
            path.AddClosedCurve(pts, 0.22f);
            using (var b = new SolidBrush(fillC)) g.FillPath(b, path);
            using (var p = new Pen(lineC, stroke)) g.DrawPath(p, path);

            float cx = x + sz * 0.5f, cy = y + sz * 0.46f, arm = sz * 0.2f;
            using var pCross = new Pen(lineC, stroke * 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pCross, cx - arm, cy, cx + arm, cy);
            g.DrawLine(pCross, cx, cy - arm, cx, cy + arm);
        }

        private static void VeVienThuoc(Graphics g, float x, float y, float w, float stroke, float angleDeg, Color c)
        {
            float h = w * 0.48f;
            GraphicsState st = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.RotateTransform(angleDeg);
            var r = new RectangleF(-w / 2f, -h / 2f, w, h);
            using var path = AppTheme.DuongBoGoc(r, h * 0.48f);
            using var p = new Pen(c, stroke);
            g.DrawPath(p, path);
            g.DrawLine(p, 0, -h / 2f, 0, h / 2f);
            g.Restore(st);
        }

        private static void VeOngNgheNho(Graphics g, float x, float y, float sz, float stroke, Color c)
        {
            using var p = new Pen(c, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(p, x, y, sz * 0.62f, sz * 0.55f, 0, 180);
            g.DrawBezier(p,
                new PointF(x + sz * 0.31f, y + sz * 0.55f),
                new PointF(x + sz * 0.31f, y + sz * 0.92f),
                new PointF(x + sz * 0.85f, y + sz * 0.95f),
                new PointF(x + sz * 0.85f, y + sz * 0.62f));
            float r = sz * 0.14f;
            g.DrawEllipse(p, x + sz * 0.85f - r, y + sz * 0.50f - r, r * 2f, r * 2f);
        }
    }
}
