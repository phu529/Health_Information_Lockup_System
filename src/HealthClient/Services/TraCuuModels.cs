using System.Text;

namespace HealthClient.Services;

public enum KieuSapXepTraCuu
{
    MucKhopGiamDan,
    PhoBienNhat,
    MoiNhat,
    TenBenhAZ
}

public sealed record NguonThamKhaoUrl(
    string TenHienThi,
    string Url,
    string PhanLoai);

public sealed record NhomCoQuanItem(
    string Ma,
    string Ten,
    string MoTaNgan,
    string[] TrieuChungTieuBieu);

public sealed record TrieuChungItem(
    int Id,
    string MaNhom,
    string Ten,
    string MoTa,
    int MucNguyHiem,
    string HuongDanSoCuu,
    string[] TuDongNghia);

public sealed record ThuocThamKhaoItem(
    int Id,
    string TenThuoc,
    string HoatChat,
    string DangBaoChe,
    string CongDung,
    string ChongChiDinh,
    string LuuY,
    bool CanKeDon,
    string[] TuKhoaDiUng,
    string PhanUngDiUngCoTheGap,
    string CanhBaoBenhNen,
    string[] TuKhoaBenhNenCanhBao,
    string Nguon,
    string NgayTruyCap,
    NguonThamKhaoUrl[] DanhSachNguon);

public sealed record BacSiGoiYItem(
    int Id,
    string HoTen,
    string ChuyenKhoa,
    string ChucVu,
    string NoiCongTac,
    string SoDienThoaiCongKhai,
    string SoCchn,
    bool DangRanh,
    string NgayDoiChieu,
    string Nguon,
    string LinkDatKham,
    string LinkTraCuuCchn,
    bool IsPublished = true,
    bool LaBacSiAoHeThong = false,
    bool CoSoCchnCongKhai = false,
    int[]? BenhPhuHopIds = null,
    string? TaiKhoanPhuTrach = null)
{
    public bool HopLeNhanPhieu =>
        IsPublished &&
        LaBacSiAoHeThong;
}

public sealed record DanhBaBenhVienItem(
    int Id,
    string TenBenhVien,
    string ChuyenKhoa,
    string KhuVuc,
    string SoTongDai,
    string TrangWeb);

public sealed record BenhLyItem(
    int Id,
    string MaNhom,
    string TenNhom,
    string TenBenh,
    string MaIcd,
    string MucDoPhoBien,
    int DiemPhoBien,
    DateTime NgayCapNhat,
    string TongQuan,
    string NguyenNhan,
    string PhongNgua,
    string KhiNaoDiKham,
    int SoTrieuChungDu,
    int[] TrieuChungIds,
    int[] ThuocIds,
    string ChuyenKhoa,
    string Nguon,
    string NgayTruyCap,
    NguonThamKhaoUrl[] DanhSachNguon,
    bool TuServer = false);

public sealed record KetQuaTraCuuBenh(
    BenhLyItem Benh,
    int SoKhop,
    int SoDu,
    int TongTrieuChungBenh,
    int NhomMuc,
    double TyLe,
    double DoPhu,
    string NhanMucDu,
    int MucNguyHiemMax,
    string[] ThuocKhopTen,
    int MucNguyHiemBenhMax = 0,
    int SoTrieuChungNguyCo = 0,
    double TyLeTrieuChungNguyCo = 0.0,
    bool CoBacSiTuVanRanh = false,
    bool CoThuocKhongKeDon = false)
{
    public string NhanKhopHienThi => $"Khớp {SoKhop}/{SoDu} – {NhanMucDu}";

    public string ChuThichKhop =>
        SoKhop >= SoDu
            ? $"Đã đạt/vượt mức tối thiểu {SoDu} triệu chứng (khớp {SoKhop}/{TongTrieuChungBenh} triệu chứng của bệnh)."
            : $"Khớp {SoKhop}/{SoDu} ngưỡng tối thiểu ({SoKhop}/{TongTrieuChungBenh} triệu chứng của bệnh).";
}

public enum MucDoiChieuDiUng
{
    TrungDiUng,
    ChuaGhiNhanTrungTrucTiep,
    ChuaCoDuLieu
}

public sealed record KetQuaDoiChieuThuoc(
    MucDoiChieuDiUng Muc,
    string TieuDe,
    string NoiDung,
    string ChiTietHoSo,
    string PhanUngHoacRuiRo,
    string KhuyenNghiHanhDong,
    string[] ChiTietDaKiemTra);

public sealed class HoSoSucKhoeTomTat
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string GioiTinh { get; set; } = string.Empty;
    public int? NamSinh { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    public string NhomMau { get; set; } = string.Empty;
    public string DiUngThuoc { get; set; } = string.Empty;
    public string BenhNen { get; set; } = string.Empty;
    public string ThuocDangDung { get; set; } = string.Empty;
    public string LienHeKhanCap { get; set; } = string.Empty;
    public bool NguonTuServer { get; set; }

    public bool DaKhaiBao =>
        !string.IsNullOrWhiteSpace(DiUngThuoc) ||
        !string.IsNullOrWhiteSpace(BenhNen) ||
        !string.IsNullOrWhiteSpace(ThuocDangDung);

    public static HoSoSucKhoeTomTat TaoMauXemTruoc(string? hoTen = null, string? email = null) => new()
    {
        HoTen = string.IsNullOrWhiteSpace(hoTen) ? "Nguyễn Văn A" : hoTen.Trim(),
        Email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim(),
        GioiTinh = "Nam",
        NamSinh = 1998,
        ChieuCaoCm = 168,
        CanNangKg = 62,
        NhomMau = "O+",
        DiUngThuoc = "Penicillin",
        BenhNen = "Dạ dày – tá tràng",
        ThuocDangDung = "Omeprazol 20mg",
        LienHeKhanCap = "0908 765 432 (Gia đình – Mẫu)",
        NguonTuServer = false
    };

    public static HoSoSucKhoeTomTat TaoTrong(string? hoTen = null, string? email = null) => new()
    {
        HoTen = string.IsNullOrWhiteSpace(hoTen) ? "Người dùng" : hoTen.Trim(),
        Email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim()
    };
}

