using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using HealthClient.Network;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Man 13a & 13b: Tram truc cap cuu 115 (vien do nhap nhay + am thanh + thong tin cuu ho)
    /// va Ho tro he thong (vien xanh tinh, tach biet hoan toan, tiep nhan bao loi tu Man 12).
    /// Chi danh cho SystemAdmin.
    /// </summary>
    // Khẩn cấp 115: giao diện Trạm trực cấp cứu 115 phía Quản trị viên để tiếp nhận và xử lý ca khẩn cấp.
    internal sealed class TrangTramTruc115HoTro : UserControl, ITrang, ICoOverlay
    {
        private readonly FrmVo _shell;
        private readonly KhungChucNangTrai _khung;
        private readonly Panel _vungNoiDung;
        private readonly KhungCuonMuot _cuon = new();
        private readonly PanelMuot _noiDungCuon = new();

        private readonly Label _lblTieuDe = new();
        private readonly TabSwitch _tabs = new("Trạm trực cấp cứu 115", "Hỗ trợ hệ thống (Báo lỗi)");
        private readonly System.Windows.Forms.Timer _timerNhayDo = new() { Interval = 550 };

        private readonly Panel _pnlTram115 = new();
        private readonly TheBoGocPanel _barTraCuuHoSoUser = new();
        private readonly Label _lblBarTraCuuHoSo = new();
        private readonly FlatButton _btnMoHoSoKhanCapUser = new();
        private readonly Panel _pnlHoTro = new();
        private readonly TheBoGocPanel _cardHoTro = new();
        private readonly Dictionary<long, DateTime> _hanMoKhoaAlerts = new();
        private readonly System.Windows.Forms.Timer _timerTuChe115 = new() { Interval = 1000 };

        private int _tabHienTai;
        private int _trang115 = 1;
        private int _trangHoTro = 1;
        private const int SoDongMoiTrang115 = 5;
        private const int SoDongMoiTrangHoTro = 6;
        private bool _nhayBat;
        private bool _dangBoTri;

        private readonly ThanhPhanTrang _phanTrang115 = new() { Visible = false };
        private readonly ThanhPhanTrang _phanTrangHoTro = new() { Visible = false };

        public IButtonControl? NutMacDinh => null;
        public FormField? OBatDau => null;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (FindForm()?.ActiveControl is not TextBoxBase)
            {
                if (_tabHienTai == 0 && _phanTrang115.XuLyPhimDieuHuong(keyData)) return true;
                if (_tabHienTai == 1 && _phanTrangHoTro.XuLyPhimDieuHuong(keyData)) return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public TrangTramTruc115HoTro(FrmVo shell, int tabMacDinh = 0)
        {
            _shell = shell;
            _tabHienTai = Math.Clamp(tabMacDinh, 0, 1);

            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _khung = new KhungChucNangTrai(_shell, MucMenuTrai.TramTruc115HoTro);
            _vungNoiDung = _khung.NoiDung;

            TaoGiaoDien();
            _vungNoiDung.Controls.Add(_cuon);
            Controls.Add(_khung);

            _shell.KhoTramTruc115.ThayDoi += OnDuLieuThayDoi;
            _shell.KhoBaoLoiHoTro.ThayDoi += OnDuLieuThayDoi;
            _vungNoiDung.Resize += (_, _) => BoTri();
            _cuon.Resize += (_, _) => BoTri();

            _timerNhayDo.Tick += (_, _) =>
            {
                if (IsDisposed || _shell.CheDoCapture || _shell.KhoTramTruc115.SoChoXuLy == 0)
                {
                    _nhayBat = true;
                    _timerNhayDo.Stop();
                    return;
                }
                _nhayBat = !_nhayBat;
                foreach (Control c in _pnlTram115.Controls) c.Invalidate();
            };

            _timerTuChe115.Tick += (_, _) => CapNhatTuChe115();

            CapNhatDuLieu();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timerNhayDo.Stop();
                _timerNhayDo.Dispose();
                _timerTuChe115.Stop();
                _timerTuChe115.Dispose();
                _hanMoKhoaAlerts.Clear();
                _shell.KhoTramTruc115.ThayDoi -= OnDuLieuThayDoi;
                _shell.KhoBaoLoiHoTro.ThayDoi -= OnDuLieuThayDoi;
            }
            base.Dispose(disposing);
        }

        private void CapNhatTuChe115()
        {
            if (IsDisposed || _hanMoKhoaAlerts.Count == 0)
            {
                _timerTuChe115.Stop();
                return;
            }
            DateTime now = DateTime.Now;
            var expired = _hanMoKhoaAlerts.Where(kv => kv.Value <= now).Select(kv => kv.Key).ToList();
            foreach (long id in expired)
                _hanMoKhoaAlerts.Remove(id);
            if (expired.Count > 0)
            {
                if (_hanMoKhoaAlerts.Count == 0) _timerTuChe115.Stop();
                CapNhatDuLieu();
            }
        }

        private void OnDuLieuThayDoi()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(OnDuLieuThayDoi));
                return;
            }
            CapNhatDuLieu();
        }

        public IEnumerable<Control> OverlayHienThi() => _khung.OverlayHienThi();

        internal void ChonTabChoCapture(int tab)
        {
            _tabHienTai = Math.Clamp(tab, 0, 1);
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            CapNhatDuLieu();
        }

        private void TaoGiaoDien()
        {
            _cuon.Dock = DockStyle.Fill;
            _cuon.BackColor = AppTheme.Nen;
            _noiDungCuon.BackColor = AppTheme.Nen;
            _cuon.Controls.Add(_noiDungCuon);

            _lblTieuDe.AutoSize = false;
            _lblTieuDe.UseMnemonic = false;
            _lblTieuDe.Text = "Trạm trực cấp cứu 115 & Hỗ trợ hệ thống";
            _lblTieuDe.Font = AppTheme.ChuTieuDeMan;
            _lblTieuDe.ForeColor = AppTheme.TieuDeMau;

            _tabs.CanGiuaTheoChu = false;
            _tabs.VeDuongKeDay = true;
            _tabs.DatChiSoKhongTruot(_tabHienTai);
            _tabs.DuocChon += idx =>
            {
                if (_tabHienTai == idx) return;
                _tabHienTai = idx;
                _cuon.HuyCuonMuot();
                _cuon.AutoScrollPosition = Point.Empty;
                _noiDungCuon.SuspendLayout();
                try
                {
                    HieuUngChuyen.KhoaVe(_tabHienTai == 0 ? _pnlTram115 : _pnlHoTro, BoTri);
                }
                finally
                {
                    _noiDungCuon.ResumeLayout(true);
                }
            };

            _pnlTram115.BackColor = AppTheme.Nen;
            _barTraCuuHoSoUser.BackColor = AppTheme.NenTrang;
            _barTraCuuHoSoUser.MauVien = Color.FromArgb(191, 219, 254);
            _barTraCuuHoSoUser.BanKinh = 10;

            _lblBarTraCuuHoSo.AutoSize = false;
            _lblBarTraCuuHoSo.UseMnemonic = false;
            _lblBarTraCuuHoSo.Text = "Cần liên hệ người thân ngoài tình huống 115? Tra cứu thông tin liên hệ khẩn cấp trong tài khoản người dùng.";
            _lblBarTraCuuHoSo.Font = AppTheme.ChuNho;
            _lblBarTraCuuHoSo.ForeColor = AppTheme.ChuPhu;
            _lblBarTraCuuHoSo.BackColor = AppTheme.NenTrang;
            _lblBarTraCuuHoSo.TextAlign = ContentAlignment.MiddleLeft;
            _barTraCuuHoSoUser.Controls.Add(_lblBarTraCuuHoSo);

            _btnMoHoSoKhanCapUser.Text = "Tra cứu hồ sơ khẩn cấp User →";
            _btnMoHoSoKhanCapUser.Kieu = KieuNut.Vien;
            _btnMoHoSoKhanCapUser.BanKinhBo = 8;
            _btnMoHoSoKhanCapUser.LucideIcon = LucideIconKind.ShieldCheck;
            _btnMoHoSoKhanCapUser.Font = AppTheme.ChuNhoDam;
            _btnMoHoSoKhanCapUser.Click += (_, _) => _shell.MoTrangPhienToanHeThong(2);
            _barTraCuuHoSoUser.Controls.Add(_btnMoHoSoKhanCapUser);

            _pnlHoTro.BackColor = AppTheme.Nen;
            _cardHoTro.BackColor = AppTheme.NenTrang;
            _cardHoTro.MauVien = Color.FromArgb(147, 197, 253); // Vien xanh tinh tach biet khoi Tram 115
            _cardHoTro.BanKinh = 12;
            _pnlHoTro.Controls.Add(_cardHoTro);

            // Phan trang 115 & Ho tro he thong
            _phanTrang115.TrangThayDoi += p =>
            {
                _trang115 = p;
                _cuon.AutoScrollPosition = Point.Empty;
                CapNhatDuLieu();
            };
            _phanTrangHoTro.TrangThayDoi += p =>
            {
                _trangHoTro = p;
                _cuon.AutoScrollPosition = Point.Empty;
                CapNhatDuLieu();
            };

            _noiDungCuon.Controls.AddRange(new Control[]
            {
                _lblTieuDe, _tabs, _barTraCuuHoSoUser, _pnlTram115, _phanTrang115, _pnlHoTro, _phanTrangHoTro
            });
        }

        private void CapNhatDuLieu()
        {
            foreach (Control old in _pnlTram115.Controls) old.Dispose();
            _pnlTram115.Controls.Clear();

            var ds115 = _shell.KhoTramTruc115.DanhSach;
            var dsBaoLoi = _shell.KhoBaoLoiHoTro.DanhSach;
            int cho115 = _shell.KhoTramTruc115.SoChoXuLy;
            int choHoTro = dsBaoLoi.Count(x => !x.DaSua);

            // Ping so tin nhan / ca 115 moi & to do tab Tram truc 115
            _tabs.CapNhatNhanTab(0, cho115 > 0 ? $"Trạm trực 115 ({cho115} mới)" : $"Trạm trực 115 ({ds115.Count})");
            _tabs.DatCanhBaoTab(0, cho115 > 0);
            _tabs.CapNhatNhanTab(1, choHoTro > 0 ? $"Hỗ trợ hệ thống ({choHoTro} chờ)" : $"Hỗ trợ hệ thống ({dsBaoLoi.Count})");

            int tongTrang115 = Math.Max(1, (int)Math.Ceiling(ds115.Count / (double)SoDongMoiTrang115));
            _trang115 = Math.Clamp(_trang115, 1, tongTrang115);
            _phanTrang115.CapNhatTrang(_trang115, tongTrang115);

            if (ds115.Count == 0)
            {
                var empty = new TheBoGocPanel { BackColor = AppTheme.NenTrang, BanKinh = 12 };
                empty.Paint += (_, e) =>
                {
                    const string l1 = "Hiện chưa có tín hiệu báo động khẩn cấp 115 nào.";
                    const string l2 = "Khi người dùng kích hoạt KHẨN CẤP 115, thông tin cảnh báo sẽ tự động hiển thị tại đây.";
                    int wText = Math.Max(120, empty.Width - this.Px(40));
                    int hLine = TextRenderer.MeasureText(e.Graphics, "Ag", AppTheme.ChuThuong, Size.Empty, TextFormatFlags.NoPrefix).Height;
                    int gapLine = this.Px(6);
                    int totalH = hLine * 2 + gapLine;
                    int yStart = Math.Max(this.Px(12), (empty.Height - totalH) / 2);
                    TextRenderer.DrawText(e.Graphics, l1, AppTheme.ChuThuong,
                        new Rectangle(this.Px(20), yStart, wText, hLine),
                        AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(e.Graphics, l2, AppTheme.ChuThuong,
                        new Rectangle(this.Px(20), yStart + hLine + gapLine, wText, hLine),
                        AppTheme.ChuPhu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                };
                _pnlTram115.Controls.Add(empty);
            }
            else
            {
                foreach (var bd in ds115.Skip((_trang115 - 1) * SoDongMoiTrang115).Take(SoDongMoiTrang115))
                {
                    var hoSo = KhoHoSoKhanCapUser.LayHoSo(bd.TenDangNhap);
                    var bdCopy = hoSo == null
                        ? bd
                        : bd with
                        {
                            NhomMau = string.IsNullOrWhiteSpace(hoSo.NhomMau) ? bd.NhomMau : hoSo.NhomMau,
                            DiUng = string.IsNullOrWhiteSpace(hoSo.DiUng) ? bd.DiUng : hoSo.DiUng,
                            BenhNen = string.IsNullOrWhiteSpace(hoSo.BenhNen) ? bd.BenhNen : hoSo.BenhNen,
                            ThuocDangDung = string.IsNullOrWhiteSpace(hoSo.ThuocDangDung) ? bd.ThuocDangDung : hoSo.ThuocDangDung,
                            SoDienThoaiNguoiThan = string.IsNullOrWhiteSpace(hoSo.SoDienThoaiNguoiThan) ? bd.SoDienThoaiNguoiThan : hoSo.SoDienThoaiNguoiThan,
                            LienHeKhanCap = string.IsNullOrWhiteSpace(hoSo.LienHeKhanCap) ? bd.LienHeKhanCap : hoSo.LienHeKhanCap,
                            DiaChiHienTai = string.IsNullOrWhiteSpace(hoSo.DiaChiHienTai) ? bd.DiaChiHienTai : hoSo.DiaChiHienTai
                        };
                    bool daMo = _hanMoKhoaAlerts.TryGetValue(bdCopy.AlertId, out DateTime han) && han > DateTime.Now;
                    var card = new CardBaoDong115(
                        bdCopy,
                        daMo,
                        () => _nhayBat,
                        onUnlockAndView: () => MoHoSoCuuHo115(bdCopy),
                        onCopy: txt =>
                        {
                            try { Clipboard.SetText(txt); } catch { }
                            _ = _shell.SessionService.GhiAuditLogAsync(
                                _shell.TenDangNhapHienTai ?? "admin01",
                                "Sao chép SĐT cứu hộ 115",
                                "EmergencyAlerts",
                                bdCopy.AlertId.ToString(),
                                $"Báo động #{bdCopy.AlertId} ({bdCopy.TenDangNhap})");
                            HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), "Đã sao chép số liên hệ", txt);
                        },
                        onReply: () => _ = PhanHoiCa115Async(bdCopy),
                        onDone: async () =>
                        {
                            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                            if (ketNoiServer)
                            {
                                var (ok, khongHoTro, msg) = await _shell.SupportAdminService.CapNhatCa115Async(
                                    bdCopy.AlertId, bdCopy.UserId, bdCopy.TenDangNhap, true, null);
                                if (IsDisposed) return;
                                if (!ok)
                                {
                                    if (khongHoTro)
                                    {
                                        HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                                            msg, LucideIconKind.Info, "Đã hiểu");
                                    }
                                    else
                                    {
                                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không cập nhật được ca 115", msg);
                                    }
                                    return;
                                }
                            }
                            _shell.KhoTramTruc115.DanhDauDaXuLy(bdCopy.AlertId);
                        });
                    _pnlTram115.Controls.Add(card);
                }
            }

            if (!_shell.CheDoCapture && _shell.KhoTramTruc115.SoChoXuLy > 0)
                _timerNhayDo.Start();
            else
            {
                _nhayBat = true;
                _timerNhayDo.Stop();
            }

            foreach (Control old in _cardHoTro.Controls) old.Dispose();
            _cardHoTro.Controls.Clear();

            var lblHead = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Text = "Hỗ trợ hệ thống — Tiếp nhận báo lỗi & góp ý (khu vực tách biệt khỏi Trạm trực 115)",
                Font = AppTheme.ChuTieuDeThe,
                ForeColor = AppTheme.Chinh,
                BackColor = AppTheme.NenTrang,
                Tag = "HEAD"
            };
            _cardHoTro.Controls.Add(lblHead);

            int tongTrangHoTro = Math.Max(1, (int)Math.Ceiling(dsBaoLoi.Count / (double)SoDongMoiTrangHoTro));
            _trangHoTro = Math.Clamp(_trangHoTro, 1, tongTrangHoTro);
            _phanTrangHoTro.CapNhatTrang(_trangHoTro, tongTrangHoTro);

            if (dsBaoLoi.Count == 0)
            {
                _cardHoTro.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Text = "Hiện chưa có yêu cầu báo lỗi hoặc góp ý nào.\nCác phản hồi do người dùng gửi sẽ tự động hiển thị tại đây.",
                    Font = AppTheme.ChuNho,
                    ForeColor = AppTheme.ChuPhu,
                    BackColor = AppTheme.NenTrang,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Tag = "EMPTY"
                });
            }
            else
            {
                foreach (var bl in dsBaoLoi.Skip((_trangHoTro - 1) * SoDongMoiTrangHoTro).Take(SoDongMoiTrangHoTro))
                {
                    var blCopy = bl;
                    var row = new DongBaoLoiAdmin(
                        blCopy,
                        onXem: () =>
                        {
                            using var dlgXem = new HopThoaiChiTietBaoLoi(blCopy, _shell.SupportAdminService);
                            if (dlgXem.ShowDialog(FindForm()) == DialogResult.Yes && !IsDisposed)
                                _ = PhanHoiBaoLoiAsync(blCopy);
                        },
                        onPhanHoi: () => _ = PhanHoiBaoLoiAsync(blCopy),
                        onDaSua: async () =>
                        {
                            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
                            if (ketNoiServer)
                            {
                                var (ok, khongHoTro, msg) = await _shell.SupportAdminService.CapNhatBaoLoiAsync(blCopy.Id, true, null);
                                if (IsDisposed) return;
                                if (!ok)
                                {
                                    if (khongHoTro)
                                    {
                                        HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                                            msg, LucideIconKind.Info, "Đã hiểu");
                                    }
                                    else
                                    {
                                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không cập nhật được phiếu hỗ trợ", msg);
                                    }
                                    return;
                                }
                            }
                            _shell.KhoBaoLoiHoTro.DanhDauDaSua(blCopy.Id);
                        },
                        onDuyetQuyen: () => _ = DuyetCapQuyenTuBaoLoiAsync(blCopy));
                    _cardHoTro.Controls.Add(row);
                }
            }

            BoTri();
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
                y = _lblTieuDe.Bottom + this.Px(4);
                _tabs.Bounds = new Rectangle(0, y, wNoiDung, this.Px(42));
                y = _tabs.Bottom + this.Px(14);

                _barTraCuuHoSoUser.Visible = _tabHienTai == 0;
                _pnlTram115.Visible = _tabHienTai == 0;
                _pnlHoTro.Visible = _tabHienTai == 1;
                _phanTrang115.Visible = _tabHienTai == 0 && _phanTrang115.TongTrang > 1;
                _phanTrangHoTro.Visible = _tabHienTai == 1 && _phanTrangHoTro.TongTrang > 1;

                int hTong = y;
                if (_tabHienTai == 0)
                {
                    int wBtnTraCuu = this.Px(264);
                    _barTraCuuHoSoUser.Bounds = new Rectangle(0, y, wNoiDung, this.Px(54));
                    _btnMoHoSoKhanCapUser.Bounds = new Rectangle(wNoiDung - this.Px(14) - wBtnTraCuu, this.Px(9), wBtnTraCuu, this.Px(36));
                    _lblBarTraCuuHoSo.Bounds = new Rectangle(this.Px(18), this.Px(6), Math.Max(140, _btnMoHoSoKhanCapUser.Left - this.Px(28)), this.Px(42));

                    int yCard = 0;
                    foreach (Control c in _pnlTram115.Controls)
                    {
                        int hCard = c is CardBaoDong115 card115
                            ? this.Px(card115.CoPhanHoi ? 320 : 278)
                            : this.Px(120);
                        c.Bounds = new Rectangle(0, yCard, wNoiDung, hCard);
                        yCard += hCard + this.Px(14);
                    }
                    _pnlTram115.Bounds = new Rectangle(0, _barTraCuuHoSoUser.Bottom + this.Px(12), wNoiDung, Math.Max(this.Px(140), yCard));
                    int yCuoi = _pnlTram115.Bottom;
                    if (_phanTrang115.Visible)
                    {
                        _phanTrang115.Bounds = new Rectangle(0, yCuoi + this.Px(6), wNoiDung, this.Px(40));
                        yCuoi = _phanTrang115.Bottom;
                    }
                    hTong = yCuoi + this.Px(24);
                }
                else
                {
                    int padC = this.Px(18);
                    int wIn = wNoiDung - padC * 2;
                    int yRow = this.Px(14);
                    foreach (Control c in _cardHoTro.Controls)
                    {
                        if (c.Tag as string == "HEAD")
                        {
                            c.Bounds = new Rectangle(padC, yRow, wIn, this.Px(30));
                            yRow = c.Bottom + this.Px(8);
                        }
                        else if (c.Tag as string == "EMPTY")
                        {
                            c.Bounds = new Rectangle(padC, yRow, wIn, this.Px(76));
                            yRow = c.Bottom + this.Px(8);
                        }
                        else
                        {
                            c.Bounds = new Rectangle(padC, yRow, wIn, this.Px(118));
                            yRow = c.Bottom + this.Px(6);
                        }
                    }
                    _cardHoTro.Bounds = new Rectangle(0, 0, wNoiDung, Math.Max(this.Px(160), yRow + this.Px(12)));
                    _pnlHoTro.Bounds = new Rectangle(0, y, wNoiDung, _cardHoTro.Bottom + this.Px(4));
                    int yCuoi = _pnlHoTro.Bottom;
                    if (_phanTrangHoTro.Visible)
                    {
                        _phanTrangHoTro.Bounds = new Rectangle(0, yCuoi + this.Px(8), wNoiDung, this.Px(40));
                        yCuoi = _phanTrangHoTro.Bottom;
                    }
                    hTong = yCuoi + this.Px(24);
                }

                _cuon.CapNhatKhungCuon(_noiDungCuon, xNoiDung, wNoiDung, hTong);
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private void MoHoSoCuuHo115(BaoDong115Item bd)
        {
            bool daMo = _hanMoKhoaAlerts.TryGetValue(bd.AlertId, out DateTime han) && han > DateTime.Now;
            if (!daMo)
            {
                if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                    FindForm(),
                    _shell.TenDangNhapHienTai,
                    $"Xem hồ sơ & Người thân của {bd.HoTen}",
                    "Số điện thoại người thân, liên hệ khẩn cấp và địa chỉ là dữ liệu nhạy cảm. Cần xác thực PIN 6 số, tự che sau 60 giây & lưu vết Audit Log.",
                    out string lyDo,
                    _shell.CheDoCapture,
                    _shell.KiemTraMatKhauHienTai))
                {
                    return;
                }
                _hanMoKhoaAlerts[bd.AlertId] = DateTime.Now.AddSeconds(60);
                _timerTuChe115.Start();
                _ = _shell.SessionService.GhiAuditLogAsync(
                    _shell.TenDangNhapHienTai ?? "admin01",
                    "Mở khóa & xem hồ sơ 115",
                    "EmergencyAlerts",
                    bd.AlertId.ToString(),
                    $"Báo động #{bd.AlertId} ({bd.TenDangNhap}) · Lý do: {lyDo}");
                CapNhatDuLieu();
            }

            using var dlg = new HopThoaiHoSoCuuHo115(bd, txt =>
            {
                try { Clipboard.SetText(txt); } catch { }
                _ = _shell.SessionService.GhiAuditLogAsync(
                    _shell.TenDangNhapHienTai ?? "admin01",
                    "Sao chép thông tin cứu hộ 115",
                    "EmergencyAlerts",
                    bd.AlertId.ToString(),
                    $"Báo động #{bd.AlertId} ({bd.TenDangNhap})");
                HopThoaiThongBao.HienSaoChepThanhCong(FindForm(), "Đã sao chép thông tin liên hệ", txt);
            });
            dlg.ShowDialog(FindForm());
        }

        private async Task PhanHoiCa115Async(BaoDong115Item bd)
        {
            using var dlg = new HopThoaiPhanHoiAdmin(
                $"Phản hồi hỗ trợ 115 tới {bd.HoTen} ({bd.TenDangNhap})",
                $"Triệu chứng báo động: {bd.TrieuChung} · Thời gian: {bd.ThoiGian:HH:mm dd/MM}",
                new[]
                {
                    "Trạm trực đã tiếp nhận khẩn cấp và đang liên hệ người thân để hỗ trợ ngay.",
                    "Đã xác minh ca 115 và điều phối hướng dẫn tới bệnh viện gần nhất.",
                    "Vui lòng giữ điện thoại ở chế độ chờ — quản trị viên đang gọi hỗ trợ bạn."
                },
                bd.PhanHoiAdmin);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            string rep = dlg.NoiDungPhanHoi;
            string noteSrv = string.Empty;
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
            if (ketNoiServer)
            {
                // Server tu dong ghi SQL AuditLogs cho EMERGENCY_REPLY / EMERGENCY_REPLY_EDIT
                var (ok, khongHoTro, msg) = await _shell.SupportAdminService.CapNhatCa115Async(
                    bd.AlertId, bd.UserId, bd.TenDangNhap, null, rep);
                if (IsDisposed) return;
                if (!ok)
                {
                    if (khongHoTro)
                    {
                        HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                            msg, LucideIconKind.Info, "Đã hiểu");
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được phản hồi 115", msg);
                    }
                    return;
                }
                _ = _shell.SessionService.LayAuditLogServerAsync();
                noteSrv = "\n(Đã gửi thông báo cá nhân tới người dùng qua máy chủ.)";
            }
            else
            {
                _shell.SessionService.ThemAuditLogLocal(
                    _shell.TenDangNhapHienTai ?? "admin01",
                    "Phản hồi khẩn cấp 115",
                    $"Báo động #{bd.AlertId} ({bd.TenDangNhap}): {rep}");
            }

            _shell.KhoTramTruc115.GhiNhanPhanHoi(bd.AlertId, rep);
            if (IsDisposed) return;
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã gửi phản hồi hỗ trợ 115",
                $"Đã lưu phản hồi hỗ trợ cho {bd.HoTen}.{noteSrv}");
        }

        private async Task PhanHoiBaoLoiAsync(BaoLoiHoTroItem bl)
        {
            using var dlg = new HopThoaiPhanHoiAdmin(
                $"Phản hồi {bl.PhanLoai.ToLowerInvariant()} tới @{bl.NguoiGui}",
                bl.MoTa,
                new[]
                {
                    "Cảm ơn bạn đã góp ý! Nhóm phát triển đã ghi nhận và sẽ cập nhật trong bản tới.",
                    "Lỗi này đã được khắc phục trên hệ thống, bạn vui lòng kiểm tra lại nhé.",
                    "Quản trị viên đã tiếp nhận yêu cầu hỗ trợ tài khoản và đang xử lý cho bạn."
                },
                bl.PhanHoiAdmin);
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

            string rep = dlg.NoiDungPhanHoi;
            string noteSrv = string.Empty;
            bool ketNoiServer = !_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture;
            if (ketNoiServer)
            {
                // Server tu dong ghi SQL AuditLogs cho SUPPORT_REPLY / SUPPORT_REPLY_EDIT
                var (ok, khongHoTro, msg) = await _shell.SupportAdminService.CapNhatBaoLoiAsync(bl.Id, null, rep);
                if (IsDisposed) return;
                if (!ok)
                {
                    if (khongHoTro)
                    {
                        HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                            msg, LucideIconKind.Info, "Đã hiểu");
                    }
                    else
                    {
                        HopThoaiThongBao.HienCanhBao(FindForm(), "Không gửi được phản hồi hỗ trợ", msg);
                    }
                    return;
                }
                _ = _shell.SessionService.LayAuditLogServerAsync();
                noteSrv = "\n(Đã gửi phản hồi cá nhân tới người dùng qua máy chủ.)";
            }
            else
            {
                _shell.SessionService.ThemAuditLogLocal(
                    _shell.TenDangNhapHienTai ?? "admin01",
                    "Phản hồi báo lỗi người dùng",
                    $"Mục #{bl.Id} (@{bl.NguoiGui}): {rep}");
            }

            _shell.KhoBaoLoiHoTro.GhiNhanPhanHoi(bl.Id, rep);
            if (IsDisposed) return;
            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã gửi phản hồi tới người dùng",
                $"Đã lưu phản hồi cho @{bl.NguoiGui}.{noteSrv}");
        }

        private async Task DuyetCapQuyenTuBaoLoiAsync(BaoLoiHoTroItem bl)
        {
            if (bl.DaSua) return;
            if (!HopThoaiStepUpAdmin.XacThucThaoTacNhayCam(
                FindForm(),
                _shell.TenDangNhapHienTai,
                $"Duyệt cấp quyền Bác sĩ / Quản trị cho @{bl.NguoiGui}",
                "Phê duyệt hồ sơ xin quyền Bác sĩ / Biên tập (ContentAdmin) và ghi vết Nhật ký thao tác.",
                out string lyDo,
                _shell.CheDoCapture,
                _shell.KiemTraMatKhauHienTai))
            {
                return;
            }

            string noteTicket = string.Empty;
            if (!_shell.LaCheDoGiaoDienThuan && !_shell.CheDoCapture)
            {
                var (okRole, msgRole) = await _shell.SessionService.DoiVaiTroServerAsync(
                    0, bl.NguoiGui, "ContentAdmin", lyDo);
                if (IsDisposed) return;
                if (!okRole)
                {
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Không duyệt được phân quyền", msgRole);
                    return;
                }
                var (okUpd, _, msgUpd) = await _shell.SupportAdminService.CapNhatBaoLoiAsync(
                    bl.Id, true, $"Đã duyệt cấp quyền ContentAdmin ({lyDo}).");
                if (IsDisposed) return;
                if (!okUpd && !string.IsNullOrWhiteSpace(msgUpd))
                    noteTicket = $"\n(Lưu ý phiếu hỗ trợ trên máy chủ chưa cập nhật trạng thái: {msgUpd})";
            }

            string actor = _shell.TenDangNhapHienTai ?? "SystemAdmin";
            _shell.SessionService.DuyetCapQuyenTheoTen(bl.NguoiGui, "ContentAdmin", actor, lyDo);
            _shell.KhoBaoLoiHoTro.GhiNhanPhanHoi(bl.Id, $"Đã duyệt cấp quyền ContentAdmin ({lyDo}).");
            _shell.KhoBaoLoiHoTro.DanhDauDaSua(bl.Id);

            HopThoaiThongBao.HienThanhCong(FindForm(), "Đã duyệt cấp quyền ContentAdmin",
                $"Đã phê duyệt yêu cầu cấp quyền cho @{bl.NguoiGui} và lưu vết vào Nhật ký thao tác (Audit Log).{noteTicket}");
        }

        private sealed class CardBaoDong115 : Panel, HealthClient.UI.INenChoCon
        {
            private readonly BaoDong115Item _bd;
            private readonly bool _daMoKhoa;
            private readonly Func<bool> _getNhay;
            private readonly FlatButton _btnHoSo = new();
            private readonly FlatButton _btnPhanHoi = new();
            private readonly FlatButton _btnCopyThan = new();
            private readonly FlatButton _btnCopyKc = new();
            private readonly FlatButton _btnDaXuLy = new();

            public bool CoPhanHoi => !string.IsNullOrWhiteSpace(_bd.PhanHoiAdmin);

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public CardBaoDong115(
                BaoDong115Item bd,
                bool daMoKhoa,
                Func<bool> getNhay,
                Action onUnlockAndView,
                Action<string> onCopy,
                Action onReply,
                Action onDone)
            {
                _bd = bd;
                _daMoKhoa = daMoKhoa;
                _getNhay = getNhay;
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnHoSo.Text = daMoKhoa ? "Xem hồ sơ & Người thân" : "Mở khóa Hồ sơ & Người thân";
                _btnHoSo.Kieu = KieuNut.Vien;
                _btnHoSo.BanKinhBo = 8;
                _btnHoSo.LucideIcon = daMoKhoa ? LucideIconKind.User : LucideIconKind.Lock;
                _btnHoSo.Font = AppTheme.ChuNhoDam;
                _btnHoSo.Click += (_, _) => onUnlockAndView();

                _btnPhanHoi.Text = CoPhanHoi ? "Chỉnh sửa phản hồi" : "Phản hồi hỗ trợ";
                _btnPhanHoi.Kieu = KieuNut.Vien;
                _btnPhanHoi.BanKinhBo = 8;
                _btnPhanHoi.LucideIcon = LucideIconKind.MessageSquare;
                _btnPhanHoi.Font = AppTheme.ChuNhoDam;
                _btnPhanHoi.Click += (_, _) => onReply();

                _btnCopyThan.Text = "Sao chép số";
                _btnCopyThan.Kieu = KieuNut.Vien;
                _btnCopyThan.BanKinhBo = 6;
                _btnCopyThan.Font = AppTheme.ChuNhoDam;
                _btnCopyThan.Visible = daMoKhoa && !string.IsNullOrWhiteSpace(bd.SoDienThoaiNguoiThan);
                _btnCopyThan.Click += (_, _) => onCopy(bd.SoDienThoaiNguoiThan!);

                _btnCopyKc.Text = "Sao chép số";
                _btnCopyKc.Kieu = KieuNut.Vien;
                _btnCopyKc.BanKinhBo = 6;
                _btnCopyKc.Font = AppTheme.ChuNhoDam;
                _btnCopyKc.Visible = daMoKhoa && !string.IsNullOrWhiteSpace(bd.LienHeKhanCap);
                _btnCopyKc.Click += (_, _) => onCopy(bd.LienHeKhanCap!);

                _btnDaXuLy.Text = bd.DaXuLy ? "Đã xử lý" : "Đánh dấu đã xử lý";
                _btnDaXuLy.Kieu = bd.DaXuLy ? KieuNut.Vien : KieuNut.Chinh;
                _btnDaXuLy.Enabled = !bd.DaXuLy;
                _btnDaXuLy.BanKinhBo = 8;
                _btnDaXuLy.Font = AppTheme.ChuNhoDam;
                _btnDaXuLy.Click += (_, _) => onDone();

                Controls.AddRange(new Control[] { _btnHoSo, _btnPhanHoi, _btnCopyThan, _btnCopyKc, _btnDaXuLy });
                Resize += (_, _) =>
                {
                    int pad = this.Px(20);
                    _btnCopyThan.Bounds = new Rectangle(Width - pad - this.Px(106), this.Px(120), this.Px(106), this.Px(30));
                    _btnCopyKc.Bounds = new Rectangle(Width - pad - this.Px(106), this.Px(156), this.Px(106), this.Px(30));
                    int yBot = Height - this.Px(48);
                    _btnDaXuLy.Bounds = new Rectangle(Width - pad - this.Px(162), yBot, this.Px(162), this.Px(36));
                    int wRepBtn = this.Px(CoPhanHoi ? 172 : 150);
                    _btnPhanHoi.Bounds = new Rectangle(_btnDaXuLy.Left - this.Px(8) - wRepBtn, yBot, wRepBtn, this.Px(36));
                    int wHoSo = this.Px(_daMoKhoa ? 198 : 226);
                    _btnHoSo.Bounds = new Rectangle(_btnPhanHoi.Left - this.Px(8) - wHoSo, yBot, wHoSo, this.Px(36));
                };
            }

            private static string CheSdt(string? s)
            {
                if (string.IsNullOrWhiteSpace(s)) return "Chưa có dữ liệu";
                return $"{KhoHoSoKhanCapUser.CheThongTin(s, true)} (cần PIN)";
            }

            private static string CheDiaChi(string? s)
                => string.IsNullOrWhiteSpace(s) ? "Chưa có dữ liệu" : "*** (bấm mở khóa để xem)";

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.Nen);

                bool flash = !_bd.DaXuLy && _getNhay();
                Color border = _bd.DaXuLy ? AppTheme.Vien : (flash ? Color.FromArgb(220, 38, 38) : Color.FromArgb(248, 113, 113));
                var rOuter = new RectangleF(1.2f, 1.2f, Width - 2.6f, Height - 2.6f);
                using (var p = AppTheme.DuongBoGoc(rOuter, this.Px(12)))
                {
                    using (var b = new SolidBrush(AppTheme.NenTrang)) g.FillPath(b, p);
                    using (var pen = new Pen(border, _bd.DaXuLy ? 1.2f : 2.2f)) g.DrawPath(pen, p);
                }

                int pad = this.Px(20);
                var rBanner = new RectangleF(pad, this.Px(14), Width - pad * 2, this.Px(38));
                using (var pBan = AppTheme.DuongBoGoc(rBanner, this.Px(8)))
                using (var bBan = new SolidBrush(_bd.DaXuLy ? AppTheme.Nen : Color.FromArgb(254, 242, 242)))
                    g.FillPath(bBan, pBan);

                string bannerTxt = $"BÁO ĐỘNG KHẨN CẤP · Triệu chứng: {_bd.TrieuChung} (Mức {_bd.Muc}) · Báo lúc {_bd.ThoiGian:HH:mm dd/MM}";
                TextRenderer.DrawText(g, bannerTxt, AppTheme.ChuDam,
                    new Rectangle(pad + this.Px(12), this.Px(14), Width - pad * 2 - this.Px(130), this.Px(38)),
                    _bd.DaXuLy ? AppTheme.ChuPhu : AppTheme.Loi,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string st = _bd.DaXuLy ? "Đã xử lý" : "Đang chờ xử lý";
                TextRenderer.DrawText(g, st, AppTheme.ChuNhoDam,
                    new Rectangle(Width - pad - this.Px(124), this.Px(14), this.Px(112), this.Px(38)),
                    _bd.DaXuLy ? AppTheme.PhuDam : AppTheme.Loi,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Thông tin cứu hộ của tài khoản {_bd.HoTen} ({_bd.TenDangNhap})", AppTheme.ChuTieuDeThe,
                    new Rectangle(pad, this.Px(62), Width - pad * 2 - this.Px(190), this.Px(24)),
                    AppTheme.TieuDeMau, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                var rRole = new RectangleF(Width - pad - this.Px(182), this.Px(62), this.Px(182), this.Px(24));
                using (var pR = AppTheme.DuongBoGoc(rRole, this.Px(6)))
                using (var bR = new SolidBrush(_daMoKhoa ? AppTheme.ChipMint : AppTheme.ChipXanh)) g.FillPath(bR, pR);
                TextRenderer.DrawText(g, _daMoKhoa ? "Đã xác thực · Ghi Audit Log" : "Chỉ SystemAdmin xem được", AppTheme.ChuNhoDam, Rectangle.Round(rRole),
                    _daMoKhoa ? AppTheme.PhuDam : AppTheme.Chinh, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                string Val(string? s) => string.IsNullOrWhiteSpace(s) ? "Chưa có dữ liệu" : s;
                TextRenderer.DrawText(g, $"Nhóm máu / Dị ứng: {Val(_bd.NhomMau)} · {Val(_bd.DiUng)}     Bệnh nền / Thuốc: {Val(_bd.BenhNen)} · {Val(_bd.ThuocDangDung)}",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(92), Width - pad * 2, this.Px(22)),
                    AppTheme.Chu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string sdtThan = _daMoKhoa ? Val(_bd.SoDienThoaiNguoiThan) : CheSdt(_bd.SoDienThoaiNguoiThan);
                string sdtKc = _daMoKhoa ? Val(_bd.LienHeKhanCap) : CheSdt(_bd.LienHeKhanCap);
                string diaChi = _daMoKhoa ? Val(_bd.DiaChiHienTai) : CheDiaChi(_bd.DiaChiHienTai);

                TextRenderer.DrawText(g, $"Số điện thoại người thân: {sdtThan}",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(122), Width - pad * 2 - this.Px(120), this.Px(26)),
                    _daMoKhoa ? AppTheme.Chu : AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Liên hệ khẩn cấp: {sdtKc}",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(158), Width - pad * 2 - this.Px(120), this.Px(26)),
                    _daMoKhoa ? AppTheme.Chu : AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, $"Địa chỉ hiện tại: {diaChi}",
                    AppTheme.ChuThuong, new Rectangle(pad, this.Px(194), Math.Max(140, Width - pad * 2), this.Px(26)),
                    _daMoKhoa ? AppTheme.Chu : AppTheme.ChuPhu, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (CoPhanHoi)
                {
                    TextRenderer.DrawText(g,
                        $"Đã phản hồi ({_bd.ThoiGianPhanHoi:HH:mm dd/MM}): {_bd.PhanHoiAdmin}",
                        AppTheme.ChuNhoDam,
                        new Rectangle(pad, this.Px(224), Width - pad * 2, this.Px(38)),
                        AppTheme.PhuDam,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        private sealed class DongBaoLoiAdmin : Panel, HealthClient.UI.INenChoCon
        {
            private readonly BaoLoiHoTroItem _item;
            private readonly FlatButton _btnXem = new();
            private readonly FlatButton _btnPhanHoi = new();
            private readonly FlatButton _btnDuyetQuyen = new();
            private readonly FlatButton _btnSua = new();

            public void VeNenChoCon(Graphics g, Rectangle vung) => g.Clear(AppTheme.NenTrang);

            public DongBaoLoiAdmin(BaoLoiHoTroItem item, Action onXem, Action onPhanHoi, Action onDaSua, Action onDuyetQuyen)
            {
                _item = item;
                bool laXinCapQuyen = item.PhanLoai.Contains("Xin cấp quyền", StringComparison.OrdinalIgnoreCase);
                BackColor = AppTheme.NenTrang;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                _btnXem.Text = "Xem";
                _btnXem.Kieu = KieuNut.Vien;
                _btnXem.BanKinhBo = 6;
                _btnXem.Font = AppTheme.ChuNhoDam;
                _btnXem.Click += (_, _) => onXem();

                bool coPhanHoi = !string.IsNullOrWhiteSpace(item.PhanHoiAdmin);
                _btnPhanHoi.Text = coPhanHoi ? "Chỉnh sửa phản hồi" : "Phản hồi";
                _btnPhanHoi.Kieu = KieuNut.Vien;
                _btnPhanHoi.BanKinhBo = 6;
                _btnPhanHoi.Font = AppTheme.ChuNhoDam;
                _btnPhanHoi.Click += (_, _) => onPhanHoi();

                _btnDuyetQuyen.Text = "Duyệt quyền";
                _btnDuyetQuyen.Kieu = KieuNut.Chinh;
                _btnDuyetQuyen.BanKinhBo = 6;
                _btnDuyetQuyen.Font = AppTheme.ChuNhoDam;
                _btnDuyetQuyen.Visible = laXinCapQuyen && !item.DaSua;
                _btnDuyetQuyen.Click += (_, _) => onDuyetQuyen();

                _btnSua.Text = item.DaSua ? "Đã xong" : (laXinCapQuyen ? "Đóng mục" : "Đánh dấu đã sửa");
                _btnSua.Kieu = (item.DaSua || _btnDuyetQuyen.Visible) ? KieuNut.Vien : KieuNut.Chinh;
                _btnSua.Enabled = !item.DaSua;
                _btnSua.BanKinhBo = 6;
                _btnSua.Font = AppTheme.ChuNhoDam;
                _btnSua.Click += (_, _) => onDaSua();

                Controls.AddRange(new Control[] { _btnXem, _btnPhanHoi, _btnDuyetQuyen, _btnSua });
                Resize += (_, _) =>
                {
                    int h = this.Px(30);
                    int y = (Height - h) / 2;
                    int wSua = _btnDuyetQuyen.Visible ? this.Px(88) : this.Px(124);
                    _btnSua.Bounds = new Rectangle(Width - wSua - this.Px(4), y, wSua, h);
                    int xNext = _btnSua.Left - this.Px(6);
                    if (_btnDuyetQuyen.Visible)
                    {
                        int wDuyet = this.Px(98);
                        _btnDuyetQuyen.Bounds = new Rectangle(xNext - wDuyet, y, wDuyet, h);
                        xNext = _btnDuyetQuyen.Left - this.Px(6);
                    }
                    bool coRepBtn = !string.IsNullOrWhiteSpace(_item.PhanHoiAdmin);
                    int wRep = this.Px(coRepBtn ? 142 : 84);
                    _btnPhanHoi.Bounds = new Rectangle(xNext - wRep, y, wRep, h);
                    int wXem = this.Px(54);
                    _btnXem.Bounds = new Rectangle(_btnPhanHoi.Left - this.Px(6) - wXem, y, wXem, h);
                };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(AppTheme.NenTrang);

                using (var pen = new Pen(Color.FromArgb(238, 242, 247), 1f))
                    g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

                TextRenderer.DrawText(g, _item.NguoiGui, AppTheme.ChuDam,
                    new Rectangle(0, this.Px(10), this.Px(116), this.Px(22)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _item.PhanLoai, AppTheme.ChuNho,
                    new Rectangle(0, this.Px(35), this.Px(116), this.Px(20)), AppTheme.Chinh,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int xMoTa = this.Px(124);
                int wMoTa = Math.Max(100, _btnXem.Left - xMoTa - this.Px(114));
                using (var bAccent = new SolidBrush(AppTheme.Chinh))
                    g.FillRectangle(bAccent, xMoTa, this.Px(9), this.Px(3), this.Px(28));
                TextRenderer.DrawText(g, _item.MoTa, AppTheme.ChuDam,
                    new Rectangle(xMoTa + this.Px(8), this.Px(6), Math.Max(80, wMoTa - this.Px(8)), this.Px(34)), AppTheme.TieuDeMau,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, $"Tệp: {_item.TenTep} · {_item.ThoiGian:dd/MM HH:mm}", AppTheme.ChuNho,
                    new Rectangle(xMoTa, this.Px(42), wMoTa, this.Px(18)), AppTheme.ChuPhu,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (!string.IsNullOrWhiteSpace(_item.PhanHoiAdmin))
                {
                    TextRenderer.DrawText(g, $"Phản hồi ({_item.ThoiGianPhanHoi:HH:mm}): {_item.PhanHoiAdmin}", AppTheme.ChuNhoDam,
                        new Rectangle(xMoTa, this.Px(61), wMoTa, this.Px(48)), AppTheme.PhuDam,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                bool coRep = !string.IsNullOrWhiteSpace(_item.PhanHoiAdmin);
                string st = _item.DaSua ? "Đã sửa" : (coRep ? "Đã phản hồi" : "Chờ xem");
                Color bgSt = _item.DaSua ? AppTheme.ChipMint : (coRep ? AppTheme.ChipXanh : AppTheme.DemoNen);
                Color fgSt = _item.DaSua ? AppTheme.PhuDam : (coRep ? AppTheme.Chinh : AppTheme.DemoChu);
                var rB = new RectangleF(_btnXem.Left - this.Px(104), (Height - this.Px(24)) / 2f, this.Px(92), this.Px(24));
                using (var pB = AppTheme.DuongBoGoc(rB, this.Px(6)))
                using (var bB = new SolidBrush(bgSt)) g.FillPath(bB, pB);
                TextRenderer.DrawText(g, st, AppTheme.ChuNhoDam, Rectangle.Round(rB),
                    fgSt, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class HopThoaiHoSoCuuHo115 : Form
        {
            public HopThoaiHoSoCuuHo115(BaoDong115Item bd, Action<string> onCopy)
            {
                Text = $"Hồ sơ cứu hộ 115 — {bd.HoTen}";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                BackColor = AppTheme.Nen;
                AutoScaleMode = AutoScaleMode.Dpi;
                ClientSize = new Size(this.Px(580), this.Px(470));

                var hdr = new Panel { Dock = DockStyle.Top, Height = this.Px(74), BackColor = AppTheme.Loi };
                hdr.Paint += (_, e) =>
                {
                    TextRenderer.DrawText(e.Graphics, $"HỒ SƠ CỨU HỘ KHẨN CẤP · {bd.HoTen} (@{bd.TenDangNhap})", AppTheme.ChuTieuDeThe,
                        new Rectangle(this.Px(18), this.Px(12), hdr.Width - this.Px(36), this.Px(26)), Color.White,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(e.Graphics, $"Triệu chứng báo động: {bd.TrieuChung} (Mức {bd.Muc}) · Lúc {bd.ThoiGian:HH:mm dd/MM/yyyy}",
                        AppTheme.ChuNho,
                        new Rectangle(this.Px(18), this.Px(40), hdr.Width - this.Px(36), this.Px(20)),
                        Color.FromArgb(254, 226, 226),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                };

                static string Val(string? s) => string.IsNullOrWhiteSpace(s) ? "Chưa có dữ liệu" : s.Trim();
                int pad = this.Px(18);
                int wCard = ClientSize.Width - pad * 2;
                int y = hdr.Bottom + this.Px(14);

                var cardLienHe = new TheBoGocPanel { BackColor = AppTheme.NenTrang, BanKinh = 10, Bounds = new Rectangle(pad, y, wCard, this.Px(172)) };
                int yRow = this.Px(14);
                void ThemDongLienHe(string nhan, string giaTri)
                {
                    var lbl = new Label
                    {
                        AutoSize = false, UseMnemonic = false,
                        Text = $"{nhan}: {giaTri}",
                        Font = AppTheme.ChuDam, ForeColor = AppTheme.TieuDeMau, BackColor = AppTheme.NenTrang,
                        Bounds = new Rectangle(this.Px(14), yRow, wCard - this.Px(140), this.Px(42)),
                        TextAlign = ContentAlignment.MiddleLeft
                    };
                    var btnCp = new FlatButton
                    {
                        Text = "Sao chép", Kieu = KieuNut.Vien, BanKinhBo = 6, Font = AppTheme.ChuNhoDam,
                        Bounds = new Rectangle(wCard - this.Px(116), yRow + this.Px(5), this.Px(102), this.Px(32)),
                        Visible = giaTri != "Chưa có dữ liệu"
                    };
                    btnCp.Click += (_, _) => onCopy(giaTri);
                    cardLienHe.Controls.AddRange(new Control[] { lbl, btnCp });
                    yRow += this.Px(50);
                }
                ThemDongLienHe("SĐT người thân", Val(bd.SoDienThoaiNguoiThan));
                ThemDongLienHe("Liên hệ khẩn cấp", Val(bd.LienHeKhanCap));
                ThemDongLienHe("Địa chỉ hiện tại", Val(bd.DiaChiHienTai));
                y = cardLienHe.Bottom + this.Px(12);

                var cardYTe = new TheBoGocPanel { BackColor = AppTheme.NenTrang, BanKinh = 10, Bounds = new Rectangle(pad, y, wCard, this.Px(134)) };
                cardYTe.Paint += (_, e) =>
                {
                    TextRenderer.DrawText(e.Graphics, "4 Mục Thông Tin Y Tế Khẩn Cấp (Thẻ QR)", AppTheme.ChuDam,
                        new Rectangle(this.Px(14), this.Px(10), wCard - this.Px(28), this.Px(24)), AppTheme.Chinh,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    string[] lines =
                    {
                        $"1. Nhóm máu: {Val(bd.NhomMau)}",
                        $"2. Tiền sử dị ứng: {Val(bd.DiUng)}",
                        $"3. Bệnh nền: {Val(bd.BenhNen)}",
                        $"4. Thuốc đang dùng: {Val(bd.ThuocDangDung)}"
                    };
                    int yT = this.Px(38);
                    foreach (string ln in lines)
                    {
                        TextRenderer.DrawText(e.Graphics, ln, AppTheme.ChuThuong,
                            new Rectangle(this.Px(14), yT, wCard - this.Px(28), this.Px(22)), AppTheme.Chu,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                        yT += this.Px(22);
                    }
                };

                var btnDong = new FlatButton
                {
                    Text = "Đóng", Kieu = KieuNut.Chinh, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(ClientSize.Width - pad - this.Px(110), cardYTe.Bottom + this.Px(14), this.Px(110), this.Px(38))
                };
                btnDong.Click += (_, _) => Close();
                Controls.AddRange(new Control[] { hdr, cardLienHe, cardYTe, btnDong });
                CancelButton = btnDong;
            }
        }

        private sealed class HopThoaiPhanHoiAdmin : Form
        {
            private readonly ONhapBoGoc _txt = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
            public string NoiDungPhanHoi => _txt.Text.Trim();

            public HopThoaiPhanHoiAdmin(string tieuDe, string nguCanh, string[] mauNhanh, string? phanHoiCu)
            {
                bool laChinhSua = !string.IsNullOrWhiteSpace(phanHoiCu);
                Text = laChinhSua ? "Chỉnh sửa phản hồi tới người dùng" : "Phản hồi tới người dùng";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                BackColor = AppTheme.NenTrang;
                AutoScaleMode = AutoScaleMode.Dpi;
                int wClient = this.Px(680);
                int pad = this.Px(22);
                int wIn = wClient - pad * 2;
                int y = this.Px(16);

                var lblHead = new Label
                {
                    AutoSize = false, UseMnemonic = false, Text = tieuDe,
                    Font = AppTheme.ChuMucLon, ForeColor = AppTheme.TieuDeMau, BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, y, wIn, this.Px(28))
                };
                y = lblHead.Bottom + this.Px(8);

                var pnlCtx = new Panel
                {
                    AutoScroll = true,
                    BackColor = Color.FromArgb(239, 246, 255)
                };
                pnlCtx.Paint += (_, e) =>
                {
                    using var bBar = new SolidBrush(AppTheme.Chinh);
                    e.Graphics.FillRectangle(bBar, 0, 0, this.Px(4), pnlCtx.Height);
                    using var pen = new Pen(Color.FromArgb(191, 219, 254), 1f);
                    e.Graphics.DrawRectangle(pen, 0, 0, pnlCtx.Width - 1, pnlCtx.Height - 1);
                };
                int wCtxText = wIn - this.Px(28);
                int hCtxDo = ChuThoang.DoCao(nguCanh, AppTheme.ChuDam, Math.Max(140, wCtxText), this.Px(4), 0);
                var lblCtxNoiDung = new DoanChuThoang
                {
                    Text = nguCanh,
                    Font = AppTheme.ChuDam,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = Color.FromArgb(239, 246, 255),
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(14), this.Px(10), wCtxText, Math.Max(this.Px(24), hCtxDo + this.Px(4)))
                };
                pnlCtx.Controls.Add(lblCtxNoiDung);
                int hBoxCtx = Math.Clamp(lblCtxNoiDung.Bottom + this.Px(12), this.Px(54), this.Px(126));
                pnlCtx.Bounds = new Rectangle(pad, y, wIn, hBoxCtx);
                y = pnlCtx.Bottom + this.Px(10);

                var flp = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoScroll = false,
                    BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, y, wIn, this.Px(mauNhanh.Length * 38))
                };
                for (int i = 0; i < mauNhanh.Length; i++)
                {
                    string txtMau = mauNhanh[i];
                    var btnMau = new FlatButton
                    {
                        Text = $"Mẫu {i + 1}: {txtMau}",
                        Kieu = KieuNut.Vien, BanKinhBo = 6, Font = AppTheme.ChuNho,
                        Size = new Size(wIn - this.Px(2), this.Px(32)),
                        Margin = new Padding(0, 0, 0, this.Px(6))
                    };
                    btnMau.Click += (_, _) => _txt.Text = txtMau;
                    flp.Controls.Add(btnMau);
                }
                y = flp.Bottom + this.Px(10);

                _txt.PlaceholderText = "Nhập nội dung phản hồi / hướng dẫn hỗ trợ cho người dùng...";
                _txt.Text = phanHoiCu ?? string.Empty;
                _txt.Bounds = new Rectangle(pad, y, wIn, this.Px(116));
                y = _txt.Bottom + this.Px(14);

                int wGui = this.Px(laChinhSua ? 186 : 156);
                var btnGui = new FlatButton
                {
                    Text = laChinhSua ? "Cập nhật phản hồi" : "Gửi phản hồi",
                    Kieu = KieuNut.Chinh, BanKinhBo = 8, LucideIcon = LucideIconKind.Send, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(pad + wIn - wGui, y, wGui, this.Px(38))
                };
                btnGui.Click += (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(_txt.Text))
                    {
                        HopThoaiThongBao.HienCanhBao(this, "Chưa nhập phản hồi", "Vui lòng chọn mẫu nhanh hoặc nhập nội dung phản hồi.");
                        return;
                    }
                    DialogResult = DialogResult.OK;
                    Close();
                };

                var btnHuy = new FlatButton
                {
                    Text = "Hủy", Kieu = KieuNut.Vien, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(btnGui.Left - this.Px(10) - this.Px(90), y, this.Px(90), this.Px(38))
                };
                btnHuy.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                ClientSize = new Size(wClient, btnGui.Bottom + this.Px(18));
                Controls.AddRange(new Control[] { lblHead, pnlCtx, flp, _txt, btnHuy, btnGui });
                AcceptButton = btnGui;
                CancelButton = btnHuy;
            }
        }

        // Hop thoai xem chi tiet phan hoi & hien thi anh/PDF dinh kem thuc te
        private sealed class HopThoaiChiTietBaoLoi : Form
        {
            private readonly BaoLoiHoTroItem _item;
            private readonly SupportAdminClientService _supportService;
            private readonly Panel _pnlAnh = new();
            private readonly Label _lblTepTrangThai = new();
            private readonly PictureBox _picAnh = new();
            private readonly FlatButton _btnMoPdf = new();
            private Image? _anhGoc;
            private byte[]? _tepBytes;
            private string _tenTepTaiVe = string.Empty;

            public HopThoaiChiTietBaoLoi(BaoLoiHoTroItem item, SupportAdminClientService supportService)
            {
                _item = item;
                _supportService = supportService;
                bool coPhanHoi = !string.IsNullOrWhiteSpace(item.PhanHoiAdmin);

                Text = $"{item.PhanLoai} — @{item.NguoiGui}";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                MaximizeBox = false;
                MinimizeBox = false;
                BackColor = AppTheme.NenTrang;
                AutoScaleMode = AutoScaleMode.Dpi;

                int wClient = this.Px(640);
                int pad = this.Px(22);
                int wIn = wClient - pad * 2;
                int y = this.Px(16);

                var lblHead = new Label
                {
                    AutoSize = false, UseMnemonic = false,
                    Text = $"{item.PhanLoai} · từ @{item.NguoiGui} · lúc {item.ThoiGian:dd/MM/yyyy HH:mm}",
                    Font = AppTheme.ChuMucLon, ForeColor = AppTheme.TieuDeMau, BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, y, wIn, this.Px(28))
                };
                y = lblHead.Bottom + this.Px(8);

                var pnlQuote = new Panel
                {
                    AutoScroll = true,
                    BackColor = Color.FromArgb(239, 246, 255)
                };
                pnlQuote.Paint += (_, e) =>
                {
                    using var bBar = new SolidBrush(AppTheme.Chinh);
                    e.Graphics.FillRectangle(bBar, 0, 0, this.Px(4), pnlQuote.Height);
                    using var pen = new Pen(Color.FromArgb(191, 219, 254), 1f);
                    e.Graphics.DrawRectangle(pen, 0, 0, pnlQuote.Width - 1, pnlQuote.Height - 1);
                };
                int wQ = wIn - this.Px(28);
                int hQ = ChuThoang.DoCao(item.MoTa, AppTheme.ChuDam, Math.Max(140, wQ), this.Px(4), 0);
                var lblMoTa = new DoanChuThoang
                {
                    Text = item.MoTa,
                    Font = AppTheme.ChuDam,
                    ForeColor = AppTheme.TieuDeMau,
                    BackColor = Color.FromArgb(239, 246, 255),
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(14), this.Px(10), wQ, Math.Max(this.Px(24), hQ + this.Px(6)))
                };
                pnlQuote.Controls.Add(lblMoTa);
                pnlQuote.Bounds = new Rectangle(pad, y, wIn, Math.Clamp(lblMoTa.Bottom + this.Px(12), this.Px(58), this.Px(128)));
                y = pnlQuote.Bottom + this.Px(10);

                var lblTepHead = new Label
                {
                    AutoSize = false, UseMnemonic = false,
                    Text = $"Tệp đính kèm: {item.TenTep} ({item.KichThuocText})",
                    Font = AppTheme.ChuNhoDam, ForeColor = AppTheme.TieuDeMau, BackColor = AppTheme.NenTrang,
                    Bounds = new Rectangle(pad, y, wIn, this.Px(22))
                };
                y = lblTepHead.Bottom + this.Px(6);

                bool coTep = !string.IsNullOrWhiteSpace(item.TenTep)
                             && !item.TenTep.Contains("Không đính kèm", StringComparison.OrdinalIgnoreCase);

                _pnlAnh.BackColor = AppTheme.Nen;
                _pnlAnh.Bounds = new Rectangle(pad, y, wIn, coTep ? this.Px(220) : this.Px(46));
                _pnlAnh.Paint += (_, e) =>
                {
                    using var pen = new Pen(AppTheme.Vien, 1f);
                    e.Graphics.DrawRectangle(pen, 0, 0, _pnlAnh.Width - 1, _pnlAnh.Height - 1);
                };

                _lblTepTrangThai.AutoSize = false;
                _lblTepTrangThai.UseMnemonic = false;
                _lblTepTrangThai.BackColor = AppTheme.Nen;
                _lblTepTrangThai.ForeColor = AppTheme.ChuPhu;
                _lblTepTrangThai.Font = AppTheme.ChuNho;
                _lblTepTrangThai.TextAlign = ContentAlignment.MiddleCenter;
                _lblTepTrangThai.Text = coTep ? "Đang tải tệp đính kèm từ máy chủ..." : "Người dùng không đính kèm ảnh hoặc tài liệu.";
                _lblTepTrangThai.Bounds = new Rectangle(this.Px(10), this.Px(6), _pnlAnh.Width - this.Px(20), _pnlAnh.Height - this.Px(12));

                _picAnh.SizeMode = PictureBoxSizeMode.Zoom;
                _picAnh.BackColor = AppTheme.Nen;
                _picAnh.Visible = false;
                _picAnh.Cursor = Cursors.Hand;
                _picAnh.Bounds = new Rectangle(this.Px(6), this.Px(6), _pnlAnh.Width - this.Px(12), _pnlAnh.Height - this.Px(12));
                _picAnh.Click += (_, _) => MoPhongToAnh();

                _btnMoPdf.Text = "Mở tệp PDF";
                _btnMoPdf.Kieu = KieuNut.Chinh;
                _btnMoPdf.BanKinhBo = 8;
                _btnMoPdf.Font = AppTheme.ChuNhoDam;
                _btnMoPdf.Visible = false;
                _btnMoPdf.Bounds = new Rectangle((_pnlAnh.Width - this.Px(150)) / 2, _pnlAnh.Height - this.Px(48), this.Px(150), this.Px(34));
                _btnMoPdf.Click += (_, _) => MoTepPdf();

                _pnlAnh.Controls.AddRange(new Control[] { _picAnh, _btnMoPdf, _lblTepTrangThai });
                y = _pnlAnh.Bottom + this.Px(10);

                string repText = coPhanHoi
                    ? $"Phản hồi của quản trị viên ({item.ThoiGianPhanHoi:HH:mm dd/MM}):\n{item.PhanHoiAdmin}"
                    : "Chưa có phản hồi từ quản trị viên.";
                var pnlRep = new Panel
                {
                    AutoScroll = true,
                    BackColor = coPhanHoi ? Color.FromArgb(240, 253, 250) : AppTheme.Nen
                };
                pnlRep.Paint += (_, e) =>
                {
                    using var pen = new Pen(coPhanHoi ? Color.FromArgb(94, 234, 212) : AppTheme.Vien, 1f);
                    e.Graphics.DrawRectangle(pen, 0, 0, pnlRep.Width - 1, pnlRep.Height - 1);
                };
                int hRep = ChuThoang.DoCao(repText, AppTheme.ChuNhoDam, Math.Max(140, wQ), this.Px(4), 0);
                var lblRep = new DoanChuThoang
                {
                    Text = repText,
                    Font = coPhanHoi ? AppTheme.ChuNhoDam : AppTheme.ChuNho,
                    ForeColor = coPhanHoi ? AppTheme.PhuDam : AppTheme.ChuPhu,
                    BackColor = pnlRep.BackColor,
                    GianDongPx = this.Px(4),
                    Bounds = new Rectangle(this.Px(12), this.Px(8), wQ, Math.Max(this.Px(22), hRep + this.Px(4)))
                };
                pnlRep.Controls.Add(lblRep);
                pnlRep.Bounds = new Rectangle(pad, y, wIn, Math.Clamp(lblRep.Bottom + this.Px(10), this.Px(48), this.Px(96)));
                y = pnlRep.Bottom + this.Px(12);

                int wSuaRep = this.Px(coPhanHoi ? 180 : 126);
                var btnPhanHoi = new FlatButton
                {
                    Text = coPhanHoi ? "Chỉnh sửa phản hồi" : "Phản hồi",
                    Kieu = KieuNut.Chinh, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    LucideIcon = LucideIconKind.MessageSquare,
                    Bounds = new Rectangle(pad + wIn - wSuaRep - this.Px(98), y, wSuaRep, this.Px(36))
                };
                btnPhanHoi.Click += (_, _) => { DialogResult = DialogResult.Yes; Close(); };

                var btnDong = new FlatButton
                {
                    Text = "Đóng", Kieu = KieuNut.Vien, BanKinhBo = 8, Font = AppTheme.ChuNut,
                    Bounds = new Rectangle(pad + wIn - this.Px(88), y, this.Px(88), this.Px(36))
                };
                btnDong.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

                ClientSize = new Size(wClient, btnDong.Bottom + this.Px(16));
                Controls.AddRange(new Control[] { lblHead, pnlQuote, lblTepHead, _pnlAnh, pnlRep, btnPhanHoi, btnDong });
                CancelButton = btnDong;

                if (coTep)
                    Shown += async (_, _) => await TaiTepAsync();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _picAnh.Image = null;
                    _anhGoc?.Dispose();
                    _anhGoc = null;
                }
                base.Dispose(disposing);
            }

            private async Task TaiTepAsync()
            {
                var (ok, tenFile, bytes, msg) = await _supportService.TaiTepDinhKemBaoLoiAsync(
                    _item.Id, _item.DuongDanTep);
                if (IsDisposed) return;

                if (!ok || bytes == null || bytes.Length == 0)
                {
                    _lblTepTrangThai.Text = string.IsNullOrWhiteSpace(msg)
                        ? "Không thể tải tệp đính kèm."
                        : msg;
                    return;
                }

                _tepBytes = bytes;
                _tenTepTaiVe = string.IsNullOrWhiteSpace(tenFile) ? _item.TenTep : tenFile;

                bool laPdf = _tenTepTaiVe.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                             || (bytes.Length >= 4 && bytes[0] == '%' && bytes[1] == 'P' && bytes[2] == 'D' && bytes[3] == 'F');
                if (laPdf)
                {
                    _lblTepTrangThai.Height = _pnlAnh.Height - this.Px(60);
                    _lblTepTrangThai.Text = $"Tài liệu PDF đính kèm: {_tenTepTaiVe} ({bytes.Length / 1024.0:F1} KB)";
                    _btnMoPdf.Visible = true;
                    return;
                }

                try
                {
                    using var ms = new System.IO.MemoryStream(bytes);
                    using var tmp = Image.FromStream(ms);
                    _anhGoc = new Bitmap(tmp);
                    _picAnh.Image = _anhGoc;
                    _picAnh.Visible = true;
                    _lblTepTrangThai.Visible = false;
                }
                catch
                {
                    _lblTepTrangThai.Text = $"Đã nhận tệp \"{_tenTepTaiVe}\" ({bytes.Length / 1024.0:F1} KB) nhưng không thể xem trực tiếp định dạng này.";
                }
            }

            private void MoPhongToAnh()
            {
                if (_anhGoc == null) return;
                using var fZoom = new Form
                {
                    Text = $"Ảnh đính kèm — {_tenTepTaiVe}",
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(15, 23, 42),
                    WindowState = FormWindowState.Normal,
                    ClientSize = new Size(this.Px(920), this.Px(680))
                };
                var pb = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(15, 23, 42),
                    Image = _anhGoc,
                    Cursor = Cursors.Hand
                };
                pb.Click += (_, _) => fZoom.Close();
                fZoom.Controls.Add(pb);
                fZoom.KeyPreview = true;
                fZoom.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) fZoom.Close(); };
                fZoom.ShowDialog(this);
            }

            private void MoTepPdf()
            {
                if (_tepBytes == null || _tepBytes.Length == 0) return;
                try
                {
                    string safeName = string.IsNullOrWhiteSpace(_tenTepTaiVe) ? $"baoloi_{_item.Id}.pdf" : System.IO.Path.GetFileName(_tenTepTaiVe);
                    if (!safeName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) safeName += ".pdf";
                    string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"HealthPdf_{_item.Id}_{safeName}");
                    System.IO.File.WriteAllBytes(tempPath, _tepBytes);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tempPath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    HopThoaiThongBao.HienCanhBao(this, "Không mở được PDF", ex.Message);
                }
            }
        }
    }
}
