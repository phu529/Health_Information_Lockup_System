using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 3b: Hop thoai dem nguoc 30 giay khi khong hoat dong.
    /// Bam "Toi con o day" -> reset thoi gian cho; bam "Dang xuat" hoac het 30s -> dang xuat.
    /// </summary>
    internal sealed class HopThoaiDemNguocDangXuat : Form
    {
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
        private readonly FlatButton _btnTiepTuc = new();
        private readonly FlatButton _btnDangXuat = new();
        private int _giayConLai = 30;
        private readonly int _phutNhanRoi;
        private readonly bool _cheDoKhoaManHinh;

        public HopThoaiDemNguocDangXuat(int phutNhanRoi, int giayBatDau = 30, bool cheDoKhoaManHinh = false)
        {
            _phutNhanRoi = Math.Max(1, phutNhanRoi);
            _giayConLai = Math.Clamp(giayBatDau, 1, 30);
            _cheDoKhoaManHinh = cheDoKhoaManHinh;

            Text = "Thông báo hết thời gian chờ";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            DoubleBuffered = true;

            int w = this.Px(440);
            int pad = this.Px(28);
            int wIn = w - pad * 2;

            _btnTiepTuc.Text = "Tôi còn ở đây";
            _btnTiepTuc.Kieu = KieuNut.Chinh;
            _btnTiepTuc.BanKinhBo = 8;
            _btnTiepTuc.Font = AppTheme.ChuNut;
            _btnTiepTuc.Click += (_, _) =>
            {
                _timer.Stop();
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnDangXuat.Text = _cheDoKhoaManHinh ? "Khóa ngay" : "Đăng xuất";
            _btnDangXuat.Kieu = _cheDoKhoaManHinh ? KieuNut.Vien : KieuNut.DoSang;
            _btnDangXuat.BanKinhBo = 8;
            _btnDangXuat.Font = AppTheme.ChuNut;
            _btnDangXuat.Click += (_, _) =>
            {
                _timer.Stop();
                DialogResult = DialogResult.Cancel;
                Close();
            };

            int gap = this.Px(12);
            int wBtn1 = (int)(wIn * 0.58);
            int wBtn2 = wIn - wBtn1 - gap;
            int yBtn = this.Px(280);
            _btnTiepTuc.Bounds = new Rectangle(pad, yBtn, wBtn1, this.Px(42));
            _btnDangXuat.Bounds = new Rectangle(_btnTiepTuc.Right + gap, yBtn, wBtn2, this.Px(42));

            ClientSize = new Size(w, _btnTiepTuc.Bottom + this.Px(26));
            Controls.AddRange(new Control[] { _btnTiepTuc, _btnDangXuat });
            AcceptButton = _btnTiepTuc;
            CancelButton = _btnDangXuat;

            _timer.Tick += (_, _) =>
            {
                _giayConLai--;
                Invalidate();
                if (_giayConLai <= 0)
                {
                    _timer.Stop();
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var bTop = new SolidBrush(AppTheme.Chinh))
                g.FillRectangle(bTop, 0, 0, Width, this.Px(4));
            using (var pen = new Pen(AppTheme.VienO, 1.2f))
                g.DrawRectangle(pen, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            // Pill thong bao che do het gio
            int wPill = this.Px(_cheDoKhoaManHinh ? 178 : 150);
            var rPill = new RectangleF((Width - wPill) / 2f, this.Px(22), wPill, this.Px(26));
            using (var pPill = AppTheme.DuongBoGoc(rPill, this.Px(13)))
            {
                using (var bP = new SolidBrush(AppTheme.DemoNen)) g.FillPath(bP, pPill);
                using (var pP = new Pen(AppTheme.DemoVien, 1f)) g.DrawPath(pP, pPill);
            }
            TextRenderer.DrawText(g, _cheDoKhoaManHinh ? "Tự động khóa màn hình" : "Tự động đăng xuất", AppTheme.ChuNhoDam,
                Rectangle.Round(rPill), AppTheme.DemoChu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "Bạn còn ở đó không?", AppTheme.ChuTieuDeMan,
                new Rectangle(this.Px(24), this.Px(56), Width - this.Px(48), this.Px(34)),
                AppTheme.TieuDeMau, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            string phutText = _phutNhanRoi >= 60 && _phutNhanRoi % 60 == 0
                ? $"{_phutNhanRoi / 60} giờ"
                : $"{_phutNhanRoi} phút";
            string moTaHanhDong = _cheDoKhoaManHinh
                ? $"Không có thao tác trong {phutText}. Hệ thống sẽ tự khóa màn hình (giữ kết nối) sau:"
                : $"Không có thao tác trong {phutText}. Hệ thống sẽ tự đăng xuất sau:";
            TextRenderer.DrawText(g, moTaHanhDong,
                AppTheme.ChuThuong,
                new Rectangle(this.Px(28), this.Px(92), Width - this.Px(56), this.Px(38)),
                AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            // Vong tron dem nguoc 30s muot ma
            int d = this.Px(112);
            float cx = Width / 2f;
            float cy = this.Px(200);
            var rRing = new RectangleF(cx - d / 2f, cy - d / 2f, d, d);
            using (var pTrack = new Pen(AppTheme.NenChip, this.Px(8)))
                g.DrawEllipse(pTrack, rRing);

            float sweep = 360f * (_giayConLai / 30f);
            Color mauVong = _giayConLai <= 8 ? AppTheme.Loi : AppTheme.Chinh;
            using (var pProg = new Pen(mauVong, this.Px(8)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pProg, rRing, -90f, sweep);

            using var fBig = new Font("Segoe UI", 22F, FontStyle.Bold);
            TextRenderer.DrawText(g, _giayConLai.ToString(), fBig,
                new Rectangle((int)rRing.X, (int)rRing.Y + this.Px(14), d, this.Px(52)),
                mauVong, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "giây", AppTheme.ChuNho,
                new Rectangle((int)rRing.X, (int)rRing.Y + this.Px(62), d, this.Px(24)),
                AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
        }

        public static bool HienDemNguoc(Form? owner, int phutNhanRoi, bool cheDoKhoaManHinh = false)
        {
            HealthClient.Services.TrinhPhatAmThanh.PhatThongBao();
            using var nenToi = TaoNenToi(owner);
            if (owner != null) nenToi.Show(owner);
            try
            {
                using var dlg = new HopThoaiDemNguocDangXuat(phutNhanRoi, 30, cheDoKhoaManHinh);
                return dlg.ShowDialog(nenToi) == DialogResult.OK;
            }
            finally
            {
                nenToi.Close();
                owner?.Activate();
            }
        }

        internal static void ChupMauChoCapture(string outPath)
        {
            using var dlg = new HopThoaiDemNguocDangXuat(15, 30)
            {
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(120, 80)
            };
            dlg.Show();
            dlg._timer.Stop();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            dlg.Close();
        }

        private static Form TaoNenToi(Form? chu) => new()
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Bounds = chu?.Bounds ?? Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720),
            BackColor = Color.Black,
            Opacity = 0.35
        };
    }
}
