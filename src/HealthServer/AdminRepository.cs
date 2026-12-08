using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;

namespace HealthServer.Repositories
{
    public class AdminRepository
    {
        private readonly string _connectionString;

        public AdminRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #region CRUD Bệnh (Benh)

        public async Task<int> CreateDiseaseAsync(string tenBenh, string moTa, string nguyenNhan, string huongXuTri, string mucDoNguyHiem)
        {
            const string sql = @"
                INSERT INTO Benh (TenBenh, MoTa, NguyenNhan, HuongXuTri, MucDoNguyHiem)
                OUTPUT INSERTED.MaBenh
                VALUES (@TenBenh, @MoTa, @NguyenNhan, @HuongXuTri, @MucDoNguyHiem);";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@TenBenh", SqlDbType.NVarChar, 200) { Value = tenBenh.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@MoTa", SqlDbType.NVarChar, -1) { Value = moTa.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@NguyenNhan", SqlDbType.NVarChar, -1) { Value = nguyenNhan.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@HuongXuTri", SqlDbType.NVarChar, -1) { Value = huongXuTri.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@MucDoNguyHiem", SqlDbType.NVarChar, 50) { Value = mucDoNguyHiem.Trim().Normalize(NormalizationForm.FormC) });

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateDiseaseAsync(int maBenh, string tenBenh, string moTa, string nguyenNhan, string huongXuTri, string mucDoNguyHiem)
        {
            const string sql = @"
                UPDATE Benh
                SET TenBenh = @TenBenh,
                    MoTa = @MoTa,
                    NguyenNhan = @NguyenNhan,
                    HuongXuTri = @HuongXuTri,
                    MucDoNguyHiem = @MucDoNguyHiem
                WHERE MaBenh = @MaBenh;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@MaBenh", SqlDbType.Int) { Value = maBenh });
            cmd.Parameters.Add(new SqlParameter("@TenBenh", SqlDbType.NVarChar, 200) { Value = tenBenh.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@MoTa", SqlDbType.NVarChar, -1) { Value = moTa.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@NguyenNhan", SqlDbType.NVarChar, -1) { Value = nguyenNhan.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@HuongXuTri", SqlDbType.NVarChar, -1) { Value = huongXuTri.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@MucDoNguyHiem", SqlDbType.NVarChar, 50) { Value = mucDoNguyHiem.Trim().Normalize(NormalizationForm.FormC) });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteDiseaseAsync(int maBenh)
        {
            const string sql = @"
                DELETE FROM Benh_TrieuChung WHERE MaBenh = @MaBenh;
                DELETE FROM Benh_Thuoc WHERE MaBenh = @MaBenh;
                DELETE FROM Benh WHERE MaBenh = @MaBenh;";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tran = (SqlTransaction)await conn.BeginTransactionAsync();

            try
            {
                await using var cmd = new SqlCommand(sql, conn, tran);
                cmd.Parameters.Add(new SqlParameter("@MaBenh", SqlDbType.Int) { Value = maBenh });
                int rows = await cmd.ExecuteNonQueryAsync();
                await tran.CommitAsync();
                return rows > 0;
            }
            catch
            {
                await tran.RollbackAsync();
                throw;
            }
        }

        #endregion

        #region CRUD Triệu Chứng (TrieuChung)

        public async Task<int> CreateSymptomAsync(string tenTrieuChung)
        {
            const string sql = @"
                INSERT INTO TrieuChung (TenTrieuChung)
                OUTPUT INSERTED.MaTrieuChung
                VALUES (@TenTrieuChung);";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@TenTrieuChung", SqlDbType.NVarChar, 200)
            {
                Value = tenTrieuChung.Trim().Normalize(NormalizationForm.FormC)
            });

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateSymptomAsync(int maTrieuChung, string tenTrieuChung)
        {
            const string sql = @"
                UPDATE TrieuChung
                SET TenTrieuChung = @TenTrieuChung
                WHERE MaTrieuChung = @MaTrieuChung;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@MaTrieuChung", SqlDbType.Int) { Value = maTrieuChung });
            cmd.Parameters.Add(new SqlParameter("@TenTrieuChung", SqlDbType.NVarChar, 200)
            {
                Value = tenTrieuChung.Trim().Normalize(NormalizationForm.FormC)
            });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteSymptomAsync(int maTrieuChung)
        {
            const string sql = @"
                DELETE FROM Benh_TrieuChung WHERE MaTrieuChung = @MaTrieuChung;
                DELETE FROM TrieuChung WHERE MaTrieuChung = @MaTrieuChung;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@MaTrieuChung", SqlDbType.Int) { Value = maTrieuChung });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        #endregion

        #region CRUD Thuốc (Thuoc)

        public async Task<int> CreateMedicineAsync(string tenThuoc, string hoatChat, string congDung, string lieuDung, string chongChiDinh)
        {
            const string sql = @"
                INSERT INTO Thuoc (TenThuoc, HoatChat, CongDung, LieuDung, ChongChiDinh)
                OUTPUT INSERTED.MaThuoc
                VALUES (@TenThuoc, @HoatChat, @CongDung, @LieuDung, @ChongChiDinh);";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@TenThuoc", SqlDbType.NVarChar, 200) { Value = tenThuoc.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@HoatChat", SqlDbType.NVarChar, 200) { Value = hoatChat.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@CongDung", SqlDbType.NVarChar, -1) { Value = congDung.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@LieuDung", SqlDbType.NVarChar, -1) { Value = lieuDung.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@ChongChiDinh", SqlDbType.NVarChar, -1) { Value = chongChiDinh.Trim().Normalize(NormalizationForm.FormC) });

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateMedicineAsync(int maThuoc, string tenThuoc, string hoatChat, string congDung, string lieuDung, string chongChiDinh)
        {
            const string sql = @"
                UPDATE Thuoc
                SET TenThuoc = @TenThuoc,
                    HoatChat = @HoatChat,
                    CongDung = @CongDung,
                    LieuDung = @LieuDung,
                    ChongChiDinh = @ChongChiDinh
                WHERE MaThuoc = @MaThuoc;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add(new SqlParameter("@MaThuoc", SqlDbType.Int) { Value = maThuoc });
            cmd.Parameters.Add(new SqlParameter("@TenThuoc", SqlDbType.NVarChar, 200) { Value = tenThuoc.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@HoatChat", SqlDbType.NVarChar, 200) { Value = hoatChat.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@CongDung", SqlDbType.NVarChar, -1) { Value = congDung.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@LieuDung", SqlDbType.NVarChar, -1) { Value = lieuDung.Trim().Normalize(NormalizationForm.FormC) });
            cmd.Parameters.Add(new SqlParameter("@ChongChiDinh", SqlDbType.NVarChar, -1) { Value = chongChiDinh.Trim().Normalize(NormalizationForm.FormC) });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteMedicineAsync(int maThuoc)
        {
            const string sql = @"
                DELETE FROM Benh_Thuoc WHERE MaThuoc = @MaThuoc;
                DELETE FROM Thuoc WHERE MaThuoc = @MaThuoc;";

            await using var conn = new SqlConnection(_connectionString);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@MaThuoc", SqlDbType.Int) { Value = maThuoc });

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        #endregion
    }
}