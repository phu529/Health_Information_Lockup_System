using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace HealthServer
{
    public class Disease
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<string> Symptoms { get; set; } = new();
        public string Description { get; set; } = string.Empty;
        public string Treatment { get; set; } = string.Empty;
        public int MatchCount { get; set; }
    }

    public class SearchResult
    {
        public bool IsEmergency115 { get; set; }
        public List<string> EmergencyKeywords { get; set; } = new();
        public List<Disease> Diseases { get; set; } = new();
    }

    public class MedicineDetail
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ActiveIngredient { get; set; } = string.Empty;
        public string Usage { get; set; } = string.Empty;
        public string Dosage { get; set; } = string.Empty;
        public string Contraindications { get; set; } = string.Empty;
    }

    public class HealthRepository
    {
        private readonly Func<SqlConnection> _connectionFactory;

        public HealthRepository() : this(new DatabaseHelper())
        {
        }

        internal HealthRepository(DatabaseHelper database)
        {
            ArgumentNullException.ThrowIfNull(database);
            _connectionFactory = database.CreateConnection;
        }

        public HealthRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string không được để trống.", nameof(connectionString));

            _connectionFactory = () => new SqlConnection(connectionString);
        }

        /// <summary>
        /// Wrapper đồng bộ tương thích với SearchRequestHandler.cs.
        /// </summary>
        public List<Disease> Search(string keyword)
        {
            return SearchAsync(keyword).GetAwaiter().GetResult().Diseases;
        }

        /// <summary>
        /// Wrapper đồng bộ tương thích với SearchRequestHandler.cs.
        /// </summary>
        public Disease? GetById(int id)
        {
            return GetByIdAsync(id).GetAwaiter().GetResult();
        }

        public Task<SearchResult> SearchAsync(string keyword)
        {
            var terms = string.IsNullOrWhiteSpace(keyword)
                ? Enumerable.Empty<string>()
                : keyword.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            return SearchAsync(terms);
        }

        /// <summary>
        /// Tìm bệnh theo danh sách nhiều triệu chứng/từ khóa (xếp hạng khớp nhiều nhất) + phát hiện cấp cứu 115.
        /// 100% SqlParameter, chuẩn hóa Unicode NFC, so khớp song song có dấu & không dấu.
        /// </summary>
        public async Task<SearchResult> SearchAsync(IEnumerable<string> keywords)
        {
            var result = new SearchResult();
            var prepared = PrepareKeywords(keywords);

            await using var conn = _connectionFactory();
            await conn.OpenAsync();

            if (prepared.Count == 0)
            {
                result.Diseases = await GetAllDiseasesAsync(conn);
                return result;
            }

            // 1. Phát hiện cấp cứu 115 (so khớp song song có dấu & không dấu)
            result.EmergencyKeywords = await DetectEmergency115Async(conn, prepared);
            result.IsEmergency115 = result.EmergencyKeywords.Count > 0;

            // 2. Truy vấn tìm bệnh và đếm số triệu chứng khớp (MatchCount)
            var scoreParts = new List<string>();
            var whereParts = new List<string>();
            await using var cmd = new SqlCommand { Connection = conn };

            for (int i = 0; i < prepared.Count; i++)
            {
                string pNfc = $"@kwNfc{i}";
                string pNoSign = $"@kwNoSign{i}";

                cmd.Parameters.Add(new SqlParameter(pNfc, SqlDbType.NVarChar, 200) { Value = $"%{prepared[i].Nfc}%" });
                cmd.Parameters.Add(new SqlParameter(pNoSign, SqlDbType.NVarChar, 200) { Value = $"%{prepared[i].Unaccented}%" });

                string cond = $@"(
                    b.TenBenh LIKE {pNfc}
                    OR b.TenBenh COLLATE Vietnamese_CI_AI LIKE {pNoSign}
                    OR b.MoTa LIKE {pNfc}
                    OR b.MoTa COLLATE Vietnamese_CI_AI LIKE {pNoSign}
                    OR EXISTS (
                        SELECT 1
                        FROM Benh_TrieuChung bt
                        INNER JOIN TrieuChung tc ON tc.MaTrieuChung = bt.MaTrieuChung
                        WHERE bt.MaBenh = b.MaBenh
                          AND (
                              tc.TenTrieuChung LIKE {pNfc}
                              OR tc.TenTrieuChung COLLATE Vietnamese_CI_AI LIKE {pNoSign}
                          )
                    )
                )";

                scoreParts.Add($"CASE WHEN {cond} THEN 1 ELSE 0 END");
                whereParts.Add(cond);
            }

            cmd.CommandText = $@"
                SELECT
                    b.MaBenh,
                    b.TenBenh,
                    b.MoTa,
                    b.HuongXuTri,
                    ({string.Join(" + ", scoreParts)}) AS MatchCount
                FROM Benh b
                WHERE {string.Join(" OR ", whereParts)}
                ORDER BY MatchCount DESC, b.TenBenh ASC;";

            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    result.Diseases.Add(new Disease
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        Treatment = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                        MatchCount = reader.GetInt32(4)
                    });
                }
            }

            foreach (var disease in result.Diseases)
            {
                disease.Symptoms = await GetSymptomsByDiseaseIdAsync(conn, disease.Id);
            }

            return result;
        }

        public async Task<Disease?> GetByIdAsync(int id)
        {
            const string sql = @"
                SELECT MaBenh, TenBenh, MoTa, HuongXuTri
                FROM Benh
                WHERE MaBenh = @Id;";

            await using var conn = _connectionFactory();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

            await conn.OpenAsync();
            Disease? disease = null;

            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    disease = new Disease
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        Treatment = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
                    };
                }
            }

            if (disease != null)
            {
                disease.Symptoms = await GetSymptomsByDiseaseIdAsync(conn, disease.Id);
            }

            return disease;
        }

        public async Task<MedicineDetail?> GetMedicineByIdAsync(int medicineId)
        {
            const string sql = @"
                SELECT MaThuoc, TenThuoc, HoatChat, CongDung, LieuDung, ChongChiDinh
                FROM Thuoc
                WHERE MaThuoc = @MaThuoc;";

            await using var conn = _connectionFactory();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@MaThuoc", SqlDbType.Int) { Value = medicineId });

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

         return new MedicineDetail
            {
                 Id = reader.GetInt32(0),
                 Name = reader.GetString(1),
                ActiveIngredient = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                 Usage = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                Dosage = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                Contraindications = reader.IsDBNull(5) ? string.Empty : reader.GetString(5)
                };
        }

        private async Task<List<string>> DetectEmergency115Async(
            SqlConnection conn,
            List<(string Nfc, string Unaccented)> keywords)
        {
            var matched = new List<string>();
            var conditions = new List<string>();
            await using var cmd = new SqlCommand { Connection = conn };

            for (int i = 0; i < keywords.Count; i++)
            {
                string pNfc = $"@emNfc{i}";
                string pNoSign = $"@emNoSign{i}";

                cmd.Parameters.Add(new SqlParameter(pNfc, SqlDbType.NVarChar, 200) { Value = keywords[i].Nfc });
                cmd.Parameters.Add(new SqlParameter(pNoSign, SqlDbType.NVarChar, 200) { Value = keywords[i].Unaccented });

                conditions.Add($@"(
                    {pNfc} LIKE N'%' + tk.TuKhoa + N'%'
                    OR {pNoSign} LIKE N'%' + (tk.TuKhoa COLLATE Vietnamese_CI_AI) + N'%'
                    OR tk.TuKhoa LIKE N'%' + {pNfc} + N'%'
                    OR tk.TuKhoa COLLATE Vietnamese_CI_AI LIKE N'%' + {pNoSign} + N'%'
                )");
            }

            cmd.CommandText = $@"
                SELECT DISTINCT tk.TuKhoa
                FROM TuKhoaCapCuu tk
                WHERE {string.Join(" OR ", conditions)};";

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                matched.Add(reader.GetString(0));
            }

            return matched;
        }

        private async Task<List<Disease>> GetAllDiseasesAsync(SqlConnection conn)
        {
            const string sql = "SELECT MaBenh, TenBenh, MoTa, HuongXuTri FROM Benh ORDER BY TenBenh ASC;";
            var list = new List<Disease>();

            await using (var cmd = new SqlCommand(sql, conn))
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    list.Add(new Disease
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        Treatment = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
                    });
                }
            }

            foreach (var d in list)
            {
                d.Symptoms = await GetSymptomsByDiseaseIdAsync(conn, d.Id);
            }

            return list;
        }

        private async Task<List<string>> GetSymptomsByDiseaseIdAsync(SqlConnection conn, int diseaseId)
        {
            const string sql = @"
                SELECT tc.TenTrieuChung
                FROM Benh_TrieuChung bt
                INNER JOIN TrieuChung tc ON tc.MaTrieuChung = bt.MaTrieuChung
                WHERE bt.MaBenh = @MaBenh
                ORDER BY tc.TenTrieuChung;";

            var symptoms = new List<string>();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add(new SqlParameter("@MaBenh", SqlDbType.Int) { Value = diseaseId });

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                symptoms.Add(reader.GetString(0));
            }

            return symptoms;
        }

        private static List<(string Nfc, string Unaccented)> PrepareKeywords(IEnumerable<string> rawKeywords)
        {
            var list = new List<(string Nfc, string Unaccented)>();
            var seen = new HashSet<string>();

            foreach (var raw in rawKeywords)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;

                string nfc = raw.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
                string unaccented = RemoveDiacritics(nfc);

                if (seen.Add(unaccented))
                {
                    list.Add((nfc, unaccented));
                }
            }

            return list;
        }

        private static string RemoveDiacritics(string nfcText)
        {
            string decomposed = nfcText.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);

            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c == 'đ' ? 'd' : c);
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}