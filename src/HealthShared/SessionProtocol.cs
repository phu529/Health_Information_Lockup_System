namespace HealthShared;

public static class SessionCommands
{
    public const string ListSessions = "LIST_SESSIONS";
    public const string ForceLogout = "FORCE_LOGOUT";
    public const string ForceLogoutOthers = "FORCE_LOGOUT_OTHERS";
    public const string Logout = "LOGOUT";
    public const string NewLoginAlert = "NEW_LOGIN_ALERT";
    public const string ForcedLogoutNotice = "FORCED_LOGOUT_NOTICE";
}

public sealed record ListSessionsRequestPayload(int? UserId = null);

public sealed record SessionInfoPayload(
    string SessionId,
    string TenMay,
    string HeDieuHanh,
    string DiaChiIP,
    DateTime ThoiGianDangNhap,
    bool LaThietBiNay);

public sealed record ForceLogoutPayload(
    string SessionId,
    string? LyDo = null);

public sealed record NewLoginAlertPayload(
    string TenMay,
    string DiaChiIP,
    DateTime ThoiGian);

public sealed record ForcedLogoutNoticePayload(
    string LyDo);
