using System.Data;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer.Network;

internal static class ReminderRoutes
{
    public const string ListCommand = "REMINDER_LIST";
    public const string CreateCommand = "REMINDER_CREATE";
    public const string UpdateCommand = "REMINDER_UPDATE";
    public const string CancelCommand = "REMINDER_CANCEL";
    public const string PushCommand = "REMINDER_PUSH";

    private sealed record CreateReminderRequest(
        string? UserTenDangNhap,
        string? HoTenUser,
        string? CreatedByUsername,
        DateTime ThoiGian,
        string? TieuDe,
        string? DiaDiem,
        string? NguonTao = null,
        string? TenBacSi = null);

    private sealed record UpdateReminderRequest(
        long Id,
        string? UserTenDangNhap = null,
        DateTime? ThoiGian = null,
        string? TieuDe = null,
        string? DiaDiem = null,
        string? TrangThai = null);

    private sealed record CancelReminderRequest(
        long Id,
        string? UserTenDangNhap = null);

    internal sealed record ReminderWireItem(
        long Id,
        DateTime ThoiGian,
        string TieuDe,
        string DiaDiem,
        bool DaThongBao,
        bool DaHoanThanh,
        string UserTenDangNhap,
        string HoTenUser,
        string CreatedByUsername,
        string NguonTao,
        string TenBacSi,
        string TrangThai,
        DateTime UpdatedAtUtc);

    // Luồng Lịch nhắc tái khám: xem, tạo, cập nhật và hủy lịch hẹn (đồng bộ realtime khi bác sĩ đặt lịch cho bệnh nhân).
    public static void Register(
        RequestRouter router,
        DatabaseHelper dbHelper,
        TcpServer tcpServer)
    {
        router.Register(ListCommand, (s, r, ct) => ListAsync(s, r, dbHelper, ct));
        router.Register(CreateCommand, (s, r, ct) => CreateAsync(s, r, dbHelper, tcpServer, ct));
        router.Register(UpdateCommand, (s, r, ct) => UpdateAsync(s, r, dbHelper, tcpServer, ct));
        router.Register(CancelCommand, (s, r, ct) => CancelAsync(s, r, dbHelper, tcpServer, ct));
    }

