using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using HealthClient.Services;

namespace HealthClient.UIToiGian
{
    // Man hinh mo dau Ban 9:
    //  - Tab Gioi thieu: co dong chu gon gang, nen xanh nhat (#F8FAFC) de cac the trang vien ro + thanh nhan Navy/Teal noi bat can bang,
    //    bo sung icon truc quan dong nhat (khong mau me), BO khoi luu y canh bao trung lap o tren chan trang, sua khuyet chu "quy" o chan trang.
    internal sealed class TrangKhoiDau : UserControl, ITrang
    {
        private readonly FrmVo _shell;
        private readonly bool _daDangNhap;
        private readonly string _hoTen;
        private readonly string _tenDangNhap;

        private readonly Panel _dau = new();
        private readonly Logo _logoDau = new();
        private readonly Label _tenDau = new();
        private readonly TabSwitch _nav;
        private readonly FlatButton _nutDangKy = new();
        private readonly FlatButton _nutDangNhap = new();
        private NutChuongHeader? _nutThongBao;
        private NutTaiKhoanHeader? _nutTaiKhoan;
        private BangThongBaoTruot? _bangThongBao;
        private BangTaiKhoanTruot? _bangTaiKhoan;
        private TrangChuSauDangNhapView? _trangChuSauDangNhap;
        private ThanhThongBaoHeThong? _bannerHeThongOffline;

        private readonly PanelMuot _than = new();
        private readonly HeroPanel _tabTrangChu = new();
        private readonly PanelMuot _tabGioiThieu = new();
        private readonly PanelMuot _tabHoTro = new();

        private readonly HeroPanel _khungTrangChu = new();
        private readonly HeroPanel _traiTrangChu = new();
        private readonly HeroPanel _minhHoa = new();
        private SloganBar? _sloganBar;
        private readonly FlatButton _nutBatDau = new();
        private readonly Panel[] _tronMuc = new Panel[3];
        private readonly float[] _hoverMucT = new float[3];
        private readonly float[] _hoverMucTu = new float[3];
        private readonly int[] _hoverMucDich = new int[3];
        private readonly Stopwatch _swHoverMuc = new();
        private readonly System.Windows.Forms.Timer _nhipHoverMuc = new() { Interval = 16 };

        private PanelMuot? _khungHoTro;
        private FormField? _oTimFaq;
        private FaqAccordion? _faq;
        private Panel? _hopHoTro;
        private readonly List<(FlatButton Nut, string Nhom)> _nutNhomFaq = new();
        private string _nhomFaqDangChon = string.Empty;
        private int _tabHienTai = -1;
        private bool _dangBoTri;

        public IButtonControl? NutMacDinh => _nav.ChiSo != 0 ? null
            : (_daDangNhap ? _trangChuSauDangNhap?.NutMacDinh : _nutBatDau);
        public FormField? OBatDau => null;

        public TrangKhoiDau(
            FrmVo shell,
            int tabMacDau = 0,
            bool daDangNhap = false,
            string? hoTen = null,
            string? tenDangNhap = null)
        {
            _shell = shell;
            _daDangNhap = daDangNhap;
            _hoTen = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim();
            _tenDangNhap = string.IsNullOrWhiteSpace(tenDangNhap) ? _hoTen : tenDangNhap.Trim();
            _nav = !_daDangNhap
                ? new TabSwitch("Trang chủ", "Giới thiệu", "Hỗ trợ")
                : (_shell.LaSystemAdmin || _shell.LaContentAdmin
                    ? new TabSwitch("Trang chủ", "Góc sức khỏe", "Giới thiệu")
                    : new TabSwitch("Trang chủ", "Góc sức khỏe", "Giới thiệu", "Hỗ trợ"));
            Dock = DockStyle.Fill;
            BackColor = AppTheme.Nen;

            TaoThanhDau(tabMacDau);

            _than.Dock = DockStyle.Fill;
            _than.BackColor = AppTheme.Nen;
            _than.AutoScroll = true;

            if (_daDangNhap)
                TaoTabTrangChuSauDangNhap();
            else
                TaoTabTrangChu();

            TaoTabGioiThieu();
            TaoTabHoTro();

            _than.Controls.Add(_tabTrangChu);
            _than.Controls.Add(_tabGioiThieu);
            _than.Controls.Add(_tabHoTro);
            _than.Resize += (_, _) => CanGiuaNoiDung();

            Controls.Add(_than);
            Controls.Add(_dau);

            if (_daDangNhap)
            {
                TaoBangTruotSauDangNhap();
                GanDongMenuTuDong(_than);
                GanDongMenuTuDong(_dau);
                Resize += (_, _) => DongMenuNgay();
            }

            _nhipHoverMuc.Tick += (_, _) =>
            {
                if (!Visible)
                {
                    _nhipHoverMuc.Stop();
                    return;
                }
                float t = Math.Clamp(_swHoverMuc.ElapsedMilliseconds / 120f, 0f, 1f);
                float k = AppTheme.EaseOutCubic(t);
                for (int i = 0; i < 3; i++)
                {
                    _hoverMucT[i] = _hoverMucTu[i] + (_hoverMucDich[i] - _hoverMucTu[i]) * k;
                    _tronMuc[i]?.Invalidate();
                }
                if (t >= 1f)
                {
                    for (int i = 0; i < 3; i++) _hoverMucT[i] = _hoverMucDich[i];
                    _nhipHoverMuc.Stop();
                }
            };

            ChonTab(tabMacDau);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _nhipHoverMuc.Stop();
                _nhipHoverMuc.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) _nhipHoverMuc.Stop();
        }

        private void TaoThanhDau(int tabMacDau)
        {
            _dau.Dock = DockStyle.Top;
            _dau.Height = this.Px(68);
            _dau.BackColor = AppTheme.NenTrang;
            _dau.Paint += (_, e) =>
            {
                using var but = new Pen(AppTheme.Vien);
                e.Graphics.DrawLine(but, 0, _dau.Height - 1, _dau.Width, _dau.Height - 1);
            };

            _logoDau.SetBounds(this.Px(28), this.Px(18), this.Px(32), this.Px(32));
            _logoDau.Click += (_, _) => ChonTab(0);

            _tenDau.AutoSize = false;
            _tenDau.UseMnemonic = false;
            _tenDau.Text = "Hệ thống tra cứu sức khỏe";
            _tenDau.Font = AppTheme.ChuMuc;
            _tenDau.ForeColor = AppTheme.TieuDeMau;
            _tenDau.TextAlign = ContentAlignment.MiddleLeft;
            _tenDau.Cursor = Cursors.Hand;
            _tenDau.Bounds = new Rectangle(this.Px(68), 0, this.Px(228), this.Px(66));
            _tenDau.Click += (_, _) => ChonTab(0);

            _nav.CanGiuaTheoChu = true;
            _nav.VeDuongKeDay = false;
            _nav.DatChiSoKhongTruot(NavIndexTuTab(tabMacDau));
            _nav.Height = this.Px(67);
            _nav.DuocChon += XuLyChonNav;

            _nutDangKy.Text = "Đăng ký";
            _nutDangKy.Kieu = KieuNut.Vien;
            _nutDangKy.BanKinhBo = 6;
            _nutDangKy.Font = AppTheme.ChuNut;
            _nutDangKy.Size = new Size(this.Px(104), this.Px(40));
            _nutDangKy.Click += (_, _) => _shell.HienDangKy();

            _nutDangNhap.Text = "Đăng nhập";
            _nutDangNhap.Kieu = KieuNut.Chinh;
            _nutDangNhap.BanKinhBo = 6;
            _nutDangNhap.Font = AppTheme.ChuNut;
            _nutDangNhap.Size = new Size(this.Px(118), this.Px(40));
            _nutDangNhap.Click += (_, _) => _shell.HienDangNhap();

            if (_daDangNhap)
            {
                _nutDangKy.Visible = false;
                _nutDangNhap.Visible = false;

                _nutThongBao = new NutChuongHeader { SoChuaDoc = 2 };
                _nutThongBao.Click += (_, _) => ChuyenTrangThaiThongBao();

                _nutTaiKhoan = new NutTaiKhoanHeader(_hoTen);
                _nutTaiKhoan.Click += (_, _) => ChuyenTrangThaiTaiKhoan();

                _dau.Controls.AddRange(new Control[] { _logoDau, _tenDau, _nav, _nutThongBao, _nutTaiKhoan });
            }
            else
            {
                _dau.Controls.AddRange(new Control[] { _logoDau, _tenDau, _nav, _nutDangKy, _nutDangNhap });
            }

            _dau.Resize += (_, _) => BoTriThanhDau();
            BoTriThanhDau();
        }

        private void BoTriThanhDau()
        {
            int pad = this.Px(28);
            int gioiHanPhai;

            if (_daDangNhap && _nutThongBao != null && _nutTaiKhoan != null)
            {
                int wTaiKhoanLyTuong = _nutTaiKhoan.DoRongLyTuong();
                int wTaiKhoanMax = Math.Max(this.Px(180), _dau.Width - _tenDau.Right - this.Px(290));
                int wTaiKhoan = Math.Min(wTaiKhoanLyTuong, wTaiKhoanMax);
                int hBtn = this.Px(38);
                int yBtn = (_dau.Height - hBtn) / 2;

                _nutTaiKhoan.Bounds = new Rectangle(_dau.Width - pad - wTaiKhoan, yBtn, wTaiKhoan, hBtn);
                _nutThongBao.Bounds = new Rectangle(_nutTaiKhoan.Left - this.Px(10) - hBtn, yBtn, hBtn, hBtn);
                gioiHanPhai = _nutThongBao.Left - this.Px(8);
            }
            else
            {
                int yNut = (_dau.Height - _nutDangNhap.Height) / 2;
                _nutDangNhap.Location = new Point(_dau.Width - pad - _nutDangNhap.Width, yNut);
                _nutDangKy.Location = new Point(_nutDangNhap.Left - this.Px(10) - _nutDangKy.Width, yNut);
                gioiHanPhai = _nutDangKy.Left - this.Px(8);
            }

            int gioiHanTrai = _tenDau.Right + this.Px(8);
            int wConLai = Math.Max(this.Px(220), gioiHanPhai - gioiHanTrai);
            int wNav = _daDangNhap ? Math.Min(this.Px(520), wConLai) : Math.Min(this.Px(410), wConLai);
            int xLyTuong = (_dau.Width - wNav) / 2;
            int xNav = Math.Clamp(xLyTuong, gioiHanTrai, Math.Max(gioiHanTrai, gioiHanPhai - wNav));
            _nav.SetBounds(xNav, 0, wNav, _dau.Height - 1);
        }

