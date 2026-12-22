using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using HealthShared;
using HealthShared.Validation;
using Microsoft.Data.SqlClient;

namespace HealthServer.Network;

internal static partial class AdminUserRoutes
{
    public const string CreateUserCommand = "ADMIN_USER_CREATE";
    public const string ListUsersCommand = "ADMIN_USERS_LIST";
    public const string SetRoleCommand = "ADMIN_USER_SET_ROLE";
    public const string ListAuditCommand = "ADMIN_AUDIT_LIST";
    public const string AppendAuditCommand = "ADMIN_AUDIT_APPEND";
    public const string ListDoctorSlotsCommand = "ADMIN_DOCTOR_SLOTS_LIST";
    public const string AssignDoctorSpecialtyCommand = "ADMIN_DOCTOR_ASSIGN_SPECIALTY";

    [GeneratedRegex(@"^[A-Za-z0-9_]{3,20}$", RegexOptions.Compiled)]
    private static partial Regex UsernameRegex();

    private sealed record CreateAdminUserRequest(
        string? TenDangNhap,
        string? HoTen,
        string? Email,
        string? VaiTro,
        string? MatKhau,
        string? LyDo = null,
        string? ChuyenKhoa = null);

    private sealed record SetUserRoleRequest(
        int UserId,
        string? TenDangNhap,
        string? VaiTroMoi,
        string? LyDo = null);

    private sealed record AssignDoctorSpecialtyRequest(
        int UserId,
        int BacSiId);

    private sealed record DoctorSlotWireItem(
        int BacSiId,
        string HoTen,
        string ChuyenKhoa,
        int? AssignedUserId,
        string AssignedUsername,
        string AssignedHoTen,
        string TrangThai);

    private sealed record AppendAuditRequest(
        string? HanhDong,
        string? TenBang,
        string? DoiTuongID,
        string? ChiTiet,
        bool? ThanhCong = true);

    private sealed record AdminUserListItem(
        int UserId,
        string TenDangNhap,
        string HoTen,
        string VaiTro,
        DateTime HoatDongGanNhat,
        List<SessionInfoPayload> PhienOnline);

    private sealed record AuditLogWireItem(
        DateTime ThoiGian,
        string NguoiThucHien,
        string HanhDong,
        string DoiTuong,
        bool ThanhCong);

    // Đăng ký các lệnh Quản trị hệ thống (bắt buộc quyền SystemAdmin): cấp/đổi vai trò tài khoản, nhật ký AuditLogs và gán chuyên khoa bác sĩ.
    public static void Register(
        RequestRouter router,
        UserRepository userRepository,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        SmtpEmailSender emailSender)
    {
        router.Register(CreateUserCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, adminId => CreateUserAsync(s, adminId, r, userRepository, dbHelper, emailSender, ct)));

