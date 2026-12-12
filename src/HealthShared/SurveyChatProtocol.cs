namespace HealthShared;

public static class SurveyChatCommands
{
    public const string DoctorStatus = "DOCTOR_STATUS";
    public const string DoctorStatusPush = "DOCTOR_STATUS_PUSH";
}

public sealed record DoctorStatusRequestPayload(
    string TrangThai,
    int DoctorId = 0);

public sealed record DoctorStatusPushPayload(
    int DoctorId,
    bool DangRanh);

public sealed record ChatRecvPayload(
    long TinNhanId,
    int DoctorId,
    string ChuyenKhoa,
    int UserId,
    string TenDangNhap,
    string HoTen,
    string NguoiGui,
    bool LaBenhNhan,
    string NoiDung,
    DateTime ThoiGian,
    QuickSurveyDto? PhieuKhaoSat = null);