public sealed class PhieuKhaoSatNhanh
{
    public long? SurveyId { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public int NamSinh { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    public bool? DangMangThaiChoConBu { get; set; }
    public string MaNhomCoQuan { get; set; } = string.Empty;
    public string TenNhomCoQuan { get; set; } = string.Empty;
    public int[] TrieuChungIds { get; set; } = Array.Empty<int>();
    public string[] TenTrieuChungChon { get; set; } = Array.Empty<string>();
    public decimal? NhietDoC { get; set; }
    public string ThoiGianKeoDai { get; set; } = string.Empty;
    public string MucDoKhoChiu { get; set; } = string.Empty;
    public string[] BenhNenChon { get; set; } = Array.Empty<string>();
    public string? TienSuPhauThuat { get; set; }
    public string? ThuocDangDung { get; set; }
    public string? DiUngThuoc { get; set; }
    public string? DiUngKhac { get; set; }
    public string? HutThuocLa { get; set; }
    public string? RuouBia { get; set; }
    public string? GhiChuThem { get; set; }
    public DateTime ThoiDiemTao { get; set; } = DateTime.Now;
    public string? GoiYThamKhao { get; set; }
    public string TrangThaiServer { get; set; } = string.Empty;

    private static string GiaTriHoacChuaCo(string? val) =>
        string.IsNullOrWhiteSpace(val) ? "Chưa có dữ liệu" : val.Trim();

    public string TaoTomTatSauPhan()
    {
        int tuoi = Math.Max(0, DateTime.Now.Year - NamSinh);
        string chieuCao = ChieuCaoCm.HasValue ? $"{ChieuCaoCm:0.#} cm" : "Chưa có dữ liệu";
        string canNang = CanNangKg.HasValue ? $"{CanNangKg:0.#} kg" : "Chưa có dữ liệu";
        string thaiKy = string.Equals(GioiTinh, "Nữ", StringComparison.OrdinalIgnoreCase)
            ? (DangMangThaiChoConBu == true ? " · Mang thai/cho con bú: Có" : " · Mang thai/cho con bú: Không")
            : string.Empty;
        string nhietDo = NhietDoC.HasValue ? $" ({NhietDoC:0.0} °C)" : string.Empty;
        string benhNen = BenhNenChon.Length > 0 ? string.Join(", ", BenhNenChon) : "Chưa có dữ liệu";
        string goiY = string.IsNullOrWhiteSpace(GoiYThamKhao) ? "Chưa có dữ liệu" : GoiYThamKhao;

        var sb = new StringBuilder();
        sb.AppendLine($"• A. Thông tin chung: {GioiTinh}, {tuoi} tuổi (sinh {NamSinh}) · Cao: {chieuCao} · Nặng: {canNang}{thaiKy}");
        sb.AppendLine($"• B. Triệu chứng chính: Nhóm {TenNhomCoQuan} · {string.Join(", ", TenTrieuChungChon)}{nhietDo}");
        sb.AppendLine($"• C. Thời gian & mức độ: {ThoiGianKeoDai} · Mức độ {MucDoKhoChiu}");
        sb.AppendLine($"• D. Tiền sử & bệnh nền: {benhNen} · Phẫu thuật: {GiaTriHoacChuaCo(TienSuPhauThuat)}");
        sb.AppendLine($"• E. Thuốc & dị ứng: Thuốc: {GiaTriHoacChuaCo(ThuocDangDung)} · Dị ứng thuốc: {GiaTriHoacChuaCo(DiUngThuoc)} · Dị ứng khác: {GiaTriHoacChuaCo(DiUngKhac)}");
        sb.AppendLine($"• F. Thói quen & ghi chú: Hút thuốc: {GiaTriHoacChuaCo(HutThuocLa)} · Rượu bia: {GiaTriHoacChuaCo(RuouBia)} · Ghi chú: {GiaTriHoacChuaCo(GhiChuThem)}");
        sb.Append($"• Gợi ý tham khảo: {goiY} (Lúc {ThoiDiemTao:dd/MM/yyyy HH:mm})");
        return sb.ToString();
    }
}

public sealed record KetQuaTraCuuTongHop(
    List<KetQuaTraCuuBenh> KetQua,
    List<ThuocThamKhaoItem> ThuocKhopTuKhoa,
    string? GhiChuDongNghia,
    List<TrieuChungItem> GoiYPheu,
    int MucNguyHiemCaoNhat,
    bool DaKetNoiServerTcp,
    string ThongBaoNguonDuLieu,
    int SoBenhAnDoLocDuVua = 0);
