using System.Data;
using System.Text.Json;
using HealthServer.Helpers;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

internal sealed class SurveyChatRepository
{
    private readonly DatabaseHelper _database;
    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private volatile bool _defaultDoctorEnsured;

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

    private sealed record SurveyPartAData(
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
        string MucDoKhoChiu);

    private sealed record SurveyPartBData(
        string[] BenhNenChon,
        string? TienSuPhauThuat,
        string? ThuocDangDung,
        string? DiUngThuoc,
        string? DiUngKhac);

    private sealed record SurveyPartCData(
        string? HutThuocLa,
        string? RuouBia);

    public SurveyChatRepository(DatabaseHelper database)
    {
        _database = database;
    }

    private async Task EnsureDefaultDoctorSeedAsync(CancellationToken ct = default)
    {
        if (_defaultDoctorEnsured) return;

        await _seedLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_defaultDoctorEnsured) return;

            const string sql = """
                IF OBJECT_ID(N'dbo.BacSi', N'U') IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM dbo.BacSi)
                BEGIN
                    INSERT INTO dbo.BacSi (HoTen, ChuyenKhoa, BenhVien, TrangThai, IsActive)
                    VALUES (N'Bác sĩ tư vấn hệ thống', N'Tư vấn chung', N'Hệ thống trực tuyến', N'Bận', 1);
                END;
                """;

            await using var conn = _database.CreateConnection();
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

