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

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var userCmd = conn.CreateCommand())
        {
            userCmd.CommandText = """
                SELECT u.TenDangNhap, ISNULL(u.HoTen, u.TenDangNhap), hp.DiUng, hp.BenhNen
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

        return new EmergencyPushPayload(
            alertId,
            userId,
            tenDangNhap,
            hoTen,
            trieuChung,
            muc,
            DateTime.Now,
            NhomMau: null,
            DiUng: diUng,
            BenhNen: benhNen,
            ThuocDangDung: null,
            SoDienThoaiNguoiThan: null,
            LienHeKhanCap: null,
            DiaChiHienTai: null);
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
}
