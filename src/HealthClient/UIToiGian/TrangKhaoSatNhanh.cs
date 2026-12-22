using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 6b: Phieu Khao sat suc khoe nhanh (1-2 phut) gom 6 phan A-F.
    /// Sua triet de loi khoang trong phia tren khi cuon/doi kich thuoc,
    /// bo tri card D 2 cot chong khuyet chu, va can le rong rai giua cac o voi vien duoi.
    /// </summary>
    internal sealed class TrangKhaoSatNhanh : UserControl, ITrang
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;

        private readonly KhungCuonMuot _cuon = new();
        private readonly TheBoGocPanel _khungNoiDung = new();
        private readonly Label _lblTieuDe = new();
        private readonly Label _lblMoTa = new();
        private readonly FlatButton _nutTuDienHoSo = new();
        private readonly Label _lblTrangThaiHoSo = new();

        private readonly ThePhanKhaoSat _theA = new("A", "Thông tin chung", "* Bắt buộc 2 mục", true, Color.FromArgb(29, 99, 184), Color.FromArgb(238, 245, 255));
        private readonly ThePhanKhaoSat _theB = new("B", "Triệu chứng hiện tại", "* Bắt buộc 2 mục", true, Color.FromArgb(15, 118, 110), Color.FromArgb(236, 250, 248));
        private readonly ThePhanKhaoSat _theC = new("C", "Thời gian & mức độ", "* Bắt buộc 2 mục", true, Color.FromArgb(180, 83, 9), Color.FromArgb(255, 251, 235));
        private readonly ThePhanKhaoSat _theD = new("D", "Tiền sử & bệnh nền", "Không bắt buộc", false, Color.FromArgb(67, 56, 202), Color.FromArgb(238, 242, 255));
        private readonly ThePhanKhaoSat _theE = new("E", "Thuốc & dị ứng", "Không bắt buộc", false, Color.FromArgb(190, 18, 60), Color.FromArgb(255, 241, 242));
        private readonly ThePhanKhaoSat _theF = new("F", "Thói quen & ghi chú", "Không bắt buộc", false, Color.FromArgb(21, 128, 61), Color.FromArgb(240, 253, 244));

        // A controls
        private readonly NhomNutChonDon _chonGioiTinh = new("Nam", "Nữ", "Khác");
        private readonly ONhapSoBoGoc _numNamSinh = new()
        {
            MinValue = 1920,
            MaxValue = DateTime.Now.Year,
            Step = 1,
            DefaultWhenEmpty = 1998,
            Decimals = 0,
            ChoPhepTrong = false,
            PlaceholderText = "VD: 1998"
        };
        private readonly Label _lblTuoi = new();
        private readonly ONhapSoBoGoc _numChieuCao = new()
        {
            MinValue = 50,
            MaxValue = 230,
            Step = 1,
            DefaultWhenEmpty = 165,
            Decimals = 0,
            ChoPhepTrong = true,
            UnitText = "cm",
            PlaceholderText = "VD: 168"
        };
        private readonly ONhapSoBoGoc _numCanNang = new()
        {
            MinValue = 10,
            MaxValue = 200,
            Step = 1,
            DefaultWhenEmpty = 60,
            Decimals = 0,
            ChoPhepTrong = true,
            UnitText = "kg",
            PlaceholderText = "VD: 62"
        };
        private readonly OTich _chkMangThai = new() { Text = "Đang mang thai / cho con bú (nếu có)", Visible = false };

        // B controls
        private readonly List<NhomCoQuanItem> _nhomItems;
        private readonly OChonBoGoc _cboNhom = new() { AccentFocusColor = Color.FromArgb(15, 118, 110) };
        private readonly ONhapSoBoGoc _numNhietDo = new()
        {
            MinValue = 35.0m,
            MaxValue = 42.5m,
            Step = 0.1m,
            DefaultWhenEmpty = 37.5m,
            Decimals = 1,
            ChoPhepTrong = true,
            UnitText = "°C",
            PlaceholderText = "VD: 38.2",
            AccentFocusColor = Color.FromArgb(15, 118, 110)
        };
        private readonly Panel _gridTrieuChung = new();
        private readonly List<OTichVienBo> _tilesTrieuChung = new();
        private readonly HashSet<int> _selectedSymptomIds = new();
        private readonly ToolTip _tipTrieuChung = new();

        // C controls
        private readonly NhomNutChonDon _chonThoiGian = new("Dưới 24 giờ", "1–3 ngày", "Trên 3 ngày")
        {
            AccentColor = Color.FromArgb(180, 83, 9),
            AccentBg = Color.FromArgb(255, 251, 235),
            SelectedIndex = 1
        };
        private readonly NhomNutChonDon _chonMucDo = new("Nhẹ", "Vừa", "Nặng")
        {
            AccentColor = Color.FromArgb(180, 83, 9),
            AccentBg = Color.FromArgb(255, 251, 235),
            SelectedIndex = 1
        };

        // D controls (6 o tich 2 cot x 3 hang -> KHONG bao gio cat chu ...)
        private readonly OTichVienBo[] _tilesBenhNen;
        private readonly ONhapBoGoc _txtPhauThuat = new()
        {
            PlaceholderText = "Bỏ trống nếu không có (phía bác sĩ hiện \"Chưa có dữ liệu\")",
            AccentFocusColor = Color.FromArgb(67, 56, 202)
        };

        // E controls
        private readonly ONhapBoGoc _txtThuocDangDung = new()
        {
            PlaceholderText = "VD: Omeprazol 20mg...",
            AccentFocusColor = Color.FromArgb(190, 18, 60)
        };
        private readonly ONhapBoGoc _txtDiUngThuoc = new()
        {
            PlaceholderText = "VD: Penicillin...",
            AccentFocusColor = Color.FromArgb(190, 18, 60)
        };
        private readonly ONhapBoGoc _txtDiUngKhac = new()
        {
            PlaceholderText = "VD: Hải sản, phấn hoa...",
            AccentFocusColor = Color.FromArgb(190, 18, 60)
        };

        // F controls
        private readonly OChonBoGoc _cboHutThuoc = new() { AccentFocusColor = Color.FromArgb(21, 128, 61) };
        private readonly OChonBoGoc _cboRuouBia = new() { AccentFocusColor = Color.FromArgb(21, 128, 61) };
        private readonly ONhapBoGoc _txtGhiChu = new()
        {
            PlaceholderText = "VD: Tối qua có ăn hải sản, sốt nhẹ về chiều...",
            AccentFocusColor = Color.FromArgb(21, 128, 61)
        };

        // Bottom action bar
        private readonly Panel _chanKhaoSat = new();
        private readonly Label _lblLuuY = new();
        private readonly Label _lblLoi = new();
        private readonly FlatButton _nutBoQua = new();
        private readonly FlatButton _nutHoanTat = new();

        private bool _dangBoTri;

        public IButtonControl? NutMacDinh => _nutHoanTat;
        public FormField? OBatDau => null;

        public TrangKhaoSatNhanh(FrmVo shell)
        {
            _shell = shell;
            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _nhomItems = _shell.TraCuuService.LayDanhSachNhomCoQuan().ToList();

            string[] benhNenTen =
            {
                "Tăng huyết áp", "Đái tháo đường",
                "Hen suyễn / bệnh phổi", "Bệnh tim mạch",
                "Dạ dày – tá tràng", "Gan / thận"
            };
            _tilesBenhNen = new OTichVienBo[benhNenTen.Length];
            for (int i = 0; i < benhNenTen.Length; i++)
            {
                _tilesBenhNen[i] = new OTichVienBo(benhNenTen[i])
                {
                    AccentColor = Color.FromArgb(67, 56, 202),
                    AccentBg = Color.FromArgb(238, 242, 255)
                };
            }

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.KhaoSatNhanh);
            _vungNoiDung = _khung.NoiDung;

            TaoNoiDungChinh();
            TaoThanhChan();

            _vungNoiDung.Controls.Add(_cuon);
            _vungNoiDung.Controls.Add(_chanKhaoSat);

            Controls.Add(_khung);

            NapTuHoSo(_shell.HoSoHienTai, hienThongBao: false);
            NapPhieuTruocNeuCo();

            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();
            _cuon.CanBoTriLai += () => { if (!IsDisposed) BoTri(); };
            _cuon.VisibleChanged += (_, _) => { if (!IsDisposed && _cuon.Visible) BeginInvoke(BoTri); };
            Disposed += (_, _) => _tipTrieuChung.Dispose();
            BoTri();
        }

        internal bool KiemTraThanhCuonDocSanSang() =>
            _cuon.VerticalScroll.Visible && _cuon.AutoScrollMinSize.Height > _cuon.ClientSize.Height;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BeginInvoke(BoTri);
        }

        internal IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();
        internal void MoThongBaoHeaderChoCapture() => _khung.MoThongBaoNgayChoCapture();
        internal void MoTaiKhoanHeaderChoCapture() => _khung.MoTaiKhoanNgayChoCapture();

        private void TaoNoiDungChinh()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _cuon.AutoScroll = true;

            _khungNoiDung.BackColor = AppTheme.Nen;

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Phiếu khảo sát sức khỏe nhanh (1–2 phút)";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _lblMoTa.AutoSize = false;
            _lblMoTa.UseMnemonic = false;
            _lblMoTa.Text = "Gồm 6 phần A–F (cuộn xuống để điền C–F). Dấu * đỏ là mục bắt buộc; mục khác có thể bỏ trống.";
            _lblMoTa.Font = AppTheme.ChuThuong;
            _lblMoTa.ForeColor = AppTheme.ChuPhu;

            _nutTuDienHoSo.Text = "Tự điền từ Hồ sơ";
            _nutTuDienHoSo.Kieu = KieuNut.Nhat;
            _nutTuDienHoSo.BanKinhBo = 8;
            _nutTuDienHoSo.LucideIcon = LucideIconKind.User;
            _nutTuDienHoSo.Font = AppTheme.ChuNut;
            _nutTuDienHoSo.Visible = false;
            _nutTuDienHoSo.Click += (_, _) => _ = TuDienTuHoSoAsync();

            _lblTrangThaiHoSo.AutoSize = false;
            _lblTrangThaiHoSo.UseMnemonic = false;
            _lblTrangThaiHoSo.Font = new Font(AppTheme.ChuNho.FontFamily, 8.8F, FontStyle.Italic);
            _lblTrangThaiHoSo.ForeColor = AppTheme.Phu;
            _lblTrangThaiHoSo.TextAlign = ContentAlignment.MiddleRight;
            _lblTrangThaiHoSo.Visible = false;

            TaoNoiDungTheA();
            TaoNoiDungTheB();
            TaoNoiDungTheC();
            TaoNoiDungTheD();
            TaoNoiDungTheE();
            TaoNoiDungTheF();

            _khungNoiDung.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _lblMoTa,
                _theA, _theB, _theC, _theD, _theE, _theF
            });

            _cuon.Controls.Add(_khungNoiDung);
        }

        private void TaoNoiDungTheA()
        {
            _theA.Controls.Add(TaoNhanBatBuoc("Giới tính"));
            _chonGioiTinh.AccentColor = _theA.AccentColor;
            _chonGioiTinh.AccentBg = _theA.HeaderBg;
            _chonGioiTinh.SelectedIndexChanged += (_, _) =>
            {
                bool laNu = _chonGioiTinh.SelectedIndex == 1;
                if (_chkMangThai.Visible != laNu)
                {
                    _chkMangThai.Visible = laNu;
                    if (!laNu) _chkMangThai.Checked = false;
                    BoTri();
                }
            };

            _theA.Controls.Add(TaoNhanBatBuoc("Năm sinh"));
            _numNamSinh.AccentFocusColor = _theA.AccentColor;
            _numNamSinh.ValueChanged += (_, _) => CapNhatTuoi();

            _lblTuoi.Font = AppTheme.ChuNhoDam;
            _lblTuoi.ForeColor = _theA.AccentColor;
            _lblTuoi.BackColor = _theA.HeaderBg;
            _lblTuoi.TextAlign = ContentAlignment.MiddleCenter;
            _lblTuoi.UseMnemonic = false;

            var lblChieuCao = TaoNhanPhu("Chiều cao (không bắt buộc)");
            var fntChieuCao = new Font(AppTheme.ChuNho.FontFamily, 8.5F);
            lblChieuCao.Font = fntChieuCao;
            lblChieuCao.Disposed += (_, _) => fntChieuCao.Dispose();
            _theA.Controls.Add(lblChieuCao);
            _numChieuCao.AccentFocusColor = _theA.AccentColor;

            var lblCanNang = TaoNhanPhu("Cân nặng (không bắt buộc)");
            var fntCanNang = new Font(AppTheme.ChuNho.FontFamily, 8.5F);
            lblCanNang.Font = fntCanNang;
            lblCanNang.Disposed += (_, _) => fntCanNang.Dispose();
            _theA.Controls.Add(lblCanNang);
            _numCanNang.AccentFocusColor = _theA.AccentColor;

            _chkMangThai.Font = AppTheme.ChuNhoDam;
            _chkMangThai.ForeColor = AppTheme.Chu;

            _theA.Controls.AddRange(new Control[]
            {
                _chonGioiTinh, _numNamSinh, _lblTuoi, _numChieuCao, _numCanNang, _chkMangThai
            });
        }

        private void TaoNoiDungTheB()
        {
            _theB.Controls.Add(TaoNhanBatBuoc("Nhóm cơ quan chính"));
            _cboNhom.DatDanhSach(_nhomItems.Select(n => n.Ten), 0);
            _cboNhom.SelectedIndexChanged += (_, _) =>
            {
                NapDanhSachTrieuChungB();
                BoTri();
            };

            _theB.Controls.Add(TaoNhanPhu("Nhiệt độ đo được (nếu có)"));

            _theB.Controls.Add(TaoNhanBatBuoc("Triệu chứng cụ thể"));
            _gridTrieuChung.BackColor = AppTheme.NenTrang;

            _theB.Controls.AddRange(new Control[] { _cboNhom, _numNhietDo, _gridTrieuChung });
            NapDanhSachTrieuChungB();
        }

        private void NapDanhSachTrieuChungB()
        {
            int idx = Math.Clamp(_cboNhom.SelectedIndex, 0, Math.Max(0, _nhomItems.Count - 1));
            var nhom = _nhomItems[idx];

            _gridTrieuChung.SuspendLayout();
            var cu = _gridTrieuChung.Controls.Cast<Control>().ToArray();
            _gridTrieuChung.Controls.Clear();
            foreach (var c in cu) c.Dispose();
            _tilesTrieuChung.Clear();

            foreach (var tc in _shell.TraCuuService.LayTrieuChungTheoNhom(nhom.Ma))
            {
                var tile = new OTichVienBo(tc.Ten, _selectedSymptomIds.Contains(tc.Id))
                {
                    Font = AppTheme.ChuNho,
                    ChoPhepXuongDong = true,
                    AccentColor = _theB.AccentColor,
                    AccentBg = _theB.HeaderBg
                };
                _tipTrieuChung.SetToolTip(tile, string.IsNullOrWhiteSpace(tc.MoTa) ? tc.Ten : $"{tc.Ten}\n{tc.MoTa}");
                int capturedId = tc.Id;
                tile.CheckedChanged += (_, _) =>
                {
                    if (tile.Checked) _selectedSymptomIds.Add(capturedId);
                    else _selectedSymptomIds.Remove(capturedId);
                };
                _tilesTrieuChung.Add(tile);
                _gridTrieuChung.Controls.Add(tile);
            }
            _gridTrieuChung.ResumeLayout();
        }

        private void TaoNoiDungTheC()
        {
            _theC.Controls.Add(TaoNhanBatBuoc("Khởi phát / kéo dài"));
            _theC.Controls.Add(TaoNhanBatBuoc("Mức độ khó chịu"));
            _theC.Controls.Add(_chonThoiGian);
            _theC.Controls.Add(_chonMucDo);
        }

        private void TaoNoiDungTheD()
        {
            foreach (var tile in _tilesBenhNen)
                _theD.Controls.Add(tile);
            _theD.Controls.Add(TaoNhanPhu("Tiền sử phẫu thuật (nếu có)"));
            _theD.Controls.Add(_txtPhauThuat);
        }

        private void TaoNoiDungTheE()
        {
            _theE.Controls.Add(TaoNhanPhu("Thuốc đang dùng (nếu có)"));
            _theE.Controls.Add(TaoNhanPhu("Dị ứng thuốc (nếu có)"));
            _theE.Controls.Add(TaoNhanPhu("Dị ứng thức ăn / khác (nếu có)"));
            _theE.Controls.AddRange(new Control[] { _txtThuocDangDung, _txtDiUngThuoc, _txtDiUngKhac });
        }

        private void TaoNoiDungTheF()
        {
            _theF.Controls.Add(TaoNhanPhu("Hút thuốc lá (không bắt buộc)"));
            _cboHutThuoc.DatDanhSach(new[] { "Chưa chọn (để trống)", "Không", "Thỉnh thoảng", "Thường xuyên" }, 0);

            _theF.Controls.Add(TaoNhanPhu("Rượu bia (không bắt buộc)"));
            _cboRuouBia.DatDanhSach(new[] { "Chưa chọn (để trống)", "Không", "Thỉnh thoảng", "Thường xuyên" }, 0);

            _theF.Controls.Add(TaoNhanPhu("Ghi chú thêm cho bác sĩ (nếu có)"));
            _theF.Controls.AddRange(new Control[] { _cboHutThuoc, _cboRuouBia, _txtGhiChu });
        }

        private void TaoThanhChan()
        {
            _chanKhaoSat.Dock = DockStyle.Bottom;
            _chanKhaoSat.Height = this.Px(74);
            _chanKhaoSat.BackColor = AppTheme.NenTrang;
            _chanKhaoSat.Paint += (_, e) =>
            {
                using var p = new Pen(AppTheme.Vien, 1f);
                e.Graphics.DrawLine(p, 0, 0, _chanKhaoSat.Width, 0);
            };

            _lblLuuY.UseMnemonic = false;
            _lblLuuY.Font = AppTheme.ChuNho;
            _lblLuuY.ForeColor = AppTheme.ChuPhu;
            _lblLuuY.Text = "Phiếu chỉ gửi cho bác sĩ khi bạn nhắn tin và rà soát tích đồng ý đính kèm.";

            _lblLoi.UseMnemonic = false;
            _lblLoi.Font = AppTheme.ChuNhoDam;
            _lblLoi.ForeColor = AppTheme.Loi;
            _lblLoi.TextAlign = ContentAlignment.TopLeft;
            _lblLoi.Visible = false;

            _nutBoQua.Text = "Bỏ qua";
            _nutBoQua.Kieu = KieuNut.Vien;
            _nutBoQua.BanKinhBo = 8;
            _nutBoQua.Font = AppTheme.ChuNut;
            _nutBoQua.Size = new Size(this.Px(118), this.Px(40));
            _nutBoQua.Click += (_, _) => _shell.MoTrangTraCuu();

            _nutHoanTat.Text = "Hoàn tất khảo sát";
            _nutHoanTat.Kieu = KieuNut.Chinh;
            _nutHoanTat.BanKinhBo = 8;
            _nutHoanTat.LucideIcon = LucideIconKind.Check;
            _nutHoanTat.Font = AppTheme.ChuNut;
            _nutHoanTat.Size = new Size(this.Px(194), this.Px(40));
            _nutHoanTat.Click += (_, _) => _ = HoanTatAsync();

            _chanKhaoSat.Controls.AddRange(new Control[] { _lblLuuY, _lblLoi, _nutBoQua, _nutHoanTat });
            _chanKhaoSat.Resize += (_, _) =>
            {
                if (_chanKhaoSat.Width < 120) return;
                int pad = this.Px(24);
                int y = (_chanKhaoSat.Height - _nutHoanTat.Height) / 2;
                _nutHoanTat.Location = new Point(_chanKhaoSat.Width - pad - _nutHoanTat.Width, y);
                _nutBoQua.Location = new Point(_nutHoanTat.Left - this.Px(10) - _nutBoQua.Width, y);
                int wLeft = Math.Max(this.Px(160), _nutBoQua.Left - pad - this.Px(12));
                _lblLuuY.Bounds = new Rectangle(pad, this.Px(10), wLeft, this.Px(22));
                _lblLoi.Bounds = new Rectangle(pad, this.Px(34), wLeft, this.Px(34));
            };
        }

        private static Label TaoNhanBatBuoc(string text) => new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Text = text + " *",
            Font = AppTheme.ChuNhoDam,
            ForeColor = AppTheme.TieuDeMau,
            BackColor = AppTheme.NenTrang
        };

        private static Label TaoNhanPhu(string text) => new()
        {
            AutoSize = false,
            UseMnemonic = false,
            Text = text,
            Font = AppTheme.ChuNho,
            ForeColor = AppTheme.ChuPhu,
            BackColor = AppTheme.NenTrang
        };

        private void CapNhatTuoi()
        {
            decimal? v = _numNamSinh.NumericValue;
            if (v.HasValue && v.Value >= 1900 && v.Value <= DateTime.Now.Year)
                _lblTuoi.Text = $"{DateTime.Now.Year - (int)v.Value} tuổi";
            else
                _lblTuoi.Text = string.Empty;
        }

        private async Task TuDienTuHoSoAsync()
        {
            _nutTuDienHoSo.Enabled = false;
            try
            {
                var hs = await _shell.TraCuuService.LayHoSoDeDienSanAsync(_shell.HoSoHienTai);
                if (IsDisposed) return;
                NapTuHoSo(hs, hienThongBao: true);
            }
            catch
            {
                if (!IsDisposed) _lblTrangThaiHoSo.Text = "Chưa lấy được hồ sơ từ máy chủ — dùng hồ sơ trong phiên.";
            }
            finally
            {
                if (!IsDisposed) _nutTuDienHoSo.Enabled = true;
            }
        }

        private void NapTuHoSo(HoSoSucKhoeTomTat hs, bool hienThongBao)
        {
            if (string.Equals(hs.GioiTinh, "Nữ", StringComparison.OrdinalIgnoreCase)) _chonGioiTinh.SelectedIndex = 1;
            else if (string.Equals(hs.GioiTinh, "Khác", StringComparison.OrdinalIgnoreCase)) _chonGioiTinh.SelectedIndex = 2;
            else if (string.Equals(hs.GioiTinh, "Nam", StringComparison.OrdinalIgnoreCase)) _chonGioiTinh.SelectedIndex = 0;

            if (hs.NamSinh.HasValue) _numNamSinh.NumericValue = hs.NamSinh.Value;
            if (hs.ChieuCaoCm.HasValue) _numChieuCao.NumericValue = hs.ChieuCaoCm.Value;
            if (hs.CanNangKg.HasValue) _numCanNang.NumericValue = hs.CanNangKg.Value;

            if (!string.IsNullOrWhiteSpace(hs.DiUngThuoc)) _txtDiUngThuoc.Text = hs.DiUngThuoc;
            if (!string.IsNullOrWhiteSpace(hs.ThuocDangDung)) _txtThuocDangDung.Text = hs.ThuocDangDung;
            if (!string.IsNullOrWhiteSpace(hs.BenhNen))
            {
                foreach (var tile in _tilesBenhNen)
                {
                    if (hs.BenhNen.Contains(tile.Text, StringComparison.OrdinalIgnoreCase) ||
                        (tile.Text.Contains("Dạ dày") && hs.BenhNen.Contains("dạ dày", StringComparison.OrdinalIgnoreCase)))
                    {
                        tile.Checked = true;
                    }
                }
            }

            if (hienThongBao)
            {
                _lblTrangThaiHoSo.Text = hs.NguonTuServer
                    ? "Đã điền sẵn từ Hồ sơ sức khỏe đã đồng bộ."
                    : "Đã điền sẵn từ Hồ sơ sức khỏe trong phiên.";
                _lblTrangThaiHoSo.Visible = true;
                BoTri();
            }
        }

        private void NapPhieuTruocNeuCo()
        {
            var prev = _shell.PhieuKhaoSatGanNhat;
            if (prev == null) return;

            int idx = _nhomItems.FindIndex(n => n.Ma == prev.MaNhomCoQuan);
            if (idx >= 0) _cboNhom.SelectedIndex = idx;

            _selectedSymptomIds.Clear();
            foreach (int id in prev.TrieuChungIds) _selectedSymptomIds.Add(id);
            NapDanhSachTrieuChungB();
            if (prev.NhietDoC.HasValue) _numNhietDo.NumericValue = prev.NhietDoC.Value;
            if (!string.IsNullOrWhiteSpace(prev.GhiChuThem)) _txtGhiChu.Text = prev.GhiChuThem;
        }

        internal void DienMauChoCapture()
        {
            _chonGioiTinh.SelectedIndex = 0;
            _numNamSinh.NumericValue = 1998;
            _numChieuCao.NumericValue = 168;
            _numCanNang.NumericValue = 62;
            _cboNhom.SelectedIndex = 0;
            _selectedSymptomIds.Clear();
            _selectedSymptomIds.Add(1);
            _selectedSymptomIds.Add(2);
            NapDanhSachTrieuChungB();
            _numNhietDo.NumericValue = 38.5m;
            _chonThoiGian.SelectedIndex = 1;
            _chonMucDo.SelectedIndex = 1;
            _txtGhiChu.Text = "Ho khan 2 ngày nay, sốt nhẹ về chiều.";
            _cuon.AutoScrollPosition = Point.Empty;
            BoTri();
        }

        internal void CuonXuongCuoiChoCapture()
        {
            _cuon.PerformLayout();
            Application.DoEvents();
            int maxY = Math.Max(0, _khungNoiDung.Height - _cuon.ClientSize.Height);
            _cuon.AutoScrollPosition = new Point(0, maxY);
            _cuon.PerformLayout();
            Application.DoEvents();
        }

        internal void CuonLenDauSauKhiCuonChoCapture()
        {
            _cuon.AutoScrollPosition = Point.Empty;
            _cuon.PerformLayout();
            Application.DoEvents();
            BoTri();
        }

        private async Task HoanTatAsync()
        {
            _lblLoi.Visible = false;

            string? gioiTinh = _chonGioiTinh.SelectedValue;
            if (string.IsNullOrEmpty(gioiTinh))
            {
                BaoLoi("Vui lòng chọn mục bắt buộc: Giới tính (*).");
                return;
            }

            decimal? nsVal = _numNamSinh.NumericValue;
            if (!nsVal.HasValue || nsVal.Value < 1900 || nsVal.Value > DateTime.Now.Year)
            {
                BaoLoi("Vui lòng nhập Năm sinh (*) hợp lệ (1900–hiện tại).");
                _numNamSinh.Focus();
                return;
            }
            int namSinh = (int)nsVal.Value;

            int idxNhom = Math.Clamp(_cboNhom.SelectedIndex, 0, Math.Max(0, _nhomItems.Count - 1));
            var nhom = _nhomItems[idxNhom];

            if (_selectedSymptomIds.Count == 0)
            {
                BaoLoi("Vui lòng chọn ít nhất 1 Triệu chứng cụ thể (*).");
                return;
            }

            string? thoiGian = _chonThoiGian.SelectedValue;
            string? mucDo = _chonMucDo.SelectedValue;
            if (string.IsNullOrEmpty(thoiGian) || string.IsNullOrEmpty(mucDo))
            {
                BaoLoi("Vui lòng chọn Thời gian khởi phát (*) và Mức độ khó chịu (*).");
                return;
            }

            string[] tenTrieuChung = _selectedSymptomIds
                .Select(id => _shell.TraCuuService.TimTrieuChungTheoId(id)?.Ten ?? "")
                .Where(s => s.Length > 0)
                .ToArray();

            var phieu = new PhieuKhaoSatNhanh
            {
                GioiTinh = gioiTinh,
                NamSinh = namSinh,
                ChieuCaoCm = _numChieuCao.NumericValue,
                CanNangKg = _numCanNang.NumericValue,
                DangMangThaiChoConBu = _chonGioiTinh.SelectedIndex == 1 ? _chkMangThai.Checked : null,
                MaNhomCoQuan = nhom.Ma,
                TenNhomCoQuan = nhom.Ten,
                TrieuChungIds = _selectedSymptomIds.ToArray(),
                TenTrieuChungChon = tenTrieuChung,
                NhietDoC = _numNhietDo.NumericValue,
                ThoiGianKeoDai = thoiGian,
                MucDoKhoChiu = mucDo,
                BenhNenChon = _tilesBenhNen.Where(c => c.Checked).Select(c => c.Text).ToArray(),
                TienSuPhauThuat = string.IsNullOrWhiteSpace(_txtPhauThuat.Text) ? null : _txtPhauThuat.Text.Trim(),
                ThuocDangDung = string.IsNullOrWhiteSpace(_txtThuocDangDung.Text) ? null : _txtThuocDangDung.Text.Trim(),
                DiUngThuoc = string.IsNullOrWhiteSpace(_txtDiUngThuoc.Text) ? null : _txtDiUngThuoc.Text.Trim(),
                DiUngKhac = string.IsNullOrWhiteSpace(_txtDiUngKhac.Text) ? null : _txtDiUngKhac.Text.Trim(),
                HutThuocLa = _cboHutThuoc.SelectedIndex > 0 ? _cboHutThuoc.SelectedText : null,
                RuouBia = _cboRuouBia.SelectedIndex > 0 ? _cboRuouBia.SelectedText : null,
                GhiChuThem = string.IsNullOrWhiteSpace(_txtGhiChu.Text) ? null : _txtGhiChu.Text.Trim(),
                ThoiDiemTao = DateTime.Now
            };

            _nutHoanTat.Enabled = false;
            try
            {
                // Tra cứu: từ phiếu khảo sát 6 phần gọi tìm kiếm bệnh gợi ý trước khi đồng bộ phiếu lên Server.
                var tim = await _shell.TraCuuService.TimKiemAsync(null, phieu.TrieuChungIds, null);
                if (IsDisposed) return;

                phieu.GoiYThamKhao = tim.KetQua.Count > 0
                    ? string.Join(", ", tim.KetQua.Take(2).Select(k => $"{k.Benh.TenBenh} ({k.NhanKhopHienThi})"))
                    : "Chưa có dữ liệu";

                phieu.TrangThaiServer = await _shell.TraCuuService.GuiPhieuKhaoSatAsync(phieu);
                if (IsDisposed) return;

                _shell.MoTrangTraCuu(tuKhaoSat: phieu);
            }
            catch (Exception ex)
            {
                if (!IsDisposed) BaoLoi($"Không thể hoàn tất khảo sát lúc này: {ex.Message}");
            }
            finally
            {
                if (!IsDisposed) _nutHoanTat.Enabled = true;
            }
        }

        private void BaoLoi(string msg)
        {
            _lblLoi.Text = msg;
            _lblLoi.Visible = true;
        }

        private void BoTri()
        {
            if (_dangBoTri || IsDisposed || _cuon.ClientSize.Width < 120) return;
            _dangBoTri = true;
            try
            {
                int wClient = Math.Max(this.Px(680), _cuon.ClientSize.Width);
                int wNoiDung = Math.Clamp(wClient - this.Px(44), this.Px(660), this.Px(1060));
                int xNoiDung = Math.Max(this.Px(22), (wClient - wNoiDung) / 2);

                int gapCol = this.Px(16);
                int gapRow = this.Px(14);
                int wColA = (int)((wNoiDung - gapCol) * 0.48f);
                int wColB = wNoiDung - gapCol - wColA;
                int wCol = (wNoiDung - gapCol) / 2;
                int wColRight = wNoiDung - wCol - gapCol;

                int y = this.Px(12);
                _lblTieuDe.Bounds = new Rectangle(0, y, wNoiDung, this.Px(32));
                _lblMoTa.Bounds = new Rectangle(0, y + this.Px(34), wNoiDung, this.Px(22));

                int yCards = _lblMoTa.Bottom + this.Px(12);

                // Row 1 (A & B): Can doi vua du de he lo phan C & D ben duoi, kich hoat thanh cuon A-F
                _theA.Width = wColA;
                _theB.Width = wColB;
                int hCardA = BoTriTheA();
                int hCardB = BoTriTheB();
                int hRow1 = Math.Max(hCardA, hCardB);
                _theA.Bounds = new Rectangle(0, yCards, wColA, hRow1);
                _theB.Bounds = new Rectangle(wColA + gapCol, yCards, wColB, hRow1);

                // Row 2 (C & D): Tinh chieu cao tu con + le duoi rong rai khong cham vien
                int yRow2 = _theA.Bottom + gapRow;
                _theC.Width = wCol;
                _theD.Width = wColRight;
                int hCardC = BoTriTheC();
                int hCardD = BoTriTheD();
                int hRow2 = Math.Max(hCardC, hCardD);
                _theC.Bounds = new Rectangle(0, yRow2, wCol, hRow2);
                _theD.Bounds = new Rectangle(wCol + gapCol, yRow2, wColRight, hRow2);

                // Row 3 (E & F): Tinh chieu cao tu con + le duoi rong rai khong cham vien
                int yRow3 = _theC.Bottom + gapRow;
                _theE.Width = wCol;
                _theF.Width = wColRight;
                int hCardE = BoTriTheE();
                int hCardF = BoTriTheF();
                int hRow3 = Math.Max(hCardE, hCardF);
                _theE.Bounds = new Rectangle(0, yRow3, wCol, hRow3);
                _theF.Bounds = new Rectangle(wCol + gapCol, yRow3, wColRight, hRow3);

                // QUAN TRONG: Cap nhat khung cuon an toan de thanh cuon doc luon giu trang thai sau resize/chuyen man
                int hTong = _theF.Bottom + this.Px(24);
                _cuon.CapNhatKhungCuon(_khungNoiDung, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private int BoTriTheA()
        {
            int p = this.Px(16);
            int y = this.Px(54);
            int w = Math.Max(160, _theA.Width - p * 2);
            int wHalf = (w - this.Px(12)) / 2;
            int xRight = p + wHalf + this.Px(12);

            _theA.Controls[0].Bounds = new Rectangle(p, y, w, this.Px(22));
            _chonGioiTinh.Bounds = new Rectangle(p, y + this.Px(24), w, this.Px(40));

            int y2 = _chonGioiTinh.Bottom + this.Px(14);
            _theA.Controls[1].Bounds = new Rectangle(p, y2, w, this.Px(22));
            int y2Ctrl = y2 + this.Px(24);
            _numNamSinh.Bounds = new Rectangle(p, y2Ctrl, Math.Max(this.Px(140), w - this.Px(92)), this.Px(40));
            _lblTuoi.Bounds = new Rectangle(_numNamSinh.Right + this.Px(10), y2Ctrl, this.Px(82), this.Px(40));

            int y3 = y2Ctrl + this.Px(54);
            _theA.Controls[2].Bounds = new Rectangle(p, y3, wHalf, this.Px(22));
            _theA.Controls[3].Bounds = new Rectangle(xRight, y3, wHalf, this.Px(22));
            int y3Ctrl = y3 + this.Px(24);
            _numChieuCao.Bounds = new Rectangle(p, y3Ctrl, wHalf, this.Px(40));
            _numCanNang.Bounds = new Rectangle(xRight, y3Ctrl, wHalf, this.Px(40));

            _chkMangThai.Bounds = new Rectangle(p, y3Ctrl + this.Px(48), w, this.Px(28));
            return (_chkMangThai.Visible ? _chkMangThai.Bottom : _numChieuCao.Bottom) + this.Px(18);
        }

        private int BoTriTheB()
        {
            int p = this.Px(16);
            int y = this.Px(54);
            int w = Math.Max(160, _theB.Width - p * 2);
            int wHalf = (w - this.Px(12)) / 2;
            int xRight = p + wHalf + this.Px(12);

            _theB.Controls[0].Bounds = new Rectangle(p, y, wHalf, this.Px(22));
            _theB.Controls[1].Bounds = new Rectangle(xRight, y, wHalf, this.Px(22));

            int yCtrl = y + this.Px(24);
            _cboNhom.Bounds = new Rectangle(p, yCtrl, wHalf, this.Px(40));
            _numNhietDo.Bounds = new Rectangle(xRight, yCtrl, wHalf, this.Px(40));

            int y2 = yCtrl + this.Px(52);
            _theB.Controls[2].Bounds = new Rectangle(p, y2, w, this.Px(22));

            int yGrid = y2 + this.Px(24);
            int gapTile = this.Px(8);
            int gapY = this.Px(6);
            int wTile = (w - gapTile) / 2;
            int minTileH = this.Px(34);
            int yRow = 0;

            using var measureFont = new Font(AppTheme.ChuNho.FontFamily, AppTheme.ChuNho.Size, FontStyle.Bold);
            for (int i = 0; i < _tilesTrieuChung.Count; i += 2)
            {
                int hRow = minTileH;
                for (int col = 0; col < 2 && i + col < _tilesTrieuChung.Count; col++)
                {
                    int tw = col == 1 ? (w - (wTile + gapTile)) : wTile;
                    int wTextMax = Math.Max(60, tw - this.Px(44));
                    int th = TextRenderer.MeasureText(
                        _tilesTrieuChung[i + col].Text,
                        measureFont,
                        new Size(wTextMax, 0),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + this.Px(12);
                    if (th > hRow) hRow = th;
                }

                for (int col = 0; col < 2 && i + col < _tilesTrieuChung.Count; col++)
                {
                    int tx = col * (wTile + gapTile);
                    int tw = col == 1 ? (w - tx) : wTile;
                    _tilesTrieuChung[i + col].Bounds = new Rectangle(tx, yRow, tw, hRow);
                }
                yRow += hRow + gapY;
            }

            _gridTrieuChung.Bounds = new Rectangle(p, yGrid, w, Math.Max(minTileH, yRow));
            return _gridTrieuChung.Bottom + this.Px(14);
        }

        private int BoTriTheC()
        {
            int p = this.Px(16);
            int y = this.Px(56);
            int w = Math.Max(160, _theC.Width - p * 2);

            _theC.Controls[0].Bounds = new Rectangle(p, y, w, this.Px(22));
            _chonThoiGian.Bounds = new Rectangle(p, y + this.Px(26), w, this.Px(40));

            int y2 = _chonThoiGian.Bottom + this.Px(18);
            _theC.Controls[1].Bounds = new Rectangle(p, y2, w, this.Px(22));
            _chonMucDo.Bounds = new Rectangle(p, y2 + this.Px(26), w, this.Px(40));

            return _chonMucDo.Bottom + this.Px(20);
        }

        private int BoTriTheD()
        {
            int p = this.Px(16);
            int y = this.Px(56);
            int w = Math.Max(160, _theD.Width - p * 2);
            int gap = this.Px(10);
            int colW = (w - gap) / 2;
            int hTile = this.Px(36);
            int gapY = this.Px(8);

            // 2 cot x 3 hang -> hien thi TRON VEN 100% ten benh nen (khong bao gio cat ...)
            for (int i = 0; i < _tilesBenhNen.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int tx = p + col * (colW + gap);
                int tw = col == 1 ? (p + w - tx) : colW;
                _tilesBenhNen[i].Bounds = new Rectangle(tx, y + row * (hTile + gapY), tw, hTile);
            }

            int y2 = y + 3 * (hTile + gapY) + this.Px(10);
            _theD.Controls[6].Bounds = new Rectangle(p, y2, w, this.Px(22));
            _txtPhauThuat.Bounds = new Rectangle(p, y2 + this.Px(24), w, this.Px(40));

            return _txtPhauThuat.Bottom + this.Px(20);
        }

        private int BoTriTheE()
        {
            int p = this.Px(16);
            int y = this.Px(56);
            int w = Math.Max(160, _theE.Width - p * 2);
            int wHalf = (w - this.Px(12)) / 2;
            int xRight = p + wHalf + this.Px(12);

            _theE.Controls[0].Bounds = new Rectangle(p, y, wHalf, this.Px(22));
            _theE.Controls[1].Bounds = new Rectangle(xRight, y, wHalf, this.Px(22));
            _txtThuocDangDung.Bounds = new Rectangle(p, y + this.Px(24), wHalf, this.Px(40));
            _txtDiUngThuoc.Bounds = new Rectangle(xRight, y + this.Px(24), wHalf, this.Px(40));

            int y2 = _txtThuocDangDung.Bottom + this.Px(16);
            _theE.Controls[2].Bounds = new Rectangle(p, y2, w, this.Px(22));
            _txtDiUngKhac.Bounds = new Rectangle(p, y2 + this.Px(24), w, this.Px(40));

            return _txtDiUngKhac.Bottom + this.Px(20);
        }

        private int BoTriTheF()
        {
            int p = this.Px(16);
            int y = this.Px(56);
            int w = Math.Max(160, _theF.Width - p * 2);
            int wHalf = (w - this.Px(12)) / 2;
            int xRight = p + wHalf + this.Px(12);

            _theF.Controls[0].Bounds = new Rectangle(p, y, wHalf, this.Px(22));
            _theF.Controls[1].Bounds = new Rectangle(xRight, y, wHalf, this.Px(22));
            _cboHutThuoc.Bounds = new Rectangle(p, y + this.Px(24), wHalf, this.Px(40));
            _cboRuouBia.Bounds = new Rectangle(xRight, y + this.Px(24), wHalf, this.Px(40));

            int y2 = _cboHutThuoc.Bottom + this.Px(16);
            _theF.Controls[2].Bounds = new Rectangle(p, y2, w, this.Px(22));
            _txtGhiChu.Bounds = new Rectangle(p, y2 + this.Px(24), w, this.Px(40));

            return _txtGhiChu.Bottom + this.Px(20);
        }

        private sealed class ThePhanKhaoSat : Panel
        {
            private static readonly Font FontTag = new(AppTheme.ChuNhoDam.FontFamily, 8.8F, FontStyle.Bold);
            private readonly string _kyHieu;
            private readonly string _tieuDe;
            private readonly string _nhanPhai;
            private readonly bool _batBuoc;

            public Color AccentColor { get; }
            public Color HeaderBg { get; }

            public ThePhanKhaoSat(string kyHieu, string tieuDe, string nhanPhai, bool batBuoc, Color accent, Color headerBg)
            {
                _kyHieu = kyHieu;
                _tieuDe = tieuDe;
                _nhanPhai = nhanPhai;
                _batBuoc = batBuoc;
                AccentColor = accent;
                HeaderBg = headerBg;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 20 || Height < 20) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(AppTheme.Nen);

                var rect = new RectangleF(1.0f, 1.0f, Width - 2.6f, Height - 2.6f);
                int hHead = this.Px(42);
                int rBo = this.Px(12);

                using (var path = AppTheme.DuongBoGoc(rect, rBo))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang))
                        g.FillPath(b, path);

                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    using (var bHead = new SolidBrush(HeaderBg))
                        g.FillRectangle(bHead, 0, 0, Width, hHead);
                    using (var pSep = new Pen(Color.FromArgb(65, AccentColor), 1.1f))
                        g.DrawLine(pSep, 1, hHead, Width - 1, hHead);
                    g.Restore(st);

                    using (var p = new Pen(Color.FromArgb(204, 216, 232), 1.35f))
                        g.DrawPath(p, path);
                }

                int pPad = this.Px(14);
                int szBadge = this.Px(24);
                var rBadge = new Rectangle(pPad, (hHead - szBadge) / 2, szBadge, szBadge);
                using (var pBd = AppTheme.DuongBoGoc(rBadge, this.Px(6)))
                using (var bBd = new SolidBrush(AccentColor))
                    g.FillPath(bBd, pBd);
                TextRenderer.DrawText(g, _kyHieu, AppTheme.ChuNhoDam, rBadge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, _tieuDe, AppTheme.ChuTieuDeThe,
                    new Rectangle(rBadge.Right + this.Px(10), 0, Math.Max(40, Width - rBadge.Right - this.Px(160)), hHead),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int wTag = TextRenderer.MeasureText(g, _nhanPhai, AppTheme.ChuNhoDam, Size.Empty, TextFormatFlags.NoPrefix).Width + this.Px(16);
                var rTag = new Rectangle(Width - pPad - wTag, (hHead - this.Px(24)) / 2, wTag, this.Px(24));
                Color bgTag = _batBuoc ? Color.FromArgb(254, 226, 226) : Color.White;
                Color fgTag = _batBuoc ? AppTheme.Loi : AppTheme.ChuPhu;
                using (var pTag = AppTheme.DuongBoGoc(rTag, this.Px(6)))
                {
                    using (var bTag = new SolidBrush(bgTag)) g.FillPath(bTag, pTag);
                    using (var penTag = new Pen(_batBuoc ? Color.FromArgb(248, 180, 180) : AppTheme.VienO, 1f)) g.DrawPath(penTag, pTag);
                }
                TextRenderer.DrawText(g, _nhanPhai, FontTag,
                    rTag, fgTag, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal static class HopThoaiXemTruocGuiBacSi
    {
        private const int ToiDaTu = 200;

        public static void Hien(Control? owner, BacSiGoiYItem? bacSi, PhieuKhaoSatNhanh? phieu, TraCuuClientService? traCuuService = null)
        {
            using var dlg = TaoHopThoai(bacSi, phieu, out _, traCuuService, owner);
            dlg.ShowDialog(owner?.FindForm());
        }

        internal static void ChupHopThoaiChoCapture(PhieuKhaoSatNhanh phieu, string outPath, BacSiGoiYItem? bacSi = null)
        {
            using var dlg = TaoHopThoai(bacSi, phieu, out _, null);
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.Location = new Point(-2400, 0);
            dlg.ShowInTaskbar = false;
            dlg.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(dlg.Width, dlg.Height);
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            Console.WriteLine($"Captured {Path.GetFileName(outPath)}");
            dlg.Close();
        }

        private static int DemSoTu(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return Regex.Matches(text.Trim(), @"\S+").Count;
        }

        private static Form TaoHopThoai(BacSiGoiYItem? bacSi, PhieuKhaoSatNhanh? phieu, out OTich chkAttachOut, TraCuuClientService? traCuuService = null, Control? owner = null)
        {
            Rectangle workArea = (owner != null ? Screen.FromControl(owner) : Screen.PrimaryScreen)?.WorkingArea
                ?? new Rectangle(0, 0, 1280, 720);

            var dlg = new Form
            {
                Text = "Nhắn tin tư vấn Bác sĩ (Đính kèm Khảo sát nhanh)",
                AutoScaleMode = AutoScaleMode.None,
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = AppTheme.Nen,
                Font = AppTheme.ChuThuong
            };

            int pad = dlg.Px(22);
            int wDlg = Math.Min(dlg.Px(820), Math.Max(dlg.Px(520), workArea.Width - dlg.Px(44)));
            int wContent = wDlg - pad * 2 - SystemInformation.VerticalScrollBarWidth - dlg.Px(4);
            int y = dlg.Px(16);

            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = AppTheme.Nen,
                AutoScroll = true,
                TabStop = false
            };
            pnlBody.HorizontalScroll.Enabled = false;
            pnlBody.HorizontalScroll.Visible = false;

            bool coBacSiHopLe = bacSi != null && bacSi.HopLeNhanPhieu;
            string tenBs = coBacSiHopLe
                ? $"{bacSi!.HoTen} · {bacSi.ChuyenKhoa}"
                : (bacSi != null ? $"{bacSi.HoTen} · Danh bạ bệnh viện" : "Chưa có bác sĩ chuyên khoa phù hợp");
            string trangThai = coBacSiHopLe
                ? $"{bacSi!.NoiCongTac} · SĐT: {bacSi.SoDienThoaiCongKhai}"
                : "Hiện chưa có bác sĩ chuyên khoa phù hợp. Vui lòng chờ quản trị viên bổ sung.";

            Color bgHead = coBacSiHopLe ? AppTheme.NenTrang : Color.FromArgb(248, 250, 252);
            Color bdHead = coBacSiHopLe ? Color.FromArgb(216, 226, 238) : Color.FromArgb(203, 213, 225);

            // Card Header bac si (hoac the xam khoa khi chua co bac si he thong hop le)
            var cardHead = new TheBoGocPanel
            {
                BackColor = AppTheme.Nen,
                Bounds = new Rectangle(pad, y, wContent, coBacSiHopLe ? dlg.Px(92) : dlg.Px(84))
            };
            cardHead.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = AppTheme.DuongBoGoc(new RectangleF(0.8f, 0.8f, cardHead.Width - 2f, cardHead.Height - 2f), dlg.Px(10));
                using (var b = new SolidBrush(bgHead)) g.FillPath(b, path);
                using (var p = new Pen(bdHead, 1.35f)) g.DrawPath(p, path);
            };
            cardHead.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = coBacSiHopLe ? AppTheme.TieuDeMau : AppTheme.ChuPhu,
                BackColor = bgHead,
                Text = tenBs,
                Bounds = new Rectangle(dlg.Px(16), dlg.Px(12), wContent - dlg.Px(168), dlg.Px(24))
            });
            cardHead.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = !coBacSiHopLe ? Color.FromArgb(100, 116, 139) : (bacSi!.DangRanh ? AppTheme.Phu : AppTheme.CamDam),
                BackColor = !coBacSiHopLe ? Color.FromArgb(226, 232, 240) : (bacSi!.DangRanh ? AppTheme.ChipMint : Color.FromArgb(254, 243, 199)),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = !coBacSiHopLe ? "Đã khóa gửi" : (bacSi!.DangRanh ? "● Đang Rảnh" : "● Đang Bận"),
                Bounds = new Rectangle(wContent - dlg.Px(134), dlg.Px(12), dlg.Px(118), dlg.Px(24))
            });
            cardHead.Controls.Add(new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = AppTheme.ChuThuong,
                ForeColor = coBacSiHopLe ? AppTheme.ChuPhu : Color.FromArgb(100, 116, 139),
                BackColor = bgHead,
                Text = trangThai,
                Bounds = new Rectangle(dlg.Px(16), dlg.Px(40), wContent - dlg.Px(32), dlg.Px(22))
            });
            if (coBacSiHopLe)
            {
                int xLink = dlg.Px(16);
                int wHalfL = (wContent - dlg.Px(40)) / 2;
                string txtHoSoLink = bacSi!.LaBacSiAoHeThong
                    ? "🔒 Xem hồ sơ bác sĩ (Tạm khóa)"
                    : $"Xem hồ sơ công khai ({bacSi.Nguon}) ↗";
                var lnkProfile = new LinkLabel
                {
                    AutoSize = false,
                    AutoEllipsis = true,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    BackColor = bgHead,
                    LinkColor = bacSi.LaBacSiAoHeThong ? AppTheme.ChuPhu : AppTheme.ChinhSang,
                    ActiveLinkColor = bacSi.LaBacSiAoHeThong ? AppTheme.Chu : AppTheme.ChinhDam,
                    Text = txtHoSoLink,
                    Bounds = new Rectangle(xLink, dlg.Px(64), wHalfL, dlg.Px(20)),
                    Cursor = Cursors.Hand
                };
                lnkProfile.LinkClicked += (_, _) =>
                {
                    if (bacSi.LaBacSiAoHeThong)
                    {
                        HopThoaiThongBao.HienKhoaTinhNang(dlg, "Hồ sơ bác sĩ hệ thống",
                            "Tính năng xem hồ sơ chi tiết của bác sĩ hệ thống sẽ tự động liên kết tới hồ sơ nội bộ khi hoàn tất cập nhật phân hệ quản lý hồ sơ bác sĩ.");
                    }
                    else
                    {
                        AppTheme.MoUrlAnToan(dlg, bacSi.LinkDatKham);
                    }
                };

                var lnkCchnDlg = new LinkLabel
                {
                    AutoSize = false,
                    AutoEllipsis = true,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNhoDam,
                    BackColor = bgHead,
                    LinkColor = AppTheme.ChinhSang,
                    ActiveLinkColor = AppTheme.ChinhDam,
                    Text = "Tra cứu CCHN công khai ↗",
                    Bounds = new Rectangle(lnkProfile.Right + dlg.Px(8), dlg.Px(64), wContent - dlg.Px(16) - lnkProfile.Right - dlg.Px(8), dlg.Px(20)),
                    Cursor = Cursors.Hand
                };
                lnkCchnDlg.LinkClicked += (_, _) => AppTheme.MoUrlAnToan(dlg, bacSi.LinkTraCuuCchn);
                cardHead.Controls.AddRange(new Control[] { lnkProfile, lnkCchnDlg });
            }
            else
            {
                cardHead.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuNho,
                    ForeColor = Color.FromArgb(100, 116, 139),
                    BackColor = bgHead,
                    Text = "Lưu ý: Danh bạ bệnh viện chỉ dùng để sao chép số tổng đài; phiếu khảo sát vẫn được giữ nguyên để gửi khi Admin thêm bác sĩ.",
                    Bounds = new Rectangle(dlg.Px(16), dlg.Px(60), wContent - dlg.Px(32), dlg.Px(20))
                });
            }
            pnlBody.Controls.Add(cardHead);
            y = cardHead.Bottom + dlg.Px(12);

            // Bang ra soat Phieu khao sat nhanh
            if (phieu != null)
            {
                string Chuan(string? s) => string.IsNullOrWhiteSpace(s) ? "Chưa có dữ liệu" : s;
                var rows = new (string Nhan, string GiaTri, Color MauNhan)[]
                {
                    ("A. Thông tin chung",
                        $"{phieu.GioiTinh}, {DateTime.Now.Year - phieu.NamSinh} tuổi (sinh {phieu.NamSinh}) · " +
                        $"Cao: {(phieu.ChieuCaoCm.HasValue ? $"{phieu.ChieuCaoCm:0.#} cm" : "Chưa có dữ liệu")} · " +
                        $"Nặng: {(phieu.CanNangKg.HasValue ? $"{phieu.CanNangKg:0.#} kg" : "Chưa có dữ liệu")}",
                        Color.FromArgb(29, 99, 184)),
                    ("B. Triệu chứng chính",
                        $"Nhóm {phieu.TenNhomCoQuan} · " +
                        $"{(phieu.TenTrieuChungChon.Length > 0 ? string.Join(", ", phieu.TenTrieuChungChon) : "Chưa có dữ liệu")}" +
                        (phieu.NhietDoC.HasValue ? $" · Nhiệt độ: {phieu.NhietDoC:0.0} °C" : ""),
                        Color.FromArgb(15, 118, 110)),
                    ("C. Thời gian & mức độ",
                        $"Khởi phát: {phieu.ThoiGianKeoDai} · Mức độ khó chịu: {phieu.MucDoKhoChiu}",
                        Color.FromArgb(180, 83, 9)),
                    ("D. Tiền sử & bệnh nền",
                        $"Bệnh nền: {(phieu.BenhNenChon.Length > 0 ? string.Join(", ", phieu.BenhNenChon) : "Chưa có dữ liệu")} · Phẫu thuật: {Chuan(phieu.TienSuPhauThuat)}",
                        Color.FromArgb(67, 56, 202)),
                    ("E. Thuốc & dị ứng",
                        $"Thuốc: {Chuan(phieu.ThuocDangDung)} · Dị ứng thuốc: {Chuan(phieu.DiUngThuoc)} · Dị ứng khác: {Chuan(phieu.DiUngKhac)}",
                        Color.FromArgb(190, 18, 60)),
                    ("F. Thói quen & ghi chú",
                        $"Hút thuốc: {Chuan(phieu.HutThuocLa)} · Rượu bia: {Chuan(phieu.RuouBia)} · Ghi chú: {Chuan(phieu.GhiChuThem)}",
                        Color.FromArgb(21, 128, 61))
                };

                int wColLabel = dlg.Px(190);
                int wColVal = wContent - wColLabel - dlg.Px(44);
                int yCard = dlg.Px(38);

                var cardTable = new TheBoGocPanel
                {
                    BackColor = AppTheme.NenTrang,
                    Location = new Point(pad, y),
                    Width = wContent
                };

                cardTable.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuDam,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = Color.FromArgb(241, 245, 249),
                    Text = "   Rà soát Phiếu tóm tắt khảo sát nhanh 6 phần trước khi gửi",
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(2, 2, wContent - 4, dlg.Px(34))
                });

                for (int i = 0; i < rows.Length; i++)
                {
                    var (nhan, giaTri, mau) = rows[i];
                    int hText = Math.Max(dlg.Px(24), ChuThoang.DoCao(giaTri, AppTheme.ChuThuong, wColVal, dlg.Px(3), 0));
                    int hRow = hText + dlg.Px(12);
                    bool even = i % 2 == 1;
                    Color rowBg = even ? Color.FromArgb(249, 251, 254) : AppTheme.NenTrang;

                    var rowPnl = new Panel
                    {
                        BackColor = rowBg,
                        Bounds = new Rectangle(2, yCard, wContent - 4, hRow)
                    };
                    if (i < rows.Length - 1)
                    {
                        rowPnl.Paint += (_, e) =>
                        {
                            using var pLine = new Pen(AppTheme.Vien, 1f);
                            e.Graphics.DrawLine(pLine, dlg.Px(12), rowPnl.Height - 1, rowPnl.Width - dlg.Px(12), rowPnl.Height - 1);
                        };
                    }

                    rowPnl.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuNhoDam,
                        ForeColor = mau,
                        BackColor = rowBg,
                        Text = nhan,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Bounds = new Rectangle(dlg.Px(14), dlg.Px(4), wColLabel, hRow - dlg.Px(8))
                    });
                    rowPnl.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuThuong,
                        ForeColor = giaTri == "Chưa có dữ liệu" ? AppTheme.ChuPhu : AppTheme.Chu,
                        BackColor = rowBg,
                        Text = giaTri,
                        GianDongPx = dlg.Px(3),
                        Bounds = new Rectangle(dlg.Px(18) + wColLabel, dlg.Px(6), wColVal, hRow - dlg.Px(8))
                    });

                    cardTable.Controls.Add(rowPnl);
                    yCard += hRow;
                }

                cardTable.Height = yCard + dlg.Px(3);
                cardTable.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var path = AppTheme.DuongBoGoc(new RectangleF(1.0f, 1.0f, cardTable.Width - 2.5f, cardTable.Height - 2.5f), dlg.Px(10));
                    using var p = new Pen(Color.FromArgb(203, 213, 225), 1.35f);
                    g.DrawPath(p, path);
                };

                pnlBody.Controls.Add(cardTable);
                y = cardTable.Bottom + dlg.Px(12);
            }

            // Hang nhan cau hoi + bo dem gon (0 / 200 tu, khong lap chu "toi da 200 tu")
            var lblMsgTitle = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDam,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Nội dung câu hỏi gửi bác sĩ:",
                Bounds = new Rectangle(pad, y, wContent - dlg.Px(190), dlg.Px(22))
            };
            var lblDemTu = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuNhoDam,
                ForeColor = AppTheme.ChuPhu,
                TextAlign = ContentAlignment.MiddleRight,
                Text = $"0 / {ToiDaTu} từ",
                Bounds = new Rectangle(pad + wContent - dlg.Px(185), y, dlg.Px(185), dlg.Px(22))
            };
            pnlBody.Controls.AddRange(new Control[] { lblMsgTitle, lblDemTu });
            y += dlg.Px(26);

            // Khung nhap cau hoi (chi khoa nut Gui khi !coBacSiHopLe, van giu noi dung phieu)
            var txtMsg = new ONhapBoGoc
            {
                Multiline = true,
                ScrollBars = ScrollBars.None,
                MaxLength = 2500,
                ReadOnly = !coBacSiHopLe,
                PlaceholderText = coBacSiHopLe
                    ? "Nhập câu hỏi cụ thể cần bác sĩ tư vấn tham khảo..."
                    : "Chức năng gửi đang khóa do chưa có bác sĩ chuyên khoa phù hợp...",
                Bounds = new Rectangle(pad, y, wContent, dlg.Px(132))
            };
            txtMsg.TextChanged += (_, _) =>
            {
                int soTu = DemSoTu(txtMsg.Text);
                if (soTu > ToiDaTu)
                {
                    lblDemTu.ForeColor = AppTheme.Loi;
                    lblDemTu.Text = $"{soTu} / {ToiDaTu} từ — Vượt giới hạn!";
                }
                else
                {
                    lblDemTu.ForeColor = AppTheme.ChuPhu;
                    lblDemTu.Text = $"{soTu} / {ToiDaTu} từ";
                }
            };
            pnlBody.Controls.Add(txtMsg);
            y = txtMsg.Bottom + dlg.Px(12);

            // O tich dong y nam DUOI CUNG, KHONG tu tich san
            var chkAttach = new OTich
            {
                Location = new Point(pad, y),
                Size = new Size(wContent, dlg.Px(32)),
                Font = AppTheme.ChuDam,
                ForeColor = coBacSiHopLe ? AppTheme.TieuDeMau : AppTheme.ChuPhu,
                Checked = false,
                Enabled = coBacSiHopLe && phieu != null,
                Text = phieu != null
                    ? "Tôi đã rà soát thông tin trên và đồng ý đính kèm Phiếu khảo sát nhanh 6 phần gửi cho Bác sĩ"
                    : "Chưa có Phiếu khảo sát nhanh (hệ thống chỉ gửi nội dung câu hỏi cho Bác sĩ)"
            };
            chkAttachOut = chkAttach;
            pnlBody.Controls.Add(chkAttach);
            y = chkAttach.Bottom + dlg.Px(12);

            int hFooter = dlg.Px(58);
            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = hFooter,
                BackColor = AppTheme.NenTrang
            };
            pnlFooter.Paint += (_, e) =>
            {
                using var pLine = new Pen(AppTheme.Vien, 1.2f);
                e.Graphics.DrawLine(pLine, 0, 0, pnlFooter.Width, 0);
            };

            int wBtnGui = dlg.Px(176);
            int wBtnDong = dlg.Px(116);
            int yFootBtn = (hFooter - dlg.Px(40)) / 2;

            var btnDong = new FlatButton
            {
                Text = "Đóng",
                Kieu = KieuNut.Vien,
                BanKinhBo = 8,
                Bounds = new Rectangle(wDlg - pad - wBtnGui - dlg.Px(10) - wBtnDong, yFootBtn, wBtnDong, dlg.Px(40))
            };
            btnDong.Click += (_, _) => dlg.Close();

            var btnGui = new FlatButton
            {
                Text = !coBacSiHopLe ? "Chưa có bác sĩ" : (bacSi!.DangRanh ? "Gửi bác sĩ" : "Gửi tin chờ"),
                Kieu = coBacSiHopLe ? KieuNut.Chinh : KieuNut.Vien,
                BanKinhBo = 8,
                Enabled = coBacSiHopLe,
                LucideIcon = coBacSiHopLe ? LucideIconKind.Send : LucideIconKind.Lock,
                Bounds = new Rectangle(wDlg - pad - wBtnGui, yFootBtn, wBtnGui, dlg.Px(40))
            };
            btnGui.Click += async (_, _) =>
            {
                if (!coBacSiHopLe)
                {
                    HopThoaiThongBao.Hien(dlg, "Chưa có bác sĩ nhận phiếu",
                        "Hiện chưa có bác sĩ chuyên khoa phù hợp. Vui lòng vào phần Báo lỗi / Góp ý gửi yêu cầu cho quản trị viên bổ sung.",
                        LucideIconKind.Lock, AppTheme.Chinh, AppTheme.ChipXanh, "Đã hiểu");
                    return;
                }

                int soTu = DemSoTu(txtMsg.Text);
                if (soTu > ToiDaTu)
                {
                    HopThoaiThongBao.HienCanhBao(dlg, "Vượt giới hạn số từ",
                        $"Nội dung câu hỏi đang có {soTu} từ, vượt quá giới hạn tối đa {ToiDaTu} từ.{Environment.NewLine}Vui lòng rút gọn lại trước khi gửi.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtMsg.Text) && !chkAttach.Checked)
                {
                    HopThoaiThongBao.HienThongTin(dlg, "Thiếu nội dung gửi",
                        "Vui lòng nhập nội dung câu hỏi hoặc rà soát tích đồng ý đính kèm phiếu khảo sát trước khi gửi.",
                        LucideIconKind.Info, "Đã hiểu");
                    return;
                }

                if (traCuuService != null && !ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
                {
                    btnGui.Enabled = false;
                    btnDong.Enabled = false;
                    try
                    {
                        if (chkAttach.Checked && phieu != null && phieu.SurveyId is null)
                            await traCuuService.GuiPhieuKhaoSatAsync(phieu);

                        // Chat tư vấn: bệnh nhân gửi tin nhắn (kèm mã phiếu khảo sát nếu tick đính kèm) qua TCP/TLS.
                        var (ok, statusCode, msg, data) = await traCuuService.GuiTinBacSiAsync(
                            bacSi!.Id,
                            bacSi.ChuyenKhoa,
                            txtMsg.Text,
                            chkAttach.Checked,
                            chkAttach.Checked ? phieu?.SurveyId : null);

                        if (dlg.IsDisposed) return;

                        if (!ok)
                        {
                            if (statusCode == HealthShared.ErrorCode.NotFound &&
                                SupportAdminClientService.DaBietChuaHoTro(HealthShared.LookupCommands.ChatSend))
                            {
                                HopThoaiThongBao.HienThongTin(dlg, "Chức năng đang hoàn thiện", msg, LucideIconKind.Info, "Đã hiểu");
                            }
                            else
                            {
                                HopThoaiThongBao.HienCanhBao(dlg,
                                    statusCode == HealthShared.ErrorCode.NotFound ? "Chưa có bác sĩ nhận phiếu" : "Không thể gửi tin nhắn",
                                    msg);
                            }
                            return;
                        }

                        string kemServer = data?.SurveyIdDinhKem is long sid
                            ? $"{Environment.NewLine}{Environment.NewLine}• Đính kèm: Phiếu khảo sát #{sid} đã được lưu trên hệ thống."
                            : (chkAttach.Checked
                                ? $"{Environment.NewLine}{Environment.NewLine}• Đính kèm: Đã gửi kèm Phiếu tóm tắt khảo sát nhanh 6 phần."
                                : $"{Environment.NewLine}{Environment.NewLine}• Đính kèm: Không đính kèm phiếu khảo sát.");

                        HopThoaiThongBao.HienThanhCong(dlg, "Đã gửi tới Bác sĩ",
                            $"{msg} ({tenBs}).{kemServer}",
                            "Hoàn tất");
                        dlg.Close();
                        return;
                    }
                    finally
                    {
                        if (!dlg.IsDisposed)
                        {
                            btnGui.Enabled = coBacSiHopLe;
                            btnDong.Enabled = true;
                        }
                    }
                }

                string kem = chkAttach.Checked
                    ? $"{Environment.NewLine}{Environment.NewLine}• Đính kèm: Đã gửi kèm Phiếu tóm tắt khảo sát nhanh 6 phần."
                    : $"{Environment.NewLine}{Environment.NewLine}• Đính kèm: Không đính kèm phiếu khảo sát.";
                HopThoaiThongBao.HienThanhCong(dlg, "Đã xác nhận gửi Bác sĩ",
                    $"Đã ghi nhận yêu cầu gửi tới {tenBs}.{kem}{Environment.NewLine}{Environment.NewLine}(Đang lưu tạm trên thiết bị — hiện chưa kết nối tới máy chủ).",
                    "Hoàn tất");
                dlg.Close();
            };

            pnlFooter.Controls.AddRange(new Control[] { btnDong, btnGui });
            int chromeH = SystemInformation.CaptionHeight + SystemInformation.FixedFrameBorderSize.Height * 2 + dlg.Px(36);
            int ownerCapH = owner?.FindForm() is Form ofrm && ofrm.Height > 0
                ? Math.Max(dlg.Px(400), ofrm.Height - chromeH)
                : int.MaxValue;
            int maxClientH = Math.Max(dlg.Px(400), Math.Min(Math.Min(dlg.Px(680), workArea.Height - chromeH), ownerCapH));
            int availBodyH = Math.Max(dlg.Px(200), maxClientH - hFooter);
            pnlBody.AutoScrollMinSize = y > availBodyH ? new Size(0, y + dlg.Px(6)) : Size.Empty;

            dlg.Controls.Add(pnlBody);
            dlg.Controls.Add(pnlFooter);
            dlg.ClientSize = new Size(wDlg, Math.Min(y + hFooter, maxClientH));
            dlg.Shown += (_, _) =>
            {
                pnlBody.AutoScrollPosition = Point.Empty;
                if (dlg.StartPosition == FormStartPosition.Manual && dlg.Left < -1000) return;
                int cx = Math.Clamp(dlg.Left, workArea.Left + 8, Math.Max(workArea.Left + 8, workArea.Right - dlg.Width - 8));
                int cy = Math.Clamp(dlg.Top, workArea.Top + 8, Math.Max(workArea.Top + 8, workArea.Bottom - dlg.Height - 8));
                dlg.Location = new Point(cx, cy);
            };
            return dlg;
        }
    }
}