        private void TaoTabTrangChuSauDangNhap()
        {
            _tabTrangChu.Dock = DockStyle.Fill;
            _tabTrangChu.BackColor = AppTheme.Nen;
            _trangChuSauDangNhap = new TrangChuSauDangNhapView(
                _hoTen,
                _shell.KhoThongBaoHeThong,
                _shell.VaiTroHienTai,
                _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh,
                _shell.KhoThongBaoCaNhan,
                _shell.KhoNhacTaiKham,
                _tenDangNhap,
                _shell.KhoGocSucKhoe);
            _trangChuSauDangNhap.BannerHeThong.CheDoCaptureKhongHoatAnh = _shell.CheDoCapture;
            _trangChuSauDangNhap.YeuCauTinhNangKhoa += ten =>
            {
                DongMenuNgay();
                HopThoaiThongBao.HienKhoaTinhNang(FindForm(), ten);
            };
            _trangChuSauDangNhap.YeuCauMoTraCuu += (tuKhoa, nhom) =>
            {
                DongMenuNgay();
                _shell.MoTrangTraCuu(tuKhoa, nhom);
            };
            _trangChuSauDangNhap.YeuCauMoKhaoSat += () =>
            {
                DongMenuNgay();
                _shell.MoTrangKhaoSatNhanh();
            };
            _trangChuSauDangNhap.YeuCauMoManThongBao += id =>
            {
                DongMenuNgay();
                _shell.MoTrangThongBao(id);
            };
            _trangChuSauDangNhap.YeuCauMoKhanCap115 += () =>
            {
                DongMenuNgay();
                _shell.MoHopThoaiKhanCap115();
            };
            _trangChuSauDangNhap.YeuCauMoBacSi += () =>
            {
                DongMenuNgay();
                _shell.MoTrangBacSiTuVan();
            };
            _trangChuSauDangNhap.YeuCauMoGocSucKhoe += id =>
            {
                DongMenuNgay();
                _shell.MoTrangGocSucKhoe(id);
            };
            _trangChuSauDangNhap.YeuCauTaoBaiGocSucKhoe += () =>
            {
                DongMenuNgay();
                _shell.MoTrangGocSucKhoe(null, moSoanBai: true);
            };
            _trangChuSauDangNhap.YeuCauMoHoSoQr += () =>
            {
                DongMenuNgay();
                _shell.MoTrangHoSoSucKhoe();
            };
            _trangChuSauDangNhap.YeuCauDanhDauDaKham += rid =>
            {
                if (!_shell.CheDoCapture && HealthClient.Network.TcpClientHelper.Shared.DangNoi)
                    _ = _shell.SupportAdminService.DanhDauDaKhamServerAsync(rid, _shell.TenDangNhapHienTai ?? string.Empty);
            };
            _trangChuSauDangNhap.YeuCauMoLichSu += () =>
            {
                DongMenuNgay();
                if (_shell.CoQuyenQuanTri)
                    _shell.MoTrangCaiDat(0);
                else
                    _shell.MoTrangLichSu();
            };
            _trangChuSauDangNhap.YeuCauMoBaoLoi += () =>
            {
                DongMenuNgay();
                _shell.MoHopThoaiBaoLoi();
            };
            _trangChuSauDangNhap.YeuCauQuanTriNoiDung += () =>
            {
                DongMenuNgay();
                _shell.MoTrangQuanTriNoiDung();
            };
            _trangChuSauDangNhap.YeuCauThongBaoHeThong += () =>
            {
                DongMenuNgay();
                _shell.MoTrangSoanThongBao();
            };
            _trangChuSauDangNhap.YeuCauPhienToanHeThong += () =>
            {
                DongMenuNgay();
                _shell.MoTrangPhienToanHeThong();
            };
            _trangChuSauDangNhap.YeuCauTram115 += () =>
            {
                DongMenuNgay();
                _shell.MoTrangTramTruc115HoTro();
            };
            _trangChuSauDangNhap.YeuCauGiaoDien += () =>
            {
                DongMenuNgay();
                _shell.MoTrangCaiDat(2);
            };
            _trangChuSauDangNhap.YeuCauKhoaManHinh += () =>
            {
                DongMenuNgay();
                _shell.KhoaManHinhQuanTri();
            };
            _trangChuSauDangNhap.YeuCauTuKhoaPin += () =>
            {
                DongMenuNgay();
                _shell.MoTrangCaiDat(1);
            };
            _trangChuSauDangNhap.YeuCauBaoMat += () =>
            {
                DongMenuNgay();
                _shell.MoTrangCaiDat(3);
            };
            _trangChuSauDangNhap.YeuCauDoiTrangThaiBacSi += async ranh =>
            {
                if (!_shell.LaCheDoGiaoDienThuan && !SupportAdminClientService.BatLuongSocketGiaiDoan23)
                {
                    _trangChuSauDangNhap.DatTrangThaiRanhBacSi(_shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh);
                    HopThoaiThongBao.HienThongTin(FindForm(), "Chức năng đang hoàn thiện",
                        SupportAdminClientService.ThongBaoChoHoanThienServer("Cập nhật trạng thái trực tuyến của bác sĩ", "NV2 Hoàng Anh"),
                        LucideIconKind.Info, "Đã hiểu");
                    return;
                }
                var (ok, msg) = await _shell.SupportAdminService.CapNhatTrangThaiBacSiAsync(ranh, _shell.CheDoCapture);
                if (IsDisposed) return;
                if (!ok)
                {
                    _trangChuSauDangNhap.DatTrangThaiRanhBacSi(_shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh);
                    HopThoaiThongBao.HienCanhBao(FindForm(), "Chưa cập nhật được trạng thái", msg);
                    return;
                }
                _shell.KhoChatBacSi.TrangThaiBacSiCuaToiRanh = ranh;
            };
            _tabTrangChu.Controls.Add(_trangChuSauDangNhap);
        }

