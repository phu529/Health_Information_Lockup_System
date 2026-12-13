using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using HealthClient.UIToiGian;

namespace HealthClient
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            HealthClient.UI.DoHieuNang.KichHoat();

            Application.SetUnhandledExceptionMode(
                UnhandledExceptionMode.CatchException);

            TaskScheduler.UnobservedTaskException += (_, e) => e.SetObserved();
            Application.ThreadException += (_, e) => HienLoiChung(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => HienLoiChung(e.ExceptionObject as Exception);
            bool isCapture = args.Length >= 2 && string.Equals(args[0], "--capture", StringComparison.OrdinalIgnoreCase);
            bool isUiPreview = !isCapture && args.Any(a => string.Equals(a, "--ui", StringComparison.OrdinalIgnoreCase));

            if (isCapture)
            {
                ThanhThongBaoHeThong.CheDoDuLieuMauDemo = true;
                HealthClient.Services.AppServices.Auth = new HealthClient.Services.AuthServiceGiaoDien();
                try
                {
                    ChupKiemThu(args[1]);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.ToString());
                    Environment.ExitCode = 1;
                }
                return;
            }

            if (isUiPreview)
            {
                ThanhThongBaoHeThong.CheDoDuLieuMauDemo = true;
                HealthClient.Services.AppServices.Auth = new HealthClient.Services.AuthServiceGiaoDien();
                using var uiPreviewForm = new FrmVo { CheDoXemTruocGiaoDien = true };
                uiPreviewForm.TraCuuService.ChoPhepKetNoiServer = false;
                Application.Run(uiPreviewForm);
                return;
            }

            ThanhThongBaoHeThong.CheDoDuLieuMauDemo = false;
            HealthClient.Services.AppServices.Auth = new HealthClient.Services.AuthServiceTcp();
            bool coChiDinhServer = ApDungThamSoServer(args);
            if (!coChiDinhServer)
                _ = HealthClient.Network.TcpClientHelper.Shared.ThuDoServerQuaUdpAsync();

            Application.Run(new FrmVo());
        }

        private static bool ApDungThamSoServer(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string? raw = null;
                if (string.Equals(args[i], "--server", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    raw = args[i + 1];
                else if (args[i].StartsWith("--server=", StringComparison.OrdinalIgnoreCase))
                    raw = args[i]["--server=".Length..];

                if (!string.IsNullOrWhiteSpace(raw) &&
                    HealthClient.Network.TcpClientHelper.TryParseHostPort(raw, out string host, out int port))
                {
                    HealthClient.Network.TcpClientHelper.Shared.DatDiaChiServer(host, port, luuCucBo: false);
                    return true;
                }
            }
            return false;
        }

        private static void ChupKiemThu(string outDir)
        {
            Directory.CreateDirectory(outDir);
            using var frm = new FrmVo
            {
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(40, 20),
                CheDoCapture = true
            };
            frm.TraCuuService.ChoPhepKetNoiServer = false;
            frm.Show();
            System.Threading.Thread.Sleep(400);
            Application.DoEvents();
            Console.WriteLine($"DPI={frm.DeviceDpi} Size={frm.Width}x{frm.Height} Client={frm.ClientSize.Width}x{frm.ClientSize.Height}");

            // Restore normal desktop size for Pre-login Home & Register capture
            Rectangle vungMacDinh = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            frm.Size = new Size(
                Math.Min((int)Math.Round(1220 * frm.DeviceDpi / 96.0), Math.Max((int)Math.Round(960 * frm.DeviceDpi / 96.0), vungMacDinh.Width - 40)),
                Math.Min((int)Math.Round(720 * frm.DeviceDpi / 96.0), Math.Max((int)Math.Round(620 * frm.DeviceDpi / 96.0), vungMacDinh.Height - 48)));
            frm.Location = new Point(40, 20);
            System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

            // 01. Pre-login Home (balanced width + HD crispness + Health Icons motifs)
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "01_prelogin_home.png"));

            // 01b. Login (xac minh khop noi cot trai-phai khong lech duong tron nen)
            var loginView = new TrangDangNhap(frm, null, null, 0);
            frm.ChuyenNgayChoCapture(loginView, 1);
            loginView.HoanTatChuyenMan();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "01b_login.png"));

            // 01c. Login Cong Quan tri vien (Navy theme, khong co tab Dang ky / Nho tai khoan)
            loginView.DatCheDoCongQuanTriChoCapture(true);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "01c_admin_portal_login.png"));

            HopThoaiCapTaiKhoanAdmin.ChupMauChoCapture(Path.Combine(outDir, "01d_admin_cap_tai_khoan_tab0.png"), 0);
            HopThoaiCapTaiKhoanAdmin.ChupMauChoCapture(Path.Combine(outDir, "01e_admin_cap_tai_khoan_tab1.png"), 1);
            HopThoaiXacThuc2LopAdmin.ChupMauChoCapture(Path.Combine(outDir, "01f_admin_2fa_pin.png"));

            // 02. Register scrolled down -> verify ZERO background smear + Health Icons motifs
            var regView = new TrangDangKy(frm, 0);
            frm.ChuyenNgayChoCapture(regView, 2);
            regView.HoanTatChuyenMan();
            regView.CuonFormPhaiChoCapture(180);
            Chup(frm, Path.Combine(outDir, "02_register_scrolled.png"));

            frm.Size = new Size(
                Math.Min((int)Math.Round(1160 * frm.DeviceDpi / 96.0), Math.Max((int)Math.Round(920 * frm.DeviceDpi / 96.0), vungMacDinh.Width - 40)),
                Math.Min((int)Math.Round(710 * frm.DeviceDpi / 96.0), Math.Max((int)Math.Round(610 * frm.DeviceDpi / 96.0), vungMacDinh.Height - 48)));
            frm.MoTrangChuNgayChoCapture("Nguyễn Văn A", "nguyenvana");
            Application.DoEvents();

            static void ChoTask(Task t)
            {
                while (!t.IsCompleted)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(15);
                }
                t.GetAwaiter().GetResult();
            }

            // 11. Man 6: Tra cuu nhom co quan, carousel 1-4/7, banner Khao sat nhanh chu to hon, vien sac net
            var tcView = new TrangTraCuu(frm);
            frm.ChuyenNgayChoCapture(tcView, 4);
            Chup(frm, Path.Combine(outDir, "11_tracuu_man6.png"));

            // 11e. Man 6 Carousel trang 2 (4-7/7): Tim mach, Than kinh - Dot quy, Co xuong khop
            tcView.LuotCarouselVaChonNhomChoCapture(3, "thankinh");
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11e_tracuu_man6_carousel_page2.png"));
            tcView.LuotCarouselVaChonNhomChoCapture(0, "hohap");
            Application.DoEvents();

            // 11f, 11g, 11h, 10_banner_cap. Test phat 6 tin Admin lien tiep -> banner GIU TOI DA 4 slot (1/4), Chuong cuon du toan bo lich su
            frm.PhatTinAdminThuNghiem();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11f_tracuu_broadcast_tin1.png"));

            frm.PhatTinAdminThuNghiem();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11g_tracuu_broadcast_tin2_push.png"));

            for (int b = 0; b < 4; b++) frm.PhatTinAdminThuNghiem();
            Application.DoEvents();
            tcView.MoThongBaoHeaderChoCapture();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "10_banner_cap_4slots.png"));
            Chup(frm, Path.Combine(outDir, "11h_tracuu_bell_synced.png"));

            // 11a. Header Bell slide-down ngay tai Man 6 Tra cuu
            tcView.MoThongBaoHeaderChoCapture();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11a_tracuu_header_bell.png"));

            // 11a2. Header User dropdown ngay tai Man 6 Tra cuu
            tcView.MoTaiKhoanHeaderChoCapture();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11a2_tracuu_header_user.png"));

            // 11b. Popover Bo loc (4 nhom + 4 sap xep + 4 o tich khong khuyet chu)
            tcView.MoPopoverBoLocChoCapture();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11b_tracuu_boloc_popover.png"));
            tcView.DongPopoverBoLocChoCapture();

            // 11c. Bam Tim kiem rong -> bao loi chu do tai cho (khong do mac dinh)
            bool emptyErrOk = tcView.KiemTraBaoLoiRongChoCapture();
            Application.DoEvents();
            Console.WriteLine($"EmptyValidationDisplayed={emptyErrOk}");
            Chup(frm, Path.Combine(outDir, "11c_tracuu_empty_error.png"));

            // 11d. Tich chon toan bo 9 trieu chung Ho hap -> dong tom tat xuong dong ro rang, khong lech cat chu
            tcView.ChonNhieuTrieuChungChoCapture(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 });
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11d_tracuu_man6_chon9.png"));

            // 12. Tim theo ten thuoc "Paracetamol" -> highlight thuoc + benh dung Paracetamol, khong lap thanh tim kiem
            ChoTask(tcView.MoKetQuaChoCaptureAsync("Paracetamol", Array.Empty<int>()));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12_tracuu_man7_paracetamol.png"));

            // 12b. Ket qua 9 trieu chung Ho hap -> Muc 1 (Cam), khong nut 115, uu tien nguy co cao + nhieu khop
            ChoTask(tcView.MoKetQuaChoCaptureAsync(null, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12b_tracuu_man7_9tc.png"));

            // 12c. Ket qua trieu chung Muc 2 ("Non ra mau") -> banner do dam phan biet ro voi Muc 1, So cuu & QR
            ChoTask(tcView.MoKetQuaChoCaptureAsync(null, new[] { 15, 10 }));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12c_tracuu_man7_muc2.png"));

            // 12d. Ket qua khoa moi Than kinh - Dot quy ("Meo mieng, noi ngong dot ngot" + "Yeu hoac te liet dot ngot nua nguoi")
            ChoTask(tcView.MoKetQuaChoCaptureAsync(null, new[] { 34, 35 }));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12d_tracuu_man7_dotquy.png"));

            // 12e. Chi dung bo loc "Canh bao nguy co" (chua chon trieu chung) -> xep Muc 2 + ti le nguy co cao len dau, gan nhan canh bao
            ChoTask(tcView.MoKetQuaLocCanhBaoChoCaptureAsync());
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12e_tracuu_man7_loc_canhbao.png"));

            // 12f. Tim kiem "as" (khong tu sua / khong khop chuoi con trong Aspirin, Clarinase, Atorvastatin) -> in dung "Không tìm thấy kết quả phù hợp"
            ChoTask(tcView.MoKetQuaChoCaptureAsync("as", Array.Empty<int>()));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "12f_tracuu_man7_as_not_found.png"));

            // 14_man7_bs_ranh_du_vua. Man 7 voi bo loc "Muc Du & Vua" + "Bac si dang ranh"
            ChoTask(tcView.MoKetQuaBoLocBsRanhDuVuaChoCaptureAsync(new[] { 1, 2 }, chiDuVaVua: true, chiBsRanh: true));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "14_man7_bs_ranh_du_vua.png"));

            // 15_man8_sot_xuat_huyet_bs. Man 8 benh Sot xuat huyet Dengue (ID 14) -> xac minh chi co BS Truyen nhiem / Noi tong hop (khong con BS Noi tiet)
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(14, 0));
            Application.DoEvents();
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "15_man8_sot_xuat_huyet_bs.png"));

            // 15d_man8_daithaoduong_bs. Man 8 benh Dai thao duong typ 2 (ID 21) -> xac minh BS Noi tiet – Dai thao duong
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(21, 0));
            Application.DoEvents();
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "15d_man8_daithaoduong_bs.png"));

            // 16_man9_decolgen_sources. Man 9 Decolgen Forte -> xac minh An Khang / DHG / Long Chau + nhan thanh phan quoc te ro rang, khong dav.gov.vn
            tcView.MoChiTietThuocChoCapture(2, hoSoTrong: false);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "16_man9_decolgen_sources.png"));

            // 13e. Man 8 benh Dot quy (ID 25) -> kiem tra bac si BV Nhan dan 115 / Cho Ray / 175 va nguon Cleveland Clinic
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(25, 0));
            Application.DoEvents();
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "13e_tracuu_man8_dotquy_bs.png"));

            // 13. Man 8 Tab 0: Chi tiet benh (Chip trieu chung rong, Thuoc co duong ngan, Bac si cong khai & CCHN & khoa chat BV)
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(2, 0));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "13_tracuu_man8_tab0.png"));
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "13c_tracuu_man8_tab0_bottom.png"));

            // 13d. Man 8 benh Tieu hoa -> kiem tra bac si danh ba Vien Y Duoc hoc Dan toc co (Tong dai BV) & Khong co du lieu CCHN
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(9, 0));
            Application.DoEvents();
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "13d_tracuu_man8_tieuhoa_bs.png"));

            // 13b. Man 8 Tab 3: Nguon tham khao da xep theo thu tu Bo Y te -> Nha thuoc -> Bac si -> Quoc te, cuon khong vo hinh
            ChoTask(tcView.MoChiTietBenhChoCaptureAsync(2, 3));
            Application.DoEvents();
            tcView.CuonMan8XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "13b_tracuu_man8_tab3_nguon.png"));

            // 14. Man 9: Thuoc Augmentin voi ho so di ung Penicillin
            tcView.MoChiTietThuocChoCapture(5, hoSoTrong: false);
            Application.DoEvents();
            tcView.CuonMan9XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "14_tracuu_man9_thuoc_diung.png"));

            // 14b. Man 9: Omeprazol DHG 20mg -> mo thang trang Long Chau chinh xac
            tcView.MoChiTietThuocChoCapture(9, hoSoTrong: false);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "14b_tracuu_man9_omeprazol.png"));

            // 14c. Man 9: Thuoc Paracetamol voi ho so trong
            tcView.MoChiTietThuocChoCapture(1, hoSoTrong: true);
            Application.DoEvents();
            tcView.CuonMan9XuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "14c_tracuu_man9_thuoc_trong.png"));

            // 14d. Man 9: Thuoc Aspirin 81mg (kiem tra nguon da sua het 404)
            tcView.MoChiTietThuocChoCapture(13, hoSoTrong: false);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "14d_tracuu_man9_aspirin.png"));

            // 15. Man 6b: Khao sat nhanh Bottom + Top (sau khi cuon xuong roi cuon len lai de xac minh co C/D he lo & khong ho top)
            var ksView = new TrangKhaoSatNhanh(frm);
            frm.ChuyenNgayChoCapture(ksView, 5);
            ksView.DienMauChoCapture();
            Application.DoEvents();
            ksView.CuonXuongCuoiChoCapture();
            Chup(frm, Path.Combine(outDir, "15b_khaosat_man6b_bottom.png"));
            ksView.CuonLenDauSauKhiCuonChoCapture();
            Chup(frm, Path.Combine(outDir, "15_khaosat_man6b_top.png"));

            // 16. Tra cuu sau Khao sat nhanh (chi chip [Tu khao sat X] + banner vang vien ro 4 canh)
            var phieuDemo = new HealthClient.Services.PhieuKhaoSatNhanh
            {
                GioiTinh = "Nam",
                NamSinh = 1998,
                ChieuCaoCm = 168,
                CanNangKg = 62,
                MaNhomCoQuan = "hohap",
                TenNhomCoQuan = "Hô hấp",
                TrieuChungIds = new[] { 1, 2 },
                TenTrieuChungChon = new[] { "Ho khan, ho có đờm", "Sốt cao" },
                NhietDoC = 38.5m,
                ThoiGianKeoDai = "1–3 ngày",
                MucDoKhoChiu = "Vừa",
                BenhNenChon = new[] { "Dạ dày – tá tràng" },
                ThuocDangDung = "Omeprazol DHG 20mg",
                DiUngThuoc = "Penicillin",
                ThoiDiemTao = DateTime.Now
            };
            frm.PhieuKhaoSatGanNhat = phieuDemo;
            var tcAfterKs = new TrangTraCuu(frm);
            frm.ChuyenNgayChoCapture(tcAfterKs, 4);
            ChoTask(tcAfterKs.MoKetQuaChoCaptureAsync(null, new[] { 1, 2 }, tuKhaoSat: true));
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "16_tracuu_sau_khaosat.png"));

            // 17. Hop thoai Nhan tin bac si he thong ("0 / 200 tu" gon gang) & 17b trang thai khoa khi chua co bac si he thong
            var bacSiAoDemo = new HealthClient.Services.BacSiGoiYItem(
                99, "BS. Tư vấn Hô hấp (Quản trị viên công bố)", "Hô hấp",
                "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
                "Hệ thống Tra cứu Sức khỏe", "1900 9095 (Đường dây nóng Bộ Y tế – Mẫu)",
                "Không có dữ liệu", true, "28/11/2026", "Quản trị viên hệ thống",
                "https://moh.gov.vn/", "https://tracuu.medinet.org.vn",
                IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false);
            HopThoaiXemTruocGuiBacSi.ChupHopThoaiChoCapture(phieuDemo, Path.Combine(outDir, "17_hopthoai_guibacsi.png"), bacSiAoDemo);
            HopThoaiXemTruocGuiBacSi.ChupHopThoaiChoCapture(phieuDemo, Path.Combine(outDir, "17b_hopthoai_khoa_bacsi.png"), null);

            // 18. Hop thoai Thong bao chung khi khoa nhan tin bac si
            HopThoaiThongBao.ChupHopThoaiMauChoCapture(
                Path.Combine(outDir, "18_hopthoai_thongbao_khoachat.png"),
                "Khóa nhắn tin trực tiếp",
                "Bác sĩ TS.BS Đỗ Minh Hùng sử dụng số tổng đài công khai của Bệnh viện Đa khoa Tâm Anh TP.HCM để người dùng tự liên hệ.\n\nHệ thống chỉ mở nhắn tin trực tiếp với bác sĩ do quản trị viên thêm và công bố. Nếu chuyên khoa/bệnh này chưa có bác sĩ, vui lòng vào phần Báo lỗi / Góp ý gửi yêu cầu cho quản trị viên bổ sung.",
                LucideIconKind.Lock,
                AppTheme.Chinh,
                AppTheme.ChipXanh,
                "Đã hiểu");

            // 19. Man 10: Canh bao Muc 2 + So cuu + 4 thong tin QR y te
            HopThoaiCanhBaoYTe.ChupChoCapture(
                2,
                "Nôn ra máu",
                "1. Nằm nghiêng an toàn, kê cao đầu nhẹ.\n2. Tuyệt đối không ăn uống thêm bất cứ thứ gì.\n3. Giữ ấm cơ thể và nhanh chóng đến ngay khoa cấp cứu hoặc bệnh viện gần nhất.",
                frm.HoSoHienTai,
                Path.Combine(outDir, "19_man10_canhbao_qr.png"));

            // 19a. Man 10b: Hop thoai xac nhan Khan cap 115 (chong spam / xac nhan truoc khi bao dong Admin)
            HopThoaiXacNhanKhanCap115.ChupChoCapture(
                0,
                Path.Combine(outDir, "19a_xac_nhan_115.png"));

            // 19b. Hop thoai Ho tro Khan cap 115 tu nut sidebar (header do ruc + bo chon trieu chung/so cuu chung + 4 muc QR y te chuan ISO 18004)
            HopThoaiCanhBaoYTe.ChupKhanCap115ChoCapture(
                frm.HoSoHienTai,
                Path.Combine(outDir, "19b_khan_cap_115_qr.png"),
                $"• Đã gửi tín hiệu báo động đến quản trị viên lúc {DateTime.Now:HH:mm:ss} (Chống gửi lặp: tối đa 1 tín hiệu / 60 giây).",
                dsTrieuChungNguyHiem: frm.TraCuuService.LayTrieuChungNguyHiem(),
                outQrRawPngPath: Path.Combine(outDir, "qr_raw_test.png"));

            // 19c. Hop thoai Khan cap 115 tren khung man hinh laptop nho 1366x728 (co dinh chan trang + vung cuon, khong che khuat nut)
            HopThoaiCanhBaoYTe.ChupKhanCap115ChoCapture(
                frm.HoSoHienTai,
                Path.Combine(outDir, "19c_khan_cap_115_small_screen.png"),
                $"• Đã gửi tín hiệu báo động đến quản trị viên lúc {DateTime.Now:HH:mm:ss} (Chống gửi lặp: tối đa 1 tín hiệu / 60 giây).",
                overrideWorkArea: new Rectangle(0, 0, 1366, 728),
                dsTrieuChungNguyHiem: frm.TraCuuService.LayTrieuChungNguyHiem());

            // 19d. Khan cap 115 voi trieu chung "Non ra mau" (ID 15) + Ho so trong ("Chua co du lieu")
            HopThoaiCanhBaoYTe.ChupKhanCap115ChoCapture(
                HealthClient.Services.HoSoSucKhoeTomTat.TaoTrong("Trần Thị B"),
                Path.Combine(outDir, "19d_khan_cap_115_nonramau_empty_qr.png"),
                $"• Đã gửi tín hiệu báo động đến quản trị viên lúc {DateTime.Now:HH:mm:ss} (Chống gửi lặp: tối đa 1 tín hiệu / 60 giây).",
                dsTrieuChungNguyHiem: frm.TraCuuService.LayTrieuChungNguyHiem(),
                trieuChungMacDinhId: 15,
                outQrRawPngPath: Path.Combine(outDir, "qr_empty_raw_test.png"));

            // Stress test maximize -> restore -> switch tab -> quay lai Khao sat nhanh van giu thanh cuon doc
            frm.WindowState = FormWindowState.Maximized;
            Application.DoEvents();
            frm.WindowState = FormWindowState.Normal;
            Application.DoEvents();
            var ksView2 = new TrangKhaoSatNhanh(frm);
            frm.ChuyenNgayChoCapture(ksView2, 5);
            ksView2.DienMauChoCapture();
            Application.DoEvents();
            bool sbOk = ksView2.KiemTraThanhCuonDocSanSang();
            Console.WriteLine($"ScrollbarPersist={(sbOk ? "OK" : "FAIL")}");
            Chup(frm, Path.Combine(outDir, "15c_khaosat_after_resize_switch.png"));

            // ==================== CAC MAN HINH BO SUNG (NV1: 1.4 & 1.7) ====================

            // 20. Man 5: Lich su tra cuu & Lich su phien dang nhap (vai User -> KHONG thay menu Admin)
            var lsView = new TrangLichSu(frm, 0);
            frm.ChuyenNgayChoCapture(lsView, 6);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "20_man5_lichsu_tracuu.png"));

            lsView.ChonTabChoCapture(1);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "20b_man5_lichsu_phien.png"));

            // 21. Man 15: Ho so suc khoe, Nhac tai kham & The QR y te chuan ISO 18004
            var hsView = new TrangHoSoSucKhoe(frm);
            frm.ChuyenNgayChoCapture(hsView, 7);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "21_man15_hoso_qr.png"));

            // 23. Man 11: Bac si & Tu van (luoi toan chieu ngang, chat toan man hinh, danh ba tach biet)
            var bsUserView = new TrangBacSiTuVan(frm);
            frm.ChuyenNgayChoCapture(bsUserView, 8);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "23_man11_bacsi_user.png"));

            bsUserView.ChonCheDoChoCapture(0, moChat: true, moRongPhieu: false);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "23c_man11_bacsi_chat.png"));

            bsUserView.ChonCheDoChoCapture(1, moChat: false);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "23d_man11_danhba_benhvien.png"));

            // 24. Man 2, Man 3 & Am thanh Thong bao
            frm.DatCanhBaoDangNhapMoiMauChoCapture(new HealthShared.NewLoginAlertPayload("PC-TRAM-02", "192.168.1.35", DateTime.Now));
            var cdView = new TrangCaiDat(frm, 0);
            frm.ChuyenNgayChoCapture(cdView, 9);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "24_man2_caidat_thietbi.png"));

            cdView.ChonTabChoCapture(1);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "24b_man3a_caidat_tudangxuat.png"));

            cdView.ChonTabChoCapture(2);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "24d_caidat_amthanh.png"));
            cdView.CuonXuongGiaoDienChoCapture();
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "24d2_caidat_giaodien.png"));
            HopThoaiDemNguocDangXuat.ChupMauChoCapture(Path.Combine(outDir, "24c_man3b_demnguoc_30s.png"));

            // 11t. Man 16: Thong bao he thong kem nut Bat/Tat am thanh nhanh
            var tbListView = new TrangThongBaoHeThong(frm, frm.KhoThongBaoHeThong, "Nguyễn Văn A", "nguyenvana");
            frm.ChuyenNgayChoCapture(tbListView, 3);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "11_thongbao_amthanh.png"));

            // 25. Man 12: Hop thoai Bao loi / Gop y dinh kem tep
            HopThoaiBaoLoi.ChupMauChoCapture(frm, Path.Combine(outDir, "25_man12_baoloi_gopy.png"));

            // Chuyen vai tro ContentAdmin -> thay Quan tri noi dung & Thong bao, KHONG thay Phien toan HT / Tram 115
            frm.MoTrangChuNgayChoCapture("BS. Trần Thị B", "content01", "ContentAdmin", 2, tuCongQuanTri: true);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "22d_contentadmin_home.png"));

            var qtView = new TrangQuanTriNoiDung(frm, 0);
            frm.ChuyenNgayChoCapture(qtView, 10);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "22_man14_quantri_benh.png"));

            qtView.ChonTabChoCapture(4);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "22b_man14_quantri_faq.png"));

            qtView.ChonTabChoCapture(3);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "22c_man14_quantri_bacsi.png"));

            var bsAdminView = new TrangBacSiTuVan(frm);
            bsAdminView.ChonCheDoChoCapture(0, moChat: true, moRongPhieu: true);
            frm.ChuyenNgayChoCapture(bsAdminView, 8);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "23b_man11b_bacsi_contentadmin.png"));

            var tbAdminView = new TrangSoanThongBao(frm);
            frm.ChuyenNgayChoCapture(tbAdminView, 11);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "28_man16b_soan_thongbao.png"));

            // Chuyen vai tro SystemAdmin -> thay du muc quan tri tren Sidebar (an Bac si & Tu van)
            frm.MoTrangChuNgayChoCapture("Quản trị viên hệ thống", "admin01", "SystemAdmin", 1, tuCongQuanTri: true);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "26b_systemadmin_home.png"));

            var phienAdminView = new TrangPhienToanHeThong(frm);
            frm.ChuyenNgayChoCapture(phienAdminView, 12);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "26_man4_systemadmin_phien.png"));

            phienAdminView.ChonTabChoCapture(1);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "26c_man4_audit_log.png"));

            var cdAdminView = new TrangCaiDat(frm, 3);
            frm.ChuyenNgayChoCapture(cdAdminView, 9);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "24e_caidat_baomat_admin.png"));

            var tram115View = new TrangTramTruc115HoTro(frm, 0);
            frm.ChuyenNgayChoCapture(tram115View, 13);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "27_man13a_tramtruc115.png"));

            tram115View.ChonTabChoCapture(1);
            Application.DoEvents();
            Chup(frm, Path.Combine(outDir, "27b_man13b_hotro_hethong.png"));

            // Stress test doi kich thuoc nho nhat -> khoi phuc -> chuyen tab khong loi
            frm.Size = new Size(320, 220);
            Application.DoEvents();
            frm.Size = new Size(1160, 710);
            Application.DoEvents();
            Console.WriteLine("StressResize=OK");

            frm.Close();
        }

        private static void Chup(FrmVo frm, string path)
        {
            Application.DoEvents();
            using var bmp = new Bitmap(Math.Max(1, frm.Width), Math.Max(1, frm.Height), PixelFormat.Format32bppArgb);
            frm.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));

            using (var g = Graphics.FromImage(bmp))
            {
                void DrawOverlay(Control overlay)
                {
                    if (!overlay.Visible || overlay.Width <= 0 || overlay.Height <= 0) return;
                    using var ovBmp = new Bitmap(overlay.Width, overlay.Height, PixelFormat.Format32bppArgb);
                    overlay.DrawToBitmap(ovBmp, new Rectangle(0, 0, overlay.Width, overlay.Height));
                    Point ovScreen = overlay.PointToScreen(Point.Empty);
                    g.DrawImageUnscaled(ovBmp, ovScreen.X - frm.Left, ovScreen.Y - frm.Top);
                }

                foreach (Control overlay in frm.OverlayHienThiHienTai()) DrawOverlay(overlay);
            }

            bmp.Save(path, ImageFormat.Png);
            Console.WriteLine($"Captured {Path.GetFileName(path)}");
        }

        private static void HienLoiChung(Exception? ex)
        {
            string chiTiet = ex == null ? "Không xác định" : ex.Message;
            MessageBox.Show(
                $"Đã xảy ra sự cố thao tác:\n{chiTiet}\n\nVui lòng thử lại thao tác.",
                "Thông báo",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}
