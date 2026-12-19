using System.Data;
using System.Text;
using HealthShared;
using Microsoft.Data.SqlClient;

namespace HealthServer;

public sealed record LoginUser(
    int UserId,
    string PasswordHash,
    string Salt,
    int Iterations,
    bool IsActive,
    DateTime? LockedUntil,
    string Role);

internal sealed record AccountProfile(
    int UserId,
    string Username,
    string FullName,
    string? Email);

public sealed class UserProfile
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User"; // Đọc từ cột VaiTro
    public bool IsActive { get; set; } = true;
}

public sealed class FullUserProfile
{
    public int UserId { get; set; }
    public string TenDangNhap { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string VaiTro { get; set; } = "User";
    public string Role { get; set; } = "User";
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    public string? DiUng { get; set; }
    public string? BenhNen { get; set; }
    public string? GhiChu { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class SearchHistoryItem
{
    public long SearchHistoryId { get; set; }
    public int UserId { get; set; }
    public string TuKhoa { get; set; } = string.Empty;
    public int? DiseaseId { get; set; }
    public string? TenBenh { get; set; }
    public int SoKetQua { get; set; }
    public DateTime ThoiGianTraCuu { get; set; }
}

public sealed class UserRepository
{
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 15;

    private readonly Func<SqlConnection> _connectionFactory;

    public UserRepository() : this(new DatabaseHelper())
    {
    }

    internal UserRepository(DatabaseHelper database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _connectionFactory = database.CreateConnection;
    }

    public UserRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string không được để trống.", nameof(connectionString));

        _connectionFactory = () => new SqlConnection(connectionString);
    }

    #region Xác thực & Tài khoản cơ bản

    public async Task<LoginUser?> FindForLoginAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;

        const string sql = """
            SELECT TOP 1
                UserID, 
                MatKhauBam,
                Salt,
                SoVongLap,
                IsActive,
                KhoaDenNgay,
                COALESCE(VaiTro, 'User') AS VaiTro
            FROM dbo.Users
            WHERE TenDangNhap = @TenDangNhap;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@TenDangNhap", SqlDbType.NVarChar, 100).Value = NormalizeNfc(username);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new LoginUser(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.GetBoolean(4),
            reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            reader.GetString(6));
    }

    public async Task<bool> RecordLoginResultAsync(int userId, bool success)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync();

        if (success)
        {
            const string resetSql = """
                UPDATE dbo.Users
                SET SoLanSai = 0,
                    KhoaDenNgay = NULL
                WHERE UserID = @UserID AND IsActive = 1;
                """;

            await using var cmd = new SqlCommand(resetSql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
        else
        {
            const string failSql = """
                UPDATE dbo.Users
                SET SoLanSai = SoLanSai + 1,
                    KhoaDenNgay = CASE
                        WHEN SoLanSai + 1 >= @MaxFailedAttempts
                            THEN DATEADD(MINUTE, @LockoutMinutes, SYSUTCDATETIME())
                        ELSE KhoaDenNgay
                    END
                WHERE UserID = @UserID AND IsActive = 1;
                """;

            await using var cmd = new SqlCommand(failSql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@MaxFailedAttempts", SqlDbType.Int).Value = MaxFailedAttempts;
            cmd.Parameters.Add("@LockoutMinutes", SqlDbType.Int).Value = LockoutMinutes;
            await cmd.ExecuteNonQueryAsync();
            return false;
        }
    }

    /// <summary>
    /// Đọc hồ sơ người dùng theo UserID, bao gồm cột VaiTro ánh xạ sang Role.
    /// </summary>
    public async Task<UserProfile?> GetProfileAsync(int userId)
    {
        const string sql = """
            SELECT TOP 1
                UserID,
                TenDangNhap,
                HoTen,
                Email,
                VaiTro,
                IsActive
            FROM dbo.Users
            WHERE UserID = @UserID;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new UserProfile
        {
            UserId = reader.GetInt32(0),
            Username = reader.GetString(1),
            FullName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            Email = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
            Role = reader.IsDBNull(4) ? "User" : reader.GetString(4),
            IsActive = reader.GetBoolean(5)
        };
    }

    public async Task<UserProfile?> FindActiveProfileByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;

        const string sql = """
            SELECT TOP 1
                UserID,
                TenDangNhap,
                HoTen,
                Email,
                VaiTro,
                IsActive
            FROM dbo.Users
            WHERE Email = @Email AND IsActive = 1;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = NormalizeNfc(email);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new UserProfile
        {
            UserId = reader.GetInt32(0),
            Username = reader.GetString(1),
            FullName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            Email = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
            Role = reader.IsDBNull(4) ? "User" : reader.GetString(4),
            IsActive = reader.GetBoolean(5)
        };
    }

    public async Task<int> CreateUserAsync(
        string username,
        string passwordHash,
        string salt,
        string fullName,
        string email,
        string role = "User",
        int iterations = MatKhau.VONG_LAP_MAC_DINH)
    {
        const string sql = """
            INSERT INTO dbo.Users
                (TenDangNhap, MatKhauBam, Salt, SoVongLap, HoTen, Email, VaiTro, IsActive)
            OUTPUT INSERTED.UserID
            VALUES
                (@TenDangNhap, @MatKhauBam, @Salt, @SoVongLap, @HoTen, @Email, @VaiTro, 1);
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@TenDangNhap", SqlDbType.NVarChar, 100).Value = NormalizeNfc(username);
        cmd.Parameters.Add("@MatKhauBam", SqlDbType.NVarChar, 64).Value = passwordHash;
        cmd.Parameters.Add("@Salt", SqlDbType.NVarChar, 32).Value = salt;
        cmd.Parameters.Add("@SoVongLap", SqlDbType.Int).Value = iterations;
        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = NormalizeNfc(fullName);
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = NormalizeNfc(email);
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = NormalizeNfc(role);

        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdatePasswordAsync(
        int userId,
        string passwordHash,
        string salt,
        int iterations)
    {
        const string sql = """
            UPDATE dbo.Users
            SET MatKhauBam = @MatKhauBam,
                Salt = @Salt,
                SoVongLap = @SoVongLap,
                SoLanSai = 0,
                KhoaDenNgay = NULL
            WHERE UserID = @UserID AND IsActive = 1;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
        cmd.Parameters.Add("@MatKhauBam", SqlDbType.NVarChar, 64).Value = passwordHash;
        cmd.Parameters.Add("@Salt", SqlDbType.NVarChar, 32).Value = salt;
        cmd.Parameters.Add("@SoVongLap", SqlDbType.Int).Value = iterations;

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    /// <summary>
    /// Cập nhật họ tên người dùng (giữ nguyên Email hiện tại).
    /// </summary>
    public Task<bool> UpdateProfileAsync(int userId, string fullName) =>
        UpdateProfileAsync(userId, fullName, null);

    /// <summary>
    /// Cập nhật họ tên và email của người dùng (100% SqlParameter, chuẩn hóa Unicode NFC).
    /// </summary>
    public async Task<bool> UpdateProfileAsync(int userId, string fullName, string? email)
    {
        const string sql = """
            UPDATE dbo.Users
            SET HoTen = @HoTen,
                Email = COALESCE(@Email, Email)
            WHERE UserID = @UserID AND IsActive = 1;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = NormalizeNfc(fullName);
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value =
            string.IsNullOrWhiteSpace(email) ? DBNull.Value : NormalizeNfc(email);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> BindInitialEmailIfUnsetAsync(int userId, string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;

        const string sql = """
            UPDATE dbo.Users
            SET Email = @Email
            WHERE UserID = @UserID
              AND IsActive = 1
              AND (Email IS NULL OR LTRIM(RTRIM(Email)) = N'');
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = NormalizeNfc(email);

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    #endregion

    #region Hồ sơ y tế đầy đủ (UserProfileHistoryRoutes)

    public async Task<FullUserProfile?> GetFullProfileAsync(int userId)
    {
        const string sql = """
            SELECT TOP 1
                u.UserID,
                u.TenDangNhap,
                u.HoTen,
                u.Email,
                u.VaiTro,
                p.NgaySinh,
                p.GioiTinh,
                p.ChieuCaoCm,
                p.CanNangKg,
                p.DiUng,
                p.BenhNen,
                p.GhiChu,
                u.IsActive
            FROM dbo.Users u
            LEFT JOIN dbo.HealthProfiles p ON p.UserID = u.UserID
            WHERE u.UserID = @UserID;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        string role = reader.IsDBNull(4) ? "User" : reader.GetString(4);

        return new FullUserProfile
        {
            UserId = reader.GetInt32(0),
            TenDangNhap = reader.GetString(1),
            HoTen = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            Email = reader.IsDBNull(3) ? null : reader.GetString(3),
            VaiTro = role,
            Role = role,
            NgaySinh = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            GioiTinh = reader.IsDBNull(6) ? null : reader.GetString(6),
            ChieuCaoCm = reader.IsDBNull(7) ? null : Convert.ToDecimal(reader.GetValue(7)),
            CanNangKg = reader.IsDBNull(8) ? null : Convert.ToDecimal(reader.GetValue(8)),
            DiUng = reader.IsDBNull(9) ? null : reader.GetString(9),
            BenhNen = reader.IsDBNull(10) ? null : reader.GetString(10),
            GhiChu = reader.IsDBNull(11) ? null : reader.GetString(11),
            IsActive = reader.GetBoolean(12)
        };
    }

    // Các overload dưới đây bảo đảm khớp kiểu dù UpdateProfilePayload dùng DateTime?/DateOnly? hay decimal?/double?
    public Task<bool> UpsertFullProfileAsync(
        int userId, string fullName, string? email, DateTime? ngaySinh, string? gioiTinh,
        decimal? chieuCaoCm, decimal? canNangKg, string? diUng, string? benhNen, string? ghiChu) =>
        UpsertFullProfileCoreAsync(userId, fullName, email, ngaySinh, gioiTinh, chieuCaoCm, canNangKg, diUng, benhNen, ghiChu);

    public Task<bool> UpsertFullProfileAsync(
        int userId, string fullName, string? email, DateOnly? ngaySinh, string? gioiTinh,
        decimal? chieuCaoCm, decimal? canNangKg, string? diUng, string? benhNen, string? ghiChu) =>
        UpsertFullProfileCoreAsync(userId, fullName, email, ngaySinh?.ToDateTime(TimeOnly.MinValue), gioiTinh, chieuCaoCm, canNangKg, diUng, benhNen, ghiChu);

    public Task<bool> UpsertFullProfileAsync(
        int userId, string fullName, string? email, DateTime? ngaySinh, string? gioiTinh,
        double? chieuCaoCm, double? canNangKg, string? diUng, string? benhNen, string? ghiChu) =>
        UpsertFullProfileCoreAsync(
            userId, fullName, email, ngaySinh, gioiTinh,
            chieuCaoCm.HasValue ? Convert.ToDecimal(chieuCaoCm.Value) : null,
            canNangKg.HasValue ? Convert.ToDecimal(canNangKg.Value) : null,
            diUng, benhNen, ghiChu);

    public Task<bool> UpsertFullProfileAsync(
        int userId, string fullName, string? email, DateOnly? ngaySinh, string? gioiTinh,
        double? chieuCaoCm, double? canNangKg, string? diUng, string? benhNen, string? ghiChu) =>
        UpsertFullProfileCoreAsync(
            userId, fullName, email, ngaySinh?.ToDateTime(TimeOnly.MinValue), gioiTinh,
            chieuCaoCm.HasValue ? Convert.ToDecimal(chieuCaoCm.Value) : null,
            canNangKg.HasValue ? Convert.ToDecimal(canNangKg.Value) : null,
            diUng, benhNen, ghiChu);

    private async Task<bool> UpsertFullProfileCoreAsync(
        int userId,
        string fullName,
        string? email,
        DateTime? ngaySinh,
        string? gioiTinh,
        decimal? chieuCaoCm,
        decimal? canNangKg,
        string? diUng,
        string? benhNen,
        string? ghiChu)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync();
        await using var tran = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            const string updateUserSql = """
                UPDATE dbo.Users
                SET HoTen = @HoTen,
                    Email = COALESCE(@Email, Email)
                WHERE UserID = @UserID AND IsActive = 1;
                """;

            await using (var userCmd = new SqlCommand(updateUserSql, conn, tran))
            {
                userCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                userCmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = NormalizeNfc(fullName);
                userCmd.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value =
                    string.IsNullOrWhiteSpace(email) ? DBNull.Value : NormalizeNfc(email);

                if (await userCmd.ExecuteNonQueryAsync() == 0)
                {
                    await tran.RollbackAsync();
                    return false;
                }
            }

            const string upsertProfileSql = """
                IF EXISTS (SELECT 1 FROM dbo.HealthProfiles WHERE UserID = @UserID)
                BEGIN
                    UPDATE dbo.HealthProfiles
                    SET NgaySinh = @NgaySinh,
                        GioiTinh = @GioiTinh,
                        ChieuCaoCm = @ChieuCaoCm,
                        CanNangKg = @CanNangKg,
                        DiUng = @DiUng,
                        BenhNen = @BenhNen,
                        GhiChu = @GhiChu,
                        NgayCapNhat = SYSUTCDATETIME()
                    WHERE UserID = @UserID;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.HealthProfiles
                        (UserID, NgaySinh, GioiTinh, ChieuCaoCm, CanNangKg, DiUng, BenhNen, GhiChu, NgayCapNhat)
                    VALUES
                        (@UserID, @NgaySinh, @GioiTinh, @ChieuCaoCm, @CanNangKg, @DiUng, @BenhNen, @GhiChu, SYSUTCDATETIME());
                END
                """;

            await using (var profileCmd = new SqlCommand(upsertProfileSql, conn, tran))
            {
                profileCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                profileCmd.Parameters.Add("@NgaySinh", SqlDbType.Date).Value = (object?)ngaySinh?.Date ?? DBNull.Value;
                profileCmd.Parameters.Add("@GioiTinh", SqlDbType.NVarChar, 10).Value =
                    string.IsNullOrWhiteSpace(gioiTinh) ? DBNull.Value : NormalizeNfc(gioiTinh);

                var pHeight = profileCmd.Parameters.Add("@ChieuCaoCm", SqlDbType.Decimal);
                pHeight.Precision = 5;
                pHeight.Scale = 2;
                pHeight.Value = (object?)chieuCaoCm ?? DBNull.Value;

                var pWeight = profileCmd.Parameters.Add("@CanNangKg", SqlDbType.Decimal);
                pWeight.Precision = 5;
                pWeight.Scale = 2;
                pWeight.Value = (object?)canNangKg ?? DBNull.Value;

                profileCmd.Parameters.Add("@DiUng", SqlDbType.NVarChar, 2000).Value =
                    string.IsNullOrWhiteSpace(diUng) ? DBNull.Value : NormalizeNfc(diUng);
                profileCmd.Parameters.Add("@BenhNen", SqlDbType.NVarChar, 2000).Value =
                    string.IsNullOrWhiteSpace(benhNen) ? DBNull.Value : NormalizeNfc(benhNen);
                profileCmd.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 2000).Value =
                    string.IsNullOrWhiteSpace(ghiChu) ? DBNull.Value : NormalizeNfc(ghiChu);

                await profileCmd.ExecuteNonQueryAsync();
            }

            await tran.CommitAsync();
            return true;
        }
        catch
        {
            await tran.RollbackAsync();
            throw;
        }
    }

    #endregion

    #region Lịch sử tra cứu (UserProfileHistoryRoutes)

    public async Task<List<SearchHistoryItem>> GetSearchHistoryAsync(int userId, int limit = 50)
    {
        int safeLimit = Math.Clamp(limit, 1, 200);

        const string sql = """
            SELECT TOP (@Limit)
                h.SearchHistoryID,
                h.UserID,
                h.TuKhoa,
                h.DiseaseID,
                b.TenBenh,
                h.SoKetQua,
                h.ThoiGianTim
            FROM dbo.SearchHistory h
            LEFT JOIN dbo.Diseases b ON b.DiseaseID = h.DiseaseID
            WHERE h.UserID = @UserID
            ORDER BY h.ThoiGianTim DESC;
            """;

        var items = new List<SearchHistoryItem>();
        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@Limit", SqlDbType.Int).Value = safeLimit;
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new SearchHistoryItem
            {
                SearchHistoryId = reader.GetInt64(0),
                UserId = reader.GetInt32(1),
                TuKhoa = reader.GetString(2),
                DiseaseId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                TenBenh = reader.IsDBNull(4) ? null : reader.GetString(4),
                SoKetQua = reader.GetInt32(5),
                ThoiGianTraCuu = reader.GetDateTime(6)
            });
        }

        return items;
    }

    public async Task<long> AddSearchHistoryAsync(
        int userId,
        string tuKhoa,
        int? diseaseId,
        int soKetQua,
        string? clientIp = null)
    {
        const string sql = """
            INSERT INTO dbo.SearchHistory
                (UserID, TuKhoa, DiseaseID, SoKetQua, ClientIP, ThoiGianTim)
            OUTPUT INSERTED.SearchHistoryID
            VALUES
                (@UserID, @TuKhoa, @DiseaseID, @SoKetQua, @ClientIP, SYSUTCDATETIME());
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
        cmd.Parameters.Add("@TuKhoa", SqlDbType.NVarChar, 500).Value = NormalizeNfc(tuKhoa);
        cmd.Parameters.Add("@DiseaseID", SqlDbType.Int).Value = (object?)diseaseId ?? DBNull.Value;
        cmd.Parameters.Add("@SoKetQua", SqlDbType.Int).Value = soKetQua;
        cmd.Parameters.Add("@ClientIP", SqlDbType.VarChar, 45).Value =
            string.IsNullOrWhiteSpace(clientIp) ? DBNull.Value : clientIp.Trim();

        await conn.OpenAsync();
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    public async Task<int> ClearSearchHistoryAsync(int userId)
    {
        const string sql = """
            DELETE FROM dbo.SearchHistory
            WHERE UserID = @UserID;
            """;

        await using var conn = _connectionFactory();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync();
    }

    #endregion

    private static string NormalizeNfc(string value) =>
        value.Trim().Normalize(NormalizationForm.FormC);
}
