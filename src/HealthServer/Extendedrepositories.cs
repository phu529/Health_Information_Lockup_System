using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace HealthServer.Data
{
    /* =========================================================================
       1. QuickSurveyRepository (Đủ 6 phần A–F)
       ========================================================================= */
    public sealed class QuickSurveyDto
    {
        public int SurveyID { get; set; }
        public int UserID { get; set; }
        public string PhanA_TrieuChung { get; set; } = string.Empty;
        public string? PhanB_TienSu { get; set; }
        public string? PhanC_SinhHoat { get; set; }
        public string? PhanD_DinhDuong { get; set; }
        public string? PhanE_TamLy { get; set; }
        public string? PhanF_MucTieu { get; set; }
        public string MucDoRuiRo { get; set; } = "Thấp";
        public string? KetQuaTomTat { get; set; }
        public DateTime NgayThucHien { get; set; }
    }

    public sealed class QuickSurveyRepository
    {
        private readonly string _cs;
        public QuickSurveyRepository(string connectionString) => _cs = connectionString;

        public async Task<int> LuuKhaoSatAsync(QuickSurveyDto m, CancellationToken ct = default)
        {
            const string sql = @"
                INSERT INTO dbo.QuickSurveys
                    (UserID, PhanA_TrieuChung, PhanB_TienSu, PhanC_SinhHoat, PhanD_DinhDuong, PhanE_TamLy, PhanF_MucTieu, MucDoRuiRo, KetQuaTomTat)
                OUTPUT INSERTED.SurveyID
                VALUES
                    (@UserID, @PhanA, @PhanB, @PhanC, @PhanD, @PhanE, @PhanF, @MucDoRuiRo, @KetQuaTomTat);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = m.UserID;
            cmd.Parameters.Add("@PhanA", SqlDbType.NVarChar, -1).Value = m.PhanA_TrieuChung;
            cmd.Parameters.Add("@PhanB", SqlDbType.NVarChar, -1).Value = (object?)m.PhanB_TienSu ?? DBNull.Value;
            cmd.Parameters.Add("@PhanC", SqlDbType.NVarChar, -1).Value = (object?)m.PhanC_SinhHoat ?? DBNull.Value;
            cmd.Parameters.Add("@PhanD", SqlDbType.NVarChar, -1).Value = (object?)m.PhanD_DinhDuong ?? DBNull.Value;
            cmd.Parameters.Add("@PhanE", SqlDbType.NVarChar, -1).Value = (object?)m.PhanE_TamLy ?? DBNull.Value;
            cmd.Parameters.Add("@PhanF", SqlDbType.NVarChar, -1).Value = (object?)m.PhanF_MucTieu ?? DBNull.Value;
            cmd.Parameters.Add("@MucDoRuiRo", SqlDbType.NVarChar, 30).Value = m.MucDoRuiRo;
            cmd.Parameters.Add("@KetQuaTomTat", SqlDbType.NVarChar, 2000).Value = (object?)m.KetQuaTomTat ?? DBNull.Value;

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }

        public async Task<List<QuickSurveyDto>> LayLichSuTheoUserAsync(int userId, int top = 20, CancellationToken ct = default)
        {
            var list = new List<QuickSurveyDto>();
            const string sql = @"
                SELECT TOP (@Top) SurveyID, UserID, PhanA_TrieuChung, PhanB_TienSu, PhanC_SinhHoat,
                       PhanD_DinhDuong, PhanE_TamLy, PhanF_MucTieu, MucDoRuiRo, KetQuaTomTat, NgayThucHien
                FROM dbo.QuickSurveys
                WHERE UserID = @UserID
                ORDER BY NgayThucHien DESC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Top", SqlDbType.Int).Value = Math.Clamp(top, 1, 100);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add(new QuickSurveyDto
                {
                    SurveyID = rd.GetInt32(0),
                    UserID = rd.GetInt32(1),
                    PhanA_TrieuChung = rd.GetString(2),
                    PhanB_TienSu = rd.IsDBNull(3) ? null : rd.GetString(3),
                    PhanC_SinhHoat = rd.IsDBNull(4) ? null : rd.GetString(4),
                    PhanD_DinhDuong = rd.IsDBNull(5) ? null : rd.GetString(5),
                    PhanE_TamLy = rd.IsDBNull(6) ? null : rd.GetString(6),
                    PhanF_MucTieu = rd.IsDBNull(7) ? null : rd.GetString(7),
                    MucDoRuiRo = rd.GetString(8),
                    KetQuaTomTat = rd.IsDBNull(9) ? null : rd.GetString(9),
                    NgayThucHien = rd.GetDateTime(10)
                });
            }
            return list;
        }
    }

    /* =========================================================================
       2. TuDongNghiaRepository & SymptomEmergencyRepository
       ========================================================================= */
    public sealed class TuDongNghiaRepository
    {
        private readonly string _cs;
        public TuDongNghiaRepository(string connectionString) => _cs = connectionString;

        public async Task<List<string>> MoRongTuKhoaAsync(string tuKhoa, CancellationToken ct = default)
        {
            var result = new List<string>();
            const string sql = @"
                SELECT DISTINCT TuKhoaGoc
                FROM dbo.TuDongNghia
                WHERE IsActive = 1 AND TuDongNghia = @TuKhoa
                UNION
                SELECT DISTINCT TuDongNghia
                FROM dbo.TuDongNghia
                WHERE IsActive = 1 AND TuKhoaGoc = @TuKhoa;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@TuKhoa", SqlDbType.NVarChar, 200).Value = tuKhoa.Trim();

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct)) result.Add(rd.GetString(0));
            return result;
        }

        public async Task<int> ThemCapTuAsync(string tuKhoaGoc, string tuDongNghia, string loaiDoiTuong = "General", CancellationToken ct = default)
        {
            const string sql = @"
                IF NOT EXISTS (SELECT 1 FROM dbo.TuDongNghia WHERE TuKhoaGoc = @Goc AND TuDongNghia = @DongNghia)
                INSERT INTO dbo.TuDongNghia (TuKhoaGoc, TuDongNghia, LoaiDoiTuong)
                VALUES (@Goc, @DongNghia, @Loai);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Goc", SqlDbType.NVarChar, 200).Value = tuKhoaGoc.Trim();
            cmd.Parameters.Add("@DongNghia", SqlDbType.NVarChar, 200).Value = tuDongNghia.Trim();
            cmd.Parameters.Add("@Loai", SqlDbType.VarChar, 30).Value = loaiDoiTuong;
            return await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    public sealed class SymptomEmergencyRepository
    {
        private readonly string _cs;
        public SymptomEmergencyRepository(string connectionString) => _cs = connectionString;

        public async Task<int> CapNhatSoCuuTrieuChungAsync(int symptomId, string mucNguyHiem, string? huongDanSoCuu, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE dbo.Symptoms
                SET MucNguyHiem = @MucNguyHiem,
                    HuongDanSoCuu = @HuongDanSoCuu
                WHERE SymptomID = @SymptomID;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@SymptomID", SqlDbType.Int).Value = symptomId;
            cmd.Parameters.Add("@MucNguyHiem", SqlDbType.NVarChar, 30).Value = mucNguyHiem;
            cmd.Parameters.Add("@HuongDanSoCuu", SqlDbType.NVarChar, -1).Value = (object?)huongDanSoCuu ?? DBNull.Value;
            return await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /* =========================================================================
       3. BacSiRepository & TinNhanRepository
       ========================================================================= */
    public sealed class BacSiDto
    {
        public int BacSiID { get; set; }
        public int? UserID { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string ChuyenKhoa { get; set; } = string.Empty;
        public string? HocVi { get; set; }
        public string? BenhVien { get; set; }
        public string? SoDienThoai { get; set; }
        public string? Email { get; set; }
        public int? KinhNghiemNam { get; set; }
        public string TrangThai { get; set; } = "Sẵn sàng";
    }

    public sealed class BacSiRepository
    {
        private readonly string _cs;
        public BacSiRepository(string connectionString) => _cs = connectionString;

        public async Task<List<BacSiDto>> TimBacSiAsync(string? chuyenKhoa = null, CancellationToken ct = default)
        {
            var list = new List<BacSiDto>();
            const string sql = @"
                SELECT BacSiID, UserID, HoTen, ChuyenKhoa, HocVi, BenhVien, SoDienThoai, Email, KinhNghiemNam, TrangThai
                FROM dbo.BacSi
                WHERE IsActive = 1
                  AND (@ChuyenKhoa IS NULL OR ChuyenKhoa LIKE N'%' + @ChuyenKhoa + N'%')
                ORDER BY HoTen ASC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@ChuyenKhoa", SqlDbType.NVarChar, 150).Value =
                string.IsNullOrWhiteSpace(chuyenKhoa) ? DBNull.Value : chuyenKhoa.Trim();

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add(new BacSiDto
                {
                    BacSiID = rd.GetInt32(0),
                    UserID = rd.IsDBNull(1) ? null : rd.GetInt32(1),
                    HoTen = rd.GetString(2),
                    ChuyenKhoa = rd.GetString(3),
                    HocVi = rd.IsDBNull(4) ? null : rd.GetString(4),
                    BenhVien = rd.IsDBNull(5) ? null : rd.GetString(5),
                    SoDienThoai = rd.IsDBNull(6) ? null : rd.GetString(6),
                    Email = rd.IsDBNull(7) ? null : rd.GetString(7),
                    KinhNghiemNam = rd.IsDBNull(8) ? null : rd.GetInt32(8),
                    TrangThai = rd.GetString(9)
                });
            }
            return list;
        }
    }

    public sealed class TinNhanDto
    {
        public long TinNhanID { get; set; }
        public int NguoiGuiID { get; set; }
        public int NguoiNhanID { get; set; }
        public int? BacSiID { get; set; }
        public string NoiDung { get; set; } = string.Empty;
        public bool DaDoc { get; set; }
        public DateTime ThoiGianGui { get; set; }
    }

    public sealed class TinNhanRepository
    {
        private readonly string _cs;
        public TinNhanRepository(string connectionString) => _cs = connectionString;

        public async Task<long> GuiTinNhanAsync(int nguoiGuiId, int nguoiNhanId, string noiDung, int? bacSiId = null, CancellationToken ct = default)
        {
            const string sql = @"
                INSERT INTO dbo.TinNhan (NguoiGuiID, NguoiNhanID, BacSiID, NoiDung)
                OUTPUT INSERTED.TinNhanID
                VALUES (@NguoiGuiID, @NguoiNhanID, @BacSiID, @NoiDung);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@NguoiGuiID", SqlDbType.Int).Value = nguoiGuiId;
            cmd.Parameters.Add("@NguoiNhanID", SqlDbType.Int).Value = nguoiNhanId;
            cmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = (object?)bacSiId ?? DBNull.Value;
            cmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, -1).Value = noiDung;

            return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        }

        public async Task<List<TinNhanDto>> LayHoiThoaiAsync(int userA, int userB, int top = 50, CancellationToken ct = default)
        {
            var list = new List<TinNhanDto>();
            const string sql = @"
                SELECT TOP (@Top) TinNhanID, NguoiGuiID, NguoiNhanID, BacSiID, NoiDung, DaDoc, ThoiGianGui
                FROM dbo.TinNhan
                WHERE (NguoiGuiID = @UserA AND NguoiNhanID = @UserB)
                   OR (NguoiGuiID = @UserB AND NguoiNhanID = @UserA)
                ORDER BY ThoiGianGui DESC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Top", SqlDbType.Int).Value = Math.Clamp(top, 1, 200);
            cmd.Parameters.Add("@UserA", SqlDbType.Int).Value = userA;
            cmd.Parameters.Add("@UserB", SqlDbType.Int).Value = userB;

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add(new TinNhanDto
                {
                    TinNhanID = rd.GetInt64(0),
                    NguoiGuiID = rd.GetInt32(1),
                    NguoiNhanID = rd.GetInt32(2),
                    BacSiID = rd.IsDBNull(3) ? null : rd.GetInt32(3),
                    NoiDung = rd.GetString(4),
                    DaDoc = rd.GetBoolean(5),
                    ThoiGianGui = rd.GetDateTime(6)
                });
            }
            return list;
        }
    }

    /* =========================================================================
       4. ThongBaoRepository (hỗ trợ ThongBao_DaDoc với DaAn)
       ========================================================================= */
    public sealed class ThongBaoDto
    {
        public int ThongBaoID { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string LoaiThongBao { get; set; } = "HeThong";
        public DateTime NgayTao { get; set; }
        public bool DaDoc { get; set; }
        public bool DaAn { get; set; }
    }

    public sealed class ThongBaoRepository
    {
        private readonly string _cs;
        public ThongBaoRepository(string connectionString) => _cs = connectionString;

        public async Task<List<ThongBaoDto>> LayThongBaoCuaUserAsync(int userId, bool baoGomDaAn = false, CancellationToken ct = default)
        {
            var list = new List<ThongBaoDto>();
            const string sql = @"
                SELECT t.ThongBaoID, t.TieuDe, t.NoiDung, t.LoaiThongBao, t.NgayTao,
                       ISNULL(d.DaDoc, CAST(0 AS bit)) AS DaDoc,
                       ISNULL(d.DaAn, CAST(0 AS bit))  AS DaAn
                FROM dbo.ThongBao AS t
                LEFT JOIN dbo.ThongBao_DaDoc AS d
                    ON d.ThongBaoID = t.ThongBaoID AND d.UserID = @UserID
                WHERE t.IsActive = 1
                  AND (t.DoiTuongNhan = 'All' OR t.TargetUserID = @UserID)
                  AND (@BaoGomDaAn = 1 OR ISNULL(d.DaAn, 0) = 0)
                ORDER BY t.NgayTao DESC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@BaoGomDaAn", SqlDbType.Bit).Value = baoGomDaAn;

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add(new ThongBaoDto
                {
                    ThongBaoID = rd.GetInt32(0),
                    TieuDe = rd.GetString(1),
                    NoiDung = rd.GetString(2),
                    LoaiThongBao = rd.GetString(3),
                    NgayTao = rd.GetDateTime(4),
                    DaDoc = rd.GetBoolean(5),
                    DaAn = rd.GetBoolean(6)
                });
            }
            return list;
        }

        public async Task<int> CapNhatTrangThaiDocAnAsync(int thongBaoId, int userId, bool daDoc, bool daAn, CancellationToken ct = default)
        {
            const string sql = @"
                IF EXISTS (SELECT 1 FROM dbo.ThongBao_DaDoc WHERE ThongBaoID = @ThongBaoID AND UserID = @UserID)
                    UPDATE dbo.ThongBao_DaDoc
                    SET DaDoc = @DaDoc, DaAn = @DaAn, ThoiGianDoc = SYSUTCDATETIME()
                    WHERE ThongBaoID = @ThongBaoID AND UserID = @UserID;
                ELSE
                    INSERT INTO dbo.ThongBao_DaDoc (ThongBaoID, UserID, DaDoc, DaAn)
                    VALUES (@ThongBaoID, @UserID, @DaDoc, @DaAn);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@ThongBaoID", SqlDbType.Int).Value = thongBaoId;
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@DaDoc", SqlDbType.Bit).Value = daDoc;
            cmd.Parameters.Add("@DaAn", SqlDbType.Bit).Value = daAn;
            return await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /* =========================================================================
       5. NhacNhoRepository (Nhắc nhở 2 phía)
       ========================================================================= */
    public sealed class NhacNhoDto
    {
        public int NhacNhoID { get; set; }
        public int NguoiTaoID { get; set; }
        public int NguoiNhanID { get; set; }
        public int? BacSiID { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string? NoiDung { get; set; }
        public string LoaiNhacNho { get; set; } = "UongThuoc";
        public DateTime ThoiGianNhac { get; set; }
        public string LapLai { get; set; } = "MotLan";
        public string TrangThai { get; set; } = "Chờ nhắc";
        public string? PhanHoiNguoiNhan { get; set; }
    }

    public sealed class NhacNhoRepository
    {
        private readonly string _cs;
        public NhacNhoRepository(string connectionString) => _cs = connectionString;

        public async Task<int> TaoNhacNhoAsync(NhacNhoDto m, CancellationToken ct = default)
        {
            const string sql = @"
                INSERT INTO dbo.NhacNho (NguoiTaoID, NguoiNhanID, BacSiID, TieuDe, NoiDung, LoaiNhacNho, ThoiGianNhac, LapLai)
                OUTPUT INSERTED.NhacNhoID
                VALUES (@NguoiTaoID, @NguoiNhanID, @BacSiID, @TieuDe, @NoiDung, @LoaiNhacNho, @ThoiGianNhac, @LapLai);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@NguoiTaoID", SqlDbType.Int).Value = m.NguoiTaoID;
            cmd.Parameters.Add("@NguoiNhanID", SqlDbType.Int).Value = m.NguoiNhanID;
            cmd.Parameters.Add("@BacSiID", SqlDbType.Int).Value = (object?)m.BacSiID ?? DBNull.Value;
            cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = m.TieuDe;
            cmd.Parameters.Add("@NoiDung", SqlDbType.NVarChar, 1000).Value = (object?)m.NoiDung ?? DBNull.Value;
            cmd.Parameters.Add("@LoaiNhacNho", SqlDbType.VarChar, 30).Value = m.LoaiNhacNho;
            cmd.Parameters.Add("@ThoiGianNhac", SqlDbType.DateTime2).Value = m.ThoiGianNhac;
            cmd.Parameters.Add("@LapLai", SqlDbType.VarChar, 20).Value = m.LapLai;
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }

        public async Task<int> PhanHoiNhacNhoAsync(int nhacNhoId, int nguoiNhanId, string trangThai, string? phanHoi, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE dbo.NhacNho
                SET TrangThai = @TrangThai,
                    PhanHoiNguoiNhan = @PhanHoi,
                    ThoiGianXacNhan = SYSUTCDATETIME()
                WHERE NhacNhoID = @NhacNhoID AND NguoiNhanID = @NguoiNhanID;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@NhacNhoID", SqlDbType.Int).Value = nhacNhoId;
            cmd.Parameters.Add("@NguoiNhanID", SqlDbType.Int).Value = nguoiNhanId;
            cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 30).Value = trangThai;
            cmd.Parameters.Add("@PhanHoi", SqlDbType.NVarChar, 500).Value = (object?)phanHoi ?? DBNull.Value;
            return await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /* =========================================================================
       6. BaoLoiRepository, FaqRepository & SessionTopRepository
       ========================================================================= */
    public sealed class BaoLoiRepository
    {
        private readonly string _cs;
        public BaoLoiRepository(string connectionString) => _cs = connectionString;

        public async Task<int> GuiBaoLoiAsync(int? userId, string tieuDe, string moTa, string loaiLoi = "KyThuat", string? doiTuong = null, CancellationToken ct = default)
        {
            const string sql = @"
                INSERT INTO dbo.BaoLoi (UserID, TieuDe, MoTa, LoaiLoi, DoiTuongLienQuan)
                OUTPUT INSERTED.BaoLoiID
                VALUES (@UserID, @TieuDe, @MoTa, @LoaiLoi, @DoiTuong);";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = (object?)userId ?? DBNull.Value;
            cmd.Parameters.Add("@TieuDe", SqlDbType.NVarChar, 200).Value = tieuDe;
            cmd.Parameters.Add("@MoTa", SqlDbType.NVarChar, -1).Value = moTa;
            cmd.Parameters.Add("@LoaiLoi", SqlDbType.VarChar, 30).Value = loaiLoi;
            cmd.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 200).Value = (object?)doiTuong ?? DBNull.Value;
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        }
    }

    public sealed class FaqDto
    {
        public int FaqID { get; set; }
        public string DanhMuc { get; set; } = "Chung";
        public string CauHoi { get; set; } = string.Empty;
        public string CauTraLoi { get; set; } = string.Empty;
        public int ThuTu { get; set; }
    }

    public sealed class FaqRepository
    {
        private readonly string _cs;
        public FaqRepository(string connectionString) => _cs = connectionString;

        public async Task<List<FaqDto>> LayDanhSachFaqAsync(string? danhMuc = null, CancellationToken ct = default)
        {
            var list = new List<FaqDto>();
            const string sql = @"
                SELECT FaqID, DanhMuc, CauHoi, CauTraLoi, ThuTu
                FROM dbo.FAQ
                WHERE IsActive = 1
                  AND (@DanhMuc IS NULL OR DanhMuc = @DanhMuc)
                ORDER BY DanhMuc ASC, ThuTu ASC, FaqID ASC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@DanhMuc", SqlDbType.NVarChar, 100).Value =
                string.IsNullOrWhiteSpace(danhMuc) ? DBNull.Value : danhMuc.Trim();

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add(new FaqDto
                {
                    FaqID = rd.GetInt32(0),
                    DanhMuc = rd.GetString(1),
                    CauHoi = rd.GetString(2),
                    CauTraLoi = rd.GetString(3),
                    ThuTu = rd.GetInt32(4)
                });
            }
            return list;
        }
    }

    public sealed class SessionTopRepository
    {
        private readonly string _cs;
        public SessionTopRepository(string connectionString) => _cs = connectionString;

        /// <summary>
        /// Truy vấn TOP 30–50 phiên đăng nhập gần nhất (tận dụng IX_Sessions_User_TaoLuc).
        /// </summary>
        public async Task<List<(Guid SessionID, DateTime TaoLuc, DateTime HetHanLuc, DateTime? ThuHoiLuc, string? ClientIP)>> LayPhienGanNhatAsync(
            int userId, int top = 30, CancellationToken ct = default)
        {
            var list = new List<(Guid, DateTime, DateTime, DateTime?, string?)>();
            const string sql = @"
                SELECT TOP (@Top) SessionID, TaoLuc, HetHanLuc, ThuHoiLuc, ClientIP
                FROM dbo.Sessions
                WHERE UserID = @UserID
                ORDER BY TaoLuc DESC;";

            await using var conn = new SqlConnection(_cs);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Top", SqlDbType.Int).Value = Math.Clamp(top, 1, 50);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
            {
                list.Add((
                    rd.GetGuid(0),
                    rd.GetDateTime(1),
                    rd.GetDateTime(2),
                    rd.IsDBNull(3) ? null : rd.GetDateTime(3),
                    rd.IsDBNull(4) ? null : rd.GetString(4)
                ));
            }
            return list;
        }
    }
}