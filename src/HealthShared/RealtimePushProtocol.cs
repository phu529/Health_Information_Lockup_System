namespace HealthShared;

public static class RealtimeCommands
{
    public const string FaqList = "FAQ_LIST";
    public const string UploadBegin = "UPLOAD_BEGIN";
    public const string UploadChunk = "UPLOAD_CHUNK";
    public const string UploadEnd = "UPLOAD_END";
}

public sealed record FaqListRequestPayload(string? TuKhoa = null);

public sealed record FaqItemDto(
    int Id,
    string Nhom,
    string CauHoi,
    string CauTraLoi,
    bool DongBoTrangDau = true);

public sealed record UploadBeginPayload(
    string FileId,
    string? TenFile,
    long TongByte,
    int SoKhoi,
    string PhanLoai,
    string MoTa);

public sealed record UploadChunkPayload(
    string FileId,
    int ChiSo,
    string DuLieuBase64);

public sealed record UploadEndPayload(string FileId);

public sealed record BaoLoiTicketDto(
    long Id,
    string NguoiGui,
    string PhanLoai,
    string MoTa,
    string? TenTep,
    string KichThuoc,
    string? DuongDanTep,
    string TrangThai,
    DateTime ThoiGianGui);
