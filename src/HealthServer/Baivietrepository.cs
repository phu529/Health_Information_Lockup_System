using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace HealthServer.Data
{
    public sealed class BaiVietDto
    {
        public int BaiVietID { get; set; }
        public int? CategoryID { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string? TomTat { get; set; }
        public string NoiDung { get; set; } = string.Empty;
        public string? ChuDe { get; set; }
        public string? AnhBiaUrl { get; set; }
        public string? Nguon { get; set; }
        public int? TacGiaID { get; set; }
        public string TrangThai { get; set; } = "Nháp";
        public DateTime? ThoiGianDang { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime NgayCapNhat { get; set; }
        public bool DaDoc { get; set; }
        public string? AuthorUsername { get; set; }
        public string? AuthorName { get; set; }
        public string? AuthorRole { get; set; }
    }

    public sealed class PagedBaiVietResult
    {
        public List<BaiVietDto> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    /// <summary>
    /// Repository cho Góc sức khỏe (dbo.BaiViet & dbo.BaiViet_DaDoc).
    /// Tuân thủ 100% SqlParameter chống SQL Injection, phân trang 10 bài/trang,
    /// đồng bộ thời gian theo SYSDATETIME().
    /// </summary>
    public sealed class BaiVietRepository
    {
        public const int DefaultPageSize = 10;
        private readonly string _connectionString;

        public BaiVietRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string không được rỗng.", nameof(connectionString));
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách bài viết đã đăng có phân trang (mặc định 10 bài/trang),
        /// kèm trạng thái đã đọc của UserID (nếu có).
        /// </summary>
        public async Task<PagedBaiVietResult> LayDanhSachDaDangAsync(
            int page = 1,
            int pageSize = DefaultPageSize,
            string? chuDe = null,
            int? userId = null,
            CancellationToken ct = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 50) pageSize = DefaultPageSize;

            int offset = (page - 1) * pageSize;
            var result = new PagedBaiVietResult { Page = page, PageSize = pageSize };

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            const string countSql = @"
                SELECT COUNT(1)
                FROM dbo.BaiViet
                WHERE TrangThai = N'Đã đăng'
                  AND (@ChuDe IS NULL OR ChuDe = @ChuDe);";

            await using (var countCmd = new SqlCommand(countSql, conn))
            {
                countCmd.Parameters.Add("@ChuDe", SqlDbType.NVarChar, 100).Value =
                    string.IsNullOrWhiteSpace(chuDe) ? DBNull.Value : chuDe.Trim();
                result.TotalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(ct));
            }

            const string listSql = @"
                SELECT b.BaiVietID, b.CategoryID, b.TieuDe, b.TomTat, b.NoiDung,
                       b.ChuDe, b.AnhBiaUrl, b.Nguon, b.TacGiaID, b.TrangThai,
                       b.ThoiGianDang, b.NgayTao, b.NgayCapNhat,
                       CAST(CASE WHEN d.UserID IS NOT NULL THEN 1 ELSE 0 END AS bit) AS DaDoc
                FROM dbo.BaiViet AS b
                LEFT JOIN dbo.BaiViet_DaDoc AS d
                    ON d.BaiVietID = b.BaiVietID AND d.UserID = @UserID
                WHERE b.TrangThai = N'Đã đăng'
                  AND (@ChuDe IS NULL OR b.ChuDe = @ChuDe)
                ORDER BY b.ThoiGianDang DESC, b.BaiVietID DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            await using (var listCmd = new SqlCommand(listSql, conn))
            {
                listCmd.Parameters.Add("@UserID", SqlDbType.Int).Value =
                    userId.HasValue ? userId.Value : DBNull.Value;
                listCmd.Parameters.Add("@ChuDe", SqlDbType.NVarChar, 100).Value =
                    string.IsNullOrWhiteSpace(chuDe) ? DBNull.Value : chuDe.Trim();
                listCmd.Parameters.Add("@Offset", SqlDbType.Int).Value = offset;
                listCmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

                await using var reader = await listCmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    result.Items.Add(MapBaiViet(reader, includeDaDoc: true));
                }
            }

            return result;
        }

        /// <summary>
        /// Lấy các bài viết đang ở trạng thái 'Chờ đăng' đã đến hạn (ThoiGianDang &lt;= SYSDATETIME()).
        /// </summary>
        public async Task<List<BaiVietDto>> LayBaiDenHanAsync(CancellationToken ct = default)
        {
            var items = new List<BaiVietDto>();
            const string sql = @"
                SELECT BaiVietID, CategoryID, TieuDe, TomTat, NoiDung,
                       ChuDe, AnhBiaUrl, Nguon, TacGiaID, TrangThai,
                       ThoiGianDang, NgayTao, NgayCapNhat
                FROM dbo.BaiViet
                WHERE TrangThai = N'Chờ đăng'
                  AND ThoiGianDang IS NOT NULL
                  AND ThoiGianDang <= SYSDATETIME()
                ORDER BY ThoiGianDang ASC, BaiVietID ASC;";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                items.Add(MapBaiViet(reader, includeDaDoc: false));
            }

            return items;
        }

        /// <summary>
        /// Chuyển trạng thái bài viết sang 'Đã đăng' một cách an toàn (idempotent guard).
        /// Gọi lần 1 trả về 1 (số dòng cập nhật); gọi lần 2 liên tiếp trên cùng BaiVietID trả về 0.
        /// </summary>
        public async Task<int> DangBaiAsync(int baiVietId, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE dbo.BaiViet
                SET TrangThai    = N'Đã đăng',
                    ThoiGianDang = COALESCE(ThoiGianDang, SYSDATETIME()),
                    NgayCapNhat  = SYSDATETIME()
                WHERE BaiVietID = @BaiVietID
                  AND TrangThai <> N'Đã đăng';";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@BaiVietID", SqlDbType.Int).Value = baiVietId;

            return await cmd.ExecuteNonQueryAsync(ct);
        }

        /// <summary>
        /// Tạo bài viết mới (trạng thái 'Nháp' hoặc 'Chờ đăng'). Trả về BaiVietID mới tạo.
        /// </summary>
        public async Task<int> TaoBaiVietAsync(BaiVietDto model, CancellationToken ct = default)
        {
            if (model is null) throw new ArgumentNullException(nameof(model));

            const string sql = @"
                INSERT INTO dbo.BaiViet
                    (CategoryID, TieuDe, TomTat, NoiDung, ChuDe, AnhBiaUrl, Nguon, TacGiaID, TrangThai, ThoiGianDang, NgayTao, NgayCapNhat)
                OUTPUT INSERTED.BaiVietID
                VALUES
                    (@CategoryID, @TieuDe, @TomTat, @NoiDung, @ChuDe, @AnhBiaUrl, @Nguon, @TacGiaID, @TrangThai, @ThoiGianDang, SYSDATETIME(), SYSDATETIME());";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@CategoryID", SqlDbType.Int).Value = (object?)model.CategoryID ?? DBNull.Value;
            cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 300).Value = model.TieuDe;
            cmd.Parameters.Add("@TomTat", SqlDbType.NVarChar, 1000).Value = (object?)model.TomTat ?? DBNull.Value;
            cmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, -1).Value = model.NoiDung;
            cmd.Parameters.Add("@ChuDe", SqlDbType.NVarChar, 100).Value = (object?)model.ChuDe ?? DBNull.Value;
            cmd.Parameters.Add("@AnhBiaUrl", SqlDbType.NVarChar, 500).Value = (object?)model.AnhBiaUrl ?? DBNull.Value;
            cmd.Parameters.Add("@Nguon", SqlDbType.NVarChar, 500).Value = (object?)model.Nguon ?? DBNull.Value;
            cmd.Parameters.Add("@TacGiaID", SqlDbType.Int).Value = (object?)model.TacGiaID ?? DBNull.Value;
            cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 20).Value = model.TrangThai;
            cmd.Parameters.Add("@ThoiGianDang", SqlDbType.DateTime2).Value = (object?)model.ThoiGianDang ?? DBNull.Value;

            object? scalar = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToInt32(scalar);
        }

        /// <summary>
        /// Đánh dấu bài viết đã đọc bởi UserID (upsert khóa chính kép BaiVietID, UserID).
        /// </summary>
        public async Task<int> DanhDauDaDocAsync(int baiVietId, int userId, CancellationToken ct = default)
        {
            const string sql = @"
                IF NOT EXISTS (
                    SELECT 1 FROM dbo.BaiViet_DaDoc
                    WHERE BaiVietID = @BaiVietID AND UserID = @UserID
                )
                BEGIN
                    INSERT INTO dbo.BaiViet_DaDoc (BaiVietID, UserID, ThoiGianDoc)
                    VALUES (@BaiVietID, @UserID, SYSDATETIME());
                END;";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@BaiVietID", SqlDbType.Int).Value = baiVietId;
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            return await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task<BaiVietDto?> LayChiTietAsync(int baiVietId, int? userId = null, CancellationToken ct = default)
        {
            const string sql = @"
                SELECT b.BaiVietID, b.CategoryID, b.TieuDe, b.TomTat, b.NoiDung,
                       b.ChuDe, b.AnhBiaUrl, b.Nguon, b.TacGiaID, b.TrangThai,
                       b.ThoiGianDang, b.NgayTao, b.NgayCapNhat,
                       CAST(CASE WHEN d.UserID IS NOT NULL THEN 1 ELSE 0 END AS bit) AS DaDoc
                FROM dbo.BaiViet AS b
                LEFT JOIN dbo.BaiViet_DaDoc AS d
                    ON d.BaiVietID = b.BaiVietID AND d.UserID = @UserID
                WHERE b.BaiVietID = @BaiVietID;";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@BaiVietID", SqlDbType.Int).Value = baiVietId;
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId.HasValue ? userId.Value : DBNull.Value;

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            return await reader.ReadAsync(ct) ? MapBaiViet(reader, includeDaDoc: true) : null;
        }

        /// <summary>
        /// Lấy danh sách bài viết hiển thị cho đồng bộ Góc sức khỏe (bài đã đăng, kèm bài chờ đăng nếu có quyền quản trị)
        /// và danh sách BaiVietID đã ẩn để Client gỡ đồng bộ.
        /// </summary>
        public async Task<(List<BaiVietDto> Articles, List<long> DeletedIds)> LayDanhSachHienThiAsync(
            bool includeScheduled,
            int? userId = null,
            int maxCount = 30,
            CancellationToken ct = default)
        {
            var articles = new List<BaiVietDto>();
            var deletedIds = new List<long>();
            int safeMax = Math.Clamp(maxCount, 1, 50);

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            const string listSql = @"
                SELECT TOP (@MaxCount)
                       b.BaiVietID, b.CategoryID, b.TieuDe, b.TomTat, b.NoiDung,
                       b.ChuDe, b.AnhBiaUrl, b.Nguon, b.TacGiaID, b.TrangThai,
                       b.ThoiGianDang, b.NgayTao, b.NgayCapNhat,
                       CAST(CASE WHEN d.UserID IS NOT NULL THEN 1 ELSE 0 END AS bit) AS DaDoc,
                       u.TenDangNhap AS AuthorUsername,
                       u.HoTen AS AuthorName,
                       u.VaiTro AS AuthorRole
                FROM dbo.BaiViet AS b
                LEFT JOIN dbo.Users AS u
                    ON u.UserID = b.TacGiaID
                LEFT JOIN dbo.BaiViet_DaDoc AS d
                    ON d.BaiVietID = b.BaiVietID AND d.UserID = @UserID
                WHERE b.TrangThai = N'Đã đăng'
                   OR (@IncludeScheduled = 1 AND b.TrangThai = N'Chờ đăng')
                ORDER BY COALESCE(b.ThoiGianDang, b.NgayTao) DESC, b.BaiVietID DESC;";

            await using (var cmd = new SqlCommand(listSql, conn))
            {
                cmd.Parameters.Add("@MaxCount", SqlDbType.Int).Value = safeMax;
                cmd.Parameters.Add("@IncludeScheduled", SqlDbType.Bit).Value = includeScheduled;
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId.HasValue ? userId.Value : DBNull.Value;

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var dto = MapBaiViet(reader, includeDaDoc: true);
                    dto.AuthorUsername = reader.IsDBNull(reader.GetOrdinal("AuthorUsername"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("AuthorUsername"));
                    dto.AuthorName = reader.IsDBNull(reader.GetOrdinal("AuthorName"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("AuthorName"));
                    dto.AuthorRole = reader.IsDBNull(reader.GetOrdinal("AuthorRole"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("AuthorRole"));
                    articles.Add(dto);
                }
            }

            const string deletedSql = @"
                SELECT TOP (200) BaiVietID
                FROM dbo.BaiViet
                WHERE TrangThai = N'Đã ẩn'
                ORDER BY NgayCapNhat DESC, BaiVietID DESC;";

            await using (var delCmd = new SqlCommand(deletedSql, conn))
            await using (var delReader = await delCmd.ExecuteReaderAsync(ct))
            {
                while (await delReader.ReadAsync(ct))
                {
                    deletedIds.Add(delReader.GetInt32(0));
                }
            }

            return (articles, deletedIds);
        }

        /// <summary>
        /// Cập nhật nội dung bài viết theo BaiVietID. Trả về số dòng được cập nhật (0 nếu không tồn tại).
        /// </summary>
        public async Task<int> CapNhatBaiVietAsync(BaiVietDto model, CancellationToken ct = default)
        {
            if (model is null) throw new ArgumentNullException(nameof(model));

            const string sql = @"
                UPDATE dbo.BaiViet
                SET TieuDe       = @TieuDe,
                    TomTat       = @TomTat,
                    NoiDung      = @NoiDung,
                    ChuDe        = @ChuDe,
                    AnhBiaUrl    = @AnhBiaUrl,
                    Nguon        = @Nguon,
                    TrangThai    = @TrangThai,
                    ThoiGianDang = @ThoiGianDang,
                    NgayCapNhat  = SYSDATETIME()
                WHERE BaiVietID = @BaiVietID
                  AND TrangThai <> N'Đã ẩn';";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@BaiVietID", SqlDbType.Int).Value = model.BaiVietID;
            cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 300).Value = model.TieuDe;
            cmd.Parameters.Add("@TomTat", SqlDbType.NVarChar, 1000).Value = (object?)model.TomTat ?? DBNull.Value;
            cmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, -1).Value = model.NoiDung;
            cmd.Parameters.Add("@ChuDe", SqlDbType.NVarChar, 100).Value = (object?)model.ChuDe ?? DBNull.Value;
            cmd.Parameters.Add("@AnhBiaUrl", SqlDbType.NVarChar, 500).Value = (object?)model.AnhBiaUrl ?? DBNull.Value;
            cmd.Parameters.Add("@Nguon", SqlDbType.NVarChar, 500).Value = (object?)model.Nguon ?? DBNull.Value;
            cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 20).Value = model.TrangThai;
            cmd.Parameters.Add("@ThoiGianDang", SqlDbType.DateTime2).Value = (object?)model.ThoiGianDang ?? DBNull.Value;

            return await cmd.ExecuteNonQueryAsync(ct);
        }

        /// <summary>
        /// Gỡ mềm bài viết (chuyển TrangThai sang 'Đã ẩn') để giữ toàn vẹn khóa ngoại và đồng bộ DeletedIds.
        /// </summary>
        public async Task<int> XoaBaiVietAsync(int baiVietId, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE dbo.BaiViet
                SET TrangThai   = N'Đã ẩn',
                    NgayCapNhat = SYSDATETIME()
                WHERE BaiVietID = @BaiVietID
                  AND TrangThai <> N'Đã ẩn';";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@BaiVietID", SqlDbType.Int).Value = baiVietId;

            return await cmd.ExecuteNonQueryAsync(ct);
        }

        private static BaiVietDto MapBaiViet(SqlDataReader reader, bool includeDaDoc)
        {
            var dto = new BaiVietDto
            {
                BaiVietID = reader.GetInt32(reader.GetOrdinal("BaiVietID")),
                CategoryID = reader.IsDBNull(reader.GetOrdinal("CategoryID")) ? null : reader.GetInt32(reader.GetOrdinal("CategoryID")),
                TieuDe = reader.GetString(reader.GetOrdinal("TieuDe")),
                TomTat = reader.IsDBNull(reader.GetOrdinal("TomTat")) ? null : reader.GetString(reader.GetOrdinal("TomTat")),
                NoiDung = reader.GetString(reader.GetOrdinal("NoiDung")),
                ChuDe = reader.IsDBNull(reader.GetOrdinal("ChuDe")) ? null : reader.GetString(reader.GetOrdinal("ChuDe")),
                AnhBiaUrl = reader.IsDBNull(reader.GetOrdinal("AnhBiaUrl")) ? null : reader.GetString(reader.GetOrdinal("AnhBiaUrl")),
                Nguon = reader.IsDBNull(reader.GetOrdinal("Nguon")) ? null : reader.GetString(reader.GetOrdinal("Nguon")),
                TacGiaID = reader.IsDBNull(reader.GetOrdinal("TacGiaID")) ? null : reader.GetInt32(reader.GetOrdinal("TacGiaID")),
                TrangThai = reader.GetString(reader.GetOrdinal("TrangThai")),
                ThoiGianDang = reader.IsDBNull(reader.GetOrdinal("ThoiGianDang")) ? null : reader.GetDateTime(reader.GetOrdinal("ThoiGianDang")),
                NgayTao = reader.GetDateTime(reader.GetOrdinal("NgayTao")),
                NgayCapNhat = reader.GetDateTime(reader.GetOrdinal("NgayCapNhat"))
            };

            if (includeDaDoc)
            {
                dto.DaDoc = reader.GetBoolean(reader.GetOrdinal("DaDoc"));
            }

            return dto;
        }
    }
}