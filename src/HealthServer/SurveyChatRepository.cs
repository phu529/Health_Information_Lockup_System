using System.Data;
using System.Text.Json;
using HealthServer.Helpers;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class SurveyChatRepository
{
    private readonly DatabaseHelper _database;
    private readonly SemaphoreSlim _schemaLock = new(1, 1);
    private volatile bool _schemaEnsured;

    // Nhóm từ đồng nghĩa y khoa phổ biến (ví dụ: ói / nôn / mửa) để gom khi đối chiếu triệu chứng
    private static readonly string[][] SynonymGroups =
    [
        ["oi", "non", "mua", "buon non", "non oi"],
        ["sot", "nong sot", "than nhiet cao", "sot cao", "sot nhe"],
        ["ho", "ho khan", "ho co dom", "ho keo dai"],
        ["dau dau", "nhuc dau", "nang dau"],
        ["kho tho", "hut hoi", "tho gap", "nghet tho"],
        ["tieu chay", "di ngoai", "di long", "dau bung di ngoai"],
        ["met moi", "ue oai", "suy nhuoc", "kiet suc"],
        ["dau hong", "rat hong", "viem hong"]
    ];

    public SurveyChatRepository(DatabaseHelper database)
    {
        _database = database;
    }

    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        if (_schemaEnsured) return;

        await _schemaLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_schemaEnsured) return;

            const string sql = """
                IF OBJECT_ID(N'dbo.QuickSurveys', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.QuickSurveys (
                        SurveyID bigint IDENTITY(1,1) PRIMARY KEY,
                        UserID int NOT NULL,
                        GioiTinh nvarchar(20) NOT NULL,
                        NamSinh int NOT NULL,
                        ChieuCaoCm decimal(5,2) NULL,
                        CanNangKg decimal(5,2) NULL,
                        DangMangThaiChoConBu bit NULL,
                        MaNhomCoQuan nvarchar(50) NOT NULL,
                        TenNhomCoQuan nvarchar(150) NOT NULL,
                        TrieuChungIdsJson nvarchar(max) NOT NULL,
                        TenTrieuChungJson nvarchar(max) NOT NULL,
                        NhietDoC decimal(4,1) NULL,
                        ThoiGianKeoDai nvarchar(100) NOT NULL,
                        MucDoKhoChiu nvarchar(100) NOT NULL,
                        BenhNenJson nvarchar(max) NULL,
                        TienSuPhauThuat nvarchar(500) NULL,
                        ThuocDangDung nvarchar(500) NULL,
                        DiUngThuoc nvarchar(500) NULL,
                        DiUngKhac nvarchar(500) NULL,
                        HutThuocLa nvarchar(100) NULL,
                        RuouBia nvarchar(100) NULL,
                        GhiChuThem nvarchar(1000) NULL,
                        GoiYThamKhao nvarchar(max) NULL,
                        NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                    CREATE INDEX IX_QuickSurveys_UserID_NgayTao ON dbo.QuickSurveys(UserID, NgayTao DESC);
                END;

                IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Doctors (
                        DoctorID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        HoTen nvarchar(150) NOT NULL,
                        ChuyenKhoa nvarchar(150) NOT NULL,
                        ChucVu nvarchar(200) NULL,
                        NoiCongTac nvarchar(250) NOT NULL,
                        SDTCongKhai nvarchar(120) NULL,
                        SoCchn nvarchar(100) NULL,
                        CoSoCchnCongKhai bit NOT NULL DEFAULT 0,
                        DangRanh bit NOT NULL DEFAULT 1,
                        IsPublished bit NOT NULL DEFAULT 1,
                        LaBacSiAoHeThong bit NOT NULL DEFAULT 0
                    );
                END;

                IF NOT EXISTS (SELECT 1 FROM dbo.Doctors)
                BEGIN
                    INSERT INTO dbo.Doctors (HoTen, ChuyenKhoa, NoiCongTac, DangRanh, IsPublished, LaBacSiAoHeThong)
                    VALUES (N'Bác sĩ tư vấn hệ thống', N'Tư vấn chung', N'Hệ thống trực tuyến', 1, 1, 1);
                END;

                IF OBJECT_ID(N'dbo.TinNhan', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.TinNhan (
                        TinNhanID bigint IDENTITY(1,1) PRIMARY KEY,
                        TuUserID int NOT NULL,
                        DenUserID int NULL,
                        DoctorID int NOT NULL,
                        ChuyenKhoa nvarchar(150) NOT NULL,
                        NguoiGui nvarchar(150) NOT NULL,
                        LaBenhNhan bit NOT NULL,
                        NoiDung nvarchar(2000) NOT NULL,
                        SurveyID bigint NULL,
                        DaGui bit NOT NULL DEFAULT 0,
                        ThoiGian datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                    CREATE INDEX IX_TinNhan_Pending ON dbo.TinNhan(DenUserID, LaBenhNhan, DaGui, ThoiGian);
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

    public async Task<SurveySubmitResponsePayload> SubmitSurveyAsync(
        int userId, SurveySubmitPayload payload, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        var symptomNames = await GetSymptomNamesByIdsAsync(payload.TrieuChungIds, ct).ConfigureAwait(false);
        var suggestedDiseases = await MatchDiseasesAsync(payload.TrieuChungIds, symptomNames, ct).ConfigureAwait(false);

        string goiYThamKhao = suggestedDiseases.Length > 0
            ? string.Join("; ", suggestedDiseases.Take(3).Select(d => $"{d.TenBenh} ({d.SoTrieuChungDu}/{d.TongTrieuChungBenh} - {d.NhanMucDu})"))
            : "Chưa có bệnh trùng khớp rõ ràng trong dữ liệu hiện có (chỉ mang tính tham khảo).";

        const string insertSql = """
            INSERT INTO dbo.QuickSurveys (
                UserID, GioiTinh, NamSinh, ChieuCaoCm, CanNangKg, DangMangThaiChoConBu,
                MaNhomCoQuan, TenNhomCoQuan, TrieuChungIdsJson, TenTrieuChungJson,
                NhietDoC, ThoiGianKeoDai, MucDoKhoChiu, BenhNenJson,
                TienSuPhauThuat, ThuocDangDung, DiUngThuoc, DiUngKhac,
                HutThuocLa, RuouBia, GhiChuThem, GoiYThamKhao
            )
            OUTPUT INSERTED.SurveyID
            VALUES (
                @UserID, @GioiTinh, @NamSinh, @ChieuCaoCm, @CanNangKg, @DangMangThaiChoConBu,
                @MaNhomCoQuan, @TenNhomCoQuan, @TrieuChungIdsJson, @TenTrieuChungJson,
                @NhietDoC, @ThoiGianKeoDai, @MucDoKhoChiu, @BenhNenJson,
                @TienSuPhauThuat, @ThuocDangDung, @DiUngThuoc, @DiUngKhac,
                @HutThuocLa, @RuouBia, @GhiChuThem, @GoiYThamKhao
            );
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = insertSql;

        cmd.Parameters.AddWithValue("@UserID", userId);
        cmd.Parameters.AddWithValue("@GioiTinh", payload.GioiTinh.Trim());
        cmd.Parameters.AddWithValue("@NamSinh", payload.NamSinh);
        cmd.Parameters.AddWithValue("@ChieuCaoCm", (object?)payload.ChieuCaoCm ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CanNangKg", (object?)payload.CanNangKg ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DangMangThaiChoConBu", (object?)payload.DangMangThaiChoConBu ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MaNhomCoQuan", payload.MaNhomCoQuan.Trim());
        cmd.Parameters.AddWithValue("@TenNhomCoQuan", payload.TenNhomCoQuan.Trim());
        cmd.Parameters.AddWithValue("@TrieuChungIdsJson", JsonSerializer.Serialize(payload.TrieuChungIds));
        cmd.Parameters.AddWithValue("@TenTrieuChungJson", JsonSerializer.Serialize(symptomNames));
        cmd.Parameters.AddWithValue("@NhietDoC", (object?)payload.NhietDoC ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ThoiGianKeoDai", payload.ThoiGianKeoDai.Trim());
        cmd.Parameters.AddWithValue("@MucDoKhoChiu", payload.MucDoKhoChiu.Trim());
        cmd.Parameters.AddWithValue("@BenhNenJson", payload.BenhNenChon is { Length: > 0 } ? JsonSerializer.Serialize(payload.BenhNenChon) : DBNull.Value);
        cmd.Parameters.AddWithValue("@TienSuPhauThuat", NullIfWhiteSpace(payload.TienSuPhauThuat));
        cmd.Parameters.AddWithValue("@ThuocDangDung", NullIfWhiteSpace(payload.ThuocDangDung));
        cmd.Parameters.AddWithValue("@DiUngThuoc", NullIfWhiteSpace(payload.DiUngThuoc));
        cmd.Parameters.AddWithValue("@DiUngKhac", NullIfWhiteSpace(payload.DiUngKhac));
        cmd.Parameters.AddWithValue("@HutThuocLa", NullIfWhiteSpace(payload.HutThuocLa));
        cmd.Parameters.AddWithValue("@RuouBia", NullIfWhiteSpace(payload.RuouBia));
        cmd.Parameters.AddWithValue("@GhiChuThem", NullIfWhiteSpace(payload.GhiChuThem));
        cmd.Parameters.AddWithValue("@GoiYThamKhao", goiYThamKhao);

        long surveyId = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
        return new SurveySubmitResponsePayload(surveyId, goiYThamKhao, suggestedDiseases);
    }

    public async Task<QuickSurveyDto?> GetLatestSurveyAsync(int userId, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        const string sql = """
            SELECT TOP 1
                SurveyID, GioiTinh, NamSinh, ChieuCaoCm, CanNangKg, DangMangThaiChoConBu,
                MaNhomCoQuan, TenNhomCoQuan, TrieuChungIdsJson, TenTrieuChungJson,
                NhietDoC, ThoiGianKeoDai, MucDoKhoChiu, BenhNenJson,
                TienSuPhauThuat, ThuocDangDung, DiUngThuoc, DiUngKhac,
                HutThuocLa, RuouBia, GhiChuThem, ISNULL(GoiYThamKhao, N''), NgayTao
            FROM dbo.QuickSurveys
            WHERE UserID = @UserID
            ORDER BY NgayTao DESC, SurveyID DESC;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await reader.ReadAsync(ct).ConfigureAwait(false))
            return null;

        return ReadQuickSurveyDto(reader);
    }

    public async Task<QuickSurveyDto?> GetSurveyByIdAsync(long surveyId, int userId, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        const string sql = """
            SELECT TOP 1
                SurveyID, GioiTinh, NamSinh, ChieuCaoCm, CanNangKg, DangMangThaiChoConBu,
                MaNhomCoQuan, TenNhomCoQuan, TrieuChungIdsJson, TenTrieuChungJson,
                NhietDoC, ThoiGianKeoDai, MucDoKhoChiu, BenhNenJson,
                TienSuPhauThuat, ThuocDangDung, DiUngThuoc, DiUngKhac,
                HutThuocLa, RuouBia, GhiChuThem, ISNULL(GoiYThamKhao, N''), NgayTao
            FROM dbo.QuickSurveys
            WHERE SurveyID = @SurveyID AND UserID = @UserID;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@SurveyID", surveyId);
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false) ? ReadQuickSurveyDto(reader) : null;
    }

    public async Task<(ChatSendResponsePayload Response, ChatRecvPayload PushPayload, int? TargetUserId)> SaveChatMessageAsync(
        int senderUserId, string senderRole, ChatSendPayload payload, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        bool isDoctorSender = string.Equals(senderRole, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        bool laBenhNhan = !isDoctorSender;

        var senderInfo = await GetUserBasicInfoAsync(senderUserId, ct).ConfigureAwait(false);
        var doctorInfo = await GetDoctorInfoAsync(payload.DoctorId, ct).ConfigureAwait(false);

        int? targetUserId = null;
        if (isDoctorSender)
        {
            targetUserId = await ResolveLatestPatientForDoctorAsync(payload.DoctorId, ct).ConfigureAwait(false);
        }

        QuickSurveyDto? attachedSurvey = null;
        if (laBenhNhan && payload.DinhKemKhaoSat)
        {
            attachedSurvey = payload.SurveyId is long sid
                ? await GetSurveyByIdAsync(sid, senderUserId, ct).ConfigureAwait(false)
                : await GetLatestSurveyAsync(senderUserId, ct).ConfigureAwait(false);
        }

        long? attachedSurveyId = attachedSurvey?.SurveyId;
        string nguoiGui = laBenhNhan
            ? (string.IsNullOrWhiteSpace(senderInfo.HoTen) ? senderInfo.TenDangNhap : senderInfo.HoTen)
            : doctorInfo.HoTen;

        const string insertSql = """
            INSERT INTO dbo.TinNhan (
                TuUserID, DenUserID, DoctorID, ChuyenKhoa, NguoiGui, LaBenhNhan, NoiDung, SurveyID, DaGui
            )
            OUTPUT INSERTED.TinNhanID, INSERTED.ThoiGian
            VALUES (
                @TuUserID, @DenUserID, @DoctorID, @ChuyenKhoa, @NguoiGui, @LaBenhNhan, @NoiDung, @SurveyID, 0
            );
            """;

        long tinNhanId;
        DateTime thoiGian;
        await using (var conn = _database.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = insertSql;
            cmd.Parameters.AddWithValue("@TuUserID", senderUserId);
            cmd.Parameters.AddWithValue("@DenUserID", (object?)targetUserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DoctorID", doctorInfo.DoctorId);
            cmd.Parameters.AddWithValue("@ChuyenKhoa", string.IsNullOrWhiteSpace(payload.ChuyenKhoa) ? doctorInfo.ChuyenKhoa : payload.ChuyenKhoa.Trim());
            cmd.Parameters.AddWithValue("@NguoiGui", nguoiGui);
            cmd.Parameters.AddWithValue("@LaBenhNhan", laBenhNhan);
            cmd.Parameters.AddWithValue("@NoiDung", payload.NoiDung.Trim());
            cmd.Parameters.AddWithValue("@SurveyID", (object?)attachedSurveyId ?? DBNull.Value);

            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await reader.ReadAsync(ct).ConfigureAwait(false);
            tinNhanId = reader.GetInt64(0);
            thoiGian = reader.GetDateTime(1);
        }

        string chuyenKhoa = string.IsNullOrWhiteSpace(payload.ChuyenKhoa) ? doctorInfo.ChuyenKhoa : payload.ChuyenKhoa.Trim();
        int patientUserId = laBenhNhan ? senderUserId : (targetUserId ?? 0);
        var patientInfo = laBenhNhan ? senderInfo : await GetUserBasicInfoAsync(patientUserId, ct).ConfigureAwait(false);

        var pushPayload = new ChatRecvPayload(
            tinNhanId,
            doctorInfo.DoctorId,
            chuyenKhoa,
            patientUserId,
            patientInfo.TenDangNhap,
            patientInfo.HoTen,
            nguoiGui,
            laBenhNhan,
            payload.NoiDung.Trim(),
            thoiGian,
            attachedSurvey);

        var sendResponse = new ChatSendResponsePayload(
            tinNhanId,
            doctorInfo.HoTen,
            doctorInfo.DangRanh,
            attachedSurveyId,
            "Đã lưu tin nhắn");

        return (sendResponse, pushPayload, targetUserId);
    }

    public async Task<List<ChatRecvPayload>> GetPendingMessagesAsync(
        int userId, string role, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        bool isDoctor = string.Equals(role, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        string sql = isDoctor
            ? """
              SELECT m.TinNhanID, m.DoctorID, m.ChuyenKhoa, m.TuUserID,
                     ISNULL(u.TenDangNhap, N''), ISNULL(u.HoTen, m.NguoiGui),
                     m.NguoiGui, m.LaBenhNhan, m.NoiDung, m.ThoiGian, m.SurveyID
              FROM dbo.TinNhan m
              LEFT JOIN dbo.Users u ON u.UserID = m.TuUserID
              WHERE m.LaBenhNhan = 1 AND m.DaGui = 0
              ORDER BY m.ThoiGian ASC, m.TinNhanID ASC;
              """
            : """
              SELECT m.TinNhanID, m.DoctorID, m.ChuyenKhoa, ISNULL(m.DenUserID, @UserID),
                     ISNULL(u.TenDangNhap, N''), ISNULL(u.HoTen, N''),
                     m.NguoiGui, m.LaBenhNhan, m.NoiDung, m.ThoiGian, m.SurveyID
              FROM dbo.TinNhan m
              LEFT JOIN dbo.Users u ON u.UserID = m.DenUserID
              WHERE m.LaBenhNhan = 0 AND m.DenUserID = @UserID AND m.DaGui = 0
              ORDER BY m.ThoiGian ASC, m.TinNhanID ASC;
              """;

        var rawItems = new List<(long TinNhanId, int DoctorId, string ChuyenKhoa, int PatientUserId, string Username, string HoTen, string NguoiGui, bool LaBenhNhan, string NoiDung, DateTime ThoiGian, long? SurveyId)>();

        await using (var conn = _database.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            if (!isDoctor)
                cmd.Parameters.AddWithValue("@UserID", userId);

            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                rawItems.Add((
                    reader.GetInt64(0),
                    reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetInt32(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetBoolean(7),
                    reader.GetString(8),
                    reader.GetDateTime(9),
                    reader.IsDBNull(10) ? null : reader.GetInt64(10)));
            }
        }

        var result = new List<ChatRecvPayload>(rawItems.Count);
        foreach (var item in rawItems)
        {
            QuickSurveyDto? phieu = item.SurveyId is long sid
                ? await GetSurveyByIdAsync(sid, item.PatientUserId, ct).ConfigureAwait(false)
                : null;

            result.Add(new ChatRecvPayload(
                item.TinNhanId,
                item.DoctorId,
                item.ChuyenKhoa,
                item.PatientUserId,
                item.Username,
                item.HoTen,
                item.NguoiGui,
                item.LaBenhNhan,
                item.NoiDung,
                item.ThoiGian,
                phieu));
        }

        return result;
    }

    public async Task MarkMessageDeliveredAsync(long tinNhanId, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE dbo.TinNhan SET DaGui = 1 WHERE TinNhanID = @Id;";
        cmd.Parameters.AddWithValue("@Id", tinNhanId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<(int DoctorId, bool DangRanh)> UpdateDoctorStatusAsync(
        int doctorId, string trangThai, CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct).ConfigureAwait(false);

        string normalized = string.Equals(trangThai, "Ranh", StringComparison.OrdinalIgnoreCase) ? "Ranh" : "Ban";
        bool dangRanh = normalized == "Ranh";

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        if (doctorId > 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE dbo.Doctors
                SET DangRanh = @DangRanh
                WHERE DoctorID = @DoctorID;
                """;
            cmd.Parameters.AddWithValue("@DangRanh", dangRanh);
            cmd.Parameters.AddWithValue("@DoctorID", doctorId);
            int affected = await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            if (affected > 0)
                return (doctorId, dangRanh);
        }

        using var fallbackCmd = conn.CreateCommand();
        fallbackCmd.CommandText = """
            UPDATE TOP (1) dbo.Doctors
            SET DangRanh = @DangRanh
            OUTPUT INSERTED.DoctorID
            WHERE LaBacSiAoHeThong = 1;
            """;
        fallbackCmd.Parameters.AddWithValue("@DangRanh", dangRanh);
        var updatedId = await fallbackCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        if (updatedId is int id)
            return (id, dangRanh);

        using var anyCmd = conn.CreateCommand();
        anyCmd.CommandText = """
            UPDATE TOP (1) dbo.Doctors
            SET DangRanh = @DangRanh
            OUTPUT INSERTED.DoctorID;
            """;
        anyCmd.Parameters.AddWithValue("@DangRanh", dangRanh);
        var firstId = await anyCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return (firstId is int fid ? fid : 1, dangRanh);
    }

    /// <summary>
    /// Đối chiếu triệu chứng (kèm gom từ đồng nghĩa như ói/nôn/mửa) và tính mức khớp x/y:
    /// Ít (&lt; 0.5), Vừa (&gt;= 0.5 và &lt; 1.0), Đủ (&gt;= 1.0).
    /// </summary>
    private async Task<SearchDiseaseItemDto[]> MatchDiseasesAsync(
        int[] selectedSymptomIds, List<string> selectedNames, CancellationToken ct)
    {
        if (selectedSymptomIds.Length == 0)
            return Array.Empty<SearchDiseaseItemDto>();

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        // 1) Nạp toàn bộ triệu chứng để mở rộng từ đồng nghĩa (ví dụ: ói / nôn / mửa)
        var expandedIds = new HashSet<int>(selectedSymptomIds);
        var normalizedTerms = new HashSet<string>(
            selectedNames.Select(TextNormalizer.RemoveDiacritics).Where(s => s.Length > 0));

        foreach (var term in normalizedTerms.ToList())
        {
            foreach (var group in SynonymGroups)
            {
                if (group.Any(g => term.Contains(g, StringComparison.Ordinal) || g.Contains(term, StringComparison.Ordinal)))
                {
                    foreach (var syn in group)
                        normalizedTerms.Add(syn);
                }
            }
        }

        using (var symCmd = conn.CreateCommand())
        {
            symCmd.CommandText = "SELECT SymptomID, TenTrieuChung FROM dbo.Symptoms;";
            await using var sr = await symCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await sr.ReadAsync(ct).ConfigureAwait(false))
            {
                int sid = sr.GetInt32(0);
                string sname = TextNormalizer.RemoveDiacritics(sr.GetString(1));
                if (normalizedTerms.Any(t => sname.Contains(t, StringComparison.Ordinal) || t.Contains(sname, StringComparison.Ordinal)))
                    expandedIds.Add(sid);
            }
        }

        // 2) Lấy danh sách bệnh kèm tổng số triệu chứng (y) và số triệu chứng khớp (x)
        const string diseaseSql = """
            SELECT d.DiseaseID,
                   d.TenBenh,
                   ISNULL(d.MaICD, N''),
                   ISNULL(d.MucDoPhoBien, N'Chưa xác định'),
                   ISNULL(d.MoTa, N''),
                   ISNULL(d.KhuyenNghiDiKham, N'Theo dõi và khám bác sĩ khi triệu chứng kéo dài.'),
                   ISNULL(d.Nguon, N''),
                   ISNULL(CONVERT(varchar(10), d.NgayTruyCap, 23), ''),
                   ds.SymptomID
            FROM dbo.Diseases d
            INNER JOIN dbo.DiseaseSymptoms ds ON ds.DiseaseID = d.DiseaseID;
            """;

        var map = new Dictionary<int, (string TenBenh, string MaIcd, string MucDoPhoBien, string MoTa, string KhiNaoDiKham, string Nguon, string NgayTruyCap, HashSet<int> AllSymptoms)>();
        using (var dCmd = conn.CreateCommand())
        {
            dCmd.CommandText = diseaseSql;
            await using var dr = await dCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await dr.ReadAsync(ct).ConfigureAwait(false))
            {
                int did = dr.GetInt32(0);
                if (!map.TryGetValue(did, out var entry))
                {
                    entry = (
                        dr.GetString(1),
                        dr.GetString(2),
                        dr.GetString(3),
                        dr.GetString(4),
                        dr.GetString(5),
                        dr.GetString(6),
                        dr.GetString(7),
                        new HashSet<int>());
                    map[did] = entry;
                }
                entry.AllSymptoms.Add(dr.GetInt32(8));
            }
        }

        var results = new List<SearchDiseaseItemDto>();
        foreach (var (did, info) in map)
        {
            int y = info.AllSymptoms.Count;
            if (y == 0) continue;

            int x = info.AllSymptoms.Count(expandedIds.Contains);
            if (x == 0) continue;

            double tyLe = (double)x / y;
            string nhanMucDu = tyLe >= 1.0 ? "Đủ" : (tyLe >= 0.5 ? "Vừa" : "Ít");
            int nhomMuc = tyLe >= 1.0 ? 3 : (tyLe >= 0.5 ? 2 : 1);

            results.Add(new SearchDiseaseItemDto(
                did,
                string.Empty,
                string.Empty,
                info.TenBenh,
                info.MaIcd,
                info.MucDoPhoBien,
                0,
                DateTime.UtcNow,
                info.MoTa,
                info.KhiNaoDiKham,
                x,
                y,
                info.AllSymptoms.ToArray(),
                Array.Empty<int>(),
                string.Empty,
                info.Nguon,
                info.NgayTruyCap,
                x,
                nhomMuc,
                Math.Round(tyLe, 2),
                Math.Round(tyLe, 2),
                nhanMucDu,
                1,
                1,
                0,
                0,
                Array.Empty<string>(),
                true,
                true));
        }

        return results
            .OrderByDescending(r => r.TyLe)
            .ThenByDescending(r => r.SoTrieuChungDu)
            .Take(15)
            .ToArray();
    }

    private async Task<List<string>> GetSymptomNamesByIdsAsync(int[] ids, CancellationToken ct)
    {
        var names = new List<string>();
        if (ids.Length == 0) return names;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var paramNames = ids.Select((_, i) => $"@id{i}").ToArray();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT TenTrieuChung FROM dbo.Symptoms WHERE SymptomID IN ({string.Join(",", paramNames)});";
        for (int i = 0; i < ids.Length; i++)
            cmd.Parameters.AddWithValue(paramNames[i], ids[i]);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            names.Add(reader.GetString(0));

        return names;
    }

    private async Task<(string TenDangNhap, string HoTen)> GetUserBasicInfoAsync(int userId, CancellationToken ct)
    {
        if (userId <= 0) return (string.Empty, string.Empty);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT TenDangNhap, ISNULL(HoTen, TenDangNhap) FROM dbo.Users WHERE UserID = @UserID;";
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false)
            ? (reader.GetString(0), reader.GetString(1))
            : (string.Empty, string.Empty);
    }

    private async Task<(int DoctorId, string HoTen, string ChuyenKhoa, bool DangRanh)> GetDoctorInfoAsync(
        int doctorId, CancellationToken ct)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = doctorId > 0
            ? "SELECT TOP 1 DoctorID, HoTen, ChuyenKhoa, DangRanh FROM dbo.Doctors WHERE DoctorID = @DoctorID;"
            : "SELECT TOP 1 DoctorID, HoTen, ChuyenKhoa, DangRanh FROM dbo.Doctors ORDER BY LaBacSiAoHeThong DESC, DoctorID ASC;";
        if (doctorId > 0)
            cmd.Parameters.AddWithValue("@DoctorID", doctorId);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            return (
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3));
        }

        return (doctorId > 0 ? doctorId : 1, "Bác sĩ tư vấn", "Tư vấn chung", true);
    }

    private async Task<int?> ResolveLatestPatientForDoctorAsync(int doctorId, CancellationToken ct)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 1 TuUserID
            FROM dbo.TinNhan
            WHERE LaBenhNhan = 1 AND (@DoctorID <= 0 OR DoctorID = @DoctorID)
            ORDER BY ThoiGian DESC, TinNhanID DESC;
            """;
        cmd.Parameters.AddWithValue("@DoctorID", doctorId);
        var val = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return val is int uid ? uid : null;
    }

    private static QuickSurveyDto ReadQuickSurveyDto(SqlDataReader reader)
    {
        int[] ids = JsonSerializer.Deserialize<int[]>(reader.GetString(8)) ?? Array.Empty<int>();
        string[] names = JsonSerializer.Deserialize<string[]>(reader.GetString(9)) ?? Array.Empty<string>();
        string[] benhNen = reader.IsDBNull(13)
            ? Array.Empty<string>()
            : (JsonSerializer.Deserialize<string[]>(reader.GetString(13)) ?? Array.Empty<string>());

        return new QuickSurveyDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetInt32(2),
            reader.IsDBNull(3) ? null : reader.GetDecimal(3),
            reader.IsDBNull(4) ? null : reader.GetDecimal(4),
            reader.IsDBNull(5) ? null : reader.GetBoolean(5),
            reader.GetString(6),
            reader.GetString(7),
            ids,
            names,
            reader.IsDBNull(10) ? null : reader.GetDecimal(10),
            reader.GetString(11),
            reader.GetString(12),
            benhNen,
            reader.IsDBNull(14) ? null : reader.GetString(14),
            reader.IsDBNull(15) ? null : reader.GetString(15),
            reader.IsDBNull(16) ? null : reader.GetString(16),
            reader.IsDBNull(17) ? null : reader.GetString(17),
            reader.IsDBNull(18) ? null : reader.GetString(18),
            reader.IsDBNull(19) ? null : reader.GetString(19),
            reader.IsDBNull(20) ? null : reader.GetString(20),
            reader.GetString(21),
            reader.GetDateTime(22));
    }

    private static object NullIfWhiteSpace(string? s) =>
        string.IsNullOrWhiteSpace(s) ? DBNull.Value : s.Trim();
}
