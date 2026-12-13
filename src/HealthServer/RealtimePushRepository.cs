using System.Collections.Concurrent;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class RealtimePushRepository
{
    private readonly DatabaseHelper _database;
    private readonly SemaphoreSlim _schemaLock = new(1, 1);
    private volatile bool _schemaEnsured;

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

    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        if (_schemaEnsured) return;

        await _schemaLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_schemaEnsured) return;

            const string sql = """
                IF OBJECT_ID(N'dbo.ThongBao', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.ThongBao (
                        ThongBaoID bigint IDENTITY(1,1) PRIMARY KEY,
                        Loai nvarchar(50) NOT NULL,
                        TieuDe nvarchar(200) NOT NULL,
                        NoiDung nvarchar(2000) NOT NULL,
                        UuTienCao bit NOT NULL DEFAULT 1,
                        NguoiTaoUserID int NULL,
                        ThoiGianPhat datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                END;

                IF OBJECT_ID(N'dbo.ThongBao_DaDoc', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.ThongBao_DaDoc (
                        ThongBaoID bigint NOT NULL,
                        UserID int NOT NULL,
                        ThoiGianNhan datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                        CONSTRAINT PK_ThongBao_DaDoc PRIMARY KEY (ThongBaoID, UserID)
                    );
                END;

                IF OBJECT_ID(N'dbo.BaoLoi', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.BaoLoi (
                        BaoLoiID bigint IDENTITY(1,1) PRIMARY KEY,
                        UserID int NOT NULL,
                        NguoiGui nvarchar(150) NOT NULL,
                        PhanLoai nvarchar(100) NOT NULL,
                        MoTa nvarchar(2000) NOT NULL,
                        TenTep nvarchar(260) NULL,
                        TongByte bigint NOT NULL DEFAULT 0,
                        DuongDanTep nvarchar(500) NULL,
                        TrangThai nvarchar(50) NOT NULL DEFAULT N'Đã tiếp nhận',
                        NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                END;

                IF OBJECT_ID(N'dbo.Faqs', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Faqs (
                        FaqID int IDENTITY(1,1) PRIMARY KEY,
                        DanhMuc nvarchar(100) NOT NULL,
                        CauHoi nvarchar(500) NOT NULL,
                        CauTraLoi nvarchar(2000) NOT NULL
                    );
                END;

                IF OBJECT_ID(N'dbo.EmergencyAlerts', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.EmergencyAlerts (
                        AlertID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        UserID int NOT NULL,
                        TrieuChung nvarchar(300) NOT NULL,
                        Muc tinyint NOT NULL,
                        TrangThai varchar(20) NOT NULL DEFAULT 'Pending',
                        ThoiGianBao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
                        FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM dbo.Faqs)
                BEGIN
                    INSERT INTO dbo.Faqs (DanhMuc, CauHoi, CauTraLoi) VALUES
                    (N'Tra cứu', N'Kết quả tra cứu trên ứng dụng có thay thế chẩn đoán bác sĩ không?', N'Không. Thông tin chỉ mang tính tham khảo; nếu triệu chứng nặng hoặc kéo dài, bạn hãy đến cơ sở y tế gần nhất.'),
                    (N'Tài khoản', N'Làm sao để khôi phục mật khẩu khi quên?', N'Chọn Quên mật khẩu ở màn hình Đăng nhập, nhập Tên đăng nhập và Email đã đăng ký để nhận mã OTP 6 chữ số.'),
                    (N'Bảo mật', N'Dữ liệu cá nhân và kết nối mạng được bảo vệ như thế nào?', N'Kết nối Client–Server được mã hóa TLS và mật khẩu được băm PBKDF2 600.000 vòng kèm salt riêng.');
                END;
                """;

            await using var conn = _database.CreateConnection();
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

            _schemaEnsured = true;
        }
        finally
        {
            _schemaLock.Release();
        }
    }

    public async Task<EmergencyPushPayload> RecordEmergencyAlertAsync(
        int userId, string trieuChung, int muc, string? clientIp, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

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
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        const string sql = """
            INSERT INTO dbo.ThongBao (Loai, TieuDe, NoiDung, UuTienCao, NguoiTaoUserID)
            OUTPUT INSERTED.ThongBaoID, INSERTED.ThoiGianPhat
            VALUES (@Loai, @TieuDe, @NoiDung, @UuTienCao, @UserID);
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Loai", string.IsNullOrWhiteSpace(payload.Loai) ? "HeThong" : payload.Loai.Trim());
        cmd.Parameters.AddWithValue("@TieuDe", payload.TieuDe.Trim());
        cmd.Parameters.AddWithValue("@NoiDung", payload.NoiDung.Trim());
        cmd.Parameters.AddWithValue("@UuTienCao", payload.UuTienCao);
        cmd.Parameters.AddWithValue("@UserID", creatorUserId);

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await r.ReadAsync(ct).ConfigureAwait(false);
        long id = r.GetInt64(0);
        DateTime thoiGian = r.GetDateTime(1);

        return new BroadcastItemDto(
            id,
            string.IsNullOrWhiteSpace(payload.Loai) ? "HeThong" : payload.Loai.Trim(),
            payload.TieuDe.Trim(),
            payload.NoiDung.Trim(),
            payload.UuTienCao,
            thoiGian);
    }

    public async Task<List<BroadcastItemDto>> GetBroadcastListAsync(CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        var list = new List<BroadcastItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 50 ThongBaoID, Loai, TieuDe, NoiDung, UuTienCao, ThoiGianPhat
            FROM dbo.ThongBao
            ORDER BY ThoiGianPhat DESC, ThongBaoID DESC;
            """;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new BroadcastItemDto(
                r.GetInt64(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetBoolean(4),
                r.GetDateTime(5)));
        }
        return list;
    }

    public async Task<List<BroadcastItemDto>> GetUnreadBroadcastsForUserAsync(int userId, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        var list = new List<BroadcastItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 20 tb.ThongBaoID, tb.Loai, tb.TieuDe, tb.NoiDung, tb.UuTienCao, tb.ThoiGianPhat
            FROM dbo.ThongBao tb
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.ThongBao_DaDoc dd
                WHERE dd.ThongBaoID = tb.ThongBaoID AND dd.UserID = @UserID
            )
            ORDER BY tb.ThoiGianPhat ASC, tb.ThongBaoID ASC;
            """;
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new BroadcastItemDto(
                r.GetInt64(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetBoolean(4),
                r.GetDateTime(5)));
        }
        return list;
    }

    public async Task MarkBroadcastDeliveredAsync(long thongBaoId, int userId, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.ThongBao_DaDoc WHERE ThongBaoID = @ThongBaoID AND UserID = @UserID)
                INSERT INTO dbo.ThongBao_DaDoc (ThongBaoID, UserID) VALUES (@ThongBaoID, @UserID);
            """;
        cmd.Parameters.AddWithValue("@ThongBaoID", thongBaoId);
        cmd.Parameters.AddWithValue("@UserID", userId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<List<FaqItemDto>> GetFaqsAsync(string? tuKhoa, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        var list = new List<FaqItemDto>();
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();

        if (string.IsNullOrWhiteSpace(tuKhoa))
        {
            cmd.CommandText = "SELECT FaqID, DanhMuc, CauHoi, CauTraLoi FROM dbo.Faqs ORDER BY FaqID ASC;";
        }
        else
        {
            cmd.CommandText = """
                SELECT FaqID, DanhMuc, CauHoi, CauTraLoi
                FROM dbo.Faqs
                WHERE DanhMuc LIKE @Kw OR CauHoi LIKE @Kw OR CauTraLoi LIKE @Kw
                ORDER BY FaqID ASC;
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
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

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

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO dbo.BaoLoi (UserID, NguoiGui, PhanLoai, MoTa, TenTep, TongByte, DuongDanTep)
            OUTPUT INSERTED.BaoLoiID, INSERTED.NgayTao
            VALUES (@UserID, @NguoiGui, @PhanLoai, @MoTa, @TenTep, @TongByte, @DuongDanTep);
            """;
        cmd.Parameters.AddWithValue("@UserID", userId);
        cmd.Parameters.AddWithValue("@NguoiGui", nguoiGui);
        cmd.Parameters.AddWithValue("@PhanLoai", phanLoai);
        cmd.Parameters.AddWithValue("@MoTa", moTa);
        cmd.Parameters.AddWithValue("@TenTep", (object?)tenTep ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TongByte", tongByte);
        cmd.Parameters.AddWithValue("@DuongDanTep", (object?)duongDanTep ?? DBNull.Value);

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await r.ReadAsync(ct).ConfigureAwait(false);
        long id = r.GetInt64(0);
        DateTime ngayTao = r.GetDateTime(1);

        string kichThuoc = tongByte <= 0
            ? "0 B"
            : (tongByte >= 1024 * 1024
                ? $"{tongByte / (1024.0 * 1024.0):0.##} MB"
                : $"{Math.Max(1, tongByte / 1024.0):0.#} KB");

        return new BaoLoiTicketDto(
            id,
            nguoiGui,
            phanLoai,
            moTa,
            tenTep,
            kichThuoc,
            duongDanTep,
            "Đã tiếp nhận",
            ngayTao);
    }
}