        router.Register(ListUsersCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, _ => ListUsersAsync(r, dbHelper, tcpServer, ct)));

        router.Register(SetRoleCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, adminId => SetRoleAsync(s, adminId, r, dbHelper, tcpServer, ct)));

        router.Register(ListAuditCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, _ => ListAuditAsync(r, dbHelper, ct)));

        router.Register(AppendAuditCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, adminId => AppendAuditAsync(s, adminId, r, dbHelper, ct)));

        router.Register(ListDoctorSlotsCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, _ => ListDoctorSlotsAsync(r, dbHelper, ct)));

        router.Register(AssignDoctorSpecialtyCommand, (s, r, ct) =>
            RequireSystemAdmin(s, r, adminId => AssignDoctorSpecialtyAsync(s, adminId, r, dbHelper, tcpServer, ct)));
    }

    private static async Task<BaseResponse> RequireSystemAdmin(
        ClientSession session,
        BaseRequest request,
        Func<int, Task<BaseResponse>> handler)
    {
        if (session.UserId is not int adminId)
            return RequestRouter.Reply(request.Command, ErrorCode.Unauthorized, "Bạn cần đăng nhập để thực hiện chức năng này.");

        if (!string.Equals(session.Role, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Chỉ Quản trị viên hệ thống mới có quyền thực hiện thao tác này.");

        return await handler(adminId).ConfigureAwait(false);
    }

    private static async Task<BaseResponse> CreateUserAsync(
        ClientSession session,
        int adminId,
        BaseRequest request,
        UserRepository userRepository,
        DatabaseHelper dbHelper,
        SmtpEmailSender emailSender,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin cấp tài khoản nội bộ.");

        CreateAdminUserRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<CreateAdminUserRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu cấp tài khoản không hợp lệ.");

        string username = (dto.TenDangNhap ?? string.Empty).Trim();
        string fullName = (dto.HoTen ?? string.Empty).Trim();
        string email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
        string password = dto.MatKhau ?? string.Empty;

        if (fullName.Length is < InputValidator.HoTenMin or > InputValidator.HoTenMax)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Họ và tên cần dài 2–50 ký tự.");

        if (!UsernameRegex().IsMatch(username))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Tên đăng nhập phải dài 3–20 ký tự (chữ không dấu, số, dấu _).");

        var pwdErrors = InputValidator.KiemTraDatLaiMatKhau(password);
        if (pwdErrors.Count > 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, string.Join(" ", pwdErrors.Values));

        var emailErrors = InputValidator.KiemTraEmail(email);
        if (emailErrors.Count > 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, string.Join(" ", emailErrors.Values));

        if (email.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) ||
            email.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
            email.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
        {
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Vui lòng nhập email thực tế hợp lệ để nhận thông tin đăng nhập và mã OTP.");
        }

        string? normalizedRole = NormalizeStaffRole(dto.VaiTro);
        if (normalizedRole is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Vai trò nội bộ chỉ nhận ContentAdmin (Bác sĩ) hoặc SystemAdmin.");

        if (await userRepository.FindForLoginAsync(username).ConfigureAwait(false) is not null)
            return RequestRouter.Reply(request.Command, ErrorCode.Conflict, $"Tên đăng nhập '{username}' đã tồn tại trên hệ thống.");

        if (await EmailExistsAsync(dbHelper, email, ct).ConfigureAwait(false))
            return RequestRouter.Reply(request.Command, ErrorCode.Conflict, $"Email '{email}' đã được sử dụng bởi tài khoản khác.");

        var (saltBase64, hashBase64) = MatKhau.Tao(password);

        int newUserId;
        try
        {
            newUserId = await userRepository
                .CreateUserAsync(username, hashBase64, saltBase64, fullName, email, normalizedRole)
                .ConfigureAwait(false);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return RequestRouter.Reply(request.Command, ErrorCode.Conflict, "Tên đăng nhập hoặc email đã tồn tại trên hệ thống.");
        }

        string doctorSpecialty = string.IsNullOrWhiteSpace(dto.ChuyenKhoa) ? "Đa khoa" : dto.ChuyenKhoa.Trim();
        if (doctorSpecialty.Length > 150)
            doctorSpecialty = doctorSpecialty[..150];

        if (string.Equals(normalizedRole, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase))
        {
            await using var bsConn = dbHelper.CreateConnection();
            await bsConn.OpenAsync(ct).ConfigureAwait(false);
            using var bsCmd = bsConn.CreateCommand();
            bsCmd.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM dbo.BacSi WHERE UserID = @Uid)
                BEGIN
                    INSERT INTO dbo.BacSi (UserID, HoTen, ChuyenKhoa, Email, TrangThai, IsActive)
                    VALUES (@Uid, @HoTen, @ChuyenKhoa, @Email, N'Bận', 1);
                END;
                """;
            bsCmd.Parameters.Add("@Uid", SqlDbType.Int).Value = newUserId;
            bsCmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = fullName.Length > 100 ? fullName[..100] : fullName;
            bsCmd.Parameters.Add("@ChuyenKhoa", SqlDbType.NVarChar, 150).Value = doctorSpecialty;
            bsCmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email.Length > 100 ? email[..100] : email;
            await bsCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        string clientIp = (session.DiaChiClient as IPEndPoint)?.Address.ToString() ?? session.DiaChiClient?.ToString() ?? string.Empty;
        string specialtyNote = string.Equals(normalizedRole, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase)
            ? $" · Chuyên khoa: {doctorSpecialty}"
            : string.Empty;
        string lyDo = string.IsNullOrWhiteSpace(dto.LyDo) ? string.Empty : $" · Lý do: {dto.LyDo.Trim()}";
        await dbHelper.WriteAuditLogAsync(
            adminId,
            CreateUserCommand,
            "Users",
            newUserId.ToString(),
            $"Cấp tài khoản {username} ({normalizedRole}{specialtyNote}){lyDo}",
            clientIp,
            success: true,
            ct).ConfigureAwait(false);

        var creatorProfile = await userRepository.GetProfileAsync(adminId).ConfigureAwait(false);
        string createdBy = creatorProfile?.Username ?? "SystemAdmin";

        _ = Task.Run(async () =>
        {
            try
            {
                await emailSender
                    .SendStaffAccountCreatedAsync(email, fullName, username, password, normalizedRole, createdBy)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SMTP] Lỗi gửi email cấp tài khoản tới {email}: {ex.Message}");
            }
        });

        string statusMsg = emailSender.IsConfigured
            ? $"Đã cấp tài khoản {username} ({normalizedRole}) và gửi thông tin đăng nhập tới {email}."
            : $"Đã cấp tài khoản {username} ({normalizedRole}). Dịch vụ email chưa cấu hình — dùng thông tin vừa tạo để bàn giao trực tiếp.";

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            statusMsg,
            ProtocolHelper.SerializeData(new { UserId = newUserId }));
    }

    private static async Task<BaseResponse> ListUsersAsync(
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        var items = new List<AdminUserListItem>();

        const string sql = """
            SELECT TOP 60
                   UserID,
                   TenDangNhap,
                   ISNULL(HoTen, TenDangNhap) AS HoTen,
                   COALESCE(VaiTro, 'User') AS VaiTro,
                   COALESCE(LanDangNhapCuoi, NgayTao) AS HoatDongGanNhat
            FROM dbo.Users
            WHERE IsActive = 1
            ORDER BY UserID ASC;
            """;

        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);

        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            int uid = reader.GetInt32(0);
            string username = reader.GetString(1);
            string fullName = reader.GetString(2);
            string role = reader.GetString(3);
            DateTime lastAct = DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc);

            var activeSessions = tcpServer.LayPhienTheoUser(uid)
                .Select(p => new SessionInfoPayload(
                    p.Id,
                    p.TenMay,
                    p.HeDieuHanh,
                    (p.DiaChiClient as IPEndPoint)?.Address.ToString() ?? "unknown",
                    DateTime.SpecifyKind(p.ThoiDiemNoiUtc, DateTimeKind.Utc),
                    false))
                .ToList();

            items.Add(new AdminUserListItem(uid, username, fullName, role, lastAct, activeSessions));
        }

        string payload = ProtocolHelper.SerializeData(items);
        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Lấy danh sách tài khoản thành công.", payload);
    }

    private static async Task<BaseResponse> SetRoleAsync(
        ClientSession session,
        int adminId,
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin phân quyền.");

        SetUserRoleRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<SetUserRoleRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null || dto.UserId <= 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "UserId không hợp lệ.");

        string? newRole = dto.VaiTroMoi?.Trim() switch
        {
            var r when string.Equals(r, UserRoles.User, StringComparison.OrdinalIgnoreCase) => UserRoles.User,
            var r when string.Equals(r, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase) => UserRoles.ContentAdmin,
            var r when string.Equals(r, "Doctor", StringComparison.OrdinalIgnoreCase) => UserRoles.ContentAdmin,
            _ => null
        };

        if (newRole is null)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chỉ cho phép chuyển đổi giữa User và ContentAdmin.");

        if (dto.UserId == adminId)
            return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Không thể tự thay đổi vai trò của tài khoản SystemAdmin đang đăng nhập.");

        string? currentRole = null;
        string? targetUsername = dto.TenDangNhap;
        await using (var conn = dbHelper.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);

            const string selectSql = "SELECT TenDangNhap, COALESCE(VaiTro, 'User') FROM dbo.Users WHERE UserID = @UserID AND IsActive = 1;";
            await using (var selCmd = new SqlCommand(selectSql, conn))
            {
                selCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
                await using var r = await selCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                if (await r.ReadAsync(ct).ConfigureAwait(false))
                {
                    targetUsername = r.GetString(0);
                    currentRole = r.GetString(1);
                }
            }

            if (currentRole is null)
                return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy tài khoản cần phân quyền.");

            if (string.Equals(currentRole, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
                return RequestRouter.Reply(request.Command, ErrorCode.Forbidden, "Không thể thay đổi vai trò của Quản trị viên hệ thống.");

            const string updateSql = "UPDATE dbo.Users SET VaiTro = @VaiTro WHERE UserID = @UserID AND IsActive = 1 AND VaiTro <> 'SystemAdmin';";
            await using var updCmd = new SqlCommand(updateSql, conn);
            updCmd.Parameters.Add("@VaiTro", SqlDbType.VarChar, 20).Value = newRole;
            updCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
            await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        string clientIp = (session.DiaChiClient as IPEndPoint)?.Address.ToString() ?? session.DiaChiClient?.ToString() ?? string.Empty;
        string lyDo = string.IsNullOrWhiteSpace(dto.LyDo) ? string.Empty : $" · {dto.LyDo.Trim()}";
        await dbHelper.WriteAuditLogAsync(
            adminId,
            SetRoleCommand,
            "Users",
            dto.UserId.ToString(),
            $"{targetUsername}: {currentRole} -> {newRole}{lyDo}",
            clientIp,
            success: true,
            ct).ConfigureAwait(false);

        if (string.Equals(newRole, UserRoles.User, StringComparison.Ordinal))
        {
            var sessions = tcpServer.LayPhienTheoUser(dto.UserId);
            foreach (var p in sessions)
            {
                await tcpServer
                    .ThuHoiMotPhienAsync(p, "Tài khoản đã bị hạ cấp về quyền User. Vui lòng đăng nhập lại.")
                    .ConfigureAwait(false);
            }
        }

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            $"Đã cập nhật quyền tài khoản {targetUsername} thành {newRole}.");
    }

    private static async Task<BaseResponse> ListAuditAsync(
        BaseRequest request,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        var items = new List<AuditLogWireItem>();

        const string sql = """
            SELECT TOP 100
                   a.ThoiGian,
                   COALESCE(u.TenDangNhap, N'system') AS NguoiThucHien,
                   a.HanhDong,
                   COALESCE(
                       NULLIF(a.ChiTiet, N''),
                       NULLIF(CONCAT(a.TenBang, CASE WHEN a.DoiTuongID IS NOT NULL THEN N'#' + a.DoiTuongID ELSE N'' END), N''),
                       N'-'
                   ) AS DoiTuong,
                   a.ThanhCong
            FROM dbo.AuditLogs AS a
            LEFT JOIN dbo.Users AS u ON u.UserID = a.UserID
            ORDER BY a.ThoiGian DESC, a.AuditLogID DESC;
            """;

        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);

        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            string doiTuong = reader.GetString(3);
            if (doiTuong.Length > 220)
                doiTuong = doiTuong[..220] + "...";

            items.Add(new AuditLogWireItem(
                DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc),
                reader.GetString(1),
                reader.GetString(2),
                doiTuong,
                reader.GetBoolean(4)));
        }

        string payload = ProtocolHelper.SerializeData(items);
        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Lấy Audit Log thành công.", payload);
    }

    private static async Task<BaseResponse> AppendAuditAsync(
        ClientSession session,
        int adminId,
        BaseRequest request,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu nội dung Audit Log.");

        AppendAuditRequest? dto = null;
        try
        {
            dto = ProtocolHelper.DeserializeData<AppendAuditRequest>(request.Payload);
        }
        catch
        {
        }

        if (dto is null || string.IsNullOrWhiteSpace(dto.HanhDong))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Dữ liệu Audit Log không hợp lệ.");

        string clientIp = (session.DiaChiClient as IPEndPoint)?.Address.ToString() ?? session.DiaChiClient?.ToString() ?? string.Empty;
        await dbHelper.WriteAuditLogAsync(
            adminId,
            dto.HanhDong,
            dto.TenBang,
            dto.DoiTuongID,
            dto.ChiTiet,
            clientIp,
            dto.ThanhCong ?? true,
            ct).ConfigureAwait(false);

        return RequestRouter.Reply(request.Command, ErrorCode.Success, "Đã ghi nhận Audit Log.");
    }

    private static async Task<BaseResponse> ListDoctorSlotsAsync(
        BaseRequest request,
        DatabaseHelper dbHelper,
        CancellationToken ct)
    {
        var items = new List<DoctorSlotWireItem>();
        const string sql = """
            SELECT b.BacSiID,
                   ISNULL(b.HoTen, N''),
                   ISNULL(b.ChuyenKhoa, N'Tư vấn chung'),
                   b.UserID,
                   ISNULL(u.TenDangNhap, N''),
                   ISNULL(u.HoTen, ISNULL(u.TenDangNhap, N'')),
                   ISNULL(b.TrangThai, N'Bận')
            FROM dbo.BacSi b
            LEFT JOIN dbo.Users u ON u.UserID = b.UserID
            WHERE b.IsActive = 1
            ORDER BY b.BacSiID ASC;
            """;

        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);

        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            items.Add(new DoctorSlotWireItem(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6)));
        }

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            "Lấy danh sách vị trí chuyên khoa bác sĩ thành công.",
            ProtocolHelper.SerializeData(items));
    }

    // Gán hoặc đổi chuyên khoa cho tài khoản bác sĩ để cô lập phạm vi xem hộp thư tư vấn đúng chuyên khoa phụ trách.
    private static async Task<BaseResponse> AssignDoctorSpecialtyAsync(
        ClientSession session,
        int adminId,
        BaseRequest request,
        DatabaseHelper dbHelper,
        TcpServer tcpServer,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thiếu thông tin gán chuyên khoa bác sĩ.");

        AssignDoctorSpecialtyRequest? dto = null;
        try { dto = ProtocolHelper.DeserializeData<AssignDoctorSpecialtyRequest>(request.Payload); } catch { }
        if (dto is null || dto.UserId <= 0 || dto.BacSiId < 0)
            return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Thông tin gán chuyên khoa không hợp lệ.");

        string? targetUsername = null;
        string? targetRole = null;
        string assignedLabel = "Bác sĩ tổng (Đa khoa · Xem tất cả chuyên khoa)";
        var resetPushIds = new HashSet<int>();
        int? onlineGeneralId = null;

        await using (var conn = dbHelper.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);

            const string userSql = "SELECT TenDangNhap, COALESCE(VaiTro, 'User') FROM dbo.Users WHERE UserID = @UserID AND IsActive = 1;";
            await using (var uCmd = new SqlCommand(userSql, conn))
            {
                uCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
                await using var r = await uCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                if (await r.ReadAsync(ct).ConfigureAwait(false))
                {
                    targetUsername = r.GetString(0);
                    targetRole = r.GetString(1);
                }
            }

            if (targetUsername is null)
                return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy tài khoản cần gán chuyên khoa.");

            if (!string.Equals(targetRole, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase))
                return RequestRouter.Reply(request.Command, ErrorCode.BadRequest, "Chỉ có thể gán chuyên khoa cho tài khoản vai trò Bác sĩ (ContentAdmin).");

            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct).ConfigureAwait(false);
            try
            {
                const string prevSql = "SELECT BacSiID FROM dbo.BacSi WHERE UserID = @UserID AND IsActive = 1;";
                await using (var pCmd = new SqlCommand(prevSql, conn, tx))
                {
                    pCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
                    await using var pr = await pCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await pr.ReadAsync(ct).ConfigureAwait(false))
                        resetPushIds.Add(pr.GetInt32(0));
                }

                const string clearSql = "UPDATE dbo.BacSi SET UserID = NULL, TrangThai = N'Bận' WHERE UserID = @UserID;";
                await using (var cCmd = new SqlCommand(clearSql, conn, tx))
                {
                    cCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
                    await cCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }

                if (dto.BacSiId > 0)
                {
                    const string slotSql = "SELECT HoTen, ChuyenKhoa FROM dbo.BacSi WHERE BacSiID = @BacSiID AND IsActive = 1;";
                    string? slotName = null;
                    string? slotCk = null;
                    await using (var sCmd = new SqlCommand(slotSql, conn, tx))
                    {
                        sCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = dto.BacSiId;
                        await using var sr = await sCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                        if (await sr.ReadAsync(ct).ConfigureAwait(false))
                        {
                            slotName = sr.GetString(0);
                            slotCk = sr.GetString(1);
                        }
                    }

                    if (slotName is null)
                    {
                        await tx.RollbackAsync(ct).ConfigureAwait(false);
                        return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không tìm thấy hồ sơ chuyên khoa bác sĩ được chọn.");
                    }

                    const string assignSql = "UPDATE dbo.BacSi SET UserID = @UserID, TrangThai = N'Bận' WHERE BacSiID = @BacSiID AND IsActive = 1;";
                    await using (var aCmd = new SqlCommand(assignSql, conn, tx))
                    {
                        aCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = dto.UserId;
                        aCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = dto.BacSiId;
                        if (await aCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) != 1)
                        {
                            await tx.RollbackAsync(ct).ConfigureAwait(false);
                            return RequestRouter.Reply(request.Command, ErrorCode.NotFound, "Không thể cập nhật vị trí chuyên khoa bác sĩ.");
                        }
                    }

                    assignedLabel = $"{slotCk} — {slotName}";
                    resetPushIds.Add(dto.BacSiId);
                }

                await tx.CommitAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                throw;
            }

            if (dto.BacSiId == 0 && tcpServer.CoPhienOnlineTheoUser(dto.UserId))
            {
                const string findGenSql = """
                    SELECT TOP 1 BacSiID
                    FROM dbo.BacSi
                    WHERE IsActive = 1
                      AND (ChuyenKhoa LIKE N'%Tư vấn chung%' OR ChuyenKhoa LIKE N'%Đa khoa%' OR ChuyenKhoa LIKE N'%Tổng quát%')
                    ORDER BY CASE WHEN UserID IS NULL THEN 0 ELSE 1 END, BacSiID ASC;
                    """;
                int resolvedGenId = 0;
                await using (var fgCmd = new SqlCommand(findGenSql, conn))
                {
                    object? found = await fgCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
                    if (found is int fid && fid > 0)
                        resolvedGenId = fid;
                }

                if (resolvedGenId <= 0)
                {
                    const string insGenSql = """
                        INSERT INTO dbo.BacSi (HoTen, ChuyenKhoa, BenhVien, TrangThai, IsActive)
                        OUTPUT INSERTED.BacSiID
                        VALUES (N'Bác sĩ tư vấn tổng hợp', N'Tư vấn chung', N'Hệ thống trực tuyến', N'Sẵn sàng', 1);
                        """;
                    await using var igCmd = new SqlCommand(insGenSql, conn);
                    resolvedGenId = Convert.ToInt32(await igCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
                }
                else
                {
                    const string updGenSql = "UPDATE dbo.BacSi SET TrangThai = N'Sẵn sàng' WHERE BacSiID = @Id AND IsActive = 1;";
                    await using var ugCmd = new SqlCommand(updGenSql, conn);
                    ugCmd.Parameters.Add("@Id", SqlDbType.Int).Value = resolvedGenId;
                    await ugCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }

                onlineGeneralId = resolvedGenId;
                resetPushIds.Remove(resolvedGenId);
            }
        }

        string clientIp = (session.DiaChiClient as IPEndPoint)?.Address.ToString() ?? session.DiaChiClient?.ToString() ?? string.Empty;
        await dbHelper.WriteAuditLogAsync(
            adminId,
            AssignDoctorSpecialtyCommand,
            "BacSi",
            dto.UserId.ToString(),
            $"Gán @{targetUsername} → {assignedLabel}",
            clientIp,
            success: true,
            ct).ConfigureAwait(false);

        foreach (int id in resetPushIds)
            await SurveyChatRoutes.BroadcastDoctorStatusAsync(tcpServer, id, false, ct).ConfigureAwait(false);

        if (onlineGeneralId is int gid)
            await SurveyChatRoutes.BroadcastDoctorStatusAsync(tcpServer, gid, true, ct).ConfigureAwait(false);

        return RequestRouter.Reply(
            request.Command,
            ErrorCode.Success,
            $"Đã gán @{targetUsername} phụ trách: {assignedLabel}.");
    }

    private static string? NormalizeStaffRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        string trimmed = role.Trim();
        if (string.Equals(trimmed, UserRoles.SystemAdmin, StringComparison.OrdinalIgnoreCase))
            return UserRoles.SystemAdmin;
        if (string.Equals(trimmed, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trimmed, "Doctor", StringComparison.OrdinalIgnoreCase))
            return UserRoles.ContentAdmin;
        return null;
    }

    private static async Task<bool> EmailExistsAsync(DatabaseHelper dbHelper, string email, CancellationToken ct)
    {
        const string sql = "SELECT TOP 1 1 FROM dbo.Users WHERE LOWER(Email) = @Email;";
        await using var conn = dbHelper.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;
        object? res = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return res is not null;
    }
}