    private static async Task<BaseResponse> ListAsync(
        ClientSession session,
        BaseRequest request,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        if (session.UserId is not int userId)
            return ChuaDangNhap(request.Command);

        bool isStaff = UserRoles.CanManageContent(session.Role);
        var list = new List<ReminderWireItem>();

        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using var cmd = conn.CreateCommand();
        cmd.CommandText = isStaff
            ? """
              SELECT TOP 200
                     n.NhacNhoID, n.ThoiGianNhac, n.TieuDe, ISNULL(n.NoiDung, N''),
                     n.TrangThai, ISNULL(n.ThoiGianXacNhan, n.NgayTao),
                     un.TenDangNhap, ISNULL(un.HoTen, un.TenDangNhap),
                     ut.TenDangNhap, ISNULL(ut.HoTen, ut.TenDangNhap), ut.VaiTro
              FROM dbo.NhacNho n
              INNER JOIN dbo.Users un ON un.UserID = n.NguoiNhanID
              INNER JOIN dbo.Users ut ON ut.UserID = n.NguoiTaoID
              WHERE ut.VaiTro <> 'User'
              ORDER BY n.ThoiGianNhac DESC, n.NhacNhoID DESC;
              """
            : """
              SELECT TOP 200
                     n.NhacNhoID, n.ThoiGianNhac, n.TieuDe, ISNULL(n.NoiDung, N''),
                     n.TrangThai, ISNULL(n.ThoiGianXacNhan, n.NgayTao),
                     un.TenDangNhap, ISNULL(un.HoTen, un.TenDangNhap),
                     ut.TenDangNhap, ISNULL(ut.HoTen, ut.TenDangNhap), ut.VaiTro
              FROM dbo.NhacNho n
              INNER JOIN dbo.Users un ON un.UserID = n.NguoiNhanID
              INNER JOIN dbo.Users ut ON ut.UserID = n.NguoiTaoID
              WHERE n.NguoiNhanID = @UserID OR n.NguoiTaoID = @UserID
              ORDER BY n.ThoiGianNhac DESC, n.NhacNhoID DESC;
              """;
        if (!isStaff)
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
            list.Add(ReadWireItem(r));

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách lịch nhắc tái khám thành công.",
            ProtocolHelper.SerializeData(list));
    }

    private static async Task<BaseResponse> CreateAsync(
        ClientSession session,
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int actorId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu dữ liệu tạo lịch nhắc.");

        CreateReminderRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<CreateReminderRequest>(request.Payload); } catch { }
        if (dto is null || string.IsNullOrWhiteSpace(dto.TieuDe))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tiêu đề lịch nhắc không được để trống.");

        bool isStaff = UserRoles.CanManageContent(session.Role);
        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        int recipientId = actorId;
        if (!string.IsNullOrWhiteSpace(dto.UserTenDangNhap))
        {
            using var uCmd = conn.CreateCommand();
            uCmd.CommandText = "SELECT UserID FROM dbo.Users WHERE TenDangNhap = @Uname AND IsActive = 1;";
            uCmd.Parameters.Add("@Uname", SqlDbType.NVarChar, 50).Value = dto.UserTenDangNhap.Trim();
            object? found = await uCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (found is not int targetUid)
                return RequestRouter.Reply(request.Command, ErrorCode.NotFound, $"Không tìm thấy tài khoản '{dto.UserTenDangNhap.Trim()}'.");

            if (!isStaff && targetUid != actorId)
                return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn chỉ có thể đặt lịch nhắc cho chính tài khoản của mình.");

            recipientId = targetUid;
        }

        string tieuDe = dto.TieuDe.Trim();
        if (tieuDe.Length > 200) tieuDe = tieuDe[..200];
        string diaDiem = string.IsNullOrWhiteSpace(dto.DiaDiem) ? string.Empty : dto.DiaDiem.Trim();
        if (diaDiem.Length > 1000) diaDiem = diaDiem[..1000];

        DateTime utcTime = NormalizeToUtc(dto.ThoiGian);

        int newId;
        using (var insCmd = conn.CreateCommand())
        {
            insCmd.CommandText = """
                INSERT INTO dbo.NhacNho
                    (NguoiTaoID, NguoiNhanID, TieuDe, NoiDung, LoaiNhacNho, ThoiGianNhac, LapLai, TrangThai, ThoiGianXacNhan)
                OUTPUT INSERTED.NhacNhoID
                VALUES
                    (@TaoID, @NhanID, @TieuDe, @NoiDung, 'TaiKham', @ThoiGian, 'MotLan', N'Chờ nhắc', SYSUTCDATETIME());
                """;
            insCmd.Parameters.Add("@TaoID", SqlDbType.Int).Value = actorId;
            insCmd.Parameters.Add("@NhanID", SqlDbType.Int).Value = recipientId;
            insCmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = tieuDe;
            insCmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, 1000).Value = string.IsNullOrEmpty(diaDiem) ? DBNull.Value : diaDiem;
            insCmd.Parameters.Add("@ThoiGian", SqlDbType.DateTime2).Value = utcTime;

            newId = Convert.ToInt32(await insCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
        }

        await dbHelper.WriteAuditLogAsync(
            actorId, "REMINDER_CREATE", "NhacNho", newId.ToString(),
            $"Đặt lịch nhắc #{newId}: {tieuDe} (UserID={recipientId})",
            session.DiaChiClient?.ToString(), true, ct).ConfigureAwait(false);

        var createdItem = await GetByIdAsync(conn, newId, ct).ConfigureAwait(false);
        if (createdItem is not null)
            await PushReminderEventAsync(tcpServer, "Create", createdItem, recipientId, actorId, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã lưu lịch nhắc tái khám lên máy chủ.",
            createdItem is null ? string.Empty : ProtocolHelper.SerializeData(createdItem));
    }

    private static async Task<BaseResponse> UpdateAsync(
        ClientSession session,
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int actorId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin REMINDER_UPDATE.");

        UpdateReminderRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<UpdateReminderRequest>(request.Payload); } catch { }
        if (dto is null || dto.Id <= 0 || dto.Id > int.MaxValue)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Mã lịch nhắc không hợp lệ.");

        int reminderId = (int)dto.Id;
        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var ownership = await GetOwnershipAsync(conn, reminderId, ct).ConfigureAwait(false);
        if (ownership is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy lịch nhắc cần cập nhật.");

        // Phân quyền sửa lịch: lịch do bác sĩ tạo thì người dùng không được tự ý đổi giờ/tiêu đề/địa điểm, còn lịch cá nhân tự tạo thì user tự sửa được.
        bool isDoctorReminder = !string.Equals(ownership.Value.CreatorRole, UserRoles.User, StringComparison.OrdinalIgnoreCase);
        bool isStaff = UserRoles.CanManageContent(session.Role);
        bool isMutatingSchedule = dto.ThoiGian.HasValue || !string.IsNullOrWhiteSpace(dto.TieuDe) || dto.DiaDiem is not null;

        if (isDoctorReminder)
        {
            if (!isStaff && (actorId != ownership.Value.NguoiNhanId || isMutatingSchedule))
                return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Lịch tái khám do bác sĩ đặt — chỉ bác sĩ mới có quyền đổi giờ hoặc chỉnh sửa.");
        }
        else if (actorId != ownership.Value.NguoiTaoId)
        {
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn không có quyền sửa lịch nhắc cá nhân này.");
        }

        string? newTitle = string.IsNullOrWhiteSpace(dto.TieuDe) ? null : dto.TieuDe.Trim();
        if (newTitle is { Length: > 200 }) newTitle = newTitle[..200];

        string? newPlace = dto.DiaDiem is null ? null : dto.DiaDiem.Trim();
        if (newPlace is { Length: > 1000 }) newPlace = newPlace[..1000];

        DateTime? newUtc = dto.ThoiGian.HasValue ? NormalizeToUtc(dto.ThoiGian.Value) : null;
        string? newDbStatus = string.IsNullOrWhiteSpace(dto.TrangThai) ? null : MapStatusToDb(dto.TrangThai);

        using (var updCmd = conn.CreateCommand())
        {
            updCmd.CommandText = """
                UPDATE dbo.NhacNho
                SET TieuDe = COALESCE(@TieuDe, TieuDe),
                    NoiDung = CASE WHEN @HasDiaDiem = 1 THEN @NoiDung ELSE NoiDung END,
                    ThoiGianNhac = COALESCE(@ThoiGian, ThoiGianNhac),
                    TrangThai = COALESCE(@TrangThai, TrangThai),
                    ThoiGianXacNhan = SYSUTCDATETIME()
                WHERE NhacNhoID = @Id;
                """;
            updCmd.Parameters.Add("@Id", SqlDbType.Int).Value = reminderId;
            updCmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = (object?)newTitle ?? DBNull.Value;
            updCmd.Parameters.Add("@HasDiaDiem", SqlDbType.Bit).Value = newPlace is not null;
            updCmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, 1000).Value = string.IsNullOrEmpty(newPlace) ? DBNull.Value : newPlace;
            updCmd.Parameters.Add("@ThoiGian", SqlDbType.DateTime2).Value = (object?)newUtc ?? DBNull.Value;
            updCmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = (object?)newDbStatus ?? DBNull.Value;

            await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await dbHelper.WriteAuditLogAsync(
            actorId, "REMINDER_UPDATE", "NhacNho", reminderId.ToString(),
            $"Cập nhật lịch nhắc #{reminderId} ({newDbStatus ?? "Giữ trạng thái"})",
            session.DiaChiClient?.ToString(), true, ct).ConfigureAwait(false);

        string pushAction = (isDoctorReminder && isStaff && isMutatingSchedule)
            ? "Update"
            : (isMutatingSchedule ? "SelfUpdate" : "StatusUpdate");
        var updatedItem = await GetByIdAsync(conn, reminderId, ct).ConfigureAwait(false);
        if (updatedItem is not null)
            await PushReminderEventAsync(tcpServer, pushAction, updatedItem, ownership.Value.NguoiNhanId, ownership.Value.NguoiTaoId, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Đã cập nhật lịch nhắc tái khám.",
            updatedItem is null ? string.Empty : ProtocolHelper.SerializeData(updatedItem));
    }

    private static async Task<BaseResponse> CancelAsync(
        ClientSession session,
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (session.UserId is not int actorId)
            return ChuaDangNhap(request.Command);

        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin REMINDER_CANCEL.");

        CancelReminderRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<CancelReminderRequest>(request.Payload); } catch { }
        if (dto is null || dto.Id <= 0 || dto.Id > int.MaxValue)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Mã lịch nhắc không hợp lệ.");

        int reminderId = (int)dto.Id;
        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var ownership = await GetOwnershipAsync(conn, reminderId, ct).ConfigureAwait(false);
        if (ownership is null)
            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy lịch nhắc cần hủy.");

        bool isDoctorReminder = !string.Equals(ownership.Value.CreatorRole, UserRoles.User, StringComparison.OrdinalIgnoreCase);
        bool isStaff = UserRoles.CanManageContent(session.Role);
        if (isDoctorReminder && !isStaff)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Lịch tái khám do bác sĩ đặt — chỉ bác sĩ mới có quyền hủy.");
        if (!isDoctorReminder && actorId != ownership.Value.NguoiTaoId)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Bạn không có quyền hủy lịch nhắc cá nhân này.");

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                UPDATE dbo.NhacNho
                SET TrangThai = N'Đã hủy',
                    ThoiGianXacNhan = SYSUTCDATETIME()
                WHERE NhacNhoID = @Id;
                """;
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = reminderId;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await dbHelper.WriteAuditLogAsync(
            actorId, "REMINDER_CANCEL", "NhacNho", reminderId.ToString(),
            $"Hủy lịch nhắc #{reminderId}",
            session.DiaChiClient?.ToString(), true, ct).ConfigureAwait(false);

        var canceledItem = await GetByIdAsync(conn, reminderId, ct).ConfigureAwait(false);
        if (canceledItem is not null)
            await PushReminderEventAsync(tcpServer, "Cancel", canceledItem, ownership.Value.NguoiNhanId, ownership.Value.NguoiTaoId, ct).ConfigureAwait(false);

        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Đã hủy lịch nhắc tái khám.");
    }

    private static async Task PushReminderEventAsync(
        TcpServer tcpServer,
        string action,
        ReminderWireItem item,
        int recipientId,
        int creatorId,
        CancellationToken ct)
    {
        var pushFrame = RequestRouter.Reply(
            PushCommand,
            ErrorCode.Success,
            "Cập nhật lịch nhắc tái khám.",
            ProtocolHelper.SerializeData(new { Action = action, Item = item }),
            requestId: string.Empty);

        string json = ProtocolHelper.SerializeData(pushFrame);
        await tcpServer.DayTinChoUserAsync(recipientId, json, allowDropOldest: false, ct).ConfigureAwait(false);
        if (creatorId != recipientId)
            await tcpServer.DayTinChoUserAsync(creatorId, json, allowDropOldest: false, ct).ConfigureAwait(false);
    }

    private static async Task<ReminderWireItem?> GetByIdAsync(SqlConnection conn, int reminderId, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT n.NhacNhoID, n.ThoiGianNhac, n.TieuDe, ISNULL(n.NoiDung, N''),
                   n.TrangThai, ISNULL(n.ThoiGianXacNhan, n.NgayTao),
                   un.TenDangNhap, ISNULL(un.HoTen, un.TenDangNhap),
                   ut.TenDangNhap, ISNULL(ut.HoTen, ut.TenDangNhap), ut.VaiTro
            FROM dbo.NhacNho n
            INNER JOIN dbo.Users un ON un.UserID = n.NguoiNhanID
            INNER JOIN dbo.Users ut ON ut.UserID = n.NguoiTaoID
            WHERE n.NhacNhoID = @Id;
            """;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = reminderId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await r.ReadAsync(ct).ConfigureAwait(false) ? ReadWireItem(r) : null;
    }

    private static async Task<(int NguoiTaoId, int NguoiNhanId, string CreatorRole)?> GetOwnershipAsync(
        SqlConnection conn, int reminderId, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT n.NguoiTaoID, n.NguoiNhanID, ut.VaiTro
            FROM dbo.NhacNho n
            INNER JOIN dbo.Users ut ON ut.UserID = n.NguoiTaoID
            WHERE n.NhacNhoID = @Id;
            """;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = reminderId;
        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await r.ReadAsync(ct).ConfigureAwait(false))
            return null;
        return (r.GetInt32(0), r.GetInt32(1), r.GetString(2));
    }

    private static ReminderWireItem ReadWireItem(SqlDataReader r)
    {
        string dbStatus = r.GetString(4);
        string status = MapStatusFromDb(dbStatus);
        bool daHoanThanh = string.Equals(status, "DaKham", StringComparison.Ordinal);
        bool daThongBao = !string.Equals(dbStatus, "Chờ nhắc", StringComparison.OrdinalIgnoreCase);
        string creatorRole = r.GetString(10);
        bool isDoctorCreator = !string.Equals(creatorRole, UserRoles.User, StringComparison.OrdinalIgnoreCase);

        return new ReminderWireItem(
            Id: r.GetInt32(0),
            ThoiGian: DateTime.SpecifyKind(r.GetDateTime(1), DateTimeKind.Utc),
            TieuDe: r.GetString(2),
            DiaDiem: r.GetString(3),
            DaThongBao: daThongBao,
            DaHoanThanh: daHoanThanh,
            UserTenDangNhap: r.GetString(6),
            HoTenUser: r.GetString(7),
            CreatedByUsername: r.GetString(8),
            NguonTao: isDoctorCreator ? "BacSiDat" : "NguoiDungTuDat",
            TenBacSi: isDoctorCreator ? r.GetString(9) : string.Empty,
            TrangThai: status,
            UpdatedAtUtc: DateTime.SpecifyKind(r.GetDateTime(5), DateTimeKind.Utc));
    }

    private static string MapStatusFromDb(string dbStatus) => dbStatus.Trim() switch
    {
        "Đã xác nhận" => "DaKham",
        "Đã hủy" or "Bỏ qua" => "DaHuy",
        _ => "SapToi"
    };

    private static string MapStatusToDb(string clientStatus) => clientStatus.Trim().ToLowerInvariant() switch
    {
        "dakham" or "daxacnhan" => "Đã xác nhận",
        "dahuy" or "boqua" => "Đã hủy",
        _ => "Chờ nhắc"
    };

    private static DateTime NormalizeToUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
    };

    private static BaseResponse ChuaDangNhap(string command) =>
        RequestRouter.Reply(command, ErrorCode.Unauthorized, "Bạn cần đăng nhập trước khi sử dụng chức năng này.");
}
