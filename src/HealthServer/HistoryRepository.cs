using System.Data;
using Microsoft.Data.SqlClient;
using HealthServer.Helpers;

namespace HealthServer.Repositories
{
    public class SearchHistoryDto
    {
        public int MaLichSu { get; set; }
        public int MaNguoiDung { get; set; }
        public string TuKhoaTraCuu { get; set; } = string.Empty;
        public int? MaBenhKetQua { get; set; }
        public string? TenBenhKetQua { get; set; }
        public bool LaCapCuu115 { get; set; }
        public DateTime ThoiGianTraCuu { get; set; }
    }

    public class HistoryRepository
    {
        private readonly string _connectionString;

        public HistoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddHistoryAsync(int maNguoiDung, string tuKhoaTraCuu, int? maBenhKetQua, bool laCapCuu115)
        {
            const string sql = @"
                INSERT INTO LichSuTraCuu (MaNguoiDung, TuKhoaTraCuu, MaBenhKetQua, LaCapCuu115, ThoiGianTraCuu)
                OUTPUT INSERTED.MaLichSu
                VALUES (@MaNguoiDung, @TuKhoaTraCuu, @MaBenhKetQua, @LaCapCuu115, SYSUTCDATETIME());";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@MaNguoiDung", SqlDbType.Int) { Value = maNguoiDung });
            cmd.Parameters.Add(new SqlParameter("@TuKhoaTraCuu", SqlDbType.NVarChar, 500)
            {
                Value = TextNormalizer.NormalizeNfc(tuKhoaTraCuu)
            });
            cmd.Parameters.Add(new SqlParameter("@MaBenhKetQua", SqlDbType.Int)
            {
                Value = (object?)maBenhKetQua ?? DBNull.Value
            });
            cmd.Parameters.Add(new SqlParameter("@LaCapCuu115", SqlDbType.Bit) { Value = laCapCuu115 });

            await conn.OpenAsync();
            var insertedId = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(insertedId);
        }

        public async Task<List<SearchHistoryDto>> GetHistoryByUserAsync(int maNguoiDung, int limit = 50)
        {
            const string sql = @"
                SELECT TOP (@Limit)
                    ls.MaLichSu,
                    ls.MaNguoiDung,
                    ls.TuKhoaTraCuu,
                    ls.MaBenhKetQua,
                    b.TenBenh,
                    ls.LaCapCuu115,
                    ls.ThoiGianTraCuu
                FROM LichSuTraCuu ls
                LEFT JOIN Benh b ON b.MaBenh = ls.MaBenhKetQua
                WHERE ls.MaNguoiDung = @MaNguoiDung
                ORDER BY ls.ThoiGianTraCuu DESC;";

            var list = new List<SearchHistoryDto>();
            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
            cmd.Parameters.Add(new SqlParameter("@MaNguoiDung", SqlDbType.Int) { Value = maNguoiDung });

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new SearchHistoryDto
                {
                    MaLichSu = reader.GetInt32(0),
                    MaNguoiDung = reader.GetInt32(1),
                    TuKhoaTraCuu = reader.GetString(2),
                    MaBenhKetQua = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    TenBenhKetQua = reader.IsDBNull(4) ? null : reader.GetString(4),
                    LaCapCuu115 = reader.GetBoolean(5),
                    ThoiGianTraCuu = reader.GetDateTime(6)
                });
            }

            return list;
        }

        public async Task<bool> DeleteHistoryItemAsync(int maLichSu, int maNguoiDung)
        {
            const string sql = @"
                DELETE FROM LichSuTraCuu
                WHERE MaLichSu = @MaLichSu AND MaNguoiDung = @MaNguoiDung;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@MaLichSu", SqlDbType.Int) { Value = maLichSu });
            cmd.Parameters.Add(new SqlParameter("@MaNguoiDung", SqlDbType.Int) { Value = maNguoiDung });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
    }
}