        private void TaoBangTruotSauDangNhap()
        {
            _bangThongBao = new BangThongBaoTruot(
                _shell.KhoThongBaoHeThong,
                hienNutXemTatCa: true,
                khoCaNhan: _shell.KhoThongBaoCaNhan,
                tenDangNhap: _tenDangNhap,
                chiHeThong: string.IsNullOrWhiteSpace(_tenDangNhap));
            _nutThongBao!.SoChuaDoc = _bangThongBao.SoChuaDoc;
            _bangThongBao.TrangThaiDocThayDoi += () =>
            {
                if (_nutThongBao != null && !IsDisposed)
                    _nutThongBao.SoChuaDoc = _bangThongBao.SoChuaDoc;
            };
            _bangThongBao.YeuCauXemTatCaTab += tab =>
            {
                DongMenuNgay();
                _shell.MoTrangThongBao(tabMacDinh: tab);
            };
            _bangThongBao.YeuCauThucHienHanhDongCaNhan += ma =>
            {
                DongMenuNgay();
                _shell.ThucHienHanhDongThongBao(ma);
            };
            _bangThongBao.YeuCauThuPhatTinAdmin += () =>
            {
                DongMenuNgay();
                _shell.PhatTinAdminThuNghiem();
            };

            _bangTaiKhoan = new BangTaiKhoanTruot(_hoTen, _tenDangNhap, laQuanTri: _shell.LaSystemAdmin || _shell.LaContentAdmin, laSystemAdmin: _shell.LaSystemAdmin);
            _bangTaiKhoan.YeuCauTinhNangKhoa += ten =>
            {
                DongMenuNgay();
                if (ten.Contains("Khóa màn hình", StringComparison.OrdinalIgnoreCase))
                    _shell.KhoaManHinhQuanTri();
                else if (ten.Contains("QR", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangHoSoSucKhoe(cuonToiQr: true);
                else if (ten.Contains("nhắc", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangHoSoSucKhoe(cuonToiNhacNho: true);
                else if (ten.Contains("Hồ sơ", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangHoSoSucKhoe();
                else if (ten.Contains("Thiết bị", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangCaiDat(0);
                else if (ten.Contains("Lịch sử", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangLichSu();
                else if (ten.Contains("Tự khóa", StringComparison.OrdinalIgnoreCase) || ten.Contains("Tự đăng xuất", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangCaiDat(1);
                else if (ten.Contains("Giao diện", StringComparison.OrdinalIgnoreCase) || ten.Contains("Âm thanh", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangCaiDat(2);
                else if (ten.Contains("Bảo mật", StringComparison.OrdinalIgnoreCase))
                    _shell.MoTrangCaiDat(3);
                else if (ten.Contains("Báo lỗi", StringComparison.OrdinalIgnoreCase) || ten.Contains("Góp ý", StringComparison.OrdinalIgnoreCase))
                    _shell.MoHopThoaiBaoLoi();
                else
                    _shell.MoTrangHoSoSucKhoe();
            };
            _bangTaiKhoan.DangXuatClick += () => _shell.DangXuat();

            Controls.Add(_bangThongBao);
            Controls.Add(_bangTaiKhoan);
        }

        private Point ViTriThongBao()
        {
            if (_nutThongBao == null || _bangThongBao == null) return Point.Empty;
            int x = Math.Clamp(_nutThongBao.Right - _bangThongBao.Width, this.Px(12), Math.Max(this.Px(12), Width - _bangThongBao.Width - this.Px(12)));
            return new Point(x, _dau.Bottom + this.Px(4));
        }

        private Point ViTriTaiKhoan()
        {
            if (_nutTaiKhoan == null || _bangTaiKhoan == null) return Point.Empty;
            int x = Math.Clamp(_nutTaiKhoan.Right - _bangTaiKhoan.Width, this.Px(12), Math.Max(this.Px(12), Width - _bangTaiKhoan.Width - this.Px(12)));
            return new Point(x, _dau.Bottom + this.Px(4));
        }

        private void ChuyenTrangThaiThongBao()
        {
            if (_bangThongBao == null) return;
            _bangTaiKhoan?.Dong(ngayLapTuc: true);
            if (_bangThongBao.DangMo) _bangThongBao.Dong();
            else _bangThongBao.Mo(ViTriThongBao());
        }

        private void ChuyenTrangThaiTaiKhoan()
        {
            if (_bangTaiKhoan == null) return;
            _bangThongBao?.Dong(ngayLapTuc: true);
            if (_bangTaiKhoan.DangMo) _bangTaiKhoan.Dong();
            else _bangTaiKhoan.Mo(ViTriTaiKhoan());
        }

        public void DongMenuNgay()
        {
            _bangThongBao?.Dong(ngayLapTuc: true);
            _bangTaiKhoan?.Dong(ngayLapTuc: true);
        }

        internal void MoThongBaoNgayChoCapture()
        {
            _bangTaiKhoan?.Dong(ngayLapTuc: true);
            _bangThongBao?.MoNgayChoCapture(ViTriThongBao());
        }

        internal void MoTaiKhoanNgayChoCapture()
        {
            _bangThongBao?.Dong(ngayLapTuc: true);
            _bangTaiKhoan?.MoNgayChoCapture(ViTriTaiKhoan());
        }

        private int NavIndexTuTab(int tabIdx)
        {
            if (!_daDangNhap) return tabIdx;
            return tabIdx <= 0 ? 0 : tabIdx + 1;
        }

        private void XuLyChonNav(int navIdx)
        {
            if (_daDangNhap && navIdx == 1)
            {
                DongMenuNgay();
                _nav.DatChiSoKhongTruot(NavIndexTuTab(Math.Max(0, _tabHienTai)));
                _shell.MoTrangGocSucKhoe();
                return;
            }

            int logicalTab = (_daDangNhap && navIdx > 1) ? navIdx - 1 : navIdx;
            ChonTab(logicalTab);
        }

        internal void ChonTabKhongHieuUng(int chiSo)
        {
            DongMenuNgay();
            int maxTab = (_daDangNhap && (_shell.LaSystemAdmin || _shell.LaContentAdmin)) ? 1 : 2;
            chiSo = Math.Clamp(chiSo, 0, maxTab);
            _nav.DatChiSoKhongTruot(NavIndexTuTab(chiSo));
            _tabHienTai = chiSo;
            _tabTrangChu.Visible = chiSo == 0;
            _tabGioiThieu.Visible = chiSo == 1;
            _tabHoTro.Visible = chiSo == 2;
            _than.BackColor = AppTheme.Nen;
            _than.AutoScroll = !(_daDangNhap && chiSo == 0);
            _than.AutoScrollMinSize = Size.Empty;
            _than.AutoScrollPosition = Point.Empty;
            CanGiuaNoiDung();
            Application.DoEvents();
        }

        internal void ChuyenLoaiThongBaoChoCapture(int chiSo)
        {
            _bannerHeThongOffline?.ChonLoaiChoCapture(chiSo);
            _trangChuSauDangNhap?.BannerHeThong.ChonLoaiChoCapture(chiSo);
        }

        internal IEnumerable<Control> OverlayHienThi()
        {
            if (_bangThongBao is { Visible: true }) yield return _bangThongBao;
            if (_bangTaiKhoan is { Visible: true }) yield return _bangTaiKhoan;
        }

        private void GanDongMenuTuDong(Control root)
        {
            if (root == _nutThongBao || root == _nutTaiKhoan || root == _bangThongBao || root == _bangTaiKhoan)
                return;

            root.MouseDown += (_, _) => DongMenuNgay();
            foreach (Control c in root.Controls)
                GanDongMenuTuDong(c);
        }

        private static void BatDoubleBuffer(Control c) =>
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(c, true);

        private void VeNenToanTrangChu(Graphics g, Control ctrl)
        {
            int wTong = Math.Max(1, _tabTrangChu.Width);
            int hTong = Math.Max(1, _tabTrangChu.Height);
            Point pt = _tabTrangChu.PointToClient(ctrl.PointToScreen(Point.Empty));

            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(-pt.X, -pt.Y);

            using (var bg = new LinearGradientBrush(
                       new Point(0, 0), new Point(wTong, hTong),
                       Color.FromArgb(249, 252, 255), Color.FromArgb(227, 238, 252)))
                g.FillRectangle(bg, 0, 0, wTong, hTong);

            using (var bWave1 = new SolidBrush(Color.FromArgb(54, 198, 222, 250)))
                g.FillEllipse(bWave1, wTong * 0.34f, -hTong * 0.12f, wTong * 0.88f, hTong * 1.25f);

            using (var bWave2 = new SolidBrush(Color.FromArgb(38, 180, 212, 248)))
                g.FillEllipse(bWave2, -wTong * 0.08f, hTong * 0.74f, wTong * 1.20f, hTong * 0.55f);

            var vungText = new Rectangle(_khungTrangChu.Left, _khungTrangChu.Top, _traiTrangChu.Width + this.Px(16), _khungTrangChu.Height);
            var vungBanner = (_bannerHeThongOffline != null && _bannerHeThongOffline.NenHienThi) ? _bannerHeThongOffline.Bounds : Rectangle.Empty;
            var vungHeroImg = new Rectangle(_khungTrangChu.Left + _minhHoa.Left, _khungTrangChu.Top + _minhHoa.Top, _minhHoa.Width, _minhHoa.Height);
            HoaTietYTeNen.VeNenTrangChuTruocDangNhap(g, wTong, hTong, _tabTrangChu.DpiScale(), vungText, vungBanner, vungHeroImg);

            g.Restore(st);
        }

        private void TaoTabTrangChu()
        {
            _tabTrangChu.Dock = DockStyle.Fill;
            _tabTrangChu.BackColor = AppTheme.NenGradTren;
            BatDoubleBuffer(_tabTrangChu);
            _tabTrangChu.Paint += (_, e) => VeNenToanTrangChu(e.Graphics, _tabTrangChu);

            _khungTrangChu.Size = new Size(this.Px(992), this.Px(484));
            _khungTrangChu.BackColor = AppTheme.NenGradTren;
            BatDoubleBuffer(_khungTrangChu);
            _khungTrangChu.Paint += (_, e) => VeNenToanTrangChu(e.Graphics, _khungTrangChu);

            _traiTrangChu.Bounds = new Rectangle(0, 0, this.Px(454), this.Px(484));
            _traiTrangChu.BackColor = AppTheme.NenGradTren;
            BatDoubleBuffer(_traiTrangChu);
            _traiTrangChu.Paint += (_, e) => VeNenToanTrangChu(e.Graphics, _traiTrangChu);

            var logoLon = new Logo { Bounds = new Rectangle(0, this.Px(10), this.Px(44), this.Px(44)) };

            var lblTieuDe = new TransparentGradientLabel
            {
                Font = AppTheme.TieuDeLon,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Hệ thống" + Environment.NewLine + "tra cứu sức khỏe",
                Bounds = new Rectangle(0, this.Px(62), this.Px(450), this.Px(96)),
                VeNenTheoCha = (g, c) => VeNenToanTrangChu(g, c)
            };

            _sloganBar = new SloganBar
            {
                Bounds = new Rectangle(0, this.Px(164), this.Px(454), this.Px(34)),
                VeNenTheoCha = (g, c) => VeNenToanTrangChu(g, c)
            };

            var lblMoTa = new TransparentGradientLabel
            {
                Font = AppTheme.ChuLon,
                ForeColor = AppTheme.ChuPhu,
                Text = "Tra cứu thông tin y tế nhanh chóng," + Environment.NewLine + "chính xác và đáng tin cậy.",
                Bounds = new Rectangle(0, this.Px(204), this.Px(446), this.Px(48)),
                VeNenTheoCha = (g, c) => VeNenToanTrangChu(g, c)
            };

            _nutBatDau.Text = "Bắt đầu tra cứu";
            _nutBatDau.Kieu = KieuNut.Chinh;
            _nutBatDau.BanKinhBo = 2;
            _nutBatDau.LucideIcon = LucideIconKind.Search;
            _nutBatDau.MuiTen = false;
            _nutBatDau.Font = AppTheme.ChuNut;
            _nutBatDau.Bounds = new Rectangle(0, this.Px(264), this.Px(216), this.Px(46));
            _nutBatDau.Click += (_, _) => YeuCauDangNhap();

            _traiTrangChu.Controls.AddRange(new Control[]
            {
                logoLon, lblTieuDe, _sloganBar, lblMoTa, _nutBatDau, TaoHangMuc(this.Px(332))
            });

            _minhHoa.Bounds = new Rectangle(this.Px(460), this.Px(4), this.Px(530), this.Px(476));
            _minhHoa.BackColor = AppTheme.NenGradTren;
            BatDoubleBuffer(_minhHoa);
            _minhHoa.Paint += (_, e) =>
            {
                VeNenToanTrangChu(e.Graphics, _minhHoa);
                Image? img = TaiNguyenAnh.Lay("hero_home.png");
                if (img != null)
                {
                    TaiNguyenAnh.VeAnhTrongSuot(e.Graphics, img, _minhHoa.ClientRectangle, 1f, fastResize: _shell.DangKeoKichThuoc);
                }
                else
                {
                    LucideIcons.Draw(e.Graphics, LucideIconKind.HeartPulse,
                        new RectangleF(this.Px(140), this.Px(100), this.Px(240), this.Px(240)), AppTheme.XanhPhu, 1.9f);
                }
            };

            _khungTrangChu.Controls.Add(_traiTrangChu);
            _khungTrangChu.Controls.Add(_minhHoa);

            _bannerHeThongOffline = new ThanhThongBaoHeThong(choPhepXemChiTiet: false, _shell.KhoThongBaoHeThong);
            _bannerHeThongOffline.CheDoCaptureKhongHoatAnh = _shell.CheDoCapture;
            _bannerHeThongOffline.VeNenCha = (g, _) => VeNenToanTrangChu(g, _bannerHeThongOffline);
            _bannerHeThongOffline.YeuCauDangNhapDeXemTin += id => _shell.HienDangNhapDeXemThongBao(id);
            _bannerHeThongOffline.TrangThaiHienThiThayDoi += CanGiuaNoiDung;

            _tabTrangChu.Controls.Add(_bannerHeThongOffline);
            _tabTrangChu.Controls.Add(_khungTrangChu);
            _bannerHeThongOffline.BringToFront();
        }

        private Panel TaoHangMuc(int y)
        {
            int wTong = this.Px(450);
            int wCot = wTong / 3;
            string nl = Environment.NewLine;
            (LucideIconKind Ic, string Ten)[] muc =
            {
                (LucideIconKind.BookOpen, "Thông tin" + nl + "sức khỏe"),
                (LucideIconKind.Pill, "Tra cứu" + nl + "thuốc"),
                (LucideIconKind.HeartPulse, "Bảo vệ" + nl + "sức khỏe")
            };

            var hang = new Panel { Bounds = new Rectangle(0, y, wTong, this.Px(142)), BackColor = AppTheme.NenGradDuoi };
            BatDoubleBuffer(hang);
            hang.Paint += (_, e) =>
            {
                VeNenToanTrangChu(e.Graphics, hang);
                using var but = new Pen(Color.FromArgb(140, AppTheme.Vien));
                for (int i = 1; i < 3; i++)
                    e.Graphics.DrawLine(but, i * wCot, this.Px(10), i * wCot, this.Px(124));
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var tron = new Panel
                {
                    Bounds = new Rectangle(i * wCot + (wCot - this.Px(66)) / 2, this.Px(4), this.Px(66), this.Px(66)),
                    BackColor = AppTheme.NenGradDuoi,
                    Cursor = Cursors.Default
                };
                BatDoubleBuffer(tron);
                tron.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    VeNenToanTrangChu(g, tron);

                    int d = this.Px(56);
                    var r = new RectangleF((tron.Width - d) / 2f, (tron.Height - d) / 2f, d, d);
                    float ht = _hoverMucT[idx];
                    Color vienMau = AppTheme.Tron(AppTheme.VienO, AppTheme.ChinhSang, ht);
                    float doDayVien = 1.4f + 0.8f * ht;

                    using (var b = new SolidBrush(AppTheme.NenTrang))
                        g.FillEllipse(b, r);
                    if (ht > 0.05f)
                    {
                        using var glow = new Pen(Color.FromArgb((int)(55 * ht), AppTheme.ChinhSang), 3.5f);
                        g.DrawEllipse(glow, r);
                    }
                    using (var p = new Pen(vienMau, doDayVien))
                        g.DrawEllipse(p, r);

                    int sz = this.Px(24);
                    LucideIcons.Draw(g, muc[idx].Ic,
                        new RectangleF(r.X + (d - sz) / 2f, r.Y + (d - sz) / 2f, sz, sz),
                        AppTheme.Tron(AppTheme.Chinh, AppTheme.ChinhSang, ht), 1.85f);
                };
                tron.MouseEnter += (_, _) => BatHoverMuc(idx, 1);
                tron.MouseLeave += (_, _) => BatHoverMuc(idx, 0);
                _tronMuc[idx] = tron;

                var lbl = new TransparentGradientLabel
                {
                    Font = AppTheme.ChuTheNho,
                    ForeColor = AppTheme.Chu,
                    Text = muc[i].Ten,
                    Centered = true,
                    Cursor = Cursors.Default,
                    Bounds = new Rectangle(i * wCot + this.Px(4), this.Px(74), wCot - this.Px(8), this.Px(54)),
                    VeNenTheoCha = (g, c) => VeNenToanTrangChu(g, c)
                };
                lbl.MouseEnter += (_, _) => BatHoverMuc(idx, 1);
                lbl.MouseLeave += (_, _) => BatHoverMuc(idx, 0);

                hang.Controls.Add(tron);
                hang.Controls.Add(lbl);
            }

            return hang;
        }

        private void BatHoverMuc(int idx, int dich)
        {
            _hoverMucDich[idx] = dich;
            if (!Visible || !IsHandleCreated || !SystemInformation.UIEffectsEnabled || AppTheme.GiamChuyenDong)
            {
                _hoverMucT[idx] = dich;
                _tronMuc[idx]?.Invalidate();
                return;
            }
            for (int i = 0; i < 3; i++) _hoverMucTu[i] = _hoverMucT[i];
            _swHoverMuc.Restart();
            _nhipHoverMuc.Start();
        }

        // Tab Gioi thieu Ban 9:
        //  - Nen xanh xam rat nhat (#F8FAFC) de cac the trang co vien ro + dai nhan Navy/Teal noi bat can bang (khong nhat nhoa, khong mau me)
        //  - Co dong noi dung suc tich, bo sung icon truc quan cho tung nhom
        //  - BO han khoi luu y canh bao trung lap (vi da co dong canh bao o day cua so)
        //  - Sua khuyet chu "quy" va khong de vien khung chan trang.
        private void TaoTabGioiThieu()
        {
            _tabGioiThieu.Dock = DockStyle.Fill;
            _tabGioiThieu.BackColor = AppTheme.Nen;

            int wKhung = this.Px(896);
            var khung = new PanelMuot
            {
                Name = "khungGioiThieu",
                Size = new Size(wKhung, this.Px(900)),
                BackColor = AppTheme.Nen
            };

            int y = this.Px(14);
            int gianDong = this.Px(7);
            int gianDoan = this.Px(11);

            // 1. Phan mo dau ro net, co chu lon de doc cho nguoi lon tuoi
            khung.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDocLoc,
                ForeColor = AppTheme.Chinh,
                Text = "GIỚI THIỆU ĐỀ TÀI",
                Bounds = new Rectangle(0, y, wKhung, this.Px(26))
            });
            y += this.Px(28);

            khung.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.TieuDeLon,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Hệ thống tra cứu triệu chứng và thông tin sức khỏe",
                Bounds = new Rectangle(0, y, wKhung, this.Px(48))
            });
            y += this.Px(54);

            const string chuMoDau = "Tập hợp thông tin triệu chứng, bệnh lý phổ biến và thuốc tham khảo trên một giao diện thống nhất — biên soạn từ các nguồn công khai uy tín (WHO, Bộ Y tế, MSD Manual).";
            var lblMoDau = new DoanChuThoang
            {
                Font = AppTheme.ChuDocMoDau,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.Nen,
                Text = chuMoDau,
                GianDongPx = gianDong,
                GianDoanPx = gianDoan
            };
            int hMoDau = lblMoDau.TinhChieuCao(wKhung);
            lblMoDau.Bounds = new Rectangle(0, y, wKhung, hMoDau);
            khung.Controls.Add(lblMoDau);
            y += hMoDau + this.Px(22);

            // 2. Nhom 2 the lon co icon + dai nhan Navy / Teal, chu lon 11.5pt + gian dong thoang
            int gap2 = this.Px(20);
            int wCol2 = (wKhung - gap2) / 2;
            int pad2 = this.Px(22);
            int wChu2 = wCol2 - pad2 * 2;

            (LucideIconKind Ic, Color Mau, Color NenIc, string TieuDe, string NoiDung)[] haiCot =
            {
                (LucideIconKind.BookOpen, AppTheme.Chinh, AppTheme.ChipXanh, "Bối cảnh & nguồn biên soạn",
                 "• Khắc phục tình trạng thông tin sức khỏe rải rác, thiếu nguồn đối chiếu.\n" +
                 "• Dữ liệu phân danh mục tập trung, ghi rõ nguồn WHO, Bộ Y tế, Cục Quản lý Dược, MSD Manual.\n" +
                 "• Ứng dụng học tập phi thương mại, hoàn toàn không quảng cáo."),

                (LucideIconKind.Search, AppTheme.Phu, AppTheme.ChipMint, "Phạm vi tra cứu & hỗ trợ",
                 "• Chọn nhiều triệu chứng kèm bộ lọc rõ ràng, hoặc tìm nhanh theo tên bệnh và thuốc.\n" +
                 "• Khảo sát sức khỏe nhanh tự chọn để nhận gợi ý tham khảo và chia sẻ trước với bác sĩ.\n" +
                 "• Lưu lịch sử tra cứu, hồ sơ sức khỏe cá nhân, quản lý thiết bị đăng nhập và khôi phục mật khẩu qua email.")
            };

            int maxNoiDung2 = 0;
            foreach (var c in haiCot)
                maxNoiDung2 = Math.Max(maxNoiDung2, ChuThoang.DoCao(c.NoiDung, AppTheme.ChuDoc, wChu2, gianDong, gianDoan));
            int hCol2 = this.Px(68) + maxNoiDung2 + this.Px(18);

            for (int i = 0; i < haiCot.Length; i++)
            {
                var c = haiCot[i];
                var box = TaoTheCoDai(new Rectangle(i * (wCol2 + gap2), y, wCol2, hCol2), c.Mau);
                int pad = pad2;
                int dIc = this.Px(38);
                box.Paint += (_, e) =>
                {
                    var rIc = new RectangleF(pad, this.Px(18), dIc, dIc);
                    using (var b = new SolidBrush(c.NenIc)) e.Graphics.FillEllipse(b, rIc);
                    using (var p = new Pen(Color.FromArgb(110, c.Mau), 1.2f)) e.Graphics.DrawEllipse(p, rIc);
                    int sz = this.Px(19);
                    LucideIcons.Draw(e.Graphics, c.Ic,
                        new RectangleF(rIc.X + (dIc - sz) / 2f, rIc.Y + (dIc - sz) / 2f, sz, sz), c.Mau, 1.9f);
                };
                box.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuDocMuc,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = c.TieuDe,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(pad + dIc + this.Px(12), this.Px(18), wCol2 - pad * 2 - dIc - this.Px(12), dIc)
                });
                box.Controls.Add(new DoanChuThoang
                {
                    Font = AppTheme.ChuDoc,
                    ForeColor = AppTheme.Chu,
                    BackColor = AppTheme.NenTrang,
                    Text = c.NoiDung,
                    GianDongPx = gianDong,
                    GianDoanPx = gianDoan,
                    Bounds = new Rectangle(pad, this.Px(68), wChu2, hCol2 - this.Px(76))
                });
                khung.Controls.Add(box);
            }
            y += hCol2 + this.Px(22);

            int ThemLuoiTheGioiThieu(
                string tieuDeMuc,
                int yBatDau,
                (LucideIconKind Ic, Color Mau, Color NenIc, string TieuDe, string MoTa)[] danhSachThe)
            {
                khung.Controls.Add(new Label
                {
                    AutoSize = false,
                    UseMnemonic = false,
                    Font = AppTheme.ChuDocMucLon,
                    ForeColor = AppTheme.TieuDeMau,
                    Text = tieuDeMuc,
                    Bounds = new Rectangle(0, yBatDau, wKhung, this.Px(34))
                });
                int yLuoi = yBatDau + this.Px(40);

                int padCard = this.Px(20);
                int dIcCard = this.Px(38);
                int wTextCard = wCol2 - padCard * 2 - dIcCard - this.Px(14);
                int maxTieuDeCard = this.Px(24);
                int maxMoTaCard = 0;
                foreach (var item in danhSachThe)
                {
                    int hTd = TextRenderer.MeasureText(item.TieuDe, AppTheme.ChuDocMuc,
                        new Size(wTextCard, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                    maxTieuDeCard = Math.Max(maxTieuDeCard, hTd + this.Px(2));
                    maxMoTaCard = Math.Max(maxMoTaCard, ChuThoang.DoCao(item.MoTa, AppTheme.ChuDoc, wTextCard, gianDong, gianDoan));
                }

                int yMoTa = this.Px(16) + maxTieuDeCard + this.Px(6);
                int hRowCard = Math.Max(this.Px(100), yMoTa + maxMoTaCard + this.Px(12));
                int rowGap = this.Px(14);

                for (int i = 0; i < danhSachThe.Length; i++)
                {
                    int col = i % 2;
                    int row = i / 2;
                    var item = danhSachThe[i];
                    int cx = col * (wCol2 + gap2);
                    int cy = yLuoi + row * (hRowCard + rowGap);

                    var card = TaoTheToiGian(new Rectangle(cx, cy, wCol2, hRowCard));
                    card.Paint += (_, e) =>
                    {
                        var rIc = new RectangleF(padCard, this.Px(16), dIcCard, dIcCard);
                        using (var b = new SolidBrush(item.NenIc)) e.Graphics.FillEllipse(b, rIc);
                        int sz = this.Px(19);
                        LucideIcons.Draw(e.Graphics, item.Ic,
                            new RectangleF(rIc.X + (dIcCard - sz) / 2f, rIc.Y + (dIcCard - sz) / 2f, sz, sz), item.Mau, 1.9f);
                    };
                    int xTxt = padCard + dIcCard + this.Px(14);
                    card.Controls.Add(new Label
                    {
                        AutoSize = false,
                        UseMnemonic = false,
                        Font = AppTheme.ChuDocMuc,
                        ForeColor = AppTheme.TieuDeMau,
                        Text = item.TieuDe,
                        Bounds = new Rectangle(xTxt, this.Px(16), wTextCard, maxTieuDeCard)
                    });
                    card.Controls.Add(new DoanChuThoang
                    {
                        Font = AppTheme.ChuDoc,
                        ForeColor = AppTheme.Chu,
                        BackColor = AppTheme.NenTrang,
                        Text = item.MoTa,
                        GianDongPx = gianDong,
                        GianDoanPx = gianDoan,
                        Bounds = new Rectangle(xTxt, yMoTa, wTextCard, Math.Max(this.Px(32), hRowCard - yMoTa - this.Px(10)))
                    });
                    khung.Controls.Add(card);
                }

                int soHang = (danhSachThe.Length + 1) / 2;
                return yLuoi + soHang * hRowCard + Math.Max(0, soHang - 1) * rowGap + this.Px(22);
            }

            // 3. Cac tinh nang noi bat trong ung dung
            (LucideIconKind Ic, Color Mau, Color NenIc, string TieuDe, string MoTa)[] tinhNangNoiBat =
            {
                (LucideIconKind.BookOpen, AppTheme.Chinh, AppTheme.ChipXanh,
                 "Góc sức khỏe & cẩm nang",
                 "Tổng hợp bài viết kiến thức và cảnh báo y tế có nguồn rõ ràng; hỗ trợ xem nhiều ảnh dạng trượt, phóng to và đọc chi tiết từng bài."),
                (LucideIconKind.Stethoscope, AppTheme.Phu, AppTheme.ChipMint,
                 "Bác sĩ & tư vấn trực tuyến",
                 "Tìm bác sĩ theo chuyên khoa, nhắn tin tư vấn trực tuyến kèm bản tóm tắt khảo sát nhanh và theo dõi lịch nhắc tái khám."),
                (LucideIconKind.Siren, AppTheme.Chinh, AppTheme.ChipXanh,
                 "Hỗ trợ khẩn cấp 115 & thẻ QR",
                 "Xem nhanh hướng dẫn sơ cứu theo từng tình huống, bật tín hiệu cảnh báo khẩn cấp 115 và tạo thẻ QR y tế lưu nhóm máu, dị ứng."),
                (LucideIconKind.Bell, AppTheme.Phu, AppTheme.ChipMint,
                 "Thông báo & âm thanh nhắc",
                 "Phân riêng thông báo cá nhân với thông báo chung, lọc nhanh theo nhóm và cho phép chọn chuông mặc định hoặc nhạc chuông riêng trên máy."),
                (LucideIconKind.ShieldCheck, AppTheme.Chinh, AppTheme.ChipXanh,
                 "Không gian Bác sĩ & Quản trị",
                 "Tách biệt rõ khu vực dành cho Người dùng, Bác sĩ biên tập và Quản trị viên; bảo vệ đăng nhập bằng mã xác nhận qua email và mã khóa màn hình."),
                (LucideIconKind.Settings, AppTheme.Phu, AppTheme.ChipMint,
                 "Cài đặt riêng tư & bảo mật",
                 "Quản lý thiết bị đang đăng nhập, tự khóa màn hình khi rời máy, dọn dữ liệu lưu trên máy và xem rõ điều khoản, chính sách quyền riêng tư.")
            };
            y = ThemLuoiTheGioiThieu("Các tính năng nổi bật", y, tinhNangNoiBat);

            // 4. 4 nguyen tac hoat dong bo tri luoi 2x2 rong rai de chu 11.5pt thoang va cuc de doc
            (LucideIconKind Ic, Color Mau, Color NenIc, string TieuDe, string MoTa)[] nguyenTac =
            {
                (LucideIconKind.Award, AppTheme.Chinh, AppTheme.ChipXanh, "Minh bạch nguồn", "Ghi rõ nguồn tham khảo công khai (WHO, Bộ Y tế, Cục Quản lý Dược, MSD Manual) ở từng mục dữ liệu."),
                (LucideIconKind.FileText, AppTheme.Phu, AppTheme.ChipMint, "Bộ lọc & trình bày rõ ràng", "Hiển thị trực quan từng điều kiện lọc đang áp dụng để dễ gỡ riêng; nêu rõ dấu hiệu cần đi khám sớm."),
                (LucideIconKind.Clock, AppTheme.Chinh, AppTheme.ChipXanh, "Chủ động & không làm phiền", "Khảo sát sức khỏe hoàn toàn tự chọn, chỉ gửi bản tóm tắt cho bác sĩ khi bạn chủ động nhắn tin tư vấn."),
                (LucideIconKind.Lock, AppTheme.Phu, AppTheme.ChipMint, "Bảo mật & phân quyền rõ ràng", "Bảo vệ mật khẩu an toàn, hỗ trợ lấy lại mật khẩu qua mã xác nhận email và tách bạch quyền người dùng với quản trị viên.")
            };
            y = ThemLuoiTheGioiThieu("Nguyên tắc tổ chức thông tin", y, nguyenTac);

            // 4. Chan trang gon, chu lon de nhin
            var chanStrip = TaoTheToiGian(new Rectangle(0, y, wKhung, this.Px(74)), AppTheme.NenTrang);
            chanStrip.Paint += (_, e) =>
            {
                int sz = this.Px(20);
                LucideIcons.Draw(e.Graphics, LucideIconKind.HeartPulse,
                    new RectangleF(this.Px(20), (chanStrip.Height - sz) / 2f, sz, sz), AppTheme.Chinh, 1.9f);
            };
            chanStrip.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.KhauHieuLon,
                ForeColor = AppTheme.Chinh,
                BackColor = AppTheme.NenTrang,
                Text = "Sức khỏe là tài sản quý giá nhất",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(this.Px(48), this.Px(14), this.Px(370), this.Px(46))
            });

            var btnCs = new FlatButton
            {
                Kieu = KieuNut.Chu,
                Text = "Chính sách quyền riêng tư",
                Font = AppTheme.ChuDocDam,
                Bounds = new Rectangle(this.Px(440), this.Px(19), this.Px(232), this.Px(36))
            };
            btnCs.Click += (_, _) => { using var dlg = new HopThoaiChinhSach(); dlg.ShowDialog(FindForm()); };

            var btnStart = new FlatButton
            {
                Kieu = KieuNut.Chinh,
                BanKinhBo = 2,
                LucideIcon = LucideIconKind.Search,
                MuiTen = false,
                Text = "Bắt đầu tra cứu",
                Font = AppTheme.ChuDocDam,
                Bounds = new Rectangle(wKhung - this.Px(210), this.Px(14), this.Px(192), this.Px(46))
            };
            btnStart.Click += (_, _) => YeuCauDangNhap();
            chanStrip.Controls.AddRange(new Control[] { btnCs, btnStart });
            khung.Controls.Add(chanStrip);

            khung.Height = chanStrip.Bottom + this.Px(22);
            _tabGioiThieu.Controls.Add(khung);
        }

        private int DoCaoChu(string chu, Font font, int rong, int buPx = 14)
        {
            int wDo = Math.Max(40, rong - this.Px(4));
            Size sz = TextRenderer.MeasureText(chu, font, new Size(wDo, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return sz.Height + this.Px(buPx);
        }

        private PanelMuot TaoTheCoDai(Rectangle bounds, Color mauDai)
        {
            var p = new PanelMuot { Bounds = bounds, BackColor = AppTheme.NenTrang };
            p.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, p.Width - 1.5f, p.Height - 1.5f);
                using var path = AppTheme.DuongBoGoc(r, this.Px(AppTheme.BoGocThe));
                using (var nen = new SolidBrush(AppTheme.NenTrang))
                    e.Graphics.FillPath(nen, path);
                var st = e.Graphics.Save();
                e.Graphics.SetClip(path, CombineMode.Intersect);
                using (var bDai = new SolidBrush(mauDai))
                    e.Graphics.FillRectangle(bDai, 0, 0, p.Width, this.Px(3));
                e.Graphics.Restore(st);
                using var but = new Pen(AppTheme.VienO, 1f);
                e.Graphics.DrawPath(but, path);
            };
            return p;
        }

        private PanelMuot TaoTheToiGian(Rectangle bounds, Color? mauNen = null)
        {
            Color bgCol = mauNen ?? AppTheme.NenTrang;
            var p = new PanelMuot { Bounds = bounds, BackColor = bgCol };
            p.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5f, 0.5f, p.Width - 1.5f, p.Height - 1.5f);
                using var path = AppTheme.DuongBoGoc(r, this.Px(AppTheme.BoGocThe));
                using var nen = new SolidBrush(bgCol);
                using var but = new Pen(AppTheme.VienO, 1f);
                e.Graphics.FillPath(nen, path);
                e.Graphics.DrawPath(but, path);
            };
            return p;
        }

        private void TaoTabHoTro()
        {
            _tabHoTro.Dock = DockStyle.Fill;
            _tabHoTro.BackColor = AppTheme.Nen;

            int wKhung = this.Px(896);
            int gianDong = this.Px(7);
            int gianDoan = this.Px(10);

            _khungHoTro = new PanelMuot
            {
                Name = "khungHoTro",
                Size = new Size(wKhung, this.Px(1000)),
                BackColor = AppTheme.Nen
            };

            int y = this.Px(10);
            _khungHoTro.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.TieuDeLon,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Hỗ trợ - Câu hỏi thường gặp",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(0, y, wKhung, this.Px(48))
            });
            y += this.Px(52);

            const string moTaHoTro = "Hướng dẫn nhanh 3 bước sử dụng và giải đáp các thắc mắc phổ biến khi thao tác.";
            var lblMoTaHt = new DoanChuThoang
            {
                Font = AppTheme.ChuDocMoDau,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.Nen,
                Text = moTaHoTro,
                GianDongPx = gianDong,
                GianDoanPx = gianDoan
            };
            int hMoTaHt = lblMoTaHt.TinhChieuCao(wKhung);
            lblMoTaHt.Bounds = new Rectangle(0, y, wKhung, hMoTaHt);
            _khungHoTro.Controls.Add(lblMoTaHt);
            y += hMoTaHt + this.Px(18);

            (string Buoc, string TieuDe, string NoiDung)[] buoc =
            {
                ("01", "Đăng ký hoặc Đăng nhập",
                 "Tạo tài khoản bằng họ tên, tên đăng nhập và email hợp lệ, hoặc đăng nhập nếu đã có tài khoản."),
                ("02", "Tra cứu lọc rõ hoặc Khảo sát nhanh",
                 "Tìm từ khóa, chọn bộ lọc hiển thị rõ từng điều kiện đang áp dụng hoặc mở bảng khảo sát nhanh tự chọn."),
                ("03", "Xem gợi ý, nhắn bác sĩ & góp ý",
                 "Đọc chi tiết bệnh/thuốc, đính kèm tóm tắt khảo sát khi nhắn tin với bác sĩ hoặc gửi góp ý tới quản trị viên.")
            };

            int gap = this.Px(18);
            int wThe = (wKhung - gap * 2) / 3;
            int padBuoc = this.Px(20);
            int wChuBuoc = wThe - padBuoc * 2;
            int maxBuocTd = 0;
            int maxBuocNd = 0;
            foreach (var b in buoc)
            {
                maxBuocTd = Math.Max(maxBuocTd, ChuThoang.DoCao(b.TieuDe, AppTheme.ChuDocMuc, wChuBuoc, this.Px(4), 0));
                maxBuocNd = Math.Max(maxBuocNd, ChuThoang.DoCao(b.NoiDung, AppTheme.ChuDoc, wChuBuoc, gianDong, gianDoan));
            }
            int hBuoc = this.Px(48) + maxBuocTd + this.Px(10) + maxBuocNd + this.Px(18);
            for (int i = 0; i < buoc.Length; i++)
            {
                var the = TaoTheBuocToiGian(buoc[i].Buoc, buoc[i].TieuDe, buoc[i].NoiDung,
                    new Rectangle(i * (wThe + gap), y, wThe, hBuoc), maxBuocTd, gianDong, gianDoan);
                _khungHoTro.Controls.Add(the);
            }

            int yFaqHeader = y + hBuoc + this.Px(28);
            _khungHoTro.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDocMucLon,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Câu hỏi thường gặp (FAQ)",
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(0, yFaqHeader, this.Px(420), this.Px(44))
            });

            _oTimFaq = new FormField
            {
                GonGang = true,
                IconTrai = LucideIconKind.Search,
                HienNutXoa = true,
                PlaceholderText = "Gõ từ khóa để lọc câu hỏi...",
                Bounds = new Rectangle(wKhung - this.Px(350), yFaqHeader - this.Px(1), this.Px(350), this.Px(46))
            };
            _oTimFaq.TextChanged += (_, _) => _faq?.Loc(_oTimFaq.Text);
            _khungHoTro.Controls.Add(_oTimFaq);

            const string NhomTaiKhoan = "Tài khoản";
            const string NhomTraCuu = "Tra cứu";
            const string NhomBaoMat = "Bảo mật";
            const string NhomKhanCap = "Khẩn cấp";
            const string NhomLienHe = "Liên hệ - Góp ý";

            (string Nhom, string Hoi, string Dap)[] dsFaq = _shell.KhoFaqHeThong.DanhSach
                .Where(f => f.DongBoTrangDau)
                .Select(f => (f.Nhom, f.CauHoi, f.CauTraLoi))
                .ToArray();

            var thanhNhom = new FlowLayoutPanel
            {
                Location = new Point(0, yFaqHeader + this.Px(58)),
                Width = wKhung,
                Height = this.Px(44),
                BackColor = AppTheme.Nen,
                WrapContents = true
            };

            (string Nhom, string Nhan)[] nhomTab =
            {
                (string.Empty, $"Tất cả ({dsFaq.Length})"),
                (NhomTaiKhoan, $"{NhomTaiKhoan} ({dsFaq.Count(x => x.Nhom == NhomTaiKhoan)})"),
                (NhomTraCuu, $"{NhomTraCuu} ({dsFaq.Count(x => x.Nhom == NhomTraCuu)})"),
                (NhomBaoMat, $"{NhomBaoMat} ({dsFaq.Count(x => x.Nhom == NhomBaoMat)})"),
                (NhomKhanCap, $"{NhomKhanCap} ({dsFaq.Count(x => x.Nhom == NhomKhanCap)})"),
                (NhomLienHe, $"{NhomLienHe} ({dsFaq.Count(x => x.Nhom == NhomLienHe)})")
            };

            _nutNhomFaq.Clear();
            int tongRongNut = 0;
            foreach (var (nhom, nhan) in nhomTab)
            {
                Size sz = TextRenderer.MeasureText(nhan, AppTheme.ChuDocLoc, Size.Empty, TextFormatFlags.NoPrefix);
                int wBtn = sz.Width + this.Px(26);
                var btnNhom = new FlatButton
                {
                    Text = nhan,
                    Font = AppTheme.ChuDocLoc,
                    BanKinhBo = 4,
                    Kieu = nhom.Length == 0 ? KieuNut.Chinh : KieuNut.Vien,
                    Size = new Size(wBtn, this.Px(38)),
                    Margin = new Padding(0, 0, this.Px(10), this.Px(6))
                };
                tongRongNut += wBtn + this.Px(10);
                string nhomCapture = nhom;
                btnNhom.Click += (_, _) => ChonNhomFaq(nhomCapture);
                _nutNhomFaq.Add((btnNhom, nhomCapture));
                thanhNhom.Controls.Add(btnNhom);
            }
            if (tongRongNut > wKhung) thanhNhom.Height = this.Px(88);
            _khungHoTro.Controls.Add(thanhNhom);

            _faq = new FaqAccordion(dsFaq)
            {
                Location = new Point(0, thanhNhom.Bottom + this.Px(12)),
                Width = wKhung
            };
            _faq.Height = _faq.ChieuCaoCanThiet();
            _faq.ChieuCaoDoi += (_, _) => CapNhatBoTriHoTro();
            _khungHoTro.Controls.Add(_faq);

            const string ndHopHoTro =
                "• Góp ý - khiếu nại: Đăng nhập và mở mục \"Góp ý - Liên hệ Admin\" (hỗ trợ đính kèm tệp).\n" +
                "• Quên mật khẩu: Chọn \"Quên mật khẩu?\" tại màn hình Đăng nhập để khôi phục qua email.";
            int wHopChu = wKhung - this.Px(248);
            int hHopNd = ChuThoang.DoCao(ndHopHoTro, AppTheme.ChuDoc, wHopChu, gianDong, gianDoan);
            int hHopTong = Math.Max(this.Px(118), this.Px(54) + hHopNd + this.Px(18));
            _hopHoTro = TaoTheToiGian(new Rectangle(0, _faq.Bottom + this.Px(22), wKhung, hHopTong));
            _hopHoTro.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDocMuc,
                ForeColor = AppTheme.TieuDeMau,
                Text = "Cần gửi góp ý, khiếu nại hoặc hỗ trợ thêm?",
                Bounds = new Rectangle(this.Px(22), this.Px(16), wHopChu, this.Px(30))
            });
            _hopHoTro.Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDoc,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Text = ndHopHoTro,
                GianDongPx = gianDong,
                GianDoanPx = gianDoan,
                Bounds = new Rectangle(this.Px(22), this.Px(52), wHopChu, hHopNd)
            });
            var nut = new FlatButton
            {
                Kieu = KieuNut.Chinh,
                BanKinhBo = 2,
                LucideIcon = LucideIconKind.Search,
                MuiTen = false,
                Text = "Bắt đầu tra cứu",
                Font = AppTheme.ChuDocDam,
                Bounds = new Rectangle(wKhung - this.Px(212), (hHopTong - this.Px(46)) / 2, this.Px(192), this.Px(46))
            };
            nut.Click += (_, _) => YeuCauDangNhap();
            _hopHoTro.Controls.Add(nut);
            _khungHoTro.Controls.Add(_hopHoTro);

            CapNhatBoTriHoTro();
            _tabHoTro.Controls.Add(_khungHoTro);
        }

        private void ChonNhomFaq(string nhom)
        {
            _nhomFaqDangChon = nhom;
            foreach (var (btn, tenNhom) in _nutNhomFaq)
            {
                btn.Kieu = tenNhom.Equals(_nhomFaqDangChon, StringComparison.OrdinalIgnoreCase)
                    ? KieuNut.Chinh
                    : KieuNut.Vien;
                btn.Invalidate();
            }
            _faq?.LocTheoNhom(_nhomFaqDangChon);
        }

        private void CapNhatBoTriHoTro()
        {
            if (_khungHoTro == null || _faq == null || _hopHoTro == null) return;
            _khungHoTro.SuspendLayout();
            _hopHoTro.Top = _faq.Bottom + this.Px(22);
            _khungHoTro.Height = _hopHoTro.Bottom + this.Px(22);
            _khungHoTro.ResumeLayout(false);
            CanGiuaNoiDung();
        }

        private Panel TaoTheBuocToiGian(string so, string tieuDe, string noiDung, Rectangle bounds, int hTieuDe, int gianDong, int gianDoan)
        {
            var the = TaoTheCoDai(bounds, AppTheme.Chinh);
            int pad = this.Px(20);
            int w = bounds.Width - pad * 2;

            the.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                Font = AppTheme.ChuDocDam,
                ForeColor = AppTheme.Chinh,
                Text = "Bước " + so,
                Bounds = new Rectangle(pad, this.Px(16), w, this.Px(26))
            });
            the.Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDocMuc,
                ForeColor = AppTheme.TieuDeMau,
                BackColor = AppTheme.NenTrang,
                Text = tieuDe,
                GianDongPx = this.Px(4),
                GianDoanPx = 0,
                Bounds = new Rectangle(pad, this.Px(46), w, hTieuDe)
            });
            int yNd = this.Px(46) + hTieuDe + this.Px(8);
            the.Controls.Add(new DoanChuThoang
            {
                Font = AppTheme.ChuDoc,
                ForeColor = AppTheme.Chu,
                BackColor = AppTheme.NenTrang,
                Text = noiDung,
                GianDongPx = gianDong,
                GianDoanPx = gianDoan,
                Bounds = new Rectangle(pad, yNd, w, bounds.Height - yNd - this.Px(12))
            });
            return the;
        }

        public void ChonTab(int chiSo)
        {
            DongMenuNgay();
            int maxTab = (_daDangNhap && (_shell.LaSystemAdmin || _shell.LaContentAdmin)) ? 1 : 2;
            chiSo = Math.Clamp(chiSo, 0, maxTab);
            _nav.ChiSo = NavIndexTuTab(chiSo);

            void DoiTab()
            {
                _than.HuyCuonMuot();
                _tabTrangChu.Visible = chiSo == 0;
                _tabGioiThieu.Visible = chiSo == 1;
                _tabHoTro.Visible = chiSo == 2;
                _than.BackColor = AppTheme.Nen;
                _than.AutoScroll = !(_daDangNhap && chiSo == 0);
                _than.AutoScrollPosition = Point.Empty;
                CanGiuaNoiDung();
            }

            if (_tabHienTai >= 0 && chiSo != _tabHienTai && IsHandleCreated && Visible)
            {
                int huong = chiSo > _tabHienTai ? 1 : -1;
                _tabHienTai = chiSo;
                HieuUngChuyen.Chay(_than, DoiTab, huong);
            }
            else
            {
                _tabHienTai = chiSo;
                DoiTab();
            }

            if (FindForm() is Form f)
                f.AcceptButton = NutMacDinh;
        }

        private void YeuCauDangNhap()
        {
            if (_daDangNhap)
            {
                ChonTab(0);
                return;
            }
            _shell.HienDangNhap("Vui lòng đăng nhập để bắt đầu tra cứu triệu chứng và thuốc.");
        }

        public void LamMoiThongBaoSauDongBo()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(LamMoiThongBaoSauDongBo)); } catch { }
                return;
            }
            _bannerHeThongOffline?.Invalidate();
            CanGiuaNoiDung();
        }

        private void CanGiuaNoiDung()
        {
            if (_dangBoTri) return;
            _dangBoTri = true;
            try
            {
                if (_daDangNhap && _tabHienTai == 0)
                {
                    if (_than.AutoScroll) _than.AutoScroll = false;
                    _than.AutoScrollMinSize = Size.Empty;
                    _than.AutoScrollPosition = Point.Empty;
                    return;
                }
                if (!_than.AutoScroll) _than.AutoScroll = true;

                Control? khung = _tabHienTai switch
                {
                    0 => _khungTrangChu,
                    1 => _tabGioiThieu.Controls.Count > 0 ? _tabGioiThieu.Controls[0] : null,
                    _ => _khungHoTro
                };
                if (khung == null) return;

                if (!_daDangNhap && _tabHienTai == 0)
                {
                    int leNgang = this.Px(24);
                    int wAvail = Math.Max(this.Px(740), _than.ClientSize.Width - leNgang * 2);
                    int wTarget = Math.Clamp(wAvail, this.Px(740), this.Px(1240));
                    int wTrai = Math.Clamp((int)(wTarget * 0.45f), this.Px(440), this.Px(510));
                    int xMh = wTrai + this.Px(14);
                    int hKhung = (_bannerHeThongOffline != null && _bannerHeThongOffline.NenHienThi)
                        ? Math.Max(this.Px(476), Math.Min(_khungTrangChu.Height, this.Px(480)))
                        : _khungTrangChu.Height;

                    var mhNewBounds = new Rectangle(xMh, this.Px(4), Math.Max(this.Px(260), wTarget - xMh), hKhung - this.Px(8));
                    bool mhChanged = _minhHoa.Bounds != mhNewBounds;

                    if (_khungTrangChu.Width != wTarget || _khungTrangChu.Height != hKhung)
                        _khungTrangChu.Size = new Size(wTarget, hKhung);
                    if (_traiTrangChu.Width != wTrai || _traiTrangChu.Height != hKhung)
                        _traiTrangChu.Size = new Size(wTrai, hKhung);
                    if (mhChanged)
                    {
                        _minhHoa.Bounds = mhNewBounds;
                        _minhHoa.Invalidate(false);
                    }

                    if (_bannerHeThongOffline != null && _bannerHeThongOffline.NenHienThi)
                    {
                        int wBan = Math.Clamp(_than.ClientSize.Width - leNgang * 2, this.Px(680), wTarget);
                        int hBan = this.Px(54);
                        int xBan = Math.Max(leNgang, (_than.ClientSize.Width - wBan) / 2);
                        int yBan = this.Px(6);
                        var banRect = new Rectangle(xBan, yBan, wBan, hBan);
                        if (_bannerHeThongOffline.Bounds != banRect)
                            _bannerHeThongOffline.Bounds = banRect;

                        int xKhoi = Math.Max(leNgang, (_than.ClientSize.Width - khung.Width) / 2);
                        int yMinDuoiBanner = _bannerHeThongOffline.Bottom + this.Px(4);
                        int vungDuoi = Math.Max(0, _than.ClientSize.Height - yMinDuoiBanner);
                        int yLyTuongOffline = yMinDuoiBanner + (vungDuoi - khung.Height) / 2;
                        int yKhoi = Math.Max(yMinDuoiBanner, yLyTuongOffline);
                        int tongCaoOffline = yKhoi + khung.Height + this.Px(4);
                        bool canCuonOffline = tongCaoOffline > _than.ClientSize.Height + 6;
                        Size minSz = canCuonOffline ? new Size(0, tongCaoOffline) : Size.Empty;
                        if (_than.AutoScrollMinSize != minSz)
                            _than.AutoScrollMinSize = minSz;
                        if (khung.Left != xKhoi || khung.Top != yKhoi)
                        {
                            khung.Location = new Point(xKhoi, yKhoi);
                            _tabTrangChu.Invalidate(false);
                        }
                        return;
                    }
                }

                int leDoc = (!_daDangNhap && _tabHienTai == 0) ? this.Px(6) : this.Px(14);
                int tongCao = khung.Height + leDoc * 2;
                bool canCuon = tongCao > _than.ClientSize.Height + 2;
                Size minScroll = canCuon ? new Size(0, tongCao) : Size.Empty;
                if (_than.AutoScrollMinSize != minScroll)
                    _than.AutoScrollMinSize = minScroll;

                int xNew = Math.Max(this.Px(14), (_than.ClientSize.Width - khung.Width) / 2);
                int yLyTuong = Math.Max(leDoc, (_than.ClientSize.Height - khung.Height) / 2);
                int yNew = canCuon ? Math.Min(leDoc, yLyTuong) : yLyTuong;
                if (khung.Left != xNew || khung.Top != yNew)
                {
                    khung.Location = new Point(xNew, yNew);
                    if (!_daDangNhap && _tabHienTai == 0)
                        _tabTrangChu.Invalidate(false);
                }
            }
            finally
            {
                _dangBoTri = false;
            }
        }

        private sealed class HeroPanel : Panel
        {
            public HeroPanel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }
        }

        private sealed class TransparentGradientLabel : Control
        {
            public Action<Graphics, Control>? VeNenTheoCha;
            public bool Centered;

            public TransparentGradientLabel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                VeNenTheoCha?.Invoke(e.Graphics, this);
                TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    (Centered ? TextFormatFlags.HorizontalCenter | TextFormatFlags.Top : TextFormatFlags.Left | TextFormatFlags.Top);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, flags);
            }
        }

        private sealed class SloganBar : Control
        {
            private const int StaggerMs = 70;
            private const int ItemDurMs = 200;
            private const int TongMs = StaggerMs * 2 + ItemDurMs;

            private static readonly (LucideIconKind Ic, string Chu)[] Items =
            {
                (LucideIconKind.Award, "Tin cậy"),
                (LucideIconKind.Heart, "Gần gũi"),
                (LucideIconKind.Users, "Đồng hành")
            };

            public Action<Graphics, Control>? VeNenTheoCha;

            private readonly Stopwatch _sw = new();
            private readonly System.Windows.Forms.Timer _nhip = new() { Interval = 16 };
            private bool _daChayVao;
            private bool _dangChay;

            public SloganBar()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
                _nhip.Tick += (_, _) =>
                {
                    if (!Visible || _sw.ElapsedMilliseconds >= TongMs)
                    {
                        _dangChay = false;
                        _nhip.Stop();
                    }
                    Invalidate();
                };
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                if (!_daChayVao && !DesignMode && SystemInformation.UIEffectsEnabled)
                {
                    _daChayVao = true;
                    _dangChay = true;
                    _sw.Restart();
                    _nhip.Start();
                }
            }

            protected override void OnVisibleChanged(EventArgs e)
            {
                base.OnVisibleChanged(e);
                if (!Visible)
                {
                    _dangChay = false;
                    _nhip.Stop();
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _nhip.Stop();
                    _nhip.Dispose();
                }
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                VeNenTheoCha?.Invoke(g, this);

                long elapsed = _dangChay ? _sw.ElapsedMilliseconds : TongMs;
                int x = 0;
                int szIc = this.Px(16);
                int gapIc = this.Px(6);
                int gapSep = this.Px(14);

                for (int i = 0; i < Items.Length; i++)
                {
                    var it = Items[i];
                    float localT = Math.Clamp((elapsed - i * StaggerMs) / (float)ItemDurMs, 0f, 1f);
                    float k = AppTheme.EaseOutCubic(localT);
                    int alpha = (int)MathF.Round(255f * k);
                    float dx = this.Px(8) * (1f - k);

                    int wChu = TextRenderer.MeasureText(g, it.Chu, AppTheme.KhauHieu, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;

                    if (alpha > 4)
                    {
                        LucideIcons.Draw(g, it.Ic,
                            new RectangleF(x + dx, (Height - szIc) / 2f, szIc, szIc),
                            Color.FromArgb(alpha, AppTheme.Chinh), 1.85f);

                        TextRenderer.DrawText(g, it.Chu, AppTheme.KhauHieu,
                            new Rectangle((int)(x + dx + szIc + gapIc), 0, wChu + this.Px(4), Height),
                            Color.FromArgb(alpha, AppTheme.TieuDeMau),
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }

                    x += szIc + gapIc + wChu;

                    if (i < Items.Length - 1)
                    {
                        x += gapSep;
                        if (alpha > 8)
                        {
                            using var pSep = new Pen(Color.FromArgb((int)(alpha * 0.7f), AppTheme.VienDam), 1.5f);
                            g.DrawLine(pSep, x, this.Px(8), x, Height - this.Px(8));
                        }
                        x += gapSep;
                    }
                }
            }
        }

        private static readonly Font FontBadgeChuong = new("Segoe UI", 7.5F, FontStyle.Bold);
        private static readonly Font FontAvatarHeader = new("Segoe UI", 8.2F, FontStyle.Bold);
    }

    internal sealed class NutChuongHeader : Control
    {
        private bool _hover, _down;
        private int _soChuaDoc;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SoChuaDoc
        {
            get => _soChuaDoc;
            set { _soChuaDoc = Math.Max(0, value); Invalidate(); }
        }

        public NutChuongHeader()
        {
            Cursor = Cursors.Hand;
            BackColor = AppTheme.NenTrang;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);

            Color nen = _down ? AppTheme.NenChipHover : _hover ? AppTheme.ChipXanh : Color.FromArgb(248, 250, 252);
            Color vien = _hover ? AppTheme.Chinh : Color.FromArgb(166, 186, 210);
            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
            using (var b = new SolidBrush(nen))
                g.FillPath(b, path);
            using (var p = new Pen(vien, _hover ? 1.55f : 1.35f))
                g.DrawPath(p, path);

            int sz = this.Px(18);
            LucideIcons.Draw(g, LucideIconKind.Bell,
                new RectangleF((Width - sz) / 2f, (Height - sz) / 2f, sz, sz),
                _hover ? AppTheme.Chinh : AppTheme.TieuDeMau, 1.9f);

            if (_soChuaDoc > 0)
            {
                int d = this.Px(16);
                var rBadge = new Rectangle(Width - d - this.Px(2), this.Px(2), d, d);
                using (var bBadge = new SolidBrush(Color.FromArgb(239, 68, 68)))
                    g.FillEllipse(bBadge, rBadge);
                using (var pVi = new Pen(AppTheme.NenTrang, 1.5f))
                    g.DrawEllipse(pVi, rBadge);
                TextRenderer.DrawText(g, _soChuaDoc > 9 ? "9+" : _soChuaDoc.ToString(),
                    FontBadge, rBadge, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        private static readonly Font FontBadge = new("Segoe UI", 7.5F, FontStyle.Bold);
    }

    internal sealed class NutTaiKhoanHeader : Control
    {
        private static readonly Font FontAvatar = new("Segoe UI", 8.2F, FontStyle.Bold);
        private readonly string _hoTen;
        private readonly string _nhan;
        private bool _hover, _down;

        public NutTaiKhoanHeader(string hoTen)
        {
            _hoTen = hoTen;
            _nhan = $"Xin chào, {_hoTen}";
            Font = AppTheme.ChuNut;
            Cursor = Cursors.Hand;
            BackColor = AppTheme.NenTrang;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int DoRongLyTuong()
        {
            int wChu = TextRenderer.MeasureText(_nhan, Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            return this.Px(10 + 24 + 8) + wChu + this.Px(6 + 14 + 10);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(AppTheme.NenTrang);

            Color nen = _down ? AppTheme.NenChipHover : _hover ? AppTheme.ChipXanh : Color.FromArgb(248, 250, 252);
            Color vien = _hover ? AppTheme.Chinh : Color.FromArgb(166, 186, 210);
            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using var path = AppTheme.DuongBoGoc(rect, this.Px(AppTheme.BoGoc));
            using (var b = new SolidBrush(nen))
                g.FillPath(b, path);
            using (var p = new Pen(vien, _hover ? 1.55f : 1.35f))
                g.DrawPath(p, path);

            int padL = this.Px(8);
            int dAv = this.Px(24);
            var rAv = new Rectangle(padL, (Height - dAv) / 2, dAv, dAv);
            using (var bAv = new SolidBrush(AppTheme.Chinh))
                g.FillEllipse(bAv, rAv);
            TextRenderer.DrawText(g, BangTaiKhoanTruot.LayChuDau(_hoTen),
                FontAvatar, rAv, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            int szChev = this.Px(14);
            int xChev = Width - this.Px(10) - szChev;
            LucideIcons.Draw(g, LucideIconKind.ChevronDown,
                new RectangleF(xChev, (Height - szChev) / 2f, szChev, szChev),
                _hover ? AppTheme.Chinh : AppTheme.ChuPhu, 1.9f);

            int xText = rAv.Right + this.Px(8);
            TextRenderer.DrawText(g, _nhan, Font,
                new Rectangle(xText, 0, Math.Max(20, xChev - xText - this.Px(4)), Height),
                _hover ? AppTheme.Chinh : AppTheme.TieuDeMau,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
