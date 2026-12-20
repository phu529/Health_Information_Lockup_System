using System.Collections.Concurrent;
using System.Data;
using HealthServer.Helpers;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class RealtimePushRepository
{
    private readonly DatabaseHelper _database;

    // Giới hạn cảnh báo khẩn cấp 115: tối đa 1 lần / 60 giây / mỗi user
    private readonly ConcurrentDictionary<int, DateTime> _emergencyLastSentUtc = new();

    public RealtimePushRepository(DatabaseHelper database)
    {
        _database = database;
    }

    public bool TryCheckEmergencyRateLimit(int userId, out int retryAfterSeconds)
    {
        var now = DateTime.UtcNow;
        if (_emergencyLastSentUtc.TryGetValue(userId, out var lastUtc))
        {
            double elapsed = (now - lastUtc).TotalSeconds;
            if (elapsed < 60.0)
            {
                retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(60.0 - elapsed));
                return false;
            }
        }

        _emergencyLastSentUtc[userId] = now;
        retryAfterSeconds = 0;
        return true;
    }

    public async Task<EmergencyPushPayload> RecordEmergencyAlertAsync(
        int userId, string trieuChung, int muc, string? clientIp, CancellationToken ct = default)
    {
        string tenDangNhap = string.Empty;
        string hoTen = string.Empty;
        string? diUng = null;
        string? benhNen = null;
        string? ghiChu = null;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var userCmd = conn.CreateCommand())
        {
            userCmd.CommandText = """
                SELECT u.TenDangNhap, ISNULL(u.HoTen, u.TenDangNhap), hp.DiUng, hp.BenhNen, hp.GhiChu
                FROM dbo.Users u
                LEFT JOIN dbo.HealthProfiles hp ON hp.UserID = u.UserID
                WHERE u.UserID = @UserID;
                """;
            userCmd.Parameters.AddWithValue("@UserID", userId);
            await using var r = await userCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                tenDangNhap = r.GetString(0);
                hoTen = r.GetString(1);
                diUng = r.IsDBNull(2) ? null : r.GetString(2);
                benhNen = r.IsDBNull(3) ? null : r.GetString(3);
                ghiChu = r.IsDBNull(4) ? null : r.GetString(4);
            }
        }

        // Ghi bản ghi khẩn cấp vào dbo.EmergencyAlerts và ghi nhật ký dbo.AuditLogs theo schema chuẩn
        long alertId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string safeSymptom = trieuChung.Length > 300 ? trieuChung[..300] : trieuChung;
        byte safeLevel = (byte)Math.Clamp(muc, 1, 255);

        using (var alertCmd = conn.CreateCommand())
        {
            alertCmd.CommandText = """
                INSERT INTO dbo.EmergencyAlerts (UserID, TrieuChung, Muc)
                OUTPUT INSERTED.AlertID
                VALUES (@UserID, @TrieuChung, @Muc);
                """;
            alertCmd.Parameters.AddWithValue("@UserID", userId);
            alertCmd.Parameters.AddWithValue("@TrieuChung", safeSymptom);
            alertCmd.Parameters.AddWithValue("@Muc", safeLevel);
            var alertObj = await alertCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (alertObj is not null)
                alertId = Convert.ToInt64(alertObj);
        }

        string? safeIp = string.IsNullOrWhiteSpace(clientIp)
            ? null
            : (clientIp.Length > 45 ? clientIp[..45] : clientIp);
        string chiTiet = $"AlertID={alertId}; Muc={safeLevel}; TrieuChung={safeSymptom}";
        if (chiTiet.Length > 2000)
            chiTiet = chiTiet[..2000];

        using (var auditCmd = conn.CreateCommand())
        {
            auditCmd.CommandText = """
                INSERT INTO dbo.AuditLogs (UserID, HanhDong, TenBang, DoiTuongID, ThanhCong, ChiTiet, ClientIP)
                OUTPUT INSERTED.AuditLogID
                VALUES (@UserID, 'EMERGENCY_ALERT', N'EmergencyAlerts', CAST(@UserID AS nvarchar(128)), 1, @ChiTiet, @IP);
                """;
            auditCmd.Parameters.AddWithValue("@UserID", userId);
            auditCmd.Parameters.AddWithValue("@ChiTiet", chiTiet);
            auditCmd.Parameters.AddWithValue("@IP", (object?)safeIp ?? DBNull.Value);
            await auditCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        }

        var (nhomMau, thuocDangDung, sdtNguoiThan, lienHeKhanCap, diaChiHienTai) = ParseEmergencyGhiChu(ghiChu);

        return new EmergencyPushPayload(
            alertId,
            userId,
            tenDangNhap,
            hoTen,
            trieuChung,
            muc,
            DateTime.Now,
            NhomMau: nhomMau,
            DiUng: diUng,
            BenhNen: benhNen,
            ThuocDangDung: thuocDangDung,
            SoDienThoaiNguoiThan: sdtNguoiThan,
            LienHeKhanCap: lienHeKhanCap,
            DiaChiHienTai: diaChiHienTai);
    }

    public async Task<BroadcastItemDto> SaveBroadcastAsync(
        int creatorUserId, BroadcastSendPayload payload, CancellationToken ct = default)
    {
        string uiLoai = string.IsNullOrWhiteSpace(payload.Loai) ? "DichBenh" : payload.Loai.Trim();
        string dbLoai = MapUiLoaiToDbThongBao(uiLoai);
        string tieuDe = payload.TieuDe.Trim();
        if (tieuDe.Length > 200)
            tieuDe = tieuDe[..200];

        const string sql = """
            INSERT INTO dbo.ThongBao (TieuDe, NoiDung, LoaiThongBao, NguoiTaoID, DoiTuongNhan, IsActive)
            OUTPUT INSERTED.ThongBaoID, INSERTED.NgayTao
            VALUES (@TieuDe, @NoiDung, @LoaiThongBao, @UserID, 'All', 1);
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = tieuDe;
        cmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, -1).Value = payload.NoiDung.Trim();
        cmd.Parameters.Add("@LoaiThongBao", SqlDbType.VarChar, 30).Value = dbLoai;
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = creatorUserId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await r.ReadAsync(ct).ConfigureAwait(false);
        long id = Convert.ToInt64(r.GetValue(0));
        DateTime thoiGian = r.GetDateTime(1);

        return new BroadcastItemDto(
            id,
            uiLoai,
            tieuDe,
            payload.NoiDung.Trim(),
            payload.UuTienCao,
            thoiGian);
    }

    public async Task<List<BroadcastItemDto>> GetBroadcastListAsync(CancellationToken ct = default)
    {
        var list = new List<BroadcastItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 50 ThongBaoID, LoaiThongBao, TieuDe, NoiDung, NgayTao
            FROM dbo.ThongBao
            WHERE IsActive = 1 AND DoiTuongNhan = 'All'
            ORDER BY NgayTao DESC, ThongBaoID DESC;
            """;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string dbLoai = r.GetString(1);
            string uiLoai = MapDbThongBaoToUiLoai(dbLoai);
            list.Add(new BroadcastItemDto(
                Convert.ToInt64(r.GetValue(0)),
                uiLoai,
                r.GetString(2),
                r.GetString(3),
                IsHighPriorityLoai(uiLoai),
                r.GetDateTime(4)));
        }
        return list;
    }

    public async Task<List<BroadcastItemDto>> GetUnreadBroadcastsForUserAsync(int userId, CancellationToken ct = default)
    {
        var list = new List<BroadcastItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 20 tb.ThongBaoID, tb.LoaiThongBao, tb.TieuDe, tb.NoiDung, tb.NgayTao
            FROM dbo.ThongBao tb
            WHERE tb.IsActive = 1
              AND (tb.DoiTuongNhan = 'All' OR tb.TargetUserID = @UserID)
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.ThongBao_DaDoc dd
                  WHERE dd.ThongBaoID = tb.ThongBaoID AND dd.UserID = @UserID
              )
            ORDER BY tb.NgayTao ASC, tb.ThongBaoID ASC;
            """;
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string dbLoai = r.GetString(1);
            string uiLoai = MapDbThongBaoToUiLoai(dbLoai);
            list.Add(new BroadcastItemDto(
                Convert.ToInt64(r.GetValue(0)),
                uiLoai,
                r.GetString(2),
                r.GetString(3),
                IsHighPriorityLoai(uiLoai),
                r.GetDateTime(4)));
        }
        return list;
    }

    public async Task MarkBroadcastDeliveredAsync(long thongBaoId, int userId, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.ThongBao_DaDoc WHERE ThongBaoID = @ThongBaoID AND UserID = @UserID)
                INSERT INTO dbo.ThongBao_DaDoc (ThongBaoID, UserID, DaDoc, DaAn) VALUES (@ThongBaoID, @UserID, 1, 0);
            """;
        cmd.Parameters.AddWithValue("@ThongBaoID", (int)thongBaoId);
        cmd.Parameters.AddWithValue("@UserID", userId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<List<FaqItemDto>> GetFaqsAsync(string? tuKhoa, CancellationToken ct = default)
    {
        var list = new List<FaqItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();

        if (string.IsNullOrWhiteSpace(tuKhoa))
        {
            cmd.CommandText = """
                SELECT FaqID, DanhMuc, CauHoi, CauTraLoi
                FROM dbo.FAQ
                WHERE IsActive = 1
                ORDER BY ThuTu ASC, FaqID ASC;
                """;
        }
        else
        {
            cmd.CommandText = """
                SELECT FaqID, DanhMuc, CauHoi, CauTraLoi
                FROM dbo.FAQ
                WHERE IsActive = 1
                  AND (DanhMuc LIKE @Kw OR CauHoi LIKE @Kw OR CauTraLoi LIKE @Kw)
                ORDER BY ThuTu ASC, FaqID ASC;
                """;
            cmd.Parameters.AddWithValue("@Kw", $"%{tuKhoa.Trim()}%");
        }

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new FaqItemDto(
                r.GetInt32(0),
                r.IsDBNull(1) ? "Chung" : r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                true));
        }
        return list;
    }

    public async Task<BaoLoiTicketDto> SaveBaoLoiAsync(
        int userId, string phanLoai, string moTa, string? tenTep, long tongByte, string? duongDanTep, CancellationToken ct = default)
    {
        string nguoiGui = $"user#{userId}";
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var uCmd = conn.CreateCommand())
        {
            uCmd.CommandText = "SELECT TenDangNhap FROM dbo.Users WHERE UserID = @UserID;";
            uCmd.Parameters.AddWithValue("@UserID", userId);
            var obj = await uCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (obj is string uname && !string.IsNullOrWhiteSpace(uname))
                nguoiGui = uname;
        }

        string safePhanLoai = string.IsNullOrWhiteSpace(phanLoai) ? "Báo lỗi" : phanLoai.Trim();
        if (safePhanLoai.Length > 200)
            safePhanLoai = safePhanLoai[..200];

        string dbLoaiLoi = MapPhanLoaiToDbBaoLoi(safePhanLoai);
        string tieuDe = safePhanLoai;

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO dbo.BaoLoi (UserID, TieuDe, MoTa, LoaiLoi, DoiTuongLienQuan, TenTep, TongByte, DuongDanTep)
            OUTPUT INSERTED.BaoLoiID, INSERTED.NgayTao
            VALUES (@UserID, @TieuDe, @MoTa, @LoaiLoi, @DoiTuong, @TenTep, @TongByte, @DuongDanTep);
            """;
        cmd.Parameters.AddWithValue("@UserID", userId);
        cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = tieuDe;
        cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = moTa;
        cmd.Parameters.Add("@LoaiLoi", SqlDbType.VarChar, 30).Value = dbLoaiLoi;
        cmd.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 200).Value = safePhanLoai;
        cmd.Parameters.Add("@TenTep", SqlDbType.NVarChar, 260).Value = (object?)tenTep ?? DBNull.Value;
        cmd.Parameters.Add("@TongByte", SqlDbType.BigInt).Value = tongByte;
        cmd.Parameters.Add("@DuongDanTep", SqlDbType.NVarChar, 500).Value = (object?)duongDanTep ?? DBNull.Value;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await r.ReadAsync(ct).ConfigureAwait(false);
        long id = Convert.ToInt64(r.GetValue(0));
        DateTime ngayTao = r.GetDateTime(1);

        string kichThuoc = tongByte <= 0
            ? "0 B"
            : (tongByte >= 1024 * 1024
                ? $"{tongByte / (1024.0 * 1024.0):0.##} MB"
                : $"{Math.Max(1, tongByte / 1024.0):0.#} KB");

        return new BaoLoiTicketDto(
            id,
            nguoiGui,
            safePhanLoai,
            moTa,
            tenTep,
            kichThuoc,
            duongDanTep,
            "Mới",
            ngayTao);
    }

    public async Task<bool> HasActiveEmergencyAlertAsync(int targetUserId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP 1 1
            FROM dbo.EmergencyAlerts
            WHERE UserID = @UserID
              AND TrangThai IN ('Pending', 'InProgress', 'Active');
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = targetUserId;
        object? res = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return res is not null;
    }

    public async Task<EmergencyContactDto?> GetEmergencyContactInfoAsync(int targetUserId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP 1
                   u.UserID,
                   u.TenDangNhap,
                   ISNULL(u.HoTen, u.TenDangNhap) AS HoTen,
                   u.Email,
                   hp.DiUng,
                   hp.BenhNen,
                   hp.GhiChu
            FROM dbo.Users AS u
            LEFT JOIN dbo.HealthProfiles AS hp ON hp.UserID = u.UserID
            WHERE u.UserID = @UserID AND u.IsActive = 1;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = targetUserId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await r.ReadAsync(ct).ConfigureAwait(false))
            return null;

        string? ghiChu = r.IsDBNull(6) ? null : r.GetString(6);
        var (nhomMau, thuocDangDung, sdtNguoiThan, lienHeKhanCap, diaChiHienTai) = ParseEmergencyGhiChu(ghiChu);

        return new EmergencyContactDto(
            UserId: r.GetInt32(0),
            TenDangNhap: r.GetString(1),
            HoTen: r.GetString(2),
            Email: r.IsDBNull(3) ? null : r.GetString(3),
            DiUng: r.IsDBNull(4) ? null : r.GetString(4),
            BenhNen: r.IsDBNull(5) ? null : r.GetString(5),
            GhiChu: ghiChu,
            NhomMau: nhomMau,
            ThuocDangDung: thuocDangDung,
            SoDienThoaiNguoiThan: sdtNguoiThan,
            LienHeKhanCap: lienHeKhanCap,
            DiaChiHienTai: diaChiHienTai);
    }

    public async Task<List<EmergencyAlertWireItem>> GetEmergencyAlertsAsync(CancellationToken ct = default)
    {
        var list = new List<EmergencyAlertWireItem>();

        const string sql = """
            SELECT TOP 50
                   ea.AlertID,
                   ea.UserID,
                   u.TenDangNhap,
                   ISNULL(u.HoTen, u.TenDangNhap) AS HoTen,
                   ea.TrieuChung,
                   ea.Muc,
                   ea.TrangThai,
                   ea.ThoiGianBao,
                   hp.DiUng,
                   hp.BenhNen,
                   hp.GhiChu
            FROM dbo.EmergencyAlerts AS ea
            INNER JOIN dbo.Users AS u ON u.UserID = ea.UserID
            LEFT JOIN dbo.HealthProfiles AS hp ON hp.UserID = ea.UserID
            ORDER BY CASE WHEN ea.TrangThai IN ('Pending', 'InProgress', 'Active') THEN 0 ELSE 1 END,
                     ea.ThoiGianBao DESC,
                     ea.AlertID DESC;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            string status = r.IsDBNull(6) ? "Pending" : r.GetString(6);
            bool daXuLy = string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase);
            string? ghiChu = r.IsDBNull(10) ? null : r.GetString(10);
            var (nhomMau, thuocDangDung, sdtNguoiThan, lienHeKhanCap, diaChiHienTai) = ParseEmergencyGhiChu(ghiChu);

            list.Add(new EmergencyAlertWireItem(
                AlertId: Convert.ToInt64(r.GetValue(0)),
                UserId: r.GetInt32(1),
                TenDangNhap: r.GetString(2),
                HoTen: r.GetString(3),
                TrieuChung: r.GetString(4),
                Muc: Convert.ToInt32(r.GetByte(5)),
                ThoiGian: DateTime.SpecifyKind(r.GetDateTime(7), DateTimeKind.Utc),
                NhomMau: nhomMau,
                DiUng: r.IsDBNull(8) ? null : r.GetString(8),
                BenhNen: r.IsDBNull(9) ? null : r.GetString(9),
                ThuocDangDung: thuocDangDung,
                SoDienThoaiNguoiThan: sdtNguoiThan,
                LienHeKhanCap: lienHeKhanCap,
                DiaChiHienTai: diaChiHienTai,
                DaXuLy: daXuLy,
                PhanHoiAdmin: null,
                ThoiGianPhanHoi: null));
        }

        return list;
    }

    public async Task<bool> UpdateEmergencyAlertAsync(
        long alertId,
        bool? daXuLy,
        string? phanHoiAdmin,
        CancellationToken ct = default)
    {
        string newStatus = daXuLy == true
            ? "Resolved"
            : (!string.IsNullOrWhiteSpace(phanHoiAdmin) || daXuLy == false ? "InProgress" : "Pending");

        const string sql = """
            UPDATE dbo.EmergencyAlerts
            SET TrangThai = @TrangThai
            WHERE AlertID = @AlertID;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add("@AlertID", SqlDbType.BigInt).Value = alertId;
        cmd.Parameters.Add("@TrangThai", SqlDbType.VarChar, 20).Value = newStatus;

        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) > 0;
    }

    private static string MapUiLoaiToDbThongBao(string uiLoai) => uiLoai.Trim().ToLowerInvariant() switch
    {
        "dichbenh" or "canhbao" => "CanhBao",
        "baotri" or "hethong" => "HeThong",
        "bacsi" or "baiviet" => "BaiViet",
        "thuoc" or "nhacnho" => "NhacNho",
        _ => "Khac"
    };

    private static string MapDbThongBaoToUiLoai(string dbLoai) => dbLoai.Trim() switch
    {
        "CanhBao" => "DichBenh",
        "HeThong" => "BaoTri",
        "BaiViet" => "BacSi",
        "NhacNho" => "Thuoc",
        _ => "DichBenh"
    };

    private static bool IsHighPriorityLoai(string uiLoai) =>
        string.Equals(uiLoai, "DichBenh", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(uiLoai, "BaoTri", StringComparison.OrdinalIgnoreCase);

    private static string MapPhanLoaiToDbBaoLoi(string phanLoai)
    {
        string norm = TextNormalizer.RemoveDiacritics(phanLoai);
        if (norm.Contains("thuoc", StringComparison.Ordinal))
            return "DuLieuThuoc";
        if (norm.Contains("noi dung", StringComparison.Ordinal) || norm.Contains("benh", StringComparison.Ordinal))
            return "DuLieuBenh";
        if (norm.Contains("giao dien", StringComparison.Ordinal))
            return "GiaoDien";
        if (norm.Contains("bao loi", StringComparison.Ordinal) || norm.Contains("ky thuat", StringComparison.Ordinal))
            return "KyThuat";
        return "Khac";
    }

    public async Task<(bool Found, string TieuDe, string DbLoai)> DeleteBroadcastAsync(
        int thongBaoId, int actorUserId, bool allowAllTypes, string? clientIp, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        string? tieuDe = null;
        string? dbLoai = null;
        using (var sel = conn.CreateCommand())
        {
            sel.CommandText = "SELECT TieuDe, LoaiThongBao FROM dbo.ThongBao WHERE ThongBaoID = @Id AND IsActive = 1;";
            sel.Parameters.Add("@Id", SqlDbType.Int).Value = thongBaoId;
            await using var r = await sel.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (!await r.ReadAsync(ct).ConfigureAwait(false))
                return (false, string.Empty, string.Empty);

            tieuDe = r.GetString(0);
            dbLoai = r.GetString(1);
        }

        if (!allowAllTypes && string.Equals(dbLoai, "HeThong", StringComparison.OrdinalIgnoreCase))
            return (false, tieuDe, "FORBIDDEN_MAINTENANCE");

        using (var upd = conn.CreateCommand())
        {
            upd.CommandText = "UPDATE dbo.ThongBao SET IsActive = 0 WHERE ThongBaoID = @Id AND IsActive = 1;";
            upd.Parameters.Add("@Id", SqlDbType.Int).Value = thongBaoId;
            if (await upd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) == 0)
                return (false, string.Empty, string.Empty);
        }

        await WriteAuditAsync(conn, actorUserId, "BROADCAST_DELETE", "ThongBao", thongBaoId.ToString(),
            $"Gỡ thông báo toàn hệ thống #{thongBaoId}: {tieuDe}", clientIp, ct).ConfigureAwait(false);

        return (true, tieuDe, dbLoai);
    }

    public async Task<List<SupportTicketWireItem>> ListSupportTicketsAsync(
        int userId, bool isStaff, CancellationToken ct = default)
    {
        var list = new List<SupportTicketWireItem>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using var cmd = conn.CreateCommand();
        cmd.CommandText = isStaff
            ? """
              SELECT TOP 100
                     b.BaoLoiID, ISNULL(u.TenDangNhap, N'user'), ISNULL(b.DoiTuongLienQuan, b.TieuDe),
                     b.MoTa, ISNULL(b.TenTep, N''), ISNULL(b.TongByte, 0), b.NgayTao,
                     b.TrangThai, b.DuongDanTep, b.GhiChuXuLy, b.NgayCapNhat
              FROM dbo.BaoLoi b
              LEFT JOIN dbo.Users u ON u.UserID = b.UserID
              ORDER BY b.NgayTao DESC, b.BaoLoiID DESC;
              """
            : """
              SELECT TOP 100
                     b.BaoLoiID, ISNULL(u.TenDangNhap, N'user'), ISNULL(b.DoiTuongLienQuan, b.TieuDe),
                     b.MoTa, ISNULL(b.TenTep, N''), ISNULL(b.TongByte, 0), b.NgayTao,
                     b.TrangThai, b.DuongDanTep, b.GhiChuXuLy, b.NgayCapNhat
              FROM dbo.BaoLoi b
              LEFT JOIN dbo.Users u ON u.UserID = b.UserID
              WHERE b.UserID = @UserID
              ORDER BY b.NgayTao DESC, b.BaoLoiID DESC;
              """;
        if (!isStaff)
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            long tongByte = Convert.ToInt64(r.GetValue(5));
            string trangThai = r.GetString(7);
            bool daSua = string.Equals(trangThai, "Đã khắc phục", StringComparison.OrdinalIgnoreCase);

            list.Add(new SupportTicketWireItem(
                Id: Convert.ToInt64(r.GetValue(0)),
                NguoiGui: r.GetString(1),
                PhanLoai: r.GetString(2),
                MoTa: r.GetString(3),
                TenTep: r.GetString(4),
                KichThuocText: FormatFileSize(tongByte),
                ThoiGian: DateTime.SpecifyKind(r.GetDateTime(6), DateTimeKind.Utc),
                DaSua: daSua,
                DuongDanTep: r.IsDBNull(8) ? null : r.GetString(8),
                PhanHoiAdmin: r.IsDBNull(9) ? null : r.GetString(9),
                ThoiGianPhanHoi: r.IsDBNull(10) ? null : DateTime.SpecifyKind(r.GetDateTime(10), DateTimeKind.Utc)));
        }
        return list;
    }

    public async Task<(SupportTicketWireItem? Ticket, int? OwnerUserId, string? OwnerUsername)> UpdateSupportTicketAsync(
        long ticketId, int actorUserId, bool? daSua, string? phanHoiAdmin, string? clientIp, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        string newStatus = daSua == true ? "Đã khắc phục" : "Đang xử lý";
        string? note = string.IsNullOrWhiteSpace(phanHoiAdmin) ? null : phanHoiAdmin.Trim();
        if (note is { Length: > 1000 }) note = note[..1000];

        using (var upd = conn.CreateCommand())
        {
            upd.CommandText = """
                UPDATE dbo.BaoLoi
                SET TrangThai = CASE WHEN @DaSua IS NULL THEN TrangThai ELSE @TrangThai END,
                    GhiChuXuLy = COALESCE(@PhanHoi, GhiChuXuLy),
                    NguoiXuLyID = @AdminID,
                    NgayCapNhat = SYSUTCDATETIME()
                WHERE BaoLoiID = @TicketID;
                """;
            upd.Parameters.Add("@TicketID", SqlDbType.Int).Value = (int)ticketId;
            upd.Parameters.Add("@DaSua", SqlDbType.Bit).Value = (object?)daSua ?? DBNull.Value;
            upd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = newStatus;
            upd.Parameters.Add("@PhanHoi", SqlDbType.NVarChar, 1000).Value = (object?)note ?? DBNull.Value;
            upd.Parameters.Add("@AdminID", SqlDbType.Int).Value = actorUserId;

            if (await upd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) == 0)
                return (null, null, null);
        }

        await WriteAuditAsync(conn, actorUserId, "SUPPORT_UPDATE", "BaoLoi", ticketId.ToString(),
            $"Cập nhật báo lỗi #{ticketId} ({newStatus}): {note}", clientIp, ct).ConfigureAwait(false);

        using var sel = conn.CreateCommand();
        sel.CommandText = """
            SELECT b.BaoLoiID, b.UserID, ISNULL(u.TenDangNhap, N'user'), ISNULL(b.DoiTuongLienQuan, b.TieuDe),
                   b.MoTa, ISNULL(b.TenTep, N''), ISNULL(b.TongByte, 0), b.NgayTao,
                   b.TrangThai, b.DuongDanTep, b.GhiChuXuLy, b.NgayCapNhat
            FROM dbo.BaoLoi b
            LEFT JOIN dbo.Users u ON u.UserID = b.UserID
            WHERE b.BaoLoiID = @TicketID;
            """;
        sel.Parameters.Add("@TicketID", SqlDbType.Int).Value = (int)ticketId;

        await using var r = await sel.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await r.ReadAsync(ct).ConfigureAwait(false))
            return (null, null, null);

        int? ownerId = r.IsDBNull(1) ? null : r.GetInt32(1);
        string ownerName = r.GetString(2);
        long tongByte = Convert.ToInt64(r.GetValue(6));
        bool done = string.Equals(r.GetString(8), "Đã khắc phục", StringComparison.OrdinalIgnoreCase);

        var item = new SupportTicketWireItem(
            Id: Convert.ToInt64(r.GetValue(0)),
            NguoiGui: ownerName,
            PhanLoai: r.GetString(3),
            MoTa: r.GetString(4),
            TenTep: r.GetString(5),
            KichThuocText: FormatFileSize(tongByte),
            ThoiGian: DateTime.SpecifyKind(r.GetDateTime(7), DateTimeKind.Utc),
            DaSua: done,
            DuongDanTep: r.IsDBNull(9) ? null : r.GetString(9),
            PhanHoiAdmin: r.IsDBNull(10) ? null : r.GetString(10),
            ThoiGianPhanHoi: r.IsDBNull(11) ? null : DateTime.SpecifyKind(r.GetDateTime(11), DateTimeKind.Utc));

        return (item, ownerId, ownerName);
    }

    public async Task<(bool Found, bool Allowed, string? TenFile, string? StoredFileKey)> GetSupportAttachmentMetaAsync(
        long ticketId, int requesterId, bool isStaff, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT UserID, TenTep, DuongDanTep FROM dbo.BaoLoi WHERE BaoLoiID = @TicketID;";
        cmd.Parameters.Add("@TicketID", SqlDbType.Int).Value = (int)ticketId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await r.ReadAsync(ct).ConfigureAwait(false))
            return (false, false, null, null);

        int? ownerId = r.IsDBNull(0) ? null : r.GetInt32(0);
        if (!isStaff && ownerId != requesterId)
            return (true, false, null, null);

        return (true, true, r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2));
    }

    public async Task<List<PersonalNoticeWireItem>> ListPersonalNoticesAsync(int userId, CancellationToken ct = default)
    {
        var list = new List<PersonalNoticeWireItem>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT TOP 50 ThongBaoID, LoaiThongBao, TieuDe, NoiDung, NgayTao
                FROM dbo.ThongBao
                WHERE IsActive = 1 AND TargetUserID = @UserID
                ORDER BY NgayTao DESC, ThongBaoID DESC;
                """;
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                string loai = r.GetString(1) switch
                {
                    "NhacNho" => "LichNhacMoi",
                    "CanhBao" => "BaoMatThietBi",
                    "BaiViet" => "TinNhanTuVan",
                    _ => "HoSoSucKhoe"
                };

                list.Add(new PersonalNoticeWireItem(
                    Id: $"tb-{r.GetInt32(0)}",
                    Loai: loai,
                    TieuDe: r.GetString(2),
                    NoiDung: r.GetString(3),
                    TenBacSi: null,
                    ThoiGian: DateTime.SpecifyKind(r.GetDateTime(4), DateTimeKind.Utc),
                    ReminderId: null,
                    MaHanhDong: null));
            }
        }

        using (var sCmd = conn.CreateCommand())
        {
            sCmd.CommandText = """
                SELECT TOP 30 BaoLoiID, ISNULL(DoiTuongLienQuan, TieuDe), GhiChuXuLy, ISNULL(NgayCapNhat, NgayTao)
                FROM dbo.BaoLoi
                WHERE UserID = @UserID AND GhiChuXuLy IS NOT NULL AND LTRIM(RTRIM(GhiChuXuLy)) <> N''
                ORDER BY ISNULL(NgayCapNhat, NgayTao) DESC, BaoLoiID DESC;
                """;
            sCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await using var r = await sCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                long tid = r.GetInt32(0);
                list.Add(new PersonalNoticeWireItem(
                    Id: $"pn-supp-rep-{tid}",
                    Loai: "BaoLoiHoTro",
                    TieuDe: $"Phản hồi hỗ trợ #{tid} ({r.GetString(1)})",
                    NoiDung: r.GetString(2),
                    TenBacSi: null,
                    ThoiGian: DateTime.SpecifyKind(r.GetDateTime(3), DateTimeKind.Utc),
                    ReminderId: null,
                    MaHanhDong: "MO_HO_TRO"));
            }
        }

        return list.OrderByDescending(x => x.ThoiGian).ToList();
    }

    private static string FormatFileSize(long tongByte) => tongByte <= 0
        ? "0 B"
        : (tongByte >= 1024 * 1024
            ? $"{tongByte / (1024.0 * 1024.0):0.##} MB"
            : $"{Math.Max(1, tongByte / 1024.0):0.#} KB");

    private static async Task WriteAuditAsync(
        SqlConnection conn,
        int userId,
        string action,
        string tableName,
        string targetId,
        string? detail,
        string? clientIp,
        CancellationToken ct)
    {
        string? safeIp = string.IsNullOrWhiteSpace(clientIp) ? null : (clientIp.Length > 45 ? clientIp[..45] : clientIp.Trim());
        string? safeDetail = string.IsNullOrWhiteSpace(detail) ? null : (detail.Length > 2000 ? detail[..2000] : detail.Trim());

        using var auditCmd = conn.CreateCommand();
        auditCmd.CommandText = """
            INSERT INTO dbo.AuditLogs (UserID, HanhDong, TenBang, DoiTuongID, ThanhCong, ChiTiet, ClientIP)
            VALUES (@UserID, @HanhDong, @TenBang, @DoiTuongID, 1, @ChiTiet, @IP);
            """;
        auditCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
        auditCmd.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 60).Value = action.Length > 60 ? action[..60] : action;
        auditCmd.Parameters.Add("@TenBang", SqlDbType.NVarChar, 128).Value = tableName;
        auditCmd.Parameters.Add("@DoiTuongID", SqlDbType.NVarChar, 128).Value = targetId;
        auditCmd.Parameters.Add("@ChiTiet", SqlDbType.NVarChar, 2000).Value = (object?)safeDetail ?? DBNull.Value;
        auditCmd.Parameters.Add("@IP", SqlDbType.VarChar, 45).Value = (object?)safeIp ?? DBNull.Value;
        await auditCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    internal static (string? NhomMau, string? ThuocDangDung, string? SdtNguoiThan, string? LienHeKhanCap, string? DiaChiHienTai)
        ParseEmergencyGhiChu(string? ghiChu)
    {
        if (string.IsNullOrWhiteSpace(ghiChu))
            return (null, null, null, null, null);

        string? nhomMau = null;
        string? thuoc = null;
        string? sdt = null;
        string? lienHe = null;
        string? diaChi = null;

        foreach (string rawLine in ghiChu.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
        {
            string s = rawLine.Trim();
            if (s.StartsWith("Nhóm máu:", StringComparison.OrdinalIgnoreCase))
            {
                string v = s["Nhóm máu:".Length..].Trim();
                if (!string.IsNullOrEmpty(v)) nhomMau = v;
            }
            else if (s.StartsWith("Thuốc đang dùng:", StringComparison.OrdinalIgnoreCase))
            {
                string v = s["Thuốc đang dùng:".Length..].Trim();
                if (!string.IsNullOrEmpty(v)) thuoc = v;
            }
            else if (s.StartsWith("SĐT người thân:", StringComparison.OrdinalIgnoreCase))
            {
                string v = s["SĐT người thân:".Length..].Trim();
                if (!string.IsNullOrEmpty(v)) sdt = v;
            }
            else if (s.StartsWith("Liên hệ khẩn cấp:", StringComparison.OrdinalIgnoreCase))
            {
                string v = s["Liên hệ khẩn cấp:".Length..].Trim();
                if (!string.IsNullOrEmpty(v)) lienHe = v;
            }
            else if (s.StartsWith("Địa chỉ hiện tại:", StringComparison.OrdinalIgnoreCase))
            {
                string v = s["Địa chỉ hiện tại:".Length..].Trim();
                if (!string.IsNullOrEmpty(v)) diaChi = v;
            }
        }

        return (nhomMau, thuoc, sdt, lienHe, diaChi);
    }

    internal sealed record EmergencyContactDto(
        int UserId,
        string TenDangNhap,
        string HoTen,
        string? Email,
        string? DiUng,
        string? BenhNen,
        string? GhiChu,
        string? NhomMau = null,
        string? ThuocDangDung = null,
        string? SoDienThoaiNguoiThan = null,
        string? LienHeKhanCap = null,
        string? DiaChiHienTai = null);

    internal sealed record EmergencyAlertWireItem(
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
        string? DiaChiHienTai,
        bool DaXuLy,
        string? PhanHoiAdmin,
        DateTime? ThoiGianPhanHoi);

    internal sealed record SupportTicketWireItem(
        long Id,
        string NguoiGui,
        string PhanLoai,
        string MoTa,
        string TenTep,
        string KichThuocText,
        DateTime ThoiGian,
        bool DaSua,
        string? DuongDanTep,
        string? PhanHoiAdmin,
        DateTime? ThoiGianPhanHoi);

    internal sealed record PersonalNoticeWireItem(
        string Id,
        string Loai,
        string TieuDe,
        string NoiDung,
        string? TenBacSi,
        DateTime ThoiGian,
        long? ReminderId,
        string? MaHanhDong);
}
