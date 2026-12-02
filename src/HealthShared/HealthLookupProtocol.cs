namespace HealthShared;

public static class LookupCommands
{
    public const string CatalogGet = "CATALOG_GET";
    public const string Search = "SEARCH";
    public const string SearchSymptoms = "SEARCH_SYMPTOMS";
    public const string GetDetail = "GET_DETAIL";
    public const string GetMedicine = "GET_MEDICINE";
    public const string SurveySubmit = "SURVEY_SUBMIT";
    public const string SurveyGetLatest = "SURVEY_GET_LATEST";
    public const string ChatSend = "CHAT_SEND";
    public const string ChatRecv = "CHAT_RECV";
    public const string EmergencyAlert = "EMERGENCY_ALERT";
    public const string EmergencyPush = "EMERGENCY_PUSH";
    public const string BroadcastList = "BROADCAST_LIST";
    public const string BroadcastSend = "BROADCAST_SEND";
    public const string Broadcast = "BROADCAST";
}

public sealed record ReferenceLinkDto(
    string TenHienThi,
    string Url,
    string PhanLoai);

public sealed record SpecialtyDto(
    string Ma,
    string Ten,
    string MoTaNgan,
    string[] TrieuChungTieuBieu);

public sealed record SymptomDto(
    int Id,
    string MaNhom,
    string Ten,
    string MoTa,
    int MucNguyHiem,
    string HuongDanSoCuu,
    string[] TuDongNghia);

public sealed record MedicineSummaryDto(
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
    ReferenceLinkDto[] DanhSachNguon);

public sealed record DoctorDto(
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
    bool IsPublished,
    bool LaBacSiAoHeThong,
    bool CoSoCchnCongKhai,
    int[]? BenhPhuHopIds);

public sealed record CatalogResponsePayload(
    SpecialtyDto[] NhomCoQuan,
    SymptomDto[] TrieuChung);

public sealed record SearchRequestPayload(
    string? Keyword,
    int[]? SymptomIds = null,
    string? CategoryCode = null,
    string SortBy = "MucKhopGiamDan",
    bool OnlySufficientOrMedium = false,
    bool OnlyEmergency = false,
    bool OnlyOtc = false,
    bool OnlyAvailableDoctor = false);

public sealed record SearchDiseaseItemDto(
    int Id,
    string MaNhom,
    string TenNhom,
    string TenBenh,
    string MaIcd,
    string MucDoPhoBien,
    int DiemPhoBien,
    DateTime NgayCapNhat,
    string TongQuan,
    string KhiNaoDiKham,
    int SoTrieuChungDu,
    int TongTrieuChungBenh,
    int[] TrieuChungIds,
    int[] ThuocIds,
    string ChuyenKhoa,
    string Nguon,
    string NgayTruyCap,
    int SoKhop,
    int NhomMuc,
    double TyLe,
    double DoPhu,
    string NhanMucDu,
    int MucNguyHiemMax,
    int MucNguyHiemBenhMax,
    int SoTrieuChungNguyCo,
    double TyLeTrieuChungNguyCo,
    string[] ThuocKhopTen,
    bool CoBacSiTuVanRanh,
    bool CoThuocKhongKeDon);

public sealed record SearchResponsePayload(
    SearchDiseaseItemDto[] KetQua,
    MedicineSummaryDto[] ThuocKhopTuKhoa,
    string? GhiChuDongNghia,
    SymptomDto[] GoiYPheu,
    int MucNguyHiemCaoNhat,
    int SoBenhAnDoLocDuVua,
    DoctorDto? BacSiHopLeMacDinh);

public sealed record GetDetailRequestPayload(int DiseaseId);

public sealed record DiseaseDetailDto(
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
    ReferenceLinkDto[] DanhSachNguon);

public sealed record GetDetailResponsePayload(
    DiseaseDetailDto Benh,
    MedicineSummaryDto[] ThuocLienQuan,
    DoctorDto[] BacSiLienQuan);

public sealed record GetMedicineRequestPayload(int MedicineId);

public sealed record SurveySubmitPayload(
    string GioiTinh,
    int NamSinh,
    decimal? ChieuCaoCm,
    decimal? CanNangKg,
    bool? DangMangThaiChoConBu,
    string MaNhomCoQuan,
    string TenNhomCoQuan,
    int[] TrieuChungIds,
    decimal? NhietDoC,
    string ThoiGianKeoDai,
    string MucDoKhoChiu,
    string[]? BenhNenChon,
    string? TienSuPhauThuat,
    string? ThuocDangDung,
    string? DiUngThuoc,
    string? DiUngKhac,
    string? HutThuocLa,
    string? RuouBia,
    string? GhiChuThem);

public sealed record QuickSurveyDto(
    long SurveyId,
    string GioiTinh,
    int NamSinh,
    decimal? ChieuCaoCm,
    decimal? CanNangKg,
    bool? DangMangThaiChoConBu,
    string MaNhomCoQuan,
    string TenNhomCoQuan,
    int[] TrieuChungIds,
    string[] TenTrieuChungChon,
    decimal? NhietDoC,
    string ThoiGianKeoDai,
    string MucDoKhoChiu,
    string[] BenhNenChon,
    string? TienSuPhauThuat,
    string? ThuocDangDung,
    string? DiUngThuoc,
    string? DiUngKhac,
    string? HutThuocLa,
    string? RuouBia,
    string? GhiChuThem,
    string GoiYThamKhao,
    DateTime NgayTao);

public sealed record SurveySubmitResponsePayload(
    long SurveyId,
    string GoiYThamKhao,
    SearchDiseaseItemDto[] BenhGoiY);

public sealed record ChatSendPayload(
    int DoctorId,
    string ChuyenKhoa,
    string NoiDung,
    bool DinhKemKhaoSat,
    long? SurveyId = null);

public sealed record ChatSendResponsePayload(
    long TinNhanId,
    string TenBacSi,
    bool BacSiDangRanh,
    long? SurveyIdDinhKem,
    string TrangThai);

public sealed record EmergencyAlertPayload(
    string TrieuChung,
    int Muc);

public sealed record EmergencyPushPayload(
    long AlertId,
    int UserId,
    string TenDangNhap,
    string HoTen,
    string TrieuChung,
    int Muc,
    DateTime ThoiGian,
    string? NhomMau,
    string? DiUng,
    string? BenhNen,
    string? ThuocDangDung,
    string? SoDienThoaiNguoiThan,
    string? LienHeKhanCap,
    string? DiaChiHienTai);

public sealed record BroadcastSendPayload(
    string Loai,
    string TieuDe,
    string NoiDung,
    bool UuTienCao = true);

public sealed record BroadcastItemDto(
    long ThongBaoId,
    string Loai,
    string TieuDe,
    string NoiDung,
    bool UuTienCao,
    DateTime ThoiGianPhat);