            _defaultDoctorEnsured = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    public async Task<SurveySubmitResponsePayload> SubmitSurveyAsync(
        int userId, SurveySubmitPayload payload, CancellationToken ct = default)
    {
        var symptomNames = await GetSymptomNamesByIdsAsync(payload.TrieuChungIds, ct).ConfigureAwait(false);
        var suggestedDiseases = await MatchDiseasesAsync(payload.TrieuChungIds, symptomNames, ct).ConfigureAwait(false);

        string goiYThamKhao = suggestedDiseases.Length > 0
            ? string.Join("; ", suggestedDiseases.Take(3).Select(d => $"{d.TenBenh} ({d.SoTrieuChungDu}/{d.TongTrieuChungBenh} - {d.NhanMucDu})"))
            : "Chưa có bệnh trùng khớp rõ ràng trong dữ liệu hiện có (chỉ mang tính tham khảo).";

        string phanAJson = JsonSerializer.Serialize(new SurveyPartAData(
            payload.GioiTinh.Trim(),
            payload.NamSinh,
            payload.ChieuCaoCm,
            payload.CanNangKg,
            payload.DangMangThaiChoConBu,
            payload.MaNhomCoQuan.Trim(),
            payload.TenNhomCoQuan.Trim(),
            payload.TrieuChungIds,
            symptomNames.ToArray(),
            payload.NhietDoC,
            payload.ThoiGianKeoDai.Trim(),
            payload.MucDoKhoChiu.Trim()));

        string? phanBJson = JsonSerializer.Serialize(new SurveyPartBData(
            payload.BenhNenChon ?? Array.Empty<string>(),
            NullToNull(payload.TienSuPhauThuat),
            NullToNull(payload.ThuocDangDung),
            NullToNull(payload.DiUngThuoc),
            NullToNull(payload.DiUngKhac)));

        string? phanCJson = (!string.IsNullOrWhiteSpace(payload.HutThuocLa) || !string.IsNullOrWhiteSpace(payload.RuouBia))
            ? JsonSerializer.Serialize(new SurveyPartCData(NullToNull(payload.HutThuocLa), NullToNull(payload.RuouBia)))
            : null;

        string mucDoRuiRo = TinhMucDoRuiRo(payload.MucDoKhoChiu, suggestedDiseases);
        string ketQuaTomTat = goiYThamKhao.Length > 2000 ? goiYThamKhao[..2000] : goiYThamKhao;

        const string insertSql = """
            INSERT INTO dbo.QuickSurveys (
                UserID, PhanA_TrieuChung, PhanB_TienSu, PhanC_SinhHoat,
                PhanD_DinhDuong, PhanE_TamLy, PhanF_MucTieu,
                MucDoRuiRo, KetQuaTomTat
            )
            OUTPUT INSERTED.SurveyID
            VALUES (
                @UserID, @PhanA, @PhanB, @PhanC,
                NULL, NULL, @PhanF,
                @MucDoRuiRo, @KetQuaTomTat
            );
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = insertSql;

        cmd.Parameters.AddWithValue("@UserID", userId);
        cmd.Parameters.Add("@PhanA", SqlDbType.NVarChar, -1).Value = phanAJson;
        cmd.Parameters.Add("@PhanB", SqlDbType.NVarChar, -1).Value = (object?)phanBJson ?? DBNull.Value;
        cmd.Parameters.Add("@PhanC", SqlDbType.NVarChar, -1).Value = (object?)phanCJson ?? DBNull.Value;
        cmd.Parameters.Add("@PhanF", SqlDbType.NVarChar, -1).Value = NullIfWhiteSpace(payload.GhiChuThem);
        cmd.Parameters.Add("@MucDoRuiRo", SqlDbType.NVarChar, 30).Value = mucDoRuiRo;
        cmd.Parameters.Add("@KetQuaTomTat", SqlDbType.NVarChar, 2000).Value = ketQuaTomTat;

        long surveyId = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
        return new SurveySubmitResponsePayload(surveyId, goiYThamKhao, suggestedDiseases);
    }

    public async Task<QuickSurveyDto?> GetLatestSurveyAsync(int userId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT TOP 1
                SurveyID, PhanA_TrieuChung, PhanB_TienSu, PhanC_SinhHoat,
                PhanF_MucTieu, ISNULL(KetQuaTomTat, N''), NgayThucHien
            FROM dbo.QuickSurveys
            WHERE UserID = @UserID
            ORDER BY NgayThucHien DESC, SurveyID DESC;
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
        const string sql = """
            SELECT TOP 1
                SurveyID, PhanA_TrieuChung, PhanB_TienSu, PhanC_SinhHoat,
                PhanF_MucTieu, ISNULL(KetQuaTomTat, N''), NgayThucHien
            FROM dbo.QuickSurveys
            WHERE SurveyID = @SurveyID AND UserID = @UserID;
            """;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@SurveyID", (int)surveyId);
        cmd.Parameters.AddWithValue("@UserID", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false) ? ReadQuickSurveyDto(reader) : null;
    }

    // [VANDAP - CHAT] Bước 1 phía Server: Lưu tin bệnh nhân vào dbo.TinNhan (SaveChatMessageAsync)
    // Luồng: Kiểm tra bác sĩ được chọn đang Rảnh hay Bận -> nếu Bận chặn ngay và trả lỗi nhắc chọn bác sĩ khác/nhắn lại sau;
    //        nếu Rảnh thì lưu tin nhắn (kèm SurveyId phiếu khảo sát nếu có) xuống SQL trước khi đẩy qua mạng.
    public async Task<(ChatSendResponsePayload? Response, ChatRecvPayload? PushPayload, int? TargetUserId, string? ErrorMessage)> SaveChatMessageAsync(
        int senderUserId, string senderRole, ChatSendPayload payload, CancellationToken ct = default)
    {
        await EnsureDefaultDoctorSeedAsync(ct).ConfigureAwait(false);

        bool isDoctorSender = string.Equals(senderRole, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        bool laBenhNhan = !isDoctorSender;

        var senderInfo = await GetUserBasicInfoAsync(senderUserId, ct).ConfigureAwait(false);
        var doctorInfo = await GetDoctorInfoAsync(payload.DoctorId, payload.ChuyenKhoa, ct).ConfigureAwait(false);

        if (laBenhNhan && !doctorInfo.DangRanh)
        {
            return (null, null, null,
                "Bác sĩ hiện đang bận, vui lòng nhắn lại sau hoặc chọn Bác sĩ tư vấn chung đang Rảnh.");
        }

        int nguoiNhanId;
        int? pushTargetUserId = null;

        if (isDoctorSender)
        {
            int? patientUid = await ResolveLatestPatientForDoctorAsync(senderUserId, doctorInfo.BacSiId, ct).ConfigureAwait(false);
            if (patientUid is not int pid || pid <= 0)
            {
                return (null, null, null, "Chưa có bệnh nhân nào gửi tin tới bác sĩ để phản hồi.");
            }
            nguoiNhanId = pid;
            pushTargetUserId = pid;
        }
        else
        {
            int? doctorAccountUid = doctorInfo.DoctorUserId ?? await ResolveFallbackDoctorUserIdAsync(ct).ConfigureAwait(false);
            nguoiNhanId = doctorAccountUid ?? senderUserId;
            pushTargetUserId = doctorInfo.DoctorUserId;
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
                NguoiGuiID, NguoiNhanID, BacSiID, NoiDung, DaDoc
            )
            OUTPUT INSERTED.TinNhanID, INSERTED.ThoiGianGui
            VALUES (
                @NguoiGuiID, @NguoiNhanID, @BacSiID, @NoiDung, 0
            );
            """;

        long tinNhanId;
        DateTime thoiGian;
        await using (var conn = _database.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = insertSql;
            cmd.Parameters.AddWithValue("@NguoiGuiID", senderUserId);
            cmd.Parameters.AddWithValue("@NguoiNhanID", nguoiNhanId);
            cmd.Parameters.AddWithValue("@BacSiID", doctorInfo.BacSiId > 0 ? doctorInfo.BacSiId : DBNull.Value);
            cmd.Parameters.AddWithValue("@NoiDung", payload.NoiDung.Trim());

            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await reader.ReadAsync(ct).ConfigureAwait(false);
            tinNhanId = reader.GetInt64(0);
            thoiGian = reader.GetDateTime(1);
        }

        string chuyenKhoa = string.IsNullOrWhiteSpace(payload.ChuyenKhoa) ? doctorInfo.ChuyenKhoa : payload.ChuyenKhoa.Trim();
        int patientUserId = laBenhNhan ? senderUserId : nguoiNhanId;
        var patientInfo = laBenhNhan ? senderInfo : await GetUserBasicInfoAsync(patientUserId, ct).ConfigureAwait(false);

        var pushPayload = new ChatRecvPayload(
            tinNhanId,
            doctorInfo.BacSiId,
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

        return (sendResponse, pushPayload, pushTargetUserId, null);
    }

    public static bool IsGeneralDoctorSpecialty(string? ck)
    {
        if (string.IsNullOrWhiteSpace(ck)) return true;
        string s = ck.Trim();
        return s.Contains("Đa khoa", StringComparison.OrdinalIgnoreCase) ||
               s.Contains("Tư vấn chung", StringComparison.OrdinalIgnoreCase) ||
               s.Contains("Tổng quát", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanDoctorAccessSpecialty(string? doctorSpecialty, string? msgSpecialty)
    {
        if (IsGeneralDoctorSpecialty(doctorSpecialty))
            return string.IsNullOrWhiteSpace(msgSpecialty) || IsGeneralDoctorSpecialty(msgSpecialty);

        if (string.IsNullOrWhiteSpace(msgSpecialty) || IsGeneralDoctorSpecialty(msgSpecialty))
            return false;

        string m = msgSpecialty.Trim();
        string d = doctorSpecialty!.Trim();
        return m.Contains(d, StringComparison.OrdinalIgnoreCase) ||
               d.Contains(m, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<(int BacSiId, string ChuyenKhoa, bool LaBacSiTong)> GetDoctorSpecialtyProfileAsync(
        int userId, CancellationToken ct = default)
    {
        if (userId <= 0)
            return (0, "Đa khoa", true);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 1 BacSiID, ISNULL(ChuyenKhoa, N'Đa khoa')
            FROM dbo.BacSi
            WHERE UserID = @Uid AND IsActive = 1
            ORDER BY BacSiID ASC;
            """;
        cmd.Parameters.Add("@Uid", SqlDbType.Int).Value = userId;

        await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (await r.ReadAsync(ct).ConfigureAwait(false))
        {
            int bid = r.GetInt32(0);
            string ck = string.IsNullOrWhiteSpace(r.GetString(1)) ? "Đa khoa" : r.GetString(1).Trim();
            return (bid, ck, IsGeneralDoctorSpecialty(ck));
        }

        return (0, "Đa khoa", true);
    }

    public async Task<List<ChatRecvPayload>> GetPendingMessagesAsync(
        int userId, string role, CancellationToken ct = default)
    {
        bool isDoctor = string.Equals(role, "ContentAdmin", StringComparison.OrdinalIgnoreCase);
        var (_, docSpecialty, _) = isDoctor
            ? await GetDoctorSpecialtyProfileAsync(userId, ct).ConfigureAwait(false)
            : (0, "Đa khoa", true);
        string sql = isDoctor
            ? """
              SELECT m.TinNhanID,
                     ISNULL(m.BacSiID, 0),
                     ISNULL(b.ChuyenKhoa, N'Tư vấn chung'),
                     m.NguoiGuiID,
                     ISNULL(ug.TenDangNhap, N''),
                     ISNULL(ug.HoTen, ug.TenDangNhap),
                     ISNULL(ug.HoTen, ug.TenDangNhap),
                     CAST(1 AS bit),
                     m.NoiDung,
                     m.ThoiGianGui
              FROM dbo.TinNhan m
              INNER JOIN dbo.Users ug ON ug.UserID = m.NguoiGuiID
              LEFT JOIN dbo.BacSi b ON b.BacSiID = m.BacSiID
              WHERE m.DaDoc = 0
                AND ug.VaiTro = 'User'
                AND (m.NguoiNhanID = @UserID OR b.UserID IS NULL OR b.UserID = @UserID)
              ORDER BY m.ThoiGianGui ASC, m.TinNhanID ASC;
              """
            : """
              SELECT m.TinNhanID,
                     ISNULL(m.BacSiID, 0),
                     ISNULL(b.ChuyenKhoa, N'Tư vấn chung'),
                     m.NguoiNhanID,
                     ISNULL(un.TenDangNhap, N''),
                     ISNULL(un.HoTen, N''),
                     CASE
                         WHEN b.ChuyenKhoa LIKE N'%Tư vấn chung%' OR b.ChuyenKhoa LIKE N'%Đa khoa%' OR b.ChuyenKhoa LIKE N'%Tổng quát%'
                             THEN N'Bác sĩ tổng · Tư vấn chung'
                         ELSE ISNULL(NULLIF(LTRIM(RTRIM(b.HoTen)), N''), ISNULL(ug.HoTen, N'Bác sĩ tư vấn'))
                     END,
                     CAST(0 AS bit),
                     m.NoiDung,
                     m.ThoiGianGui
              FROM dbo.TinNhan m
              INNER JOIN dbo.Users ug ON ug.UserID = m.NguoiGuiID
              LEFT JOIN dbo.Users un ON un.UserID = m.NguoiNhanID
              LEFT JOIN dbo.BacSi b ON b.BacSiID = m.BacSiID
              WHERE m.DaDoc = 0
                AND ug.VaiTro <> 'User'
                AND m.NguoiNhanID = @UserID
              ORDER BY m.ThoiGianGui ASC, m.TinNhanID ASC;
              """;

        var rawItems = new List<(long TinNhanId, int BacSiId, string ChuyenKhoa, int PatientUserId, string Username, string HoTen, string NguoiGui, bool LaBenhNhan, string NoiDung, DateTime ThoiGian)>();

        await using (var conn = _database.CreateConnection())
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@UserID", userId);

            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                string itemCk = reader.GetString(2);
                if (isDoctor && !CanDoctorAccessSpecialty(docSpecialty, itemCk))
                    continue;

                rawItems.Add((
                    reader.GetInt64(0),
                    reader.GetInt32(1),
                    itemCk,
                    reader.GetInt32(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetBoolean(7),
                    reader.GetString(8),
                    reader.GetDateTime(9)));
            }
        }

        var result = new List<ChatRecvPayload>(rawItems.Count);
        foreach (var item in rawItems)
        {
            QuickSurveyDto? phieu = item.LaBenhNhan
                ? await GetLatestSurveyAsync(item.PatientUserId, ct).ConfigureAwait(false)
                : null;

            result.Add(new ChatRecvPayload(
                item.TinNhanId,
                item.BacSiId,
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
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE dbo.TinNhan SET DaDoc = 1, ThoiGianDoc = SYSUTCDATETIME() WHERE TinNhanID = @Id;";
        cmd.Parameters.AddWithValue("@Id", tinNhanId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    // [VANDAP - CHAT] Bước 2 phía Server: Lưu phản hồi của bác sĩ (SaveDoctorReplyAsync)
    // Luồng: Kiểm quyền bác sĩ có được phép trả lời đúng chuyên khoa đó không (cô lập hộp thư từng chuyên khoa),
    //        lưu tin nhắn phản hồi vào dbo.TinNhan rồi trả TargetUserId bệnh nhân để tầng mạng đẩy realtime.
    public async Task<(ChatRecvPayload? PushPayload, int TargetUserId, string? ErrorMessage)> SaveDoctorReplyAsync(
        int staffUserId,
        string? staffRole,
        int targetUserId,
        string? targetUsername,
        int doctorId,
        string noiDung,
        string? tenBacSiHienThi,
        CancellationToken ct = default)
    {
        await EnsureDefaultDoctorSeedAsync(ct).ConfigureAwait(false);

        int resolvedPatientId = targetUserId;
        string patientUsername = string.Empty;
        string patientHoTen = string.Empty;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        if (resolvedPatientId > 0)
        {
            using var uCmd = conn.CreateCommand();
            uCmd.CommandText = "SELECT UserID, TenDangNhap, ISNULL(HoTen, TenDangNhap) FROM dbo.Users WHERE UserID = @Uid;";
            uCmd.Parameters.Add("@Uid", SqlDbType.Int).Value = resolvedPatientId;
            await using var r = await uCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                resolvedPatientId = r.GetInt32(0);
                patientUsername = r.GetString(1);
                patientHoTen = r.GetString(2);
            }
            else
            {
                resolvedPatientId = 0;
            }
        }

        if (resolvedPatientId <= 0 && !string.IsNullOrWhiteSpace(targetUsername))
        {
            using var uCmd = conn.CreateCommand();
            uCmd.CommandText = "SELECT UserID, TenDangNhap, ISNULL(HoTen, TenDangNhap) FROM dbo.Users WHERE TenDangNhap = @Uname;";
            uCmd.Parameters.Add("@Uname", SqlDbType.NVarChar, 50).Value = targetUsername.Trim();
            await using var r = await uCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                resolvedPatientId = r.GetInt32(0);
                patientUsername = r.GetString(1);
                patientHoTen = r.GetString(2);
            }
        }

        if (resolvedPatientId <= 0)
            return (null, 0, "Không tìm thấy tài khoản bệnh nhân cần phản hồi.");

        var doctorInfo = await GetDoctorInfoAsync(doctorId, null, ct).ConfigureAwait(false);

        bool isContentAdmin = string.Equals(staffRole, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase);
        string actorCk = "Đa khoa";
        bool actorLaTong = true;
        if (isContentAdmin)
        {
            (_, actorCk, actorLaTong) = await GetDoctorSpecialtyProfileAsync(staffUserId, ct).ConfigureAwait(false);
            if (!CanDoctorAccessSpecialty(actorCk, doctorInfo.ChuyenKhoa))
            {
                return (null, 0, "FORBIDDEN:Bạn chỉ được phản hồi hội thoại thuộc đúng chuyên khoa phụ trách của mình.");
            }
        }

        string senderName;
        if (actorLaTong)
        {
            senderName = !string.IsNullOrWhiteSpace(tenBacSiHienThi)
                ? tenBacSiHienThi.Trim()
                : "Bác sĩ tổng · Tư vấn chung";
        }
        else
        {
            senderName = !string.IsNullOrWhiteSpace(tenBacSiHienThi)
                ? tenBacSiHienThi.Trim()
                : $"{doctorInfo.HoTen} · {actorCk}";
        }

        long tinNhanId;
        DateTime thoiGianGui;
        using (var insCmd = conn.CreateCommand())
        {
            insCmd.CommandText = """
                INSERT INTO dbo.TinNhan (NguoiGuiID, NguoiNhanID, BacSiID, NoiDung, DaDoc)
                OUTPUT INSERTED.TinNhanID, INSERTED.ThoiGianGui
                VALUES (@GuiID, @NhanID, @BacSiID, @NoiDung, 0);
                """;
            insCmd.Parameters.Add("@GuiID", SqlDbType.Int).Value = staffUserId;
            insCmd.Parameters.Add("@NhanID", SqlDbType.Int).Value = resolvedPatientId;
            insCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = doctorInfo.BacSiId > 0 ? doctorInfo.BacSiId : DBNull.Value;
            insCmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, -1).Value = noiDung.Trim();

            await using var r = await insCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await r.ReadAsync(ct).ConfigureAwait(false);
            tinNhanId = r.GetInt64(0);
            thoiGianGui = DateTime.SpecifyKind(r.GetDateTime(1), DateTimeKind.Utc);
        }

        var pushPayload = new ChatRecvPayload(
            tinNhanId,
            doctorInfo.BacSiId,
            doctorInfo.ChuyenKhoa,
            resolvedPatientId,
            patientUsername,
            patientHoTen,
            senderName,
            LaBenhNhan: false,
            noiDung.Trim(),
            thoiGianGui);

        return (pushPayload, resolvedPatientId, null);
    }

    public async Task<List<ChatSyncWireItem>> SyncChatMessagesAsync(
        int userId, bool isStaff, string? role = null, CancellationToken ct = default)
    {
        bool restrictByDoctorSpecialty = isStaff &&
            string.Equals(role, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase);
        string docSpecialty = "Đa khoa";
        if (restrictByDoctorSpecialty)
            (_, docSpecialty, _) = await GetDoctorSpecialtyProfileAsync(userId, ct).ConfigureAwait(false);

        var raw = new List<(long Id, int DocId, string ChuyenKhoa, int PatientUid, string PatientUsername, string PatientHoTen, string NguoiGui, bool LaBenhNhan, string NoiDung, DateTime ThoiGian, bool TinCho)>();

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = isStaff
                ? """
                  SELECT TOP 200
                         m.TinNhanID,
                         ISNULL(m.BacSiID, 0),
                         ISNULL(b.ChuyenKhoa, N'Tư vấn chung'),
                         CASE WHEN ug.VaiTro = 'User' THEN m.NguoiGuiID ELSE m.NguoiNhanID END AS PatientUid,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.TenDangNhap, N'') ELSE ISNULL(un.TenDangNhap, N'') END AS PatientUsername,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.HoTen, ug.TenDangNhap) ELSE ISNULL(un.HoTen, un.TenDangNhap) END AS PatientHoTen,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.HoTen, ug.TenDangNhap)
                              WHEN b.ChuyenKhoa LIKE N'%Tư vấn chung%' OR b.ChuyenKhoa LIKE N'%Đa khoa%' OR b.ChuyenKhoa LIKE N'%Tổng quát%' OR b.ChuyenKhoa IS NULL
                                  THEN N'Bác sĩ tổng · Tư vấn chung'
                              ELSE ISNULL(NULLIF(LTRIM(RTRIM(ug.HoTen)), N''), ISNULL(b.HoTen, N'Bác sĩ tư vấn')) + N' · ' + b.ChuyenKhoa END AS NguoiGui,
                         CASE WHEN ug.VaiTro = 'User' THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS LaBenhNhan,
                         m.NoiDung,
                         m.ThoiGianGui,
                         CASE WHEN m.DaDoc = 0 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS TinCho
                  FROM dbo.TinNhan m
                  INNER JOIN dbo.Users ug ON ug.UserID = m.NguoiGuiID
                  LEFT JOIN dbo.Users un ON un.UserID = m.NguoiNhanID
                  LEFT JOIN dbo.BacSi b ON b.BacSiID = m.BacSiID
                  ORDER BY m.ThoiGianGui DESC, m.TinNhanID DESC;
                  """
                : """
                  SELECT TOP 200
                         m.TinNhanID,
                         ISNULL(m.BacSiID, 0),
                         ISNULL(b.ChuyenKhoa, N'Tư vấn chung'),
                         CASE WHEN ug.VaiTro = 'User' THEN m.NguoiGuiID ELSE m.NguoiNhanID END AS PatientUid,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.TenDangNhap, N'') ELSE ISNULL(un.TenDangNhap, N'') END AS PatientUsername,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.HoTen, ug.TenDangNhap) ELSE ISNULL(un.HoTen, un.TenDangNhap) END AS PatientHoTen,
                         CASE WHEN ug.VaiTro = 'User' THEN ISNULL(ug.HoTen, ug.TenDangNhap)
                              WHEN b.ChuyenKhoa LIKE N'%Tư vấn chung%' OR b.ChuyenKhoa LIKE N'%Đa khoa%' OR b.ChuyenKhoa LIKE N'%Tổng quát%' OR b.ChuyenKhoa IS NULL
                                  THEN N'Bác sĩ tổng · Tư vấn chung'
                              ELSE ISNULL(NULLIF(LTRIM(RTRIM(ug.HoTen)), N''), ISNULL(b.HoTen, N'Bác sĩ tư vấn')) + N' · ' + b.ChuyenKhoa END AS NguoiGui,
                         CASE WHEN ug.VaiTro = 'User' THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS LaBenhNhan,
                         m.NoiDung,
                         m.ThoiGianGui,
                         CASE WHEN m.DaDoc = 0 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS TinCho
                  FROM dbo.TinNhan m
                  INNER JOIN dbo.Users ug ON ug.UserID = m.NguoiGuiID
                  LEFT JOIN dbo.Users un ON un.UserID = m.NguoiNhanID
                  LEFT JOIN dbo.BacSi b ON b.BacSiID = m.BacSiID
                  WHERE m.NguoiGuiID = @UserID OR m.NguoiNhanID = @UserID
                  ORDER BY m.ThoiGianGui DESC, m.TinNhanID DESC;
                  """;

            if (!isStaff)
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                string itemCk = r.GetString(2);
                if (restrictByDoctorSpecialty && !CanDoctorAccessSpecialty(docSpecialty, itemCk))
                    continue;

                raw.Add((
                    r.GetInt64(0),
                    r.GetInt32(1),
                    itemCk,
                    r.GetInt32(3),
                    r.GetString(4),
                    r.GetString(5),
                    r.GetString(6),
                    r.GetBoolean(7),
                    r.GetString(8),
                    DateTime.SpecifyKind(r.GetDateTime(9), DateTimeKind.Utc),
                    r.GetBoolean(10)));
            }
        }

        raw.Reverse();

        var surveyCache = new Dictionary<int, QuickSurveyDto?>();
        var list = new List<ChatSyncWireItem>(raw.Count);
        foreach (var m in raw)
        {
            QuickSurveyDto? phieu = null;
            if (m.LaBenhNhan && m.PatientUid > 0)
            {
                if (!surveyCache.TryGetValue(m.PatientUid, out phieu))
                {
                    phieu = await GetLatestSurveyAsync(m.PatientUid, ct).ConfigureAwait(false);
                    surveyCache[m.PatientUid] = phieu;
                }
            }

            list.Add(new ChatSyncWireItem(
                m.Id,
                m.DocId,
                m.ChuyenKhoa,
                m.PatientUid,
                m.PatientUsername,
                m.PatientHoTen,
                m.NguoiGui,
                m.LaBenhNhan,
                m.NoiDung,
                m.ThoiGian,
                m.TinCho,
                phieu));
        }

        return list;
    }

    internal sealed record ChatSyncWireItem(
        long TinNhanId,
        int DoctorId,
        string ChuyenKhoa,
        int UserId,
        string TenDangNhap,
        string HoTenBenhNhan,
        string NguoiGui,
        bool LaBenhNhan,
        string NoiDung,
        DateTime ThoiGian,
        bool TinCho,
        QuickSurveyDto? PhieuKhaoSat = null);

    public async Task ResetAllDoctorsBusyAsync(CancellationToken ct = default)
    {
        await EnsureDefaultDoctorSeedAsync(ct).ConfigureAwait(false);
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF OBJECT_ID(N'dbo.BacSi', N'U') IS NOT NULL
            BEGIN
                UPDATE dbo.BacSi
                SET TrangThai = N'Bận'
                WHERE IsActive = 1 AND TrangThai <> N'Bận';
            END;
            """;
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<int?> GetDoctorUserIdAsync(int bacSiId, CancellationToken ct = default)
    {
        if (bacSiId <= 0) return null;
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT TOP 1 UserID FROM dbo.BacSi WHERE BacSiID = @Id AND IsActive = 1;";
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = bacSiId;
        object? val = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return val is int uid ? uid : null;
    }

    private async Task<int> ResolveOrEnsureGeneralDoctorRowAsync(SqlConnection conn, bool initialAvailable, CancellationToken ct)
    {
        using (var findCmd = conn.CreateCommand())
        {
            findCmd.CommandText = """
                SELECT TOP 1 BacSiID
                FROM dbo.BacSi
                WHERE IsActive = 1
                  AND (ChuyenKhoa LIKE N'%Tư vấn chung%' OR ChuyenKhoa LIKE N'%Đa khoa%' OR ChuyenKhoa LIKE N'%Tổng quát%')
                ORDER BY CASE WHEN UserID IS NULL THEN 0 ELSE 1 END, BacSiID ASC;
                """;
            object? found = await findCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (found is int fid && fid > 0)
                return fid;
        }

        using var insCmd = conn.CreateCommand();
        insCmd.CommandText = """
            INSERT INTO dbo.BacSi (HoTen, ChuyenKhoa, BenhVien, TrangThai, IsActive)
            OUTPUT INSERTED.BacSiID
            VALUES (N'Bác sĩ tư vấn tổng hợp', N'Tư vấn chung', N'Hệ thống trực tuyến', @TrangThai, 1);
            """;
        insCmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = initialAvailable ? "Sẵn sàng" : "Bận";
        return Convert.ToInt32(await insCmd.ExecuteScalarAsync(ct).ConfigureAwait(false));
    }

    public async Task<int?> SetGeneralDoctorAvailableOnLoginAsync(int userId, CancellationToken ct = default)
    {
        await EnsureDefaultDoctorSeedAsync(ct).ConfigureAwait(false);
        var (bacSiId, _, laBacSiTong) = await GetDoctorSpecialtyProfileAsync(userId, ct).ConfigureAwait(false);
        if (!laBacSiTong)
            return null;

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        int targetDocId = bacSiId > 0
            ? bacSiId
            : await ResolveOrEnsureGeneralDoctorRowAsync(conn, initialAvailable: true, ct).ConfigureAwait(false);

        using var updCmd = conn.CreateCommand();
        updCmd.CommandText = """
            UPDATE dbo.BacSi
            SET TrangThai = N'Sẵn sàng'
            WHERE BacSiID = @Id AND IsActive = 1;
            """;
        updCmd.Parameters.Add("@Id", SqlDbType.Int).Value = targetDocId;
        await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        return targetDocId;
    }

    public async Task<List<int>> SetDoctorBusyOnOfflineAsync(
        int userId, bool hasOtherOnlineGeneralDoctors, CancellationToken ct = default)
    {
        var changedIds = new List<int>();
        if (userId <= 0) return changedIds;

        var (_, _, isGeneralDoc) = await GetDoctorSpecialtyProfileAsync(userId, ct).ConfigureAwait(false);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                UPDATE dbo.BacSi
                SET TrangThai = N'Bận'
                OUTPUT INSERTED.BacSiID
                WHERE UserID = @UserID AND IsActive = 1 AND TrangThai = N'Sẵn sàng';
                """;
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await r.ReadAsync(ct).ConfigureAwait(false))
                changedIds.Add(r.GetInt32(0));
        }

        if (changedIds.Count == 0 && isGeneralDoc && !hasOtherOnlineGeneralDoctors)
        {
            using var genCmd = conn.CreateCommand();
            genCmd.CommandText = """
                UPDATE dbo.BacSi
                SET TrangThai = N'Bận'
                OUTPUT INSERTED.BacSiID
                WHERE IsActive = 1
                  AND UserID IS NULL
                  AND TrangThai = N'Sẵn sàng'
                  AND (ChuyenKhoa LIKE N'%Tư vấn chung%' OR ChuyenKhoa LIKE N'%Đa khoa%' OR ChuyenKhoa LIKE N'%Tổng quát%');
                """;
            await using var gr = await genCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await gr.ReadAsync(ct).ConfigureAwait(false))
                changedIds.Add(gr.GetInt32(0));
        }

        return changedIds;
    }

    // [VANDAP - CHAT] Đổi trạng thái Rảnh/Bận của bác sĩ trong SQL (UpdateDoctorStatusAsync)
    // Luồng: Ghi cột TrangThai ("Sẵn sàng" / "Bận") xuống bảng dbo.BacSi làm nguồn chuẩn,
    //        sau đó SurveyChatRoutes phát DOCTOR_STATUS_PUSH realtime tới toàn bộ Client đang mở.
    public async Task<(bool Ok, ErrorCode Status, string Message, int DoctorId, bool DangRanh)> UpdateDoctorStatusAsync(
        int actorUserId,
        int requestedDoctorId,
        string trangThai,
        Func<int, bool> isUserOnline,
        CancellationToken ct = default)
    {
        await EnsureDefaultDoctorSeedAsync(ct).ConfigureAwait(false);

        bool dangRanh = string.Equals(trangThai, "Ranh", StringComparison.OrdinalIgnoreCase);
        string dbTrangThai = dangRanh ? "Sẵn sàng" : "Bận";

        var (actorDocId, _, actorLaTong) = await GetDoctorSpecialtyProfileAsync(actorUserId, ct).ConfigureAwait(false);

        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        if (!actorLaTong)
        {
            if (requestedDoctorId > 0 && requestedDoctorId != actorDocId)
            {
                return (false, ErrorCode.Forbidden,
                    "Bác sĩ chuyên khoa chỉ được đổi trạng thái Rảnh/Bận của chính chuyên khoa mình.",
                    0, false);
            }

            if (actorDocId <= 0)
            {
                return (false, ErrorCode.NotFound,
                    "Không tìm thấy hồ sơ bác sĩ gắn với tài khoản của bạn.",
                    0, false);
            }

            using var specCmd = conn.CreateCommand();
            specCmd.CommandText = """
                UPDATE dbo.BacSi
                SET TrangThai = @TrangThai
                WHERE BacSiID = @BacSiID AND UserID = @ActorUserID AND IsActive = 1;
                """;
            specCmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = dbTrangThai;
            specCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = actorDocId;
            specCmd.Parameters.Add("@ActorUserID", SqlDbType.Int).Value = actorUserId;
            int rows = await specCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            if (rows <= 0)
            {
                return (false, ErrorCode.Forbidden,
                    "Không thể cập nhật trạng thái trực cho bác sĩ này.",
                    0, false);
            }

            return (true, ErrorCode.Success,
                dangRanh ? "Đã chuyển trạng thái của bạn sang Rảnh." : "Đã chuyển trạng thái của bạn sang Bận.",
                actorDocId, dangRanh);
        }

        int targetDocId = requestedDoctorId > 0
            ? requestedDoctorId
            : (actorDocId > 0
                ? actorDocId
                : await ResolveOrEnsureGeneralDoctorRowAsync(conn, dangRanh, ct).ConfigureAwait(false));

        int? targetUid = null;
        string targetCk = "Tư vấn chung";
        bool foundTarget = false;
        using (var infoCmd = conn.CreateCommand())
        {
            infoCmd.CommandText = "SELECT TOP 1 UserID, ISNULL(ChuyenKhoa, N'') FROM dbo.BacSi WHERE BacSiID = @BacSiID AND IsActive = 1;";
            infoCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = targetDocId;
            await using var ir = await infoCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await ir.ReadAsync(ct).ConfigureAwait(false))
            {
                foundTarget = true;
                targetUid = ir.IsDBNull(0) ? null : ir.GetInt32(0);
                targetCk = ir.GetString(1);
            }
        }

        if (!foundTarget)
            return (false, ErrorCode.NotFound, "Không tìm thấy bác sĩ cần cập nhật trạng thái.", 0, false);

        bool targetingOwnGeneral = targetDocId == actorDocId ||
                                   (targetUid is null && IsGeneralDoctorSpecialty(targetCk));
        if (requestedDoctorId > 0 && !targetingOwnGeneral)
        {
            bool targetOnline = targetUid is int tid && isUserOnline(tid);
            if (dangRanh && !targetOnline)
            {
                return (false, ErrorCode.Conflict,
                    "Bác sĩ chuyên khoa này hiện chưa đăng nhập, không thể bật Rảnh.",
                    targetDocId, false);
            }
        }

        using var updCmd = conn.CreateCommand();
        updCmd.CommandText = """
            UPDATE dbo.BacSi
            SET TrangThai = @TrangThai
            WHERE BacSiID = @BacSiID AND IsActive = 1;
            """;
        updCmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = dbTrangThai;
        updCmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = targetDocId;
        await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

        return (true, ErrorCode.Success,
            dangRanh ? "Đã chuyển trạng thái bác sĩ sang Rảnh." : "Đã chuyển trạng thái bác sĩ sang Bận.",
            targetDocId, dangRanh);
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

        const string diseaseSql = """
            SELECT d.DiseaseID,
                   d.TenBenh,
                   ISNULL(d.MaICD, N''),
                   ISNULL(d.MucDoPhoBien, N'Chưa xác định'),
                   ISNULL(d.TongQuan, N''),
                   ISNULL(d.CanhBao, N'Theo dõi và khám bác sĩ khi triệu chứng kéo dài.'),
                   ISNULL(d.Nguon, N''),
                   ISNULL(CONVERT(varchar(10), d.NgayTruyCap, 23), ''),
                   ds.SymptomID
            FROM dbo.Diseases d
            INNER JOIN dbo.DiseaseSymptoms ds ON ds.DiseaseID = d.DiseaseID;
            """;

        var map = new Dictionary<int, (string TenBenh, string MaIcd, string MucDoPhoBien, string TongQuan, string KhiNaoDiKham, string Nguon, string NgayTruyCap, HashSet<int> AllSymptoms)>();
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
                info.TongQuan,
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

    private async Task<(int BacSiId, int? DoctorUserId, string HoTen, string ChuyenKhoa, bool DangRanh)> GetDoctorInfoAsync(
        int doctorId, string? chuyenKhoaHint = null, CancellationToken ct = default)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        if (doctorId > 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TOP 1 BacSiID, UserID, HoTen, ChuyenKhoa, TrangThai FROM dbo.BacSi WHERE BacSiID = @BacSiID AND IsActive = 1;";
            cmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = doctorId;
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                string trangThai = reader.IsDBNull(4) ? "Bận" : reader.GetString(4);
                return (
                    reader.GetInt32(0),
                    reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    string.Equals(trangThai, "Sẵn sàng", StringComparison.OrdinalIgnoreCase));
            }
        }

        if (!string.IsNullOrWhiteSpace(chuyenKhoaHint))
        {
            using var ckCmd = conn.CreateCommand();
            ckCmd.CommandText = "SELECT TOP 1 BacSiID, UserID, HoTen, ChuyenKhoa, TrangThai FROM dbo.BacSi WHERE IsActive = 1 AND ChuyenKhoa LIKE @Ck ORDER BY CASE WHEN TrangThai = N'Sẵn sàng' THEN 0 ELSE 1 END, BacSiID ASC;";
            ckCmd.Parameters.Add("@Ck", SqlDbType.NVarChar, 160).Value = "%" + chuyenKhoaHint.Trim() + "%";
            await using var cr = await ckCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await cr.ReadAsync(ct).ConfigureAwait(false))
            {
                string trangThai = cr.IsDBNull(4) ? "Bận" : cr.GetString(4);
                return (
                    cr.GetInt32(0),
                    cr.IsDBNull(1) ? null : cr.GetInt32(1),
                    cr.GetString(2),
                    cr.GetString(3),
                    string.Equals(trangThai, "Sẵn sàng", StringComparison.OrdinalIgnoreCase));
            }
        }

        if (doctorId <= 0)
        {
            using var anyCmd = conn.CreateCommand();
            anyCmd.CommandText = "SELECT TOP 1 BacSiID, UserID, HoTen, ChuyenKhoa, TrangThai FROM dbo.BacSi WHERE IsActive = 1 ORDER BY CASE WHEN TrangThai = N'Sẵn sàng' THEN 0 ELSE 1 END, BacSiID ASC;";
            await using var ar = await anyCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await ar.ReadAsync(ct).ConfigureAwait(false))
            {
                string trangThai = ar.IsDBNull(4) ? "Bận" : ar.GetString(4);
                return (
                    ar.GetInt32(0),
                    ar.IsDBNull(1) ? null : ar.GetInt32(1),
                    ar.GetString(2),
                    ar.GetString(3),
                    string.Equals(trangThai, "Sẵn sàng", StringComparison.OrdinalIgnoreCase));
            }
        }

        return (0, null, "Bác sĩ tư vấn", string.IsNullOrWhiteSpace(chuyenKhoaHint) ? "Tư vấn chung" : chuyenKhoaHint.Trim(), false);
    }

    private async Task<int?> ResolveFallbackDoctorUserIdAsync(CancellationToken ct)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 1 UserID
            FROM dbo.Users
            WHERE IsActive = 1
            ORDER BY CASE WHEN VaiTro = 'ContentAdmin' THEN 0 WHEN VaiTro = 'SystemAdmin' THEN 1 ELSE 2 END, UserID ASC;
            """;
        var val = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return val is int uid ? uid : null;
    }

    private async Task<int?> ResolveLatestPatientForDoctorAsync(int doctorSenderUserId, int bacSiId, CancellationToken ct)
    {
        await using var conn = _database.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT TOP 1 m.NguoiGuiID
            FROM dbo.TinNhan m
            INNER JOIN dbo.Users u ON u.UserID = m.NguoiGuiID
            WHERE u.VaiTro = 'User'
              AND (m.NguoiNhanID = @DoctorUserID OR (@BacSiID > 0 AND m.BacSiID = @BacSiID))
            ORDER BY m.ThoiGianGui DESC, m.TinNhanID DESC;
            """;
        cmd.Parameters.AddWithValue("@DoctorUserID", doctorSenderUserId);
        cmd.Parameters.AddWithValue("@BacSiID", bacSiId);
        var val = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return val is int uid ? uid : null;
    }

    private static QuickSurveyDto ReadQuickSurveyDto(SqlDataReader reader)
    {
        long surveyId = Convert.ToInt64(reader.GetValue(0));
        string phanARaw = reader.GetString(1);
        string? phanBRaw = reader.IsDBNull(2) ? null : reader.GetString(2);
        string? phanCRaw = reader.IsDBNull(3) ? null : reader.GetString(3);
        string? phanFRaw = reader.IsDBNull(4) ? null : reader.GetString(4);
        string tomTat = reader.GetString(5);
        DateTime ngayThucHien = reader.GetDateTime(6);

        var partA = TryDeserialize<SurveyPartAData>(phanARaw);
        var partB = TryDeserialize<SurveyPartBData>(phanBRaw);
        var partC = TryDeserialize<SurveyPartCData>(phanCRaw);

        if (partA is not null)
        {
            return new QuickSurveyDto(
                surveyId,
                partA.GioiTinh,
                partA.NamSinh,
                partA.ChieuCaoCm,
                partA.CanNangKg,
                partA.DangMangThaiChoConBu,
                partA.MaNhomCoQuan,
                partA.TenNhomCoQuan,
                partA.TrieuChungIds,
                partA.TenTrieuChungChon,
                partA.NhietDoC,
                partA.ThoiGianKeoDai,
                partA.MucDoKhoChiu,
                partB?.BenhNenChon ?? Array.Empty<string>(),
                partB?.TienSuPhauThuat,
                partB?.ThuocDangDung,
                partB?.DiUngThuoc,
                partB?.DiUngKhac,
                partC?.HutThuocLa,
                partC?.RuouBia,
                phanFRaw,
                tomTat,
                ngayThucHien);
        }

        return new QuickSurveyDto(
            surveyId,
            "Khac",
            2000,
            null,
            null,
            null,
            string.Empty,
            string.Empty,
            Array.Empty<int>(),
            new[] { phanARaw },
            null,
            string.Empty,
            string.Empty,
            string.IsNullOrWhiteSpace(phanBRaw) ? Array.Empty<string>() : new[] { phanBRaw },
            null,
            null,
            null,
            null,
            phanCRaw,
            null,
            phanFRaw,
            tomTat,
            ngayThucHien);
    }

    private static string TinhMucDoRuiRo(string? mucDoKhoChiu, SearchDiseaseItemDto[] suggestedDiseases)
    {
        string text = TextNormalizer.RemoveDiacritics(mucDoKhoChiu ?? string.Empty);
        if (text.Contains("nang", StringComparison.Ordinal) || text.Contains("khan", StringComparison.Ordinal) || text.Contains("nguy", StringComparison.Ordinal))
            return "Cao";

        if (suggestedDiseases.Any(d => d.TyLe >= 0.5))
            return "Trung bình";

        return "Thấp";
    }

    private static T? TryDeserialize<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        string trimmed = json.TrimStart();
        if (!trimmed.StartsWith('{')) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch
        {
            return null;
        }
    }

    private static string? NullToNull(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static object NullIfWhiteSpace(string? s) =>
        string.IsNullOrWhiteSpace(s) ? DBNull.Value : s.Trim();
}
