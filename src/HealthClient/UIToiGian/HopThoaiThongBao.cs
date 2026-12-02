using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    // Hop thoai thong bao toi gian, trang trong (thay the MessageBox mac dinh cua Windows)
    internal sealed class HopThoaiThongBao : Form
    {
        private readonly Color _mauNhan;
        private readonly Color _mauNenIcon;
        private readonly LucideIconKind _icon;

        private HopThoaiThongBao(
            string tieuDe,
            string noiDung,
            string chuNut,
            Color mauNhan,
            Color mauNenIcon,
            LucideIconKind icon,
            string? chuNutPhu = null,
            KieuNut kieuNutChinh = KieuNut.Chinh)
        {
            _mauNhan = mauNhan;
            _mauNenIcon = mauNenIcon;
            _icon = icon;

            Text = tieuDe;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = AppTheme.NenTrang;
            Font = AppTheme.ChuThuong;
            DoubleBuffered = true;

            int w = (noiDung.Length > 150 || !string.IsNullOrEmpty(chuNutPhu)) ? this.Px(468) : this.Px(430);
            int pad = this.Px(28);
            int wNoiDung = w - pad * 2;

            var lblTd = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuMucLon,
                ForeColor = AppTheme.TieuDeMau,
                BackColor = AppTheme.NenTrang,
                Text = tieuDe,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(pad, this.Px(96), wNoiDung, this.Px(34))
            };

            int hNd = ChuThoang.DoCao(noiDung, AppTheme.ChuDoc, wNoiDung, this.Px(6), this.Px(8));
            var lblNd = new DoanChuThoang
            {
                Font = AppTheme.ChuDoc,
                ForeColor = AppTheme.ChuPhu,
                BackColor = AppTheme.NenTrang,
                Text = noiDung,
                GianDongPx = this.Px(6),
                GianDoanPx = this.Px(8),
                Bounds = new Rectangle(pad, this.Px(134), wNoiDung, Math.Max(this.Px(44), hNd + this.Px(10)))
            };

            int yNut = lblNd.Bottom + this.Px(20);
            var btnOk = new FlatButton
            {
                Kieu = kieuNutChinh,
                BanKinhBo = 6,
                Text = chuNut,
                Font = AppTheme.ChuDocDam
            };
            btnOk.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

            if (!string.IsNullOrEmpty(chuNutPhu))
            {
                int gapBtn = this.Px(12);
                int wBtn = this.Px(176);
                int xStart = (w - (wBtn * 2 + gapBtn)) / 2;
                var btnPhu = new FlatButton
                {
                    Kieu = KieuNut.Vien,
                    BanKinhBo = 6,
                    Text = chuNutPhu,
                    Font = AppTheme.ChuDocDam,
                    Bounds = new Rectangle(xStart, yNut, wBtn, this.Px(44))
                };
                btnPhu.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
                btnOk.Bounds = new Rectangle(xStart + wBtn + gapBtn, yNut, wBtn, this.Px(44));

                ClientSize = new Size(w, btnOk.Bottom + this.Px(26));
                Controls.AddRange(new Control[] { lblTd, lblNd, btnPhu, btnOk });
                AcceptButton = btnOk;
                CancelButton = btnPhu;
            }
            else
            {
                int wNut = this.Px(210);
                btnOk.Bounds = new Rectangle((w - wNut) / 2, yNut, wNut, this.Px(44));

                ClientSize = new Size(w, btnOk.Bottom + this.Px(26));
                Controls.AddRange(new Control[] { lblTd, lblNd, btnOk });
                AcceptButton = btnOk;
                CancelButton = btnOk;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Dai mau nhan trang trong o canh tren (4px)
            using (var bDai = new SolidBrush(_mauNhan))
                g.FillRectangle(bDai, 0, 0, Width, this.Px(4));

            // Vien khung sach se
            using (var pVien = new Pen(AppTheme.VienO, 1.2f))
                g.DrawRectangle(pVien, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            // Vong tron hao quang mem + bieu tuong chinh giua
            int dNgoai = this.Px(58);
            int dTrong = this.Px(44);
            float cx = Width / 2f;
            float cy = this.Px(52);

            using (var bNgoai = new SolidBrush(Color.FromArgb(145, _mauNenIcon)))
                g.FillEllipse(bNgoai, cx - dNgoai / 2f, cy - dNgoai / 2f, dNgoai, dNgoai);
            using (var bTrong = new SolidBrush(_mauNenIcon))
                g.FillEllipse(bTrong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);
            using (var pVong = new Pen(Color.FromArgb(120, _mauNhan), 1.4f))
                g.DrawEllipse(pVong, cx - dTrong / 2f, cy - dTrong / 2f, dTrong, dTrong);

            int szIc = this.Px(22);
            LucideIcons.Draw(g, _icon,
                new RectangleF(cx - szIc / 2f, cy - szIc / 2f, szIc, szIc), _mauNhan, 2.3f);
        }

        public static void Hien(
            IWin32Window? owner,
            string tieuDe,
            string noiDung,
            LucideIconKind icon,
            Color mauNhan,
            Color mauNenIcon,
            string chuNut = "Đã hiểu",
            KieuNut kieuNutChinh = KieuNut.Chinh)
        {
            using var dlg = new HopThoaiThongBao(
                tieuDe,
                noiDung,
                chuNut,
                mauNhan,
                mauNenIcon,
                icon,
                null,
                kieuNutChinh);
            if (owner != null) dlg.ShowDialog(owner);
            else dlg.ShowDialog();
        }

        public static bool HoiXacNhan(
            IWin32Window? owner,
            string tieuDe,
            string noiDung,
            string chuNutDongY,
            string chuNutHuy,
            LucideIconKind icon,
            Color mauNhan,
            Color mauNenIcon,
            KieuNut kieuNutDongY = KieuNut.Chinh)
        {
            using var dlg = new HopThoaiThongBao(
                tieuDe,
                noiDung,
                chuNutDongY,
                mauNhan,
                mauNenIcon,
                icon,
                chuNutHuy,
                kieuNutDongY);
            DialogResult res = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
            return res == DialogResult.OK;
        }

        public static void HienThanhCong(IWin32Window? owner, string tieuDe, string noiDung, string chuNut = "Tiếp tục")
        {
            Hien(owner, tieuDe, noiDung, LucideIconKind.Check, AppTheme.Phu, AppTheme.ChipMint, chuNut);
        }

        public static void HienSaoChepThanhCong(IWin32Window? owner, string tieuDe, string noiDung)
        {
            Hien(owner, tieuDe, noiDung, LucideIconKind.CircleCheck, AppTheme.Phu, AppTheme.ChipMint, "Đã hiểu");
        }

        public static void HienThongTin(
            IWin32Window? owner,
            string tieuDe,
            string noiDung,
            LucideIconKind icon = LucideIconKind.Info,
            string chuNut = "Đã hiểu")
        {
            Hien(owner, tieuDe, noiDung, icon, AppTheme.Chinh, AppTheme.ChipXanh, chuNut);
        }

        public static void HienCanhBao(
            IWin32Window? owner,
            string tieuDe,
            string noiDung,
            string chuNut = "Đã hiểu")
        {
            Hien(owner, tieuDe, noiDung, LucideIconKind.TriangleAlert, AppTheme.CamDam, Color.FromArgb(255, 247, 237), chuNut);
        }

        public static void HienKhoaTinhNang(IWin32Window? owner, string tenTinhNang, string? moTa = null)
        {
            Hien(
                owner,
                $"{tenTinhNang} đang tạm khóa",
                string.IsNullOrWhiteSpace(moTa)
                    ? "Tính năng này sẽ được mở và hoàn thiện ở bước xây dựng tiếp theo. Hiện tại phiên bản đang tập trung hoàn chỉnh giao diện Trang chủ."
                    : moTa,
                LucideIconKind.Lock,
                AppTheme.Chinh,
                AppTheme.ChipXanh,
                "Đã hiểu");
        }

        public static void HienKhoaNhanTinBacSi(IWin32Window? owner, string hoTenBs, string noiCongTac)
        {
            string noiDung =
                $"Bác sĩ {hoTenBs} sử dụng số tổng đài công khai của {noiCongTac} để người dùng tự liên hệ." +
                $"{Environment.NewLine}{Environment.NewLine}" +
                "Hệ thống chỉ mở nhắn tin trực tiếp với bác sĩ do quản trị viên thêm và công bố. Nếu chuyên khoa/bệnh này chưa có bác sĩ, vui lòng vào phần Báo lỗi / Góp ý gửi yêu cầu cho quản trị viên bổ sung.";
            Hien(
                owner,
                "Khóa nhắn tin trực tiếp",
                noiDung,
                LucideIconKind.Lock,
                AppTheme.Chinh,
                AppTheme.ChipXanh,
                "Đã hiểu");
        }

        public static void HienChiTietThongBao(
            IWin32Window? owner,
            string loai,
            string tieuDe,
            string thoiGian,
            string noiDungChiTiet,
            Color mauNhan,
            Color mauNenIcon,
            LucideIconKind icon)
        {
            string noiDung = $"[{loai}] · Phát lúc {thoiGian}{Environment.NewLine}{Environment.NewLine}{noiDungChiTiet}";
            Hien(owner, tieuDe, noiDung, icon, mauNhan, mauNenIcon, "Đóng");
        }

        internal static void ChupHopThoaiMauChoCapture(
            string outPath,
            string tieuDe,
            string noiDung,
            LucideIconKind icon,
            Color mauNhan,
            Color mauNenIcon,
            string chuNut = "Đã hiểu",
            string? chuNutPhu = null,
            KieuNut kieuNutChinh = KieuNut.Chinh)
        {
            using var dlg = new HopThoaiThongBao(tieuDe, noiDung, chuNut, mauNhan, mauNenIcon, icon, chuNutPhu, kieuNutChinh)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-2400, 0),
                ShowInTaskbar = false
            };
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            Console.WriteLine($"Captured {Path.GetFileName(outPath)}");
            dlg.Close();
        }
    }
}
