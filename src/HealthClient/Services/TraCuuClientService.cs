using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using HealthClient.Network;
using HealthShared;

namespace HealthClient.Services;

internal sealed record MucLichSuCucBo(
    DateTime ThoiGian,
    string TuKhoa,
    string Loai,
    string MoTaPhu,
    int? DiseaseId,
    int SoKetQua);

internal sealed class TraCuuClientService
{
    private const int FallbackSymptomIdOffset = 10000;
    private readonly UserProfileHistoryService _userHistoryService = new();
    private readonly List<MucLichSuCucBo> _lichSuCucBo = new();
    private readonly HashSet<int> _fallbackResultDiseaseIds = new();
    private readonly HashSet<string> _nhomBoSungChiCucBo = new(StringComparer.OrdinalIgnoreCase);
    private NhomCoQuanItem[] _nhomCache = NhomCoQuan;
    private TrieuChungItem[] _tcCache = TrieuChung;
    private BenhLyItem[] _benhCache = BenhLy;
    private ThuocThamKhaoItem[] _thuocCache = Thuoc;
    private BacSiGoiYItem[] _bacSiCache = BacSi;
    private readonly Dictionary<int, ThuocThamKhaoItem> _thuocServerCache = new();
    private BacSiGoiYItem? _bacSiServerHopLe;
    private string? _chuyenKhoaBacSiServer;
    private bool? _virtualDoctorAvailableOverride;
    private readonly Dictionary<int, bool> _doctorAvailableOverrides = new();
    private string? _lastLogKey;
    private DateTime _lastLogTimeUtc = DateTime.MinValue;

    public bool ChoPhepKetNoiServer { get; set; } = true;

    public IReadOnlyList<MucLichSuCucBo> LayLichSuCucBo() => _lichSuCucBo.ToList();

    public void XoaLichSuCucBo()
    {
        _lichSuCucBo.Clear();
        _lastLogKey = null;
        _lastLogTimeUtc = DateTime.MinValue;
    }

    public void GhiLichSuTraCuu(string tuKhoa, string loai, string moTaPhu, int? diseaseId, int soKetQua)
    {
        string clean = (tuKhoa ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(clean)) return;
        if (clean.Length > 480) clean = clean[..480];

        string key = $"{loai}|{clean}";
        DateTime utcNow = DateTime.UtcNow;
        if (string.Equals(_lastLogKey, key, StringComparison.OrdinalIgnoreCase) &&
            (utcNow - _lastLogTimeUtc).TotalSeconds < 2.0)
        {
            return;
        }
        _lastLogKey = key;
        _lastLogTimeUtc = utcNow;

        _lichSuCucBo.Insert(0, new MucLichSuCucBo(
            DateTime.Now,
            clean,
            string.IsNullOrWhiteSpace(loai) ? "Bệnh" : loai.Trim(),
            string.IsNullOrWhiteSpace(moTaPhu) ? $"{soKetQua} kết quả gợi ý tham khảo" : moTaPhu.Trim(),
            diseaseId,
            soKetQua));
        if (_lichSuCucBo.Count > 100)
            _lichSuCucBo.RemoveRange(100, _lichSuCucBo.Count - 100);

        if (TcpClientHelper.Shared.DangNoi)
            _ = _userHistoryService.ThemLichSuAsync(clean, diseaseId, soKetQua, CancellationToken.None);
    }

    public IReadOnlyList<NhomCoQuanItem> LayDanhSachNhomCoQuan() => _nhomCache;
    public IReadOnlyList<TrieuChungItem> LayTatCaTrieuChung() => _tcCache;
    public IReadOnlyList<BenhLyItem> LayTatCaBenh() => _benhCache;
    public IReadOnlyList<ThuocThamKhaoItem> LayTatCaThuoc() => _thuocCache;
    public IReadOnlyList<BacSiGoiYItem> LayTatCaBacSi()
    {
        if (_doctorAvailableOverrides.Count == 0 && !_virtualDoctorAvailableOverride.HasValue)
            return _bacSiCache;
        return _bacSiCache.Select(b =>
        {
            if (_doctorAvailableOverrides.TryGetValue(b.Id, out bool perDoc))
                return b with { DangRanh = perDoc };
            if (b.LaBacSiAoHeThong && _virtualDoctorAvailableOverride.HasValue)
                return b with { DangRanh = _virtualDoctorAvailableOverride.Value };
            return b;
        }).ToList();
    }

    public void CapNhatTrangThaiBacSiHeThong(bool dangRanh, int doctorId = 0)
    {
        if (doctorId > 0)
        {
            _doctorAvailableOverrides[doctorId] = dangRanh;
            for (int i = 0; i < _bacSiCache.Length; i++)
            {
                if (_bacSiCache[i].Id == doctorId)
                    _bacSiCache[i] = _bacSiCache[i] with { DangRanh = dangRanh };
            }
            if (_bacSiServerHopLe != null && _bacSiServerHopLe.Id == doctorId)
                _bacSiServerHopLe = _bacSiServerHopLe with { DangRanh = dangRanh };
            return;
        }

        _doctorAvailableOverrides.Clear();
        _virtualDoctorAvailableOverride = dangRanh;
        for (int i = 0; i < _bacSiCache.Length; i++)
        {
            if (_bacSiCache[i].LaBacSiAoHeThong)
                _bacSiCache[i] = _bacSiCache[i] with { DangRanh = dangRanh };
        }
        if (_bacSiServerHopLe != null && _bacSiServerHopLe.LaBacSiAoHeThong)
            _bacSiServerHopLe = _bacSiServerHopLe with { DangRanh = dangRanh };
    }
    public IReadOnlyList<DanhBaBenhVienItem> LayDanhBaBenhVien() => DanhBaBenhVien;
    public IReadOnlyList<TrieuChungItem> LayTrieuChungTheoNhom(string maNhom) =>
        _tcCache.Where(t => string.Equals(t.MaNhom, maNhom, StringComparison.OrdinalIgnoreCase)).ToList();

    public IReadOnlyList<TrieuChungItem> LayTrieuChungNguyHiem() =>
        _tcCache
            .Where(t => t.MucNguyHiem > 0)
            .OrderByDescending(t => t.MucNguyHiem)
            .ThenBy(t => t.Id)
            .ToList();

    private static int NormalizeFallbackSymptomId(int id) =>
        id >= FallbackSymptomIdOffset ? id - FallbackSymptomIdOffset : id;

    public TrieuChungItem? TimTrieuChungTheoId(int id)
    {
        var exact = _tcCache.FirstOrDefault(t => t.Id == id);
        if (exact != null) return exact;
        if (id >= FallbackSymptomIdOffset)
            return TrieuChung.FirstOrDefault(t => t.Id == id - FallbackSymptomIdOffset);
        return _tcCache.FirstOrDefault(t => t.Id == FallbackSymptomIdOffset + id)
            ?? TrieuChung.FirstOrDefault(t => t.Id == id);
    }

    private TrieuChungItem? TimTrieuChungDuPhongTheoId(int rawId)
    {
        int id = NormalizeFallbackSymptomId(rawId);
        return TrieuChung.FirstOrDefault(t => t.Id == id)
            ?? _tcCache.FirstOrDefault(t => t.Id == id || t.Id == FallbackSymptomIdOffset + id);
    }

    public NhomCoQuanItem? TimNhomTheoTenHoacMa(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string s = BoDau(text);
        return _nhomCache.FirstOrDefault(n =>
            string.Equals(BoDau(n.Ma), s, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(BoDau(n.Ten), s, StringComparison.OrdinalIgnoreCase) ||
            s.Contains(BoDau(n.Ten), StringComparison.OrdinalIgnoreCase));
    }

    public Task<bool> NapDanhMucTuServerAsync(CancellationToken ct = default) =>
        NapDanhMucTuServerAsync(null, ct);

    public async Task<bool> NapDanhMucTuServerAsync(KhoFaqHeThong? khoFaq, CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer) return false;
        try
        {
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.CatalogGet, null, ct, TimeSpan.FromSeconds(6));
            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return false;

            var cat = ProtocolHelper.DeserializeData<CatalogResponsePayload>(resp.Payload);
            if (cat is null) return false;

            if (cat.NhomCoQuan.Length > 0)
            {
                _nhomCache = cat.NhomCoQuan
                    .Select(n => new NhomCoQuanItem(n.Ma, n.Ten, n.MoTaNgan, n.TrieuChungTieuBieu))
                    .ToArray();
            }
            if (cat.TrieuChung.Length > 0)
            {
                var localSynsById = new Dictionary<int, string[]>();
                var dangerByNormTen = new Dictionary<string, TrieuChungItem>(StringComparer.Ordinal);
                foreach (var t in TrieuChung)
                {
                    localSynsById.TryAdd(t.Id, t.TuDongNghia);
                    if (t.MucNguyHiem > 0)
                        dangerByNormTen.TryAdd(BoDau(t.Ten), t);
                }

                var merged = cat.TrieuChung
                    .Select(s =>
                    {
                        var syns = s.TuDongNghia is { Length: > 0 }
                            ? s.TuDongNghia
                            : (localSynsById.TryGetValue(s.Id, out var ls) ? ls : Array.Empty<string>());
                        var item = new TrieuChungItem(s.Id, s.MaNhom, s.Ten, s.MoTa, s.MucNguyHiem, s.HuongDanSoCuu, syns);
                        return BoSungMucNguyHiemVaSoCuu(item, dangerByNormTen);
                    })
                    .ToList();

                _nhomBoSungChiCucBo.Clear();
                foreach (var nhom in _nhomCache)
                {
                    if (merged.Any(s => string.Equals(s.MaNhom, nhom.Ma, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    _nhomBoSungChiCucBo.Add(nhom.Ma);
                    foreach (var t in TrieuChung.Where(x => string.Equals(x.MaNhom, nhom.Ma, StringComparison.OrdinalIgnoreCase)))
                        merged.Add(t with { Id = FallbackSymptomIdOffset + t.Id });
                }

                _tcCache = merged.ToArray();
            }

            await NapCatalogExtrasTuServerAsync(khoFaq, ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static readonly (string[] Keywords, int Muc, int TemplateId, string? FallbackGuide)[] _dangerSymptomRules =
    {
        (new[] { "non ra mau", "oi mau", "phan den" }, 2, 15, null),
        (new[] { "dau that nguc", "nhoi mau", "lan vai trai" }, 2, 31, null),
        (new[] { "meo mieng", "noi ngong", "dot quy" }, 2, 34, null),
        (new[] { "yeu nua nguoi", "liet nua nguoi", "tai bien", "te liet dot ngot" }, 2, 35, null),
        (new[] { "va mo hoi lanh", "ngat xiu" }, 2, 0,
            "1. Cho người bệnh nằm nơi thoáng mát, nới lỏng cổ áo và kê chân cao nhẹ nếu đang choáng váng.\n" +
            "• Nếu ở một mình: Không đứng dậy đột ngột hoặc tự lái xe; mở sẵn chốt cửa chính và gọi ngay 115 bật loa ngoài.\n" +
            "• Nếu có người bên cạnh: Gọi ngay 115, theo dõi nhịp thở/mạch và chuẩn bị sẵn Thẻ QR y tế khi đội cấp cứu tới."),
        (new[] { "dau ho chau phai", "viem ruot thua" }, 2, 0,
            "1. Nằm nghỉ yên ở tư thế thoải mái; TUYỆT ĐỐI không tự ý uống thuốc giảm đau mạnh, thuốc tẩy ruột hay chườm nóng lên vùng bụng.\n" +
            "• Nếu ở một mình: Nhịn ăn uống hoàn toàn (đề phòng cần phẫu thuật) và đến ngay khoa cấp cứu / gọi 115 nếu đau tăng dồn hoặc sốt cao.\n" +
            "• Nếu có người bên cạnh: Đưa người bệnh đi khám cấp cứu ngoại khoa ngay trong vài giờ đầu kèm Thẻ QR y tế."),
        (new[] { "kho tho khi nam", "phu chan", "phu hai chi duoi", "phu nhe co chan" }, 1, 32, null),
        (new[] { "kho tho khi gang suc" }, 1, 25, null),
        (new[] { "kho tho", "tho kho khe", "tho rit" }, 1, 5, null),
        (new[] { "dau tuc nguc", "tuc nguc", "dau nguc" }, 1, 6, null),
        (new[] { "hoi hop", "danh trong nguc", "tim dap nhanh" }, 1, 23, null),
        (new[] { "huyet ap tang cao", "tang huyet ap" }, 1, 33, null),
        (new[] { "te yeu chan" }, 1, 40, null),
    };

    private static TrieuChungItem BoSungMucNguyHiemVaSoCuu(
        TrieuChungItem s,
        IReadOnlyDictionary<string, TrieuChungItem> dangerByNormTen)
    {
        if (s.MucNguyHiem > 0 && !string.IsNullOrWhiteSpace(s.HuongDanSoCuu))
            return s;

        string normTen = BoDau(s.Ten);
        if (dangerByNormTen.TryGetValue(normTen, out var exact))
        {
            int level = s.MucNguyHiem > 0 ? s.MucNguyHiem : exact.MucNguyHiem;
            string guide = !string.IsNullOrWhiteSpace(s.HuongDanSoCuu) ? s.HuongDanSoCuu : exact.HuongDanSoCuu;
            return s with { MucNguyHiem = level, HuongDanSoCuu = guide };
        }

        string normFull = BoDau($"{s.Ten} {s.MoTa}");
        foreach (var rule in _dangerSymptomRules)
        {
            if (rule.Keywords.Any(k => normFull.Contains(k, StringComparison.Ordinal)))
            {
                string? tmplGuide = rule.TemplateId > 0
                    ? TrieuChung.FirstOrDefault(t => t.Id == rule.TemplateId)?.HuongDanSoCuu
                    : rule.FallbackGuide;
                int level = s.MucNguyHiem > 0 ? s.MucNguyHiem : rule.Muc;
                string guide = !string.IsNullOrWhiteSpace(s.HuongDanSoCuu) ? s.HuongDanSoCuu : (tmplGuide ?? string.Empty);
                return s with { MucNguyHiem = level, HuongDanSoCuu = guide };
            }
        }

        return s;
    }

    private async Task NapCatalogExtrasTuServerAsync(KhoFaqHeThong? khoFaq, CancellationToken ct)
    {
        try
        {
            var respDocs = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                "CATALOG_EXTRAS_GET",
                ProtocolHelper.SerializeData(new { Section = "DoctorsAndFaqs" }),
                ct,
                TimeSpan.FromSeconds(4));
            if (respDocs != null && respDocs.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(respDocs.Payload))
            {
                using var doc = JsonDocument.Parse(respDocs.Payload);
                var root = doc.RootElement;
                if (root.TryGetProperty("Doctors", out var pDocs) && pDocs.ValueKind == JsonValueKind.Array)
                {
                    var localDocMap = BacSi.ToDictionary(b => b.Id);
                    var loadedDocs = new List<BacSiGoiYItem>();
                    foreach (var el in pDocs.EnumerateArray())
                    {
                        int id = JsonInt(el, "Id");
                        if (id <= 0) continue;
                        localDocMap.TryGetValue(id, out var lb);
                        loadedDocs.Add(new BacSiGoiYItem(
                            id,
                            JsonStr(el, "HoTen"),
                            JsonStr(el, "ChuyenKhoa"),
                            JsonStr(el, "ChucVu"),
                            JsonStr(el, "NoiCongTac"),
                            JsonStr(el, "SoDienThoaiCongKhai"),
                            JsonStr(el, "SoCchn"),
                            JsonBool(el, "DangRanh", false),
                            JsonStr(el, "NgayDoiChieu", "28/11/2026"),
                            JsonStr(el, "Nguon"),
                            JsonStr(el, "LinkDatKham"),
                            JsonStr(el, "LinkTraCuuCchn"),
                            JsonBool(el, "IsPublished", true),
                            JsonBool(el, "LaBacSiAoHeThong", false),
                            JsonBool(el, "CoSoCchnCongKhai", false),
                            lb?.BenhPhuHopIds,
                            lb?.TaiKhoanPhuTrach));
                    }
                    if (loadedDocs.Count > 0)
                    {
                        _bacSiCache = loadedDocs.ToArray();
                        _doctorAvailableOverrides.Clear();
                        _virtualDoctorAvailableOverride = null;
                    }
                }

                if (khoFaq != null)
                {
                    var faqs = new List<FaqHeThongItem>();
                    if (root.TryGetProperty("Faqs", out var pFaqs) && pFaqs.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in pFaqs.EnumerateArray())
                        {
                            int fid = JsonInt(el, "Id");
                            string ch = JsonStr(el, "CauHoi");
                            string tl = JsonStr(el, "CauTraLoi");
                            if (fid > 0 && !string.IsNullOrWhiteSpace(ch))
                                faqs.Add(new FaqHeThongItem(fid, JsonStr(el, "Nhom", "Tra cứu"), ch, tl, JsonBool(el, "DongBoTrangDau", true)));
                        }
                    }
                    var delIds = new List<int>();
                    if (root.TryGetProperty("DeletedFaqIds", out var pDel) && pDel.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var d in pDel.EnumerateArray())
                            if (d.TryGetInt32(out int did)) delIds.Add(did);
                    }
                    if (faqs.Count > 0 || delIds.Count > 0)
                        khoFaq.ApDungDongBoServer(faqs, delIds);
                }
            }

            foreach (string sec in new[] { "Diseases", "Medicines" })
            {
                var respCat = await TcpClientHelper.Shared.SendAsync(
                    "CATALOG_EXTRAS_GET",
                    ProtocolHelper.SerializeData(new { Section = sec }),
                    ct,
                    TimeSpan.FromSeconds(4));
                if (respCat.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(respCat.Payload))
                    continue;

                using var doc = JsonDocument.Parse(respCat.Payload);
                var root = doc.RootElement;
                if (root.TryGetProperty("Diseases", out var pDis) && pDis.ValueKind == JsonValueKind.Array && pDis.GetArrayLength() > 0)
                {
                    var localBenhMap = BenhLy.ToDictionary(b => b.Id);
                    var loadedBenh = new List<BenhLyItem>();
                    foreach (var el in pDis.EnumerateArray())
                    {
                        int id = JsonInt(el, "Id");
                        if (id <= 0) continue;
                        localBenhMap.TryGetValue(id, out var lb);
                        DateTime ngayCapNhat = el.TryGetProperty("NgayCapNhat", out var pNc) && pNc.TryGetDateTime(out var dtNc)
                            ? dtNc
                            : (lb?.NgayCapNhat ?? DateTime.Now);
                        loadedBenh.Add(new BenhLyItem(
                            id,
                            JsonStr(el, "MaNhom", lb?.MaNhom ?? "hohap"),
                            JsonStr(el, "TenNhom", lb?.TenNhom ?? "Hô hấp"),
                            JsonStr(el, "TenBenh"),
                            JsonStr(el, "MaIcd"),
                            JsonStr(el, "MucDoPhoBien", "Trung bình"),
                            JsonInt(el, "DiemPhoBien", 60),
                            ngayCapNhat,
                            JsonStr(el, "TongQuan"),
                            JsonStr(el, "NguyenNhan", lb?.NguyenNhan ?? string.Empty),
                            JsonStr(el, "PhongNgua", lb?.PhongNgua ?? string.Empty),
                            JsonStr(el, "KhiNaoDiKham"),
                            Math.Max(1, JsonInt(el, "SoTrieuChungDu", 2)),
                            JsonIntArray(el, "TrieuChungIds", lb?.TrieuChungIds),
                            JsonIntArray(el, "ThuocIds", lb?.ThuocIds),
                            JsonStr(el, "ChuyenKhoa"),
                            JsonStr(el, "Nguon"),
                            JsonStr(el, "NgayTruyCap", "28/11/2026"),
                            lb?.DanhSachNguon ?? Array.Empty<NguonThamKhaoUrl>(),
                            TuServer: true));
                    }
                    if (loadedBenh.Count > 0)
                        _benhCache = loadedBenh.ToArray();
                }

                if (root.TryGetProperty("Medicines", out var pMed) && pMed.ValueKind == JsonValueKind.Array && pMed.GetArrayLength() > 0)
                {
                    var localThuocMap = Thuoc.ToDictionary(t => t.Id);
                    var loadedMeds = new List<ThuocThamKhaoItem>();
                    foreach (var el in pMed.EnumerateArray())
                    {
                        int id = JsonInt(el, "Id");
                        if (id <= 0) continue;
                        localThuocMap.TryGetValue(id, out var lm);
                        var mapped = new ThuocThamKhaoItem(
                            id,
                            JsonStr(el, "TenThuoc"),
                            JsonStr(el, "HoatChat"),
                            JsonStr(el, "DangBaoChe"),
                            JsonStr(el, "CongDung"),
                            JsonStr(el, "ChongChiDinh"),
                            JsonStr(el, "LuuY", lm?.LuuY ?? string.Empty),
                            JsonBool(el, "CanKeDon", false),
                            JsonStrArray(el, "TuKhoaDiUng", lm?.TuKhoaDiUng),
                            JsonStr(el, "PhanUngDiUngCoTheGap", lm?.PhanUngDiUngCoTheGap ?? string.Empty),
                            JsonStr(el, "CanhBaoBenhNen", lm?.CanhBaoBenhNen ?? string.Empty),
                            JsonStrArray(el, "TuKhoaBenhNenCanhBao", lm?.TuKhoaBenhNenCanhBao),
                            JsonStr(el, "Nguon"),
                            JsonStr(el, "NgayTruyCap", "28/11/2026"),
                            lm?.DanhSachNguon ?? Array.Empty<NguonThamKhaoUrl>());
                        loadedMeds.Add(mapped);
                        _thuocServerCache[id] = mapped;
                    }
                    if (loadedMeds.Count > 0)
                        _thuocCache = loadedMeds.ToArray();
                }
            }
        }
        catch
        {
        }
    }

    private static string JsonStr(JsonElement el, string name, string fallback = "") =>
        el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
            ? (p.GetString() ?? fallback)
            : fallback;

    private static int JsonInt(JsonElement el, string name, int fallback = 0) =>
        el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out int v)
            ? v
            : fallback;

    private static bool JsonBool(JsonElement el, string name, bool fallback = false) =>
        el.TryGetProperty(name, out var p)
            ? (p.ValueKind == JsonValueKind.True ? true : p.ValueKind == JsonValueKind.False ? false : fallback)
            : fallback;

    private static int[] JsonIntArray(JsonElement el, string name, int[]? fallback)
    {
        if (!el.TryGetProperty(name, out var p) || p.ValueKind != JsonValueKind.Array)
            return fallback ?? Array.Empty<int>();
        var list = new List<int>();
        foreach (var item in p.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int v)) list.Add(v);
        return list.ToArray();
    }

    private static string[] JsonStrArray(JsonElement el, string name, string[]? fallback)
    {
        if (!el.TryGetProperty(name, out var p) || p.ValueKind != JsonValueKind.Array)
            return fallback ?? Array.Empty<string>();
        var list = new List<string>();
        foreach (var item in p.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String && item.GetString() is string s && !string.IsNullOrWhiteSpace(s))
                list.Add(s.Trim());
        return list.ToArray();
    }

    private static string BoDau(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        string n = input.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(n.Length);
        foreach (char c in n)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c switch
            {
                'đ' => 'd',
                'Đ' => 'D',
                _ => c
            });
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    private static bool CoDauTiengViet(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string formC = input.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        return !string.Equals(formC, BoDau(formC), StringComparison.Ordinal);
    }

    private static List<string> TachToken(string normalizedLower)
    {
        var tokens = new List<string>();
        var sb = new StringBuilder();
        foreach (char c in normalizedLower)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
            else if (sb.Length > 0)
            {
                tokens.Add(sb.ToString());
                sb.Clear();
            }
        }
        if (sb.Length > 0) tokens.Add(sb.ToString());
        return tokens;
    }

    private static bool KhopChuoiChinhXac(string? nguon, string rawKeyword, bool coDau)
    {
        if (string.IsNullOrWhiteSpace(nguon) || string.IsNullOrWhiteSpace(rawKeyword)) return false;
        string left = coDau ? nguon.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant() : BoDau(nguon);
        string right = coDau ? rawKeyword.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant() : BoDau(rawKeyword);
        return string.Equals(left, right, StringComparison.Ordinal);
    }

    private static bool KhopTuKhoaChinhXac(string? nguon, string rawKeyword)
    {
        if (string.IsNullOrWhiteSpace(nguon) || string.IsNullOrWhiteSpace(rawKeyword)) return false;
        bool coDau = CoDauTiengViet(rawKeyword);
        string normQuery = coDau
            ? rawKeyword.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant()
            : BoDau(rawKeyword);
        var queryTokens = TachToken(normQuery);
        if (queryTokens.Count == 0) return false;

        string normSource = coDau
            ? nguon.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant()
            : BoDau(nguon);
        var sourceTokens = TachToken(normSource);
        if (sourceTokens.Count < queryTokens.Count) return false;

        for (int i = 0; i <= sourceTokens.Count - queryTokens.Count; i++)
        {
            bool allMatch = true;
            for (int j = 0; j < queryTokens.Count; j++)
            {
                if (!string.Equals(sourceTokens[i + j], queryTokens[j], StringComparison.Ordinal))
                {
                    allMatch = false;
                    break;
                }
            }
            if (allMatch) return true;
        }
        return false;
    }

    // Tra cứu: tìm kiếm đa triệu chứng & bộ lọc (chạy bất đồng bộ async/await để không đơ giao diện).
    public async Task<KetQuaTraCuuTongHop> TimKiemAsync(
        string? tuKhoa,
        IReadOnlyCollection<int> trieuChungIds,
        string? maNhomLoc,
        KieuSapXepTraCuu kieuSapXep = KieuSapXepTraCuu.MucKhopGiamDan,
        bool chiDuVaVua = false,
        bool chiCanhBao115 = false,
        bool chiThuocKhongKeDon = false,
        bool chiBacSiDangRanh = false,
        CancellationToken ct = default)
    {
        _fallbackResultDiseaseIds.Clear();
        string rawKeyword = (tuKhoa ?? string.Empty).Trim();
        var chonIdsList = trieuChungIds.Distinct().ToArray();

        bool coTrieuChungBoSung = chonIdsList.Any(id => id >= FallbackSymptomIdOffset);
        bool nhomChiBoSung = !string.IsNullOrWhiteSpace(maNhomLoc) && _nhomBoSungChiCucBo.Contains(maNhomLoc);

        // Ưu tiên gửi yêu cầu qua TCP/TLS lên Server để lấy kết quả tìm kiếm mới nhất.
        KetQuaTraCuuTongHop? serverResult = null;
        if (ChoPhepKetNoiServer && !coTrieuChungBoSung && !nhomChiBoSung)
        {
            serverResult = await ThuTimKiemQuaTcpAsync(
                rawKeyword, chonIdsList, maNhomLoc, kieuSapXep,
                chiDuVaVua, chiCanhBao115, chiThuocKhongKeDon, chiBacSiDangRanh, ct);
            if (serverResult != null &&
                (serverResult.KetQua.Count > 0 || serverResult.ThuocKhopTuKhoa.Count > 0 || string.IsNullOrWhiteSpace(rawKeyword)))
            {
                return serverResult;
            }
        }

        // Mất mạng hoặc chỉ lọc nhóm bổ sung: lùi về tìm trên bộ đệm đã tải sẵn.
        string[] tokens = TachTuKhoaTraCuu(rawKeyword);
        var chonIds = new HashSet<int>(chonIdsList.Select(NormalizeFallbackSymptomId));

        // 1) Tach nhieu tu khoa & gom tu dong nghia du phong (offline)
        var expandedTokens = new List<(string RawTok, bool CoDau, List<string> Terms, HashSet<int> MatchedSymIds)>();
        var synNotes = new List<string>();
        foreach (string rawTok in tokens)
        {
            bool coDauTok = CoDauTiengViet(rawTok);
            var terms = MoRongTuDongNghiaOffline(rawTok);
            var tokenSymIds = new HashSet<int>();

            foreach (var tc in _tcCache)
            {
                bool directHit = terms.Any(t => KhopTuKhoaChinhXac(tc.Ten, t));
                bool synHit = tc.TuDongNghia.Any(s => terms.Any(t => KhopChuoiChinhXac(s, t, CoDauTiengViet(t))));
                if (directHit || synHit)
                {
                    int normId = NormalizeFallbackSymptomId(tc.Id);
                    tokenSymIds.Add(normId);
                    chonIds.Add(normId);
                    if (!KhopTuKhoaChinhXac(tc.Ten, rawTok) && synNotes.Count < 3)
                    {
                        string note = $"\"{rawTok}\" → \"{tc.Ten}\"";
                        if (!synNotes.Contains(note, StringComparer.OrdinalIgnoreCase))
                            synNotes.Add(note);
                    }
                }
            }

            expandedTokens.Add((rawTok, coDauTok, terms, tokenSymIds));
        }

        string? ghiChuDongNghia = synNotes.Count > 0
            ? (tokens.Length > 1
                ? $"Đã tách {tokens.Length} từ khóa; gom đồng nghĩa {string.Join(", ", synNotes)}."
                : $"Đã gom từ đồng nghĩa {synNotes[0]}.")
            : (tokens.Length > 1 ? $"Đang lọc theo {tokens.Length} từ khóa triệu chứng nhập vào." : null);

        // 2) Tim thuoc khop chinh xac theo tung tu khoa / tu dong nghia
        var thuocKhopTuKhoa = new List<ThuocThamKhaoItem>();
        if (expandedTokens.Count > 0)
        {
            foreach (var med in _thuocCache)
            {
                bool matchMed = expandedTokens.Any(tok => tok.Terms.Any(term =>
                    KhopTuKhoaChinhXac(med.TenThuoc, term)
                    || KhopTuKhoaChinhXac(med.HoatChat, term)
                    || med.TuKhoaDiUng.Any(k => KhopTuKhoaChinhXac(k, term))));
                if (matchMed)
                    thuocKhopTuKhoa.Add(med);
            }
        }

        bool serverOk = ChoPhepKetNoiServer && (coTrieuChungBoSung || nhomChiBoSung);
        string serverNote = serverOk
            ? "Đã tải dữ liệu chuyên khoa mở rộng của hệ thống"
            : "Chế độ giao diện cục bộ (chưa kết nối máy chủ)";

        // 3) Tinh diem khop r = x / SoTrieuChungDu tren danh muc du phong offline
        var matches = new List<(KetQuaTraCuuBenh Item, int SoTuKhoaKhop)>();
        bool hasQuery = expandedTokens.Count > 0 || chonIds.Count > 0 || !string.IsNullOrWhiteSpace(maNhomLoc);
        int soBenhAnDoLocDuVua = 0;

        foreach (var benh in _benhCache)
        {
            if (serverResult != null && !_nhomBoSungChiCucBo.Contains(benh.MaNhom))
                continue;

            if (!string.IsNullOrWhiteSpace(maNhomLoc) &&
                !string.Equals(benh.MaNhom, maNhomLoc, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var thuocBenh = benh.ThuocIds
                .Select(id => _thuocCache.FirstOrDefault(m => m.Id == id))
                .Where(m => m != null)
                .Cast<ThuocThamKhaoItem>()
                .ToList();
            bool coOtc = thuocBenh.Any(m => !m.CanKeDon);
            bool coBsRanh = HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo && _bacSiCache.Any(bs =>
                bs.HopLeNhanPhieu && bs.DangRanh && string.Equals(bs.ChuyenKhoa, benh.ChuyenKhoa, StringComparison.OrdinalIgnoreCase));

            string[] thuocKhopTrenBenh = Array.Empty<string>();
            if (expandedTokens.Count > 0)
            {
                thuocKhopTrenBenh = thuocBenh
                    .Where(m => expandedTokens.Any(tok => tok.Terms.Any(term =>
                        KhopTuKhoaChinhXac(m.TenThuoc, term)
                        || KhopTuKhoaChinhXac(m.HoatChat, term)
                        || m.TuKhoaDiUng.Any(k => KhopTuKhoaChinhXac(k, term)))))
                    .Select(m => m.TenThuoc)
                    .ToArray();
            }

            var benhSymptoms = benh.TrieuChungIds
                .Select(TimTrieuChungDuPhongTheoId)
                .Where(tc => tc != null)
                .Cast<TrieuChungItem>()
                .ToArray();

            int soTuKhoaKhop = 0;
            bool matchTenTrucTiep = false;
            if (expandedTokens.Count > 0)
            {
                foreach (var (rawTok, coDauTok, terms, tokenSymIds) in expandedTokens)
                {
                    bool tokDirect = terms.Any(term =>
                    {
                        bool coDauTerm = CoDauTiengViet(term);
                        return KhopTuKhoaChinhXac(benh.TenBenh, term)
                            || KhopChuoiChinhXac(benh.MaIcd, term, coDauTerm)
                            || KhopTuKhoaChinhXac(benh.ChuyenKhoa, term)
                            || KhopTuKhoaChinhXac(benh.TenNhom, term)
                            || thuocBenh.Any(m =>
                                KhopTuKhoaChinhXac(m.TenThuoc, term)
                                || KhopTuKhoaChinhXac(m.HoatChat, term)
                                || m.TuKhoaDiUng.Any(k => KhopTuKhoaChinhXac(k, term)));
                    });
                    if (tokDirect)
                        matchTenTrucTiep = true;

                    bool tokSym = benh.TrieuChungIds.Any(tokenSymIds.Contains) ||
                        benhSymptoms.Any(tc => terms.Any(term =>
                            KhopTuKhoaChinhXac(tc.Ten, term) ||
                            tc.TuDongNghia.Any(s => KhopChuoiChinhXac(s, term, CoDauTiengViet(term)))));

                    if (tokDirect || tokSym)
                        soTuKhoaKhop++;
                }
            }

            bool matchKeyword = expandedTokens.Count == 0 || soTuKhoaKhop > 0;
            if (!matchKeyword) continue;

            if (chiThuocKhongKeDon && !coOtc)
                continue;

            if (chiBacSiDangRanh && !coBsRanh)
                continue;

            int[] benhSymptomIds = benh.TrieuChungIds.Distinct().ToArray();
            int tongTcBenh = Math.Max(1, benhSymptomIds.Length);
            int soDu = Math.Clamp(benh.SoTrieuChungDu, 1, tongTcBenh);
            int mucNguyBenhMax = benhSymptomIds.Select(id => TimTrieuChungDuPhongTheoId(id)?.MucNguyHiem ?? 0).DefaultIfEmpty(0).Max();
            int soTcNguyCo = benhSymptomIds.Count(id => (TimTrieuChungDuPhongTheoId(id)?.MucNguyHiem ?? 0) > 0);
            int soTcMuc2 = benhSymptomIds.Count(id => (TimTrieuChungDuPhongTheoId(id)?.MucNguyHiem ?? 0) >= 2);
            double tyLeNguyCo = tongTcBenh > 0 ? (soTcMuc2 * 1.5 + (soTcNguyCo - soTcMuc2)) / tongTcBenh : 0.0;

            int soKhop = 0;
            int mucNguyMaxBenh = 0;
            if (chonIds.Count > 0)
            {
                foreach (int tcId in benhSymptomIds)
                {
                    if (chonIds.Contains(tcId))
                    {
                        soKhop++;
                        int m = TimTrieuChungDuPhongTheoId(tcId)?.MucNguyHiem ?? 0;
                        if (m > mucNguyMaxBenh) mucNguyMaxBenh = m;
                    }
                }
                soKhop = Math.Min(soKhop, tongTcBenh);

                if (soKhop == 0 && !matchTenTrucTiep && soTuKhoaKhop == 0)
                    continue;
            }
            else if (!hasQuery || thuocKhopTrenBenh.Length > 0)
            {
                soKhop = soDu;
            }

            double tyLe = chonIds.Count > 0 ? soKhop / (double)soDu : 1.0;
            double doPhu = tongTcBenh > 0 ? soKhop / (double)tongTcBenh : 0.0;
            int nhomMuc = tyLe >= 1.0 ? 3 : (tyLe >= 0.5 ? 2 : 1);
            string nhan = nhomMuc == 3 ? "Đủ" : (nhomMuc == 2 ? "Vừa" : "Ít");

            var item = benh;

            if (chiDuVaVua && chonIds.Count > 0 && tyLe < 0.5)
            {
                soBenhAnDoLocDuVua++;
                continue;
            }
            if (chiCanhBao115 && mucNguyBenhMax == 0)
                continue;

            matches.Add((new KetQuaTraCuuBenh(
                item, soKhop, soDu, tongTcBenh, nhomMuc, tyLe, doPhu, nhan, mucNguyMaxBenh, thuocKhopTrenBenh,
                mucNguyBenhMax, soTcNguyCo, tyLeNguyCo, coBsRanh, coOtc), soTuKhoaKhop));
        }

        IOrderedEnumerable<(KetQuaTraCuuBenh Item, int SoTuKhoaKhop)> ordered = kieuSapXep switch
        {
            KieuSapXepTraCuu.PhoBienNhat => chiCanhBao115
                ? matches.OrderByDescending(x => x.Item.MucNguyHiemBenhMax)
                    .ThenByDescending(x => x.SoTuKhoaKhop)
                    .ThenByDescending(x => x.Item.TyLeTrieuChungNguyCo)
                    .ThenByDescending(x => x.Item.Benh.DiemPhoBien)
                    .ThenByDescending(x => x.Item.SoKhop)
                : matches.OrderByDescending(x => x.Item.Benh.DiemPhoBien)
                    .ThenByDescending(x => x.SoTuKhoaKhop)
                    .ThenByDescending(x => x.Item.NhomMuc)
                    .ThenByDescending(x => x.Item.SoKhop),
            KieuSapXepTraCuu.MoiNhat =>
                matches.OrderByDescending(x => x.Item.Benh.NgayCapNhat).ThenByDescending(x => x.SoTuKhoaKhop).ThenByDescending(x => x.Item.Benh.DiemPhoBien),
            KieuSapXepTraCuu.TenBenhAZ =>
                matches.OrderBy(x => x.Item.Benh.TenBenh, StringComparer.Create(new CultureInfo("vi-VN"), true)),
            _ => chonIds.Count > 0 || expandedTokens.Count > 0
                ? matches
                    .OrderByDescending(x => x.SoTuKhoaKhop)
                    .ThenByDescending(x => x.Item.NhomMuc)
                    .ThenByDescending(x => x.Item.MucNguyHiemMax)
                    .ThenByDescending(x => x.Item.SoKhop)
                    .ThenByDescending(x => x.Item.DoPhu)
                    .ThenByDescending(x => x.Item.MucNguyHiemBenhMax)
                    .ThenByDescending(x => x.Item.TyLeTrieuChungNguyCo)
                    .ThenByDescending(x => x.Item.Benh.DiemPhoBien)
                : (chiCanhBao115
                    ? matches
                        .OrderByDescending(x => x.Item.MucNguyHiemBenhMax)
                        .ThenByDescending(x => x.Item.TyLeTrieuChungNguyCo)
                        .ThenByDescending(x => x.Item.SoTrieuChungNguyCo)
                        .ThenByDescending(x => x.Item.Benh.DiemPhoBien)
                    : matches
                        .OrderByDescending(x => x.Item.NhomMuc)
                        .ThenByDescending(x => x.Item.MucNguyHiemBenhMax)
                        .ThenByDescending(x => x.Item.Benh.DiemPhoBien))
        };

        var ketQua = ordered.Select(x => x.Item).ToList();
        if (serverResult != null && ketQua.Count == 0)
            return serverResult;
        if (serverResult != null && ketQua.Count > 0)
        {
            serverOk = true;
            serverNote = "Đã đồng bộ dữ liệu trực tiếp từ máy chủ";
        }
        foreach (var k in ketQua)
            _fallbackResultDiseaseIds.Add(k.Benh.Id);

        // 5) Loc pheu dong khi nhap it trieu chung (<= 1 trieu chung hoac muc cao nhat chua dat Du)
        var goiYPheu = new List<TrieuChungItem>();
        if (ketQua.Count > 0 && (chonIds.Count == 1 || (chonIds.Count > 0 && ketQua.Max(k => k.TyLe) < 1.0)))
        {
            goiYPheu = ketQua
                .SelectMany(k => k.Benh.TrieuChungIds)
                .Where(id => !chonIds.Contains(id))
                .GroupBy(id => id)
                .OrderByDescending(g => g.Count())
                .Select(g => _tcCache.FirstOrDefault(t => t.Id == FallbackSymptomIdOffset + g.Key)
                          ?? TimTrieuChungDuPhongTheoId(g.Key))
                .Where(tc => tc != null)
                .Take(4)
                .Cast<TrieuChungItem>()
                .ToList();
        }

        // 6) Muc nguy hiem cao nhat cua tap trieu chung dang chon
        int mucNguyCaoNhat = chonIds
            .Select(id => TimTrieuChungDuPhongTheoId(id)?.MucNguyHiem ?? 0)
            .DefaultIfEmpty(0)
            .Max();

        return new KetQuaTraCuuTongHop(ketQua, thuocKhopTuKhoa, ghiChuDongNghia, goiYPheu, mucNguyCaoNhat, serverOk, serverNote, soBenhAnDoLocDuVua);
    }

    // Tra cứu: chỉ khi bấm vào 1 bệnh mới gọi GET_DETAIL (giữ gói tin tra cứu ban đầu nhẹ, phản hồi nhanh).
    public async Task<(BenhLyItem? Benh, List<ThuocThamKhaoItem> ThuocLienQuan, List<BacSiGoiYItem> BacSiLienQuan, bool TuServer)> LayChiTietBenhAsync(
        int diseaseId, CancellationToken ct = default)
    {
        if (ChoPhepKetNoiServer && !_fallbackResultDiseaseIds.Contains(diseaseId))
        {
            var fromServer = await ThuLayChiTietQuaTcpAsync(diseaseId, ct);
            if (fromServer != null)
                return fromServer.Value;
        }

        var benh = _benhCache.FirstOrDefault(b => b.Id == diseaseId);
        if (benh == null)
            return (null, new(), new(), false);

        var dsThuoc = benh.ThuocIds
            .Select(id => _thuocCache.FirstOrDefault(t => t.Id == id))
            .Where(t => t != null)
            .Cast<ThuocThamKhaoItem>()
            .ToList();

        bool choPhepBacSiMau = HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo;
        var dsBacSi = _bacSiCache
            .Where(bs => bs.IsPublished &&
                (choPhepBacSiMau || !bs.LaBacSiAoHeThong) &&
                (bs.LaBacSiAoHeThong
                    ? (bs.BenhPhuHopIds is { Length: > 0 }
                        ? bs.BenhPhuHopIds.Contains(benh.Id)
                        : LaChuyenKhoaPhuHop(bs.ChuyenKhoa, benh.ChuyenKhoa, benh.TenNhom))
                    : (bs.BenhPhuHopIds is { Length: > 0 } && bs.BenhPhuHopIds.Contains(benh.Id))))
            .ToList();

        BoSungBacSiBenhVien(dsBacSi, benh);

        dsBacSi = dsBacSi
            .OrderBy(bs => LaChuyenKhoaPhuHop(bs.ChuyenKhoa, benh.ChuyenKhoa, benh.TenNhom) ? 0 : 1)
            .ThenBy(bs => bs.LaBacSiAoHeThong)
            .ThenBy(bs => bs.NoiCongTac.Contains("Tâm Anh", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenByDescending(bs => bs.DangRanh)
            .ThenBy(bs => bs.BenhPhuHopIds?.Length ?? 99)
            .ThenBy(bs => bs.Id)
            .ToList();

        return (benh, dsThuoc, dsBacSi, false);
    }

    public BacSiGoiYItem? TimBacSiHeThongHopLe(string? chuyenKhoa)
    {
        if (_bacSiServerHopLe != null &&
            (string.IsNullOrWhiteSpace(chuyenKhoa) ||
             string.Equals(_bacSiServerHopLe.ChuyenKhoa, chuyenKhoa, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(_chuyenKhoaBacSiServer, chuyenKhoa, StringComparison.OrdinalIgnoreCase)))
        {
            return _bacSiServerHopLe;
        }

        if (!HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return null;

        if (string.IsNullOrWhiteSpace(chuyenKhoa))
            return _bacSiCache.Where(bs => bs.HopLeNhanPhieu).OrderByDescending(bs => bs.DangRanh).FirstOrDefault();

        return _bacSiCache
            .Where(bs => bs.HopLeNhanPhieu && string.Equals(bs.ChuyenKhoa, chuyenKhoa, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(bs => bs.DangRanh)
            .FirstOrDefault();
    }

    public static int ThuTuUuTienNguon(NguonThamKhaoUrl src)
    {
        string url = src.Url.ToLowerInvariant();
        string pl = src.PhanLoai.ToLowerInvariant();
        if (pl.Contains("bộ y tế") || pl.Contains("trong nước") || pl.Contains("hãng dược") || pl.Contains("dược thư") ||
            url.Contains("moh.gov.vn") || url.Contains("kcb.vn") || url.Contains("dhgpharma.com.vn"))
            return 0;
        if (pl.Contains("nhà thuốc") || url.Contains("nhathuocankhang") || url.Contains("nhathuoclongchau") ||
            url.Contains("trungtamthuoc") || url.Contains("pharmacity") || url.Contains("hellobacsi.com/thuoc"))
            return 1;
        if (pl.Contains("bác sĩ") || pl.Contains("bệnh viện") || url.Contains("vienydhdt.gov.vn") || url.Contains("tamanhhospital") ||
            url.Contains("bvchoray") || url.Contains("benhvien175") || url.Contains("benhviennhandan115") ||
            url.Contains("bvdaihoc.com.vn") || url.Contains("bachmai.gov.vn") || url.Contains("bvbnd.vn") ||
            url.Contains("taimuihongtphcm.vn") || url.Contains("vienhuyethoc.vn") ||
            url.Contains("umc.edu.vn") || url.Contains("bvdl.org.vn") || url.Contains("vientimtphcm") || url.Contains("medinet.org.vn"))
            return 2;
        return 3; // Quoc te (WHO, CDC, MedlinePlus, MSD Manual)
    }

    public static IReadOnlyList<NguonThamKhaoUrl> SapXepNguonUuTienVietNam(IEnumerable<NguonThamKhaoUrl> nguons) =>
        nguons
            .GroupBy(s => s.Url.Trim().TrimEnd('/'), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(ThuTuUuTienNguon)
            .ThenBy(s => s.TenHienThi, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public ThuocThamKhaoItem? LayThuocTheoId(int medicineId) =>
        _thuocServerCache.TryGetValue(medicineId, out var cached)
            ? cached
            : _thuocCache.FirstOrDefault(t => t.Id == medicineId);

    public async Task<ThuocThamKhaoItem?> LayThuocTuServerAsync(int medicineId, CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer)
            return LayThuocTheoId(medicineId);

        try
        {
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.GetMedicine,
                ProtocolHelper.SerializeData(new GetMedicineRequestPayload(medicineId)),
                ct,
                TimeSpan.FromSeconds(3));
            if (resp != null && resp.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(resp.Payload))
            {
                var dto = ProtocolHelper.DeserializeData<MedicineSummaryDto>(resp.Payload);
                if (dto != null)
                {
                    var mapped = MapThuoc(dto);
                    _thuocServerCache[mapped.Id] = mapped;
                    return mapped;
                }
            }
        }
        catch
        {
        }
        return LayThuocTheoId(medicineId);
    }

    public KetQuaDoiChieuThuoc DoiChieuThuocVoiHoSo(ThuocThamKhaoItem thuoc, HoSoSucKhoeTomTat? hoSo)
    {
        bool thieuDiUng = hoSo == null || string.IsNullOrWhiteSpace(hoSo.DiUngThuoc);
        bool thieuBenhNen = hoSo == null || string.IsNullOrWhiteSpace(hoSo.BenhNen);
        bool thieuThuocDangDung = hoSo == null || string.IsNullOrWhiteSpace(hoSo.ThuocDangDung);

        string rx = thuoc.PhanUngDiUngCoTheGap.TrimEnd('.');
        string bnWarn = thuoc.CanhBaoBenhNen.TrimEnd('.');

        if (hoSo == null || (thieuDiUng && thieuBenhNen && thieuThuocDangDung))
        {
            return new KetQuaDoiChieuThuoc(
                MucDoiChieuDiUng.ChuaCoDuLieu,
                "Chưa có dữ liệu hồ sơ để đối chiếu dị ứng & bệnh nền",
                "Hồ sơ sức khỏe hiện tại chưa khai báo tiền sử dị ứng thuốc, bệnh nền hay thuốc đang sử dụng nên hệ thống không đủ căn cứ kiểm tra xung đột.",
                "Dị ứng thuốc: Chưa có dữ liệu · Bệnh nền: Chưa có dữ liệu",
                $"Nếu có cơ địa mẫn cảm tiềm ẩn với {thuoc.HoatChat}, người dùng vẫn có thể gặp các phản ứng như: {rx}. Ngoài ra cần thận trọng bệnh nền: {bnWarn}.",
                "Không kết luận thuốc \"an toàn\". Vui lòng cập nhật mục Hồ sơ sức khỏe hoặc điền Khảo sát nhanh (phần D & E), đồng thời hỏi trực tiếp bác sĩ / dược sĩ trước khi dùng.",
                new[]
                {
                    "Dị ứng thuốc: Chưa có dữ liệu",
                    "Bệnh nền: Chưa có dữ liệu",
                    "Thuốc đang dùng: Chưa có dữ liệu"
                });
        }

        string diUng = string.IsNullOrWhiteSpace(hoSo.DiUngThuoc) ? "Chưa có dữ liệu" : hoSo.DiUngThuoc.Trim();
        string benhNen = string.IsNullOrWhiteSpace(hoSo.BenhNen) ? "Chưa có dữ liệu" : hoSo.BenhNen.Trim();
        string thuocDangDung = string.IsNullOrWhiteSpace(hoSo.ThuocDangDung) ? "Chưa có dữ liệu" : hoSo.ThuocDangDung.Trim();

        bool trungDiUng = !thieuDiUng && (
            thuoc.TuKhoaDiUng.Any(kw => BoDau(diUng).Contains(BoDau(kw), StringComparison.OrdinalIgnoreCase)) ||
            BoDau(diUng).Contains(BoDau(thuoc.TenThuoc), StringComparison.OrdinalIgnoreCase) ||
            BoDau(thuoc.HoatChat).Contains(BoDau(diUng), StringComparison.OrdinalIgnoreCase));

        bool trungBenhNen = !thieuBenhNen && thuoc.TuKhoaBenhNenCanhBao.Any(kw =>
            BoDau(benhNen).Contains(BoDau(kw), StringComparison.OrdinalIgnoreCase));

        string[] daKiemTra =
        {
            $"Hoạt chất đối chiếu: {thuoc.HoatChat}",
            $"Dị ứng thuốc trong hồ sơ: {diUng}",
            $"Bệnh nền trong hồ sơ: {benhNen}",
            $"Thuốc đang dùng: {thuocDangDung}"
        };

        if (trungDiUng)
        {
            return new KetQuaDoiChieuThuoc(
                MucDoiChieuDiUng.TrungDiUng,
                "Cảnh báo TRÙNG DỊ ỨNG ghi nhận trong hồ sơ",
                $"Hồ sơ của bạn khai báo dị ứng \"{diUng}\", trùng trực tiếp với nhóm hoạt chất của {thuoc.TenThuoc} ({thuoc.HoatChat}).{(trungBenhNen ? $" Đồng thời ghi nhận bệnh nền \"{benhNen}\" cần thận trọng cao." : string.Empty)}",
                $"Dị ứng ghi nhận: {diUng}",
                $"Nguy cơ phản ứng có thể gặp khi dùng thuốc này: {rx}. Trường hợp nặng có thể đe dọa tính mạng nếu xảy ra sốc phản vệ.",
                "TUYỆT ĐỐI KHÔNG tự ý sử dụng chế phẩm này. Thông báo ngay tiền sử dị ứng cho bác sĩ hoặc dược sĩ để được đổi nhóm thuốc thay thế phù hợp.",
                daKiemTra);
        }

        if (trungBenhNen)
        {
            return new KetQuaDoiChieuThuoc(
                MucDoiChieuDiUng.TrungDiUng,
                "Cảnh báo THẬN TRỌNG BỆNH NỀN trong hồ sơ",
                $"Hồ sơ của bạn ghi nhận bệnh nền \"{benhNen}\" thuộc nhóm cần thận trọng hoặc chống chỉ định tương đối với {thuoc.TenThuoc} ({thuoc.HoatChat}).",
                $"Bệnh nền ghi nhận: {benhNen}",
                $"Nguy cơ làm nặng thêm triệu chứng bệnh nền hoặc tương tác bất lợi: {bnWarn}. Các biểu hiện kích ứng hoặc quá mẫn khác có thể gặp: {rx}.",
                "Không tự ý mua hoặc dùng kéo dài khi chưa được bác sĩ đánh giá trực tiếp trên bệnh nền hiện có.",
                daKiemTra);
        }

        return new KetQuaDoiChieuThuoc(
            MucDoiChieuDiUng.ChuaGhiNhanTrungTrucTiep,
            "Chưa ghi nhận trùng trực tiếp hoạt chất chính — Vẫn cần theo dõi",
            $"Đối chiếu dữ liệu đã khai báo (Dị ứng: \"{diUng}\"; Bệnh nền: \"{benhNen}\") chưa thấy trùng trực tiếp với hoạt chất chính {thuoc.HoatChat}. Tuy nhiên dữ liệu tá dược và tương tác với \"{thuocDangDung}\" chưa đủ để loại trừ rủi ro.",
            $"Dị ứng: {diUng} · Bệnh nền: {benhNen}",
            $"Phản ứng bất lợi vẫn có thể xuất hiện ở cơ địa nhạy cảm hoặc dị ứng tá dược gồm: {rx}. Lưu ý bệnh nền: {bnWarn}.",
            "Hệ thống không bao giờ gắn nhãn \"an toàn\". Theo dõi phản ứng bất thường (nổi mẩn, ngứa, khó thở, đau bụng) và hỏi ý kiến dược sĩ/bác sĩ trước khi dùng chung với thuốc đang sử dụng.",
            daKiemTra);
    }

    public async Task<HoSoSucKhoeTomTat> LayHoSoDeDienSanAsync(HoSoSucKhoeTomTat macDinh, CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer)
            return macDinh;

        var res = await _userHistoryService.LayHoSoAsync(ct);
        if (!res.ThanhCong || res.DuLieu == null)
            return macDinh;

        var p = res.DuLieu;
        return new HoSoSucKhoeTomTat
        {
            HoTen = p.HoTen,
            Email = p.Email ?? macDinh.Email,
            GioiTinh = p.GioiTinh switch
            {
                "Nu" => "Nữ",
                "Nam" => "Nam",
                "Khac" => "Khác",
                _ => p.GioiTinh ?? macDinh.GioiTinh
            },
            NamSinh = p.NgaySinh?.Year ?? macDinh.NamSinh,
            ChieuCaoCm = p.ChieuCaoCm ?? macDinh.ChieuCaoCm,
            CanNangKg = p.CanNangKg ?? macDinh.CanNangKg,
            NhomMau = string.IsNullOrWhiteSpace(p.NhomMau) ? macDinh.NhomMau : p.NhomMau,
            DiUngThuoc = p.DiUng ?? macDinh.DiUngThuoc,
            BenhNen = p.BenhNen ?? macDinh.BenhNen,
            ThuocDangDung = string.IsNullOrWhiteSpace(p.ThuocDangDung) ? macDinh.ThuocDangDung : p.ThuocDangDung,
            LienHeKhanCap = string.IsNullOrWhiteSpace(p.LienHeKhanCap) ? macDinh.LienHeKhanCap : p.LienHeKhanCap,
            NguonTuServer = true
        };
    }

    // Chat tư vấn: gửi phiếu khảo sát nhanh 6 phần lên Server lưu DB (SURVEY_SUBMIT) để đính kèm khi chat.
    public async Task<string> GuiPhieuKhaoSatAsync(PhieuKhaoSatNhanh phieu, CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer || !TcpClientHelper.Shared.DangNoi)
            return "Đã lưu phiếu khảo sát trong phiên giao diện để gợi ý tra cứu (chưa kết nối máy chủ).";

        try
        {
            var payload = new SurveySubmitPayload(
                phieu.GioiTinh,
                phieu.NamSinh,
                phieu.ChieuCaoCm,
                phieu.CanNangKg,
                phieu.DangMangThaiChoConBu,
                phieu.MaNhomCoQuan,
                phieu.TenNhomCoQuan,
                phieu.TrieuChungIds,
                phieu.NhietDoC,
                phieu.ThoiGianKeoDai,
                phieu.MucDoKhoChiu,
                phieu.BenhNenChon,
                phieu.TienSuPhauThuat,
                phieu.ThuocDangDung,
                phieu.DiUngThuoc,
                phieu.DiUngKhac,
                phieu.HutThuocLa,
                phieu.RuouBia,
                phieu.GhiChuThem);

            // Chuyển SurveySubmitPayload thành JSON rồi gửi lệnh SURVEY_SUBMIT qua GuiLenhNenNeuCoAsync -> TCP/TLS.
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.SurveySubmit,
                ProtocolHelper.SerializeData(payload),
                ct,
                TimeSpan.FromSeconds(4));

            if (resp is null)
                return "Đã lưu phiếu khảo sát trong phiên giao diện để gợi ý tra cứu (luồng lưu phiếu lên máy chủ chưa kết nối).";

            if (resp.Status == ErrorCode.Success)
            {
                if (!string.IsNullOrWhiteSpace(resp.Payload))
                {
                    var okData = ProtocolHelper.DeserializeData<SurveySubmitResponsePayload>(resp.Payload);
                    if (okData != null)
                        phieu.SurveyId = okData.SurveyId;
                }
                return "Đã đồng bộ phiếu khảo sát nhanh lên máy chủ.";
            }

            return $"Máy chủ không thể xử lý yêu cầu ({resp.Message}) — phiếu vẫn được lưu trên thiết bị để lọc gợi ý.";
        }
        catch
        {
            return "Không gửi được phiếu khảo sát lên máy chủ — phiếu vẫn được lưu cục bộ trong phiên.";
        }
    }

    public async Task<QuickSurveyDto?> LayPhieuKhaoSatMoiNhatAsync(CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer || !TcpClientHelper.Shared.DangNoi)
            return null;

        try
        {
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.SurveyGetLatest, null, ct, TimeSpan.FromSeconds(3));
            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return null;

            return ProtocolHelper.DeserializeData<QuickSurveyDto>(resp.Payload);
        }
        catch
        {
            return null;
        }
    }

    // Chat tư vấn: bệnh nhân gửi tin nhắn tư vấn qua TCP/TLS (CHAT_SEND, kèm SurveyId nếu chọn).
    public async Task<(bool ThanhCong, ErrorCode Status, string ThongBao, ChatSendResponsePayload? Data)> GuiTinBacSiAsync(
        int doctorId,
        string chuyenKhoa,
        string noiDung,
        bool dinhKemKhaoSat,
        long? surveyId = null,
        CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, ErrorCode.Success, "Đã ghi nhận tin nhắn tư vấn trong chế độ xem trước giao diện.", null);

        if (!ChoPhepKetNoiServer)
            return (false, ErrorCode.InternalServerError, "Không kết nối được với máy chủ.", null);

        try
        {
            var payload = new ChatSendPayload(doctorId, chuyenKhoa, noiDung, dinhKemKhaoSat, surveyId);
            // Chuyển ChatSendPayload thành JSON rồi gửi lệnh CHAT_SEND qua TcpClientHelper.Shared.SendAsync.
            var resp = await TcpClientHelper.Shared.SendAsync(
                LookupCommands.ChatSend,
                ProtocolHelper.SerializeData(payload),
                ct,
                TimeSpan.FromSeconds(4));

            if (SupportAdminClientService.LaLoiLenhChuaHoTro(resp))
            {
                SupportAdminClientService.DanhDauChuaHoTro(LookupCommands.ChatSend);
                return (false, ErrorCode.NotFound, SupportAdminClientService.ThongBaoChoHoanThienServer("Nhắn tin tư vấn trực tuyến với bác sĩ"), null);
            }
            SupportAdminClientService.DanhDauCoHoTro(LookupCommands.ChatSend);

            ChatSendResponsePayload? data = null;
            if (resp.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(resp.Payload))
                data = ProtocolHelper.DeserializeData<ChatSendResponsePayload>(resp.Payload);

            return (resp.Status == ErrorCode.Success, resp.Status, resp.Message, data);
        }
        catch (TimeoutException)
        {
            return (false, ErrorCode.InternalServerError, "Hết thời gian chờ phản hồi từ máy chủ.", null);
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            return (false, ErrorCode.InternalServerError, "Không kết nối được với máy chủ.", null);
        }
    }

    // Khẩn cấp 115: bệnh nhân phát tín hiệu báo động Khẩn cấp 115 (EMERGENCY_ALERT) về Trạm trực Quản trị.
    public async Task<(bool ThanhCong, ErrorCode Status, string ThongBao, EmergencyPushPayload? Data)> GuiCanhBaoKhanCapAsync(
        string trieuChung, int muc, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, ErrorCode.Success, "Đã kích hoạt cảnh báo 115 trên chế độ xem trước giao diện.", null);

        if (!ChoPhepKetNoiServer)
            return (false, ErrorCode.InternalServerError, "Không kết nối được với máy chủ.", null);

        try
        {
            var payload = new EmergencyAlertPayload(trieuChung, muc);
            // Chuyển EmergencyAlertPayload thành JSON rồi gửi lệnh EMERGENCY_ALERT qua TcpClientHelper.Shared.SendAsync.
            var resp = await TcpClientHelper.Shared.SendAsync(
                LookupCommands.EmergencyAlert,
                ProtocolHelper.SerializeData(payload),
                ct,
                TimeSpan.FromSeconds(4));

            if (SupportAdminClientService.LaLoiLenhChuaHoTro(resp))
            {
                SupportAdminClientService.DanhDauChuaHoTro(LookupCommands.EmergencyAlert);
                return (false, ErrorCode.NotFound, SupportAdminClientService.ThongBaoChoHoanThienServer("Gửi tín hiệu báo động 115 tới Trạm trực Quản trị"), null);
            }
            SupportAdminClientService.DanhDauCoHoTro(LookupCommands.EmergencyAlert);

            EmergencyPushPayload? data = null;
            if (resp.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(resp.Payload))
                data = ProtocolHelper.DeserializeData<EmergencyPushPayload>(resp.Payload);

            return (resp.Status == ErrorCode.Success, resp.Status, resp.Message, data);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return (false, ErrorCode.InternalServerError, "Không kết nối được với máy chủ.", null);
        }
    }

    public async Task<List<BroadcastItemDto>?> TaiThongBaoHeThongAsync(CancellationToken ct = default)
    {
        if (!ChoPhepKetNoiServer) return null;
        try
        {
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.BroadcastList, null, ct, TimeSpan.FromSeconds(3));
            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return null;

            return ProtocolHelper.DeserializeData<List<BroadcastItemDto>>(resp.Payload);
        }
        catch
        {
            return null;
        }
    }

    private static readonly (string Goc, string DongNghia)[] _tuDongNghiaOfflineMacDinh =
    [
        ("Đau rát họng", "đau họng"),
        ("Đau họng, nuốt đau", "nuốt đau"),
        ("Ho khan, ho có đờm", "ho đờm"),
        ("Ho khan, ho có đờm", "ho có đờm"),
        ("Ho khan, ho có đờm", "ho khan"),
        ("Sổ mũi, nghẹt mũi", "sổ mũi"),
        ("Sổ mũi, nghẹt mũi", "chảy nước mũi"),
        ("Sổ mũi, nghẹt mũi", "nghẹt mũi"),
        ("Khó thở, thở khò khè", "khó thở"),
        ("Sốt cao", "sốt"),
        ("Mệt mỏi, suy nhược", "mệt mỏi"),
        ("Đau bụng", "đau dạ dày"),
        ("Đau bụng", "đau bao tử"),
        ("Buồn nôn, nôn", "buồn nôn"),
        ("Buồn nôn, nôn", "mắc ói"),
        ("Tiêu chảy", "đi ngoài"),
        ("Đau đầu, nhức mỏi cơ khớp", "đau đầu"),
        ("Đau đầu, nhức mỏi cơ khớp", "nhức đầu"),
        ("Chóng mặt", "hoa mắt"),
        ("Đau tức ngực", "tức ngực"),
        ("Phát ban, nổi mẩn", "phát ban"),
        ("Cảm cúm mùa", "cúm"),
        ("Viêm họng cấp", "viêm họng"),
        ("Paracetamol", "thuốc hạ sốt")
    ];

    private static string[] TachTuKhoaTraCuu(string? rawKeyword)
    {
        if (string.IsNullOrWhiteSpace(rawKeyword))
            return Array.Empty<string>();

        string normalized = rawKeyword
            .Replace('\t', ' ')
            .Replace("\r", ",")
            .Replace("\n", ",")
            .Replace(';', ',')
            .Replace('+', ',')
            .Replace('/', ',');

        var list = new List<string>();
        foreach (string piece in normalized.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (string sub in piece.Split([" và ", " VÀ ", " Và "], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrWhiteSpace(sub) && !list.Contains(sub, StringComparer.OrdinalIgnoreCase))
                    list.Add(sub);
            }
        }
        return list.ToArray();
    }

    private static List<string> MoRongTuDongNghiaOffline(string rawTok)
    {
        var terms = new List<string> { rawTok };
        bool coDau = CoDauTiengViet(rawTok);
        foreach (var (goc, dn) in _tuDongNghiaOfflineMacDinh)
        {
            if (KhopChuoiChinhXac(dn, rawTok, coDau) && !terms.Contains(goc, StringComparer.OrdinalIgnoreCase))
                terms.Add(goc);
            if (KhopChuoiChinhXac(goc, rawTok, coDau) && !terms.Contains(dn, StringComparer.OrdinalIgnoreCase))
                terms.Add(dn);
        }
        return terms;
    }

    // Tra cứu: gom từ khóa, triệu chứng và bộ lọc thành JSON rồi gửi lệnh SEARCH_SYMPTOMS qua TCP/TLS.
    private async Task<KetQuaTraCuuTongHop?> ThuTimKiemQuaTcpAsync(
        string rawKeyword,
        int[] trieuChungIds,
        string? maNhomLoc,
        KieuSapXepTraCuu kieuSapXep,
        bool chiDuVaVua,
        bool chiCanhBao115,
        bool chiThuocKhongKeDon,
        bool chiBacSiDangRanh,
        CancellationToken ct)
    {
        try
        {
            // Gom từ khóa, danh sách triệu chứng và các cờ bộ lọc vào SearchRequestPayload.
            var req = new SearchRequestPayload(
                string.IsNullOrWhiteSpace(rawKeyword) ? null : rawKeyword,
                trieuChungIds,
                string.IsNullOrWhiteSpace(maNhomLoc) ? null : maNhomLoc,
                kieuSapXep.ToString(),
                chiDuVaVua,
                chiCanhBao115,
                chiThuocKhongKeDon,
                chiBacSiDangRanh);

            // Chuyển SearchRequestPayload thành chuỗi JSON rồi chuyển tiếp qua GuiLenhNenNeuCoAsync -> TcpClientHelper.SendAsync.
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.SearchSymptoms,
                ProtocolHelper.SerializeData(req),
                ct,
                TimeSpan.FromSeconds(4));

            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return null;

            // Giải mã chuỗi JSON phản hồi từ Server thành SearchResponsePayload.
            var dto = ProtocolHelper.DeserializeData<SearchResponsePayload>(resp.Payload);
            if (dto is null) return null;

            var meds = dto.ThuocKhopTuKhoa.Select(MapThuoc).ToList();
            foreach (var med in meds)
                _thuocServerCache[med.Id] = med;

            if (dto.BacSiHopLeMacDinh != null)
            {
                _bacSiServerHopLe = MapBacSi(dto.BacSiHopLeMacDinh);
                _chuyenKhoaBacSiServer = _bacSiServerHopLe.ChuyenKhoa;
            }
            else if (dto.KetQua.Length > 0)
            {
                _bacSiServerHopLe = null;
                _chuyenKhoaBacSiServer = dto.KetQua[0].ChuyenKhoa;
            }

            var items = dto.KetQua.Select(d =>
            {
                var benh = new BenhLyItem(
                    d.Id, d.MaNhom, d.TenNhom, d.TenBenh, d.MaIcd,
                    d.MucDoPhoBien, d.DiemPhoBien, d.NgayCapNhat,
                    d.TongQuan, "", "", d.KhiNaoDiKham,
                    d.SoTrieuChungDu, d.TrieuChungIds, d.ThuocIds,
                    d.ChuyenKhoa, d.Nguon, d.NgayTruyCap,
                    Array.Empty<NguonThamKhaoUrl>(), TuServer: true);

                return new KetQuaTraCuuBenh(
                    benh, d.SoKhop, d.SoTrieuChungDu, d.TongTrieuChungBenh,
                    d.NhomMuc, d.TyLe, d.DoPhu, d.NhanMucDu,
                    d.MucNguyHiemMax, d.ThuocKhopTen,
                    d.MucNguyHiemBenhMax, d.SoTrieuChungNguyCo, d.TyLeTrieuChungNguyCo,
                    d.CoBacSiTuVanRanh, d.CoThuocKhongKeDon);
            }).ToList();

            var pheu = dto.GoiYPheu
                .Select(s => new TrieuChungItem(s.Id, s.MaNhom, s.Ten, s.MoTa, s.MucNguyHiem, s.HuongDanSoCuu, s.TuDongNghia))
                .ToList();

            return new KetQuaTraCuuTongHop(
                items,
                meds,
                dto.GhiChuDongNghia,
                pheu,
                dto.MucNguyHiemCaoNhat,
                true,
                "Đã đồng bộ dữ liệu trực tiếp từ máy chủ",
                dto.SoBenhAnDoLocDuVua);
        }
        catch
        {
            return null;
        }
    }

    // Tra cứu: đóng gói DiseaseId thành JSON rồi gửi lệnh GET_DETAIL qua TCP/TLS khi user bấm xem 1 bệnh.
    private async Task<(BenhLyItem? Benh, List<ThuocThamKhaoItem> ThuocLienQuan, List<BacSiGoiYItem> BacSiLienQuan, bool TuServer)?> ThuLayChiTietQuaTcpAsync(
        int diseaseId, CancellationToken ct)
    {
        try
        {
            // Chuyển GetDetailRequestPayload thành JSON rồi gửi qua GuiLenhNenNeuCoAsync -> TcpClientHelper.SendAsync.
            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                LookupCommands.GetDetail,
                ProtocolHelper.SerializeData(new GetDetailRequestPayload(diseaseId)),
                ct,
                TimeSpan.FromSeconds(4));

            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return null;

            var dto = ProtocolHelper.DeserializeData<GetDetailResponsePayload>(resp.Payload);
            if (dto is null) return null;

            var b = dto.Benh;
            var benh = new BenhLyItem(
                b.Id, b.MaNhom, b.TenNhom, b.TenBenh, b.MaIcd,
                b.MucDoPhoBien, b.DiemPhoBien, b.NgayCapNhat,
                b.TongQuan, b.NguyenNhan, b.PhongNgua, b.KhiNaoDiKham,
                b.SoTrieuChungDu, b.TrieuChungIds, b.ThuocIds,
                b.ChuyenKhoa, b.Nguon, b.NgayTruyCap,
                b.DanhSachNguon.Select(r => new NguonThamKhaoUrl(r.TenHienThi, r.Url, r.PhanLoai)).ToArray(),
                TuServer: true);

            var meds = dto.ThuocLienQuan.Select(MapThuoc).ToList();
            foreach (var med in meds)
                _thuocServerCache[med.Id] = med;

            var docs = dto.BacSiLienQuan.Select(MapBacSi).ToList();
            BoSungBacSiBenhVien(docs, benh);

            docs = docs
                .OrderBy(bs => LaChuyenKhoaPhuHop(bs.ChuyenKhoa, benh.ChuyenKhoa, benh.TenNhom) ? 0 : 1)
                .ThenBy(bs => bs.LaBacSiAoHeThong)
                .ThenBy(bs => bs.NoiCongTac.Contains("Tâm Anh", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenByDescending(bs => bs.DangRanh)
                .ThenBy(bs => bs.Id)
                .ToList();

            return (benh, meds, docs, true);
        }
        catch
        {
            return null;
        }
    }

    private static string ChuanHoaNhomKhoa(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string n = BoDau(raw)
            .Replace("–", " ")
            .Replace("-", " ")
            .Replace("&", " ")
            .Replace("/", " ")
            .Replace(",", " ")
            .Replace("·", " ");
        if (n.Contains("tieu hoa", StringComparison.Ordinal) || n.Contains("gan mat", StringComparison.Ordinal))
            return "tieuhoa";
        if (n.Contains("ho hap", StringComparison.Ordinal) || n.Contains("tai mui hong", StringComparison.Ordinal) || n.Contains("phoi", StringComparison.Ordinal))
            return "hohap";
        if (n.Contains("tim mach", StringComparison.Ordinal))
            return "timmach";
        if (n.Contains("da lieu", StringComparison.Ordinal))
            return "dalieu";
        if (n.Contains("than kinh", StringComparison.Ordinal) || n.Contains("dot quy", StringComparison.Ordinal))
            return "thankinh";
        if (n.Contains("co xuong khop", StringComparison.Ordinal) || n.Contains("chan thuong chinh hinh", StringComparison.Ordinal) || n.Contains("xuong khop", StringComparison.Ordinal))
            return "coxuongkhop";
        if (n.Contains("toan than", StringComparison.Ordinal) || n.Contains("noi tong hop", StringComparison.Ordinal) ||
            n.Contains("noi tong quat", StringComparison.Ordinal) || n.Contains("truyen nhiem", StringComparison.Ordinal) ||
            n.Contains("noi tiet", StringComparison.Ordinal) || n.Contains("huyet hoc", StringComparison.Ordinal))
            return "toanthan";
        return string.Empty;
    }

    private static bool LaChuyenKhoaPhuHop(string? docCk, string? diseaseCk, string? diseaseTenNhom)
    {
        if (string.IsNullOrWhiteSpace(docCk)) return false;
        string gDoc = ChuanHoaNhomKhoa(docCk);
        string gDis = ChuanHoaNhomKhoa(diseaseCk);
        string gNhom = ChuanHoaNhomKhoa(diseaseTenNhom);
        if (!string.IsNullOrEmpty(gDoc) &&
            ((!string.IsNullOrEmpty(gDis) && string.Equals(gDoc, gDis, StringComparison.Ordinal)) ||
             (!string.IsNullOrEmpty(gNhom) && string.Equals(gDoc, gNhom, StringComparison.Ordinal))))
        {
            return true;
        }

        string dc = docCk.Trim();
        bool matchDiseaseCk = !string.IsNullOrWhiteSpace(diseaseCk) &&
            (KhopTuKhoaChinhXac(dc, diseaseCk) || KhopTuKhoaChinhXac(diseaseCk, dc));
        bool matchNhom = !string.IsNullOrWhiteSpace(diseaseTenNhom) &&
            (KhopTuKhoaChinhXac(dc, diseaseTenNhom) || KhopTuKhoaChinhXac(diseaseTenNhom, dc));
        return matchDiseaseCk || matchNhom;
    }

    private static int TimStaticBenhId(BenhLyItem benh)
    {
        string normTen = BoDau(benh.TenBenh);
        if (!string.IsNullOrEmpty(normTen))
        {
            var byName = BenhLy.FirstOrDefault(b => string.Equals(BoDau(b.TenBenh), normTen, StringComparison.Ordinal));
            if (byName != null) return byName.Id;
        }

        string icd = (benh.MaIcd ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(icd))
        {
            var byIcd = BenhLy.FirstOrDefault(b => string.Equals((b.MaIcd ?? string.Empty).Trim(), icd, StringComparison.OrdinalIgnoreCase));
            if (byIcd != null) return byIcd.Id;
        }

        return 0;
    }

    private static bool CoTuKhoaHoa(string nguonNorm, params string[] tuKhoas)
        => tuKhoas.Any(k => nguonNorm.Contains(k, StringComparison.Ordinal));

    private static bool CoMaIcdBatDau(string icdUpper, params string[] prefixes)
        => prefixes.Any(p => icdUpper.StartsWith(p, StringComparison.Ordinal));

    private static int[]? LayDanhSachIdBacSiTuyenSau(BenhLyItem benh)
    {
        string ten = BoDau(benh.TenBenh);
        string icd = (benh.MaIcd ?? string.Empty).Trim().ToUpperInvariant();

        // Tai Mui Hong tach rieng khoi Noi Ho hap / Phoi
        if (CoTuKhoaHoa(ten, "viem hong", "viem mui", "viem xoang", "viem thanh quan", "amidan") ||
            CoMaIcdBatDau(icd, "J02", "J04", "J30", "J32"))
        {
            return new[] { 27, 28, 37, 61, 62 };
        }

        // Noi Ho hap / Phoi (khong tron Tai Mui Hong)
        if (CoTuKhoaHoa(ten, "viem phoi", "hen", "copd", "phe quan", "lao phoi", "ap xe phoi", "tran dich mang phoi", "cam cum") ||
            CoMaIcdBatDau(icd, "J11", "J18", "J20", "J44", "J45", "J85", "J90", "A15"))
        {
            return new[] { 1, 2, 35, 36 };
        }

        // Toan than tách bạch rõ Truyền nhiễm / Nội tiết / Huyết học
        if (CoTuKhoaHoa(ten, "sot xuat huyet", "sot ret", "thuong han", "thuy dau", "viem gan virus b cap", "truyen nhiem") ||
            CoMaIcdBatDau(icd, "A01", "A97", "B01", "B16", "B54"))
        {
            return new[] { 9, 34, 44, 45 };
        }

        if (CoTuKhoaHoa(ten, "dai thao duong", "tieu duong", "suy giap", "cuong giap", "basedow", "tuyen giap") ||
            CoMaIcdBatDau(icd, "E03", "E05", "E11"))
        {
            return new[] { 24, 31, 55, 56 };
        }

        if (CoTuKhoaHoa(ten, "thieu mau", "huyet hoc") ||
            CoMaIcdBatDau(icd, "D50"))
        {
            return new[] { 32, 33, 48 };
        }

        // Tieu hoa – Gan mat: Ngoại tiêu hóa / PTNS vs Nội tiêu hóa
        if (CoTuKhoaHoa(ten, "ruot thua", "soi tui mat", "benh tri") ||
            CoMaIcdBatDau(icd, "K35", "K80", "K64"))
        {
            return new[] { 6, 29, 39, 41 };
        }

        if (CoTuKhoaHoa(ten, "gerd", "trao nguoc", "da day", "tieu chay", "ibs", "ruot kich thich", "viem gan", "gan nhiem mo", "viem tuy") ||
            CoMaIcdBatDau(icd, "K21", "A09", "K58", "B18", "K76", "K85"))
        {
            return new[] { 5, 29, 30, 39, 41 };
        }

        // Tim mach: Rối loạn nhịp vs Mạch vành / Nhồi máu cơ tim vs Tim mạch nội khoa
        if (CoTuKhoaHoa(ten, "roi loan nhip") || CoMaIcdBatDau(icd, "I49"))
            return new[] { 11, 15, 50 };

        if (CoTuKhoaHoa(ten, "nhoi mau co tim", "mach vanh", "dau that nguc") || CoMaIcdBatDau(icd, "I21", "I25"))
            return new[] { 11, 12, 14, 15, 49 };

        if (CoTuKhoaHoa(ten, "suy tim", "tang huyet ap", "ha huyet ap", "viem co tim") || CoMaIcdBatDau(icd, "I10", "I40", "I50", "I95"))
            return new[] { 11, 15, 49 };

        // Da liễu, Thần kinh, Cơ xương khớp
        if (string.Equals(benh.MaNhom, "dalieu", StringComparison.OrdinalIgnoreCase) ||
            CoMaIcdBatDau(icd, "L20", "L40", "L50", "L70", "B86", "B35", "B02"))
        {
            return new[] { 7, 8, 13, 42, 43, 63 };
        }

        if (string.Equals(benh.MaNhom, "thankinh", StringComparison.OrdinalIgnoreCase))
            return new[] { 17, 18, 19, 57, 58, 59, 60 };

        if (string.Equals(benh.MaNhom, "coxuongkhop", StringComparison.OrdinalIgnoreCase))
            return new[] { 21, 22, 54 };

        return null;
    }

    private static void BoSungBacSiBenhVien(List<BacSiGoiYItem> docs, BenhLyItem benh)
    {
        bool daCoBacSiBenhVien = docs.Any(d =>
            !d.LaBacSiAoHeThong && LaChuyenKhoaPhuHop(d.ChuyenKhoa, benh.ChuyenKhoa, benh.TenNhom));
        if (daCoBacSiBenhVien)
            return;

        int staticId = TimStaticBenhId(benh);
        IEnumerable<BacSiGoiYItem> boSung;
        if (staticId > 0)
        {
            boSung = BacSi.Where(bs =>
                bs.IsPublished &&
                !bs.LaBacSiAoHeThong &&
                bs.BenhPhuHopIds is { Length: > 0 } &&
                bs.BenhPhuHopIds.Contains(staticId));
        }
        else
        {
            var matchedIds = LayDanhSachIdBacSiTuyenSau(benh);
            if (matchedIds is null || matchedIds.Length == 0)
                return;

            var allowed = new HashSet<int>(matchedIds);
            boSung = BacSi.Where(bs =>
                bs.IsPublished &&
                !bs.LaBacSiAoHeThong &&
                allowed.Contains(bs.Id));
        }

        foreach (var bs in boSung)
        {
            if (!docs.Any(x => string.Equals(x.HoTen, bs.HoTen, StringComparison.OrdinalIgnoreCase)))
                docs.Add(bs);
        }
    }

    private static ThuocThamKhaoItem MapThuoc(MedicineSummaryDto m) => new(
        m.Id, m.TenThuoc, m.HoatChat, m.DangBaoChe, m.CongDung, m.ChongChiDinh,
        m.LuuY, m.CanKeDon, m.TuKhoaDiUng, m.PhanUngDiUngCoTheGap,
        m.CanhBaoBenhNen, m.TuKhoaBenhNenCanhBao, m.Nguon, m.NgayTruyCap,
        m.DanhSachNguon.Select(r => new NguonThamKhaoUrl(r.TenHienThi, r.Url, r.PhanLoai)).ToArray());

    private static BacSiGoiYItem MapBacSi(DoctorDto d) => new(
        d.Id, d.HoTen, d.ChuyenKhoa, d.ChucVu, d.NoiCongTac, d.SoDienThoaiCongKhai,
        d.SoCchn, d.DangRanh, d.NgayDoiChieu, d.Nguon, d.LinkDatKham, d.LinkTraCuuCchn,
        d.IsPublished, d.LaBacSiAoHeThong, d.CoSoCchnCongKhai, d.BenhPhuHopIds);

    // ==================== DANH MUC THAM KHAO DONG BO NGUON Y KHOA DA XAC MINH ====================

    private static readonly NhomCoQuanItem[] NhomCoQuan =
    {
        new("hohap", "Hô hấp", "Ho, sốt, đau họng, khó thở", new[] { "Ho", "Sốt cao", "Khó thở" }),
        new("tieuhoa", "Tiêu hóa", "Đau bụng, buồn nôn, tiêu chảy", new[] { "Đau bụng", "Buồn nôn / Ói", "Tiêu chảy" }),
        new("dalieu", "Da liễu", "Phát ban, mề đay, zona, ngứa", new[] { "Phát ban đỏ", "Ngứa da", "Mề đay" }),
        new("toanthan", "Toàn thân", "Sốt xuất huyết, tiểu đường", new[] { "Mệt mỏi", "Sốt cao", "Khát nước nhiều" }),
        new("timmach", "Tim mạch", "Huyết áp, đau ngực, nhịp tim", new[] { "Đau thắt ngực", "Hồi hộp", "Tăng huyết áp" }),
        new("thankinh", "Thần kinh – Đột quỵ", "Đột quỵ, đau nửa đầu, tiền đình", new[] { "Méo miệng", "Tê yếu nửa người", "Chóng mặt" }),
        new("coxuongkhop", "Cơ xương khớp", "Thoái hóa khớp, gout, đĩa đệm", new[] { "Đau khớp", "Sưng ngón chân", "Đau thắt lưng" })
    };

    private static readonly TrieuChungItem[] TrieuChung =
    {
        // Ho hap (1..9, 25..26)
        new(1, "hohap", "Ho khan, ho có đờm", "Ho kéo dài kèm đờm trắng hoặc vàng xanh.", 0, "", new[] { "ho", "ho khan", "ho đờm", "ho co dom" }),
        new(2, "hohap", "Sốt cao", "Nhiệt độ cơ thể trên 38.5°C, có thể kèm ớn lạnh.", 0, "", new[] { "sốt", "sot", "sốt nhẹ", "sot cao" }),
        new(3, "hohap", "Đau rát họng", "Đau rát cổ họng rõ rệt khi nuốt nước bọt hoặc ăn.", 0, "", new[] { "đau họng", "dau hong", "rát họng" }),
        new(4, "hohap", "Sổ mũi, nghẹt mũi", "Chảy nước mũi trong hoặc đặc, nghẹt mũi.", 0, "", new[] { "sổ mũi", "nghẹt mũi", "ngạt mũi" }),
        new(5, "hohap", "Khó thở, thở khò khè", "Hụt hơi, thở gấp hoặc phát ra tiếng rít khi thở.", 1,
            "1. Ngồi thẳng người hoặc hơi nghiêng ra trước, nới lỏng cổ áo và hít thở chậm đều (tránh nơi khói bụi).\n" +
            "• Nếu ở một mình: Mở thông thoáng cửa phòng/cửa chính, giữ điện thoại bật sẵn 115 loa ngoài và đến ngay cơ sở y tế (tránh tự lái xe nếu đang chóng mặt).\n" +
            "• Nếu có người bên cạnh: Nhờ người thân hỗ trợ mở cửa thoáng khí, chuẩn bị sẵn thuốc xịt cắt cơn (nếu có tiền sử hen) và đưa đi cấp cứu / gọi 115 ngay nếu tím tái, khó nói thành câu.", new[] { "khó thở", "thở khò khè", "hụt hơi" }),
        new(6, "hohap", "Đau tức ngực", "Cảm giác nặng hoặc đau nhói vùng ngực khi hít sâu.", 1,
            "1. Ngừng mọi vận động ngay lập tức, ngồi hoặc nằm nửa ngồi nghỉ ngơi yên tĩnh.\n" +
            "• Nếu ở một mình: Không tự lái xe; mở sẵn chốt cửa chính và gọi ngay 115 / người thân nếu đau tăng dần hoặc lan lên vai, cổ, hàm.\n" +
            "• Nếu có người bên cạnh: Nhờ người bên cạnh nới lỏng quần áo chật, theo dõi nhịp thở, gọi ngay 115 và xuất trình Thẻ QR y tế khi đội cấp cứu tới.", new[] { "đau ngực", "tức ngực" }),
        new(7, "hohap", "Hắt hơi liên tục", "Cơn hắt hơi đột ngột khi tiếp xúc bụi hoặc phấn hoa.", 0, "", new[] { "hắt hơi", "nhảy mũi" }),
        new(8, "hohap", "Khàn tiếng, mất tiếng", "Thay đổi âm sắc giọng hoặc khàn giọng.", 0, "", new[] { "khàn tiếng", "mất giọng" }),
        new(9, "hohap", "Khạc đờm vàng xanh", "Đờm đặc đổi màu do bội nhiễm đường thở.", 0, "", new[] { "đờm xanh", "khạc đờm" }),

        // Tieu hoa (10..15, 27)
        new(10, "tieuhoa", "Đau bụng", "Đau âm ỉ hoặc quặn vùng thượng vị hay quanh rốn.", 0, "", new[] { "đau bụng", "dau bung", "đau thượng vị" }),
        new(11, "tieuhoa", "Buồn nôn / Ói", "Cảm giác nôn nao hoặc nôn ói thức ăn, dịch vị.", 0, "", new[] { "ói", "nôn", "mửa", "buồn nôn", "oi", "non", "mua" }),
        new(12, "tieuhoa", "Tiêu chảy", "Đi ngoài phân lỏng nhiều lần trong ngày.", 0, "", new[] { "tiêu chảy", "tieu chay", "đi ngoài lỏng" }),
        new(13, "tieuhoa", "Ợ chua, nóng rát", "Cảm giác nóng rát sau xương ức, ợ hơi, ợ chua.", 0, "", new[] { "ợ chua", "trào ngược", "nóng rát thượng vị" }),
        new(14, "tieuhoa", "Đầy hơi, khó tiêu", "Căng tức bụng sau ăn, ăn nhanh no.", 0, "", new[] { "đầy hơi", "chướng bụng", "khó tiêu" }),
        new(15, "tieuhoa", "Nôn ra máu", "Dấu hiệu xuất huyết tiêu hóa trên (màu đỏ tươi hoặc nâu sẫm).", 2,
            "1. Tuyệt đối KHÔNG ăn uống thêm bất cứ thứ gì (kể cả nước lọc hay thuốc) và nằm nghỉ yên tĩnh, kê đầu cao nhẹ hoặc nằm nghiêng an toàn.\n" +
            "• Nếu ở một mình: Bấm gọi ngay 115 bật loa ngoài, cố gắng mở sẵn chốt cửa nhà (nếu còn sức) và nằm nghiêng tránh sặc, mở sẵn Thẻ QR bên dưới.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân gọi ngay 115, đỡ người bệnh nằm nghiêng đầu sang một bên, giữ ấm cơ thể, giữ lại mẫu chất nôn nếu cần cho bác sĩ và đưa ngay đi cấp cứu.", new[] { "nôn ra máu", "ói máu" }),

        // Da lieu (16..19, 28)
        new(16, "dalieu", "Phát ban đỏ", "Nổi nốt hoặc mảng đỏ lan trên vùng da.", 0, "", new[] { "phát ban", "nổi ban", "mẩn đỏ" }),
        new(17, "dalieu", "Ngứa da kéo dài", "Cảm giác ngứa ngáy khó chịu dễ gây trầy xước khi gãi.", 0, "", new[] { "ngứa", "ngứa da" }),
        new(18, "dalieu", "Nổi mề đay sần phù", "Các mảng sẩn gồ trên mặt da thay đổi kích thước nhanh.", 0, "", new[] { "mề đay", "nổi mẩn" }),
        new(19, "dalieu", "Khô tróc vảy da", "Vùng da khô căng, bong tróc vảy mịn.", 0, "", new[] { "bong tróc da", "khô da" }),

        // Toan than (20, 24, 29, 30)
        new(20, "toanthan", "Mệt mỏi, uể oải", "Giảm sức lực, mệt mỏi toàn thân.", 0, "", new[] { "mệt mỏi", "suy nhược" }),
        new(21, "thankinh", "Đau đầu, nhức hốc mắt", "Đau đầu âm ỉ hoặc nhức hai bên hốc mắt, thái dương.", 0, "", new[] { "đau đầu", "nhức đầu", "thần kinh" }),
        new(22, "thankinh", "Chóng mặt, quay cuồng", "Cảm giác mất thăng bằng hoặc đồ vật xoay tròn.", 0, "", new[] { "chóng mặt", "tiền đình", "hoa mắt" }),
        new(23, "timmach", "Hồi hộp, tim đập nhanh", "Cảm nhận tim đập dồn hoặc huyết áp dao động.", 1,
            "1. Ngừng hoạt động, ngồi hoặc nằm nghỉ yên tĩnh và hít thở sâu chậm đều.\n" +
            "• Nếu ở một mình: Uống ngụm nước lọc nhỏ, đo huyết áp (nếu có máy), chuẩn bị sẵn Thẻ QR và gọi ngay 115 nếu kèm chóng mặt muốn ngất hoặc đau ngực.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân kiểm tra mạch/huyết áp, nới lỏng cổ áo, báo 115 nếu tình trạng không giảm sau 10 phút hoặc có dấu hiệu lơ mơ.", new[] { "tim mạch", "đánh trống ngực", "hồi hộp" }),
        new(24, "toanthan", "Đau nhức cơ khớp", "Đau mỏi các bó cơ, khớp tay chân khi sốt.", 0, "", new[] { "đau cơ", "đau nhức mỏi" }),

        // Mo rong trieu chung theo 7 chuyen khoa (25..40)
        new(25, "hohap", "Khó thở khi gắng sức", "Hụt hơi tăng rõ khi đi bộ nhanh, leo cầu thang hoặc lao động nhẹ.", 1,
            "1. Ngưng gắng sức ngay, ngồi nghỉ hơi cúi người ra trước đặt tay lên đùi để dễ thở.\n" +
            "• Nếu ở một mình: Mở cửa thông gió, tuyệt đối không cố leo cầu thang hay tự lái xe; gọi 115 hoặc người thân nếu hụt hơi kéo dài.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân nới lỏng trang phục chật, hỗ trợ đưa tới cơ sở y tế khám chuyên khoa Hô hấp/Tim mạch sớm.", new[] { "khó thở gắng sức", "hụt hơi khi đi" }),
        new(26, "hohap", "Nhức vùng trán, chảy dịch mũi đặc", "Cảm giác căng tức vùng xoang mặt, gò má kèm dịch mũi đặc.", 0, "", new[] { "viêm xoang", "nhức xoang", "mũi đặc" }),
        new(27, "tieuhoa", "Táo bón hoặc đi ngoài thất thường", "Số lần đại tiện thay đổi thất thường, lúc táo bón lúc phân lỏng.", 0, "", new[] { "táo bón", "rối loạn đại tiện", "ibs" }),
        new(28, "dalieu", "Mụn nước đau rát một bên thân mình", "Chùm mụn nước mọc dọc dải dây thần kinh một bên da kèm rát bỏng.", 0, "", new[] { "zona", "giời leo", "mụn nước rát" }),
        new(29, "toanthan", "Khát nước nhiều, tiểu nhiều bất thường", "Cảm giác khát liên tục, đi tiểu nhiều lần kể cả ban đêm.", 0, "", new[] { "tiểu đường", "khát nước", "tiểu nhiều" }),
        new(30, "toanthan", "Da xanh xao, hoa mắt khi đứng dậy", "Niêm mạc nhợt nhạt kèm choáng nhẹ khi thay đổi tư thế.", 0, "", new[] { "thiếu máu", "da nhợt", "choáng váng" }),
        new(31, "timmach", "Đau thắt ngực lan vai trái hoặc hàm", "Cơn đau bóp nghẹt sau xương ức có xu hướng lan lên vai trái, cánh tay hoặc hàm.", 2,
            "1. Ngừng mọi hoạt động ngay, ngồi tựa lưng 45 độ yên tĩnh, nới lỏng cổ áo/thắt lưng.\n" +
            "• Nếu ở một mình: Gọi ngay 115 bật loa ngoài, mở khóa cửa chính nếu còn sức và TUYỆT ĐỐI không tự lái xe đến bệnh viện.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân gọi ngay 115 hoặc đưa khẩn cấp tới khoa cấp cứu gần nhất, chuẩn bị sẵn Thẻ QR thông tin thuốc đang dùng.", new[] { "đau thắt ngực", "mạch vành", "nhồi máu" }),
        new(32, "timmach", "Phù nhẹ cổ chân, khó thở khi nằm", "Phù hai mắt cá chân về chiều hoặc khó thở tăng khi nằm đầu bằng.", 1,
            "1. Kê cao đầu bằng 2 gối hoặc ngồi thẳng nghỉ ngơi (tránh nằm đầu thấp).\n" +
            "• Nếu ở một mình: Chuẩn bị sẵn hồ sơ thuốc đang dùng trên Thẻ QR, hạn chế đi lại và gọi người thân/y tế nếu khó thở tăng đột ngột về đêm.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân kê cao chân nhẹ, theo dõi nhịp thở và đưa đi khám chuyên khoa Tim mạch sớm tại bệnh viện.", new[] { "phù chân", "khó thở khi nằm" }),
        new(33, "timmach", "Huyết áp tăng cao kèm đau đầu vùng chẩm", "Chỉ số huyết áp tăng vọt kèm nặng gáy hoặc ù tai.", 1,
            "1. Ngồi nghỉ yên tĩnh nơi thoáng mát, nhắm mắt thư giãn và không tự ý uống gấp đôi liều thuốc hạ áp.\n" +
            "• Nếu ở một mình: Đo lại huyết áp sau 5–10 phút; nếu vẫn rất cao hoặc kèm mờ mắt/đau ngực thì gọi ngay 115 và mở sẵn cửa chính.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân theo dõi huyết áp, giữ không gian yên tĩnh, nới lỏng quần áo và đưa đi khám cấp cứu kịp thời.", new[] { "tăng huyết áp", "cao huyết áp" }),
        new(34, "thankinh", "Méo miệng, nói ngọng đột ngột", "Lệch nhân trung, xệ một bên mặt hoặc nói khó, không rõ chữ đột ngột.", 2,
            "1. Ghi nhận chính xác giờ khởi phát; TUYỆT ĐỐI không tự ý cho uống nước, ăn uống hay chích lể đầu ngón tay.\n" +
            "• Nếu ở một mình: Gọi ngay 115 (dù khó nói vẫn giữ kết nối), mở chốt cửa nếu còn cử động được và nằm nghiêng đầu nâng cao nhẹ 30 độ để tránh sặc.\n" +
            "• Nếu có người bên cạnh: Gọi ngay 115, đặt người bệnh nằm nghiêng an toàn, nới lỏng cổ áo và chuyển khẩn cấp tới bệnh viện có đơn vị Đột quỵ gần nhất.", new[] { "đột quỵ", "méo miệng", "nói ngọng" }),
        new(35, "thankinh", "Yếu hoặc tê liệt đột ngột nửa người", "Mất sức cơ hoặc tê bì đột ngột một bên tay, chân hay nửa mặt.", 2,
            "1. Ghi nhớ mốc giờ khởi phát (giờ vàng cấp cứu đột quỵ) và giữ người bệnh nằm yên, không đi lại tránh té ngã.\n" +
            "• Nếu ở một mình: Dùng tay còn cử động được bấm gọi 115 bật loa ngoài, giữ tư thế nằm nghiêng an toàn tại chỗ, không cố đứng dậy.\n" +
            "• Nếu có người bên cạnh: Gọi ngay 115, giữ người bệnh nằm nghiêng nâng đầu nhẹ 30 độ, không tự ý cho uống thuốc và chuyển ngay tới bệnh viện gần nhất.", new[] { "yếu nửa người", "liệt nửa người", "tai biến" }),
        new(36, "thankinh", "Đau giật nhói nửa đầu, sợ ánh sáng", "Cơn đau đầu theo nhịp mạch một bên, nhạy cảm với ánh sáng và tiếng ồn.", 0, "", new[] { "đau nửa đầu", "migraine" }),
        new(37, "coxuongkhop", "Đau cứng khớp buổi sáng, lạo xạo khớp", "Khớp gối/khớp bàn tay cứng vào sáng sớm và đau tăng khi vận động.", 0, "", new[] { "thoái hóa khớp", "đau khớp gối", "cứng khớp" }),
        new(38, "coxuongkhop", "Sưng nóng đỏ đau khớp ngón chân cái", "Khớp ngón chân cái sưng phồng, nóng đỏ và đau nhức dữ dội về đêm.", 0, "", new[] { "gout", "gút", "sưng ngón chân" }),
        new(39, "coxuongkhop", "Đau thắt lưng lan xuống mông và chân", "Đau vùng thắt lưng lan theo mặt sau đùi, bắp chân hoặc bàn chân.", 0, "", new[] { "thoát vị đĩa đệm", "đau thần kinh tọa", "đau lưng" }),
        new(40, "coxuongkhop", "Tê yếu chân kèm đau cột sống", "Cảm giác tê bì, châm chích hoặc yếu sức hai chân khi đi lại.", 1,
            "1. Nằm nghỉ yên trên mặt phẳng vừa phải, không xoay vặn mạnh cột sống hay tự ý đắp/nắn bóp mạnh.\n" +
            "• Nếu ở một mình: Không cố gắng khuân vác hay đi cầu thang; giữ điện thoại bên cạnh và gọi người thân/115 nếu xuất hiện tê liệt hoặc bí tiểu đột ngột.\n" +
            "• Nếu có người bên cạnh: Nhờ người thân dìu nằm nghỉ thẳng lưng, hỗ trợ đưa tới bệnh viện khám chuyên khoa Cơ xương khớp / Thần kinh sớm.", new[] { "tê yếu chân", "chèn ép rễ" })
    };

    private static readonly ThuocThamKhaoItem[] Thuoc =
    {
        new(1, "Paracetamol 500mg", "Paracetamol (Acetaminophen)", "Viên nén",
            "Giảm đau mức độ nhẹ đến vừa (đau đầu, đau cơ, đau họng) và hỗ trợ hạ sốt.",
            "Chống chỉ định hoặc thận trọng cao ở người suy gan nặng, thiếu G6PD, uống rượu nhiều hoặc quá mẫn với Paracetamol.",
            "Tránh dùng đồng thời nhiều chế phẩm khác nhau có cùng hoạt chất Acetaminophen (như thuốc cảm cúm phối hợp) vì dễ quá liều gây tổn thương gan.",
            false,
            new[] { "paracetamol", "acetaminophen" },
            "Phát ban đỏ da, nổi mề đay, ngứa, nặng hơn có thể phù mạch hoặc phản ứng quá mẫn hiếm gặp; dùng quá liều gây độc tính nặng lên tế bào gan.",
            "Người có bệnh lý gan mạn tính, suy dinh dưỡng hoặc sử dụng rượu bia thường xuyên dễ tăng nguy cơ tổn thương gan.",
            new[] { "gan", "suy gan", "viêm gan" },
            "FPT Long Châu · An Khang · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Nhà thuốc FPT Long Châu – Paracetamol Stada 500mg", "https://nhathuoclongchau.com.vn/thuoc/paracetamol-stada-500mg-10x10-32980.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Hoạt chất Paracetamol", "https://www.nhathuocankhang.com/hoat-chat/paracetamol", "Nhà thuốc"),
                new("Dược thư Quốc gia – Paracetamol (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/paracetamol", "Dược thư VN"),
                new("NIH MedlinePlus – Acetaminophen (tên quốc tế của Paracetamol)", "https://medlineplus.gov/druginfo/meds/a681004.html", "Quốc tế")
            }),

        new(2, "Decolgen Forte", "Paracetamol, Phenylephrine HCl, Chlorpheniramine maleate", "Viên nén dài",
            "Hỗ trợ giảm các biểu hiện cảm lạnh, nghẹt mũi, sổ mũi, sốt và đau đầu.",
            "Không dùng cho người quá mẫn thành phần, tăng huyết áp nặng, bệnh mạch vành, cường giáp hoặc suy gan nặng.",
            "Có thành phần kháng histamin thế hệ 1 gây buồn ngủ nhẹ; không lái xe hoặc vận hành máy móc sau khi uống.",
            false,
            new[] { "paracetamol", "phenylephrine", "chlorpheniramine", "decolgen" },
            "Buồn ngủ, khô miệng, hồi hộp đánh trống ngực, tăng nhịp tim, phát ban dị ứng hoặc phản vệ do quá mẫn thành phần phối hợp.",
            "Người tăng huyết áp, bệnh tim mạch hoặc phì đại tuyến tiền liệt có thể tăng huyết áp kịch phát, nhịp tim nhanh hoặc bí tiểu do Phenylephrine.",
            new[] { "huyết áp", "tim mạch", "gan" },
            "An Khang · FPT Long Châu · DHG Pharma · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Hapacol Cảm cúm (cùng nhóm hoạt chất)", "https://dhgpharma.com.vn/vi/san-pham/giam-dau-ha-sot/hapacol-cam-cum-0", "Hãng dược VN"),
                new("Nhà thuốc An Khang – Decolgen Forte UIP", "https://www.nhathuocankhang.com/thuoc-tri-cam-cum/decolgen-forte", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Decolgen Forte United", "https://nhathuoclongchau.com.vn/thuoc/decolgen-forte-united-30-x4.html", "Nhà thuốc"),
                new("NIH MedlinePlus – Thành phần Paracetamol (Acetaminophen) trong Decolgen Forte", "https://medlineplus.gov/druginfo/meds/a681004.html", "Quốc tế"),
                new("NIH MedlinePlus – Thành phần Chlorpheniramine trong Decolgen Forte", "https://medlineplus.gov/druginfo/meds/a682543.html", "Quốc tế")
            }),

        new(3, "Acetylcystein 200mg", "Acetylcysteine", "Thuốc bột pha uống / viên nang",
            "Làm loãng chất nhầy đường hô hấp trong các tình trạng viêm phế quản có đờm đặc quánh.",
            "Thận trọng ở người có tiền sử loét dạ dày – tá tràng hoặc người hen suyễn dễ kích phát co thắt phế quản.",
            "Không dùng cho trẻ em dưới 2 tuổi khi chưa có chỉ định của bác sĩ; uống đủ nước ấm để tăng hiệu quả tiêu nhầy.",
            false,
            new[] { "acetylcystein", "acetylcysteine" },
            "Co thắt phế quản cấp, khó thở, khò khè, buồn nôn, đau thượng vị hoặc nổi mề đay phát ban.",
            "Người có bệnh lý dạ dày – tá tràng hoặc hen suyễn có thể bị kích ứng niêm mạc dạ dày, ợ nóng hoặc khởi phát cơn co thắt phế quản.",
            new[] { "dạ dày", "tá tràng", "loét", "hen suyễn", "phổi" },
            "FPT Long Châu · An Khang · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Acetylcystein (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/acetylcystein", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Acetylcystein 200mg", "https://nhathuoclongchau.com.vn/thuoc/acetylcystein-200mg-khapharco-10x10-30627.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Acetylcystein: Công dụng & lưu ý", "https://www.nhathuocankhang.com/ban-tin-suc-khoe/acetylcystein-cong-dung-lieu-dung-va-luu-y-1588094", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Acetylcysteine", "https://medlineplus.gov/druginfo/meds/a615021.html", "Quốc tế")
            }),

        new(4, "Ventolin Inhaler 100mcg", "Salbutamol sulfate", "Bình xịt hít định liều",
            "Hỗ trợ giãn cơ trơn phế quản cắt cơn co thắt đường thở ở người hen suyễn hoặc COPD.",
            "Chống chỉ định nếu quá mẫn với Salbutamol hoặc đang có rối loạn nhịp tim nhanh nặng chưa kiểm soát.",
            "Thuốc kê đơn: luôn sử dụng đúng kỹ thuật hít và theo đơn trực tiếp của bác sĩ chuyên khoa Hô hấp.",
            true,
            new[] { "salbutamol", "albuterol", "ventolin" },
            "Run đầu chi, tim đập nhanh, hồi hộp đánh trống ngực, co thắt phế quản nghịch thường hiếm gặp hoặc phản ứng quá mẫn đường thở.",
            "Người có bệnh nền tim mạch, tăng huyết áp, rối loạn nhịp tim cần được bác sĩ theo dõi chặt chẽ khi dùng thuốc chủ vận beta-2.",
            new[] { "tim mạch", "huyết áp", "nhịp tim" },
            "FPT Long Châu · An Khang · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Salbutamol (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/salbutamol", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Ventolin Inhaler 100mcg/liều", "https://nhathuoclongchau.com.vn/thuoc/hon-dich-xit-ventolin-gsk-ho-tro-gian-co-tron-phe-quan-100mcglieu-1814.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Hoạt chất Salbutamol", "https://www.nhathuocankhang.com/hoat-chat/salbutamol", "Nhà thuốc"),
                new("NIH MedlinePlus – Albuterol (tên quốc tế của Salbutamol)", "https://medlineplus.gov/druginfo/meds/a682145.html", "Quốc tế")
            }),

        new(5, "Augmentin 1g", "Amoxicillin / Clavulanic acid", "Viên nén bao phim",
            "Kháng sinh phổ rộng nhóm Beta-lactam phối hợp điều trị nhiễm khuẩn đường hô hấp do vi khuẩn nhạy cảm.",
            "CHỐNG CHỈ ĐỊNH tuyệt đối ở người dị ứng kháng sinh nhóm Penicillin hoặc từng dị ứng chéo với Cephalosporin.",
            "Thuốc kê đơn bắt buộc: không tự ý mua dùng khi chưa được bác sĩ chẩn đoán xác định nhiễm khuẩn.",
            true,
            new[] { "penicillin", "amoxicillin", "augmentin", "cephalosporin", "beta-lactam", "clavulanic" },
            "Nổi mề đay toàn thân, phát ban nặng, phù thanh quản/phù Quincke, khó thở cấp hoặc sốc phản vệ đe dọa tính mạng ở người mẫn cảm nhóm Penicillin; có thể gây rối loạn tiêu hóa, vàng da ứ mật ở người suy gan.",
            "Người từng dị ứng Penicillin, có tiền sử vàng da/rối loạn chức năng gan liên quan Amoxicillin-Clavulanate tuyệt đối không sử dụng.",
            new[] { "gan", "thận" },
            "FPT Long Châu · An Khang · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Amoxicillin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/amoxicillin", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Augmentin 1g", "https://nhathuoclongchau.com.vn/thuoc/augmentin-1g-4635.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Hoạt chất Amoxicillin", "https://www.nhathuocankhang.com/hoat-chat/amoxicillin", "Nhà thuốc"),
                new("NIH MedlinePlus – Amoxicillin and Clavulanic Acid", "https://medlineplus.gov/druginfo/meds/a685024.html", "Quốc tế")
            }),

        new(6, "Clarinase", "Loratadine, Pseudoephedrine sulfate", "Viên nén phóng thích chậm",
            "Giảm nghẹt mũi, hắt hơi, chảy nước mũi trong viêm mũi dị ứng theo mùa hoặc quanh năm.",
            "Không dùng cho trẻ dưới 12 tuổi, người tăng huyết áp nặng, bệnh mạch vành hoặc đang dùng thuốc IMAO.",
            "Thuốc kê đơn / cần tư vấn bác sĩ hoặc dược sĩ nếu bạn có bệnh nền tim mạch hay huyết áp.",
            true,
            new[] { "loratadine", "pseudoephedrine", "clarinase" },
            "Khô miệng, mất ngủ, tăng nhịp tim, đánh trống ngực, tăng huyết áp thoáng qua hoặc phát ban dị ứng hiếm gặp.",
            "Thành phần Pseudoephedrine gây co mạch, dễ làm tăng huyết áp hoặc nhịp tim ở người bệnh tim mạch, tăng huyết áp.",
            new[] { "huyết áp", "tim mạch" },
            "DHG Pharma · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Clanoz (chứa hoạt chất Loratadine)", "https://dhgpharma.com.vn/vi/san-pham/ho-hap/clanoz", "Hãng dược VN"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Loratadine", "https://nhathuoclongchau.com.vn/thanh-phan/loratadine", "Nhà thuốc"),
                new("NIH MedlinePlus – Thành phần Loratadine trong Clarinase", "https://medlineplus.gov/druginfo/meds/a697038.html", "Quốc tế"),
                new("NIH MedlinePlus – Thành phần Pseudoephedrine trong Clarinase", "https://medlineplus.gov/druginfo/meds/a682619.html", "Quốc tế")
            }),

        new(7, "Bisolvon 8mg", "Bromhexine hydrochloride", "Viên nén",
            "Hỗ trợ tiêu nhầy, giảm độ quánh đờm giúp làm thông thoáng đường thở và dễ khạc đờm.",
            "Chống chỉ định với người quá mẫn Bromhexine; thận trọng cao ở người loét dạ dày tiến triển.",
            "Tham vấn bác sĩ ngay nếu ho có đờm kéo dài hơn 7 ngày, sốt tái phát hoặc đờm lẫn máu.",
            false,
            new[] { "bromhexin", "bromhexine", "bisolvon" },
            "Buồn nôn, đau cồn cào thượng vị, phát ban dị ứng hoặc rất hiếm gặp phản ứng da nặng.",
            "Người có tiền sử loét dạ dày – tá tràng cần thận trọng vì thuốc tiêu nhầy có thể ảnh hưởng lớp chất nhầy bảo vệ niêm mạc dạ dày.",
            new[] { "dạ dày", "tá tràng", "loét" },
            "FPT Long Châu · Dược thư QG", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Bromhexin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/bromhexin", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Bisolvon 8mg", "https://nhathuoclongchau.com.vn/thuoc/bisolvon-8mg-4477.html", "Nhà thuốc")
            }),

        new(8, "Oresol (Bù điện giải)", "Glucose khan, Natri clorid, Kali clorid, Natri citrat", "Gói bột pha uống",
            "Bù nước và chất điện giải theo tỷ lệ chuẩn khi sốt cao, tiêu chảy cấp hoặc nôn ói mất nước.",
            "Không dùng đường uống khi đang vô niệu, tắc ruột, liệt ruột hoặc nôn liên tục không giữ được dịch.",
            "Bắt buộc pha đúng lượng nước đun sôi để nguội ghi trên bao bì; không chia nhỏ gói bột khi pha để tránh rối loạn điện giải.",
            false,
            new[] { "oresol", "điện giải" },
            "Hiếm gặp quá mẫn; pha đặc quá mức hoặc uống sai chỉ dẫn có thể gây tăng natri máu, phù hoặc rối loạn điện giải.",
            "Người suy thận nặng, suy tim sung huyết hoặc tăng huyết áp cần hỏi bác sĩ về tổng lượng dịch và muối nạp hằng ngày.",
            new[] { "thận", "suy tim" },
            "FPT Long Châu · An Khang · WHO", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Nhà thuốc FPT Long Châu – Oresol 245 Domesco", "https://nhathuoclongchau.com.vn/thuoc/oresol-245-domesco-20-goi-33612.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Hướng dẫn pha Oresol đúng cách", "https://www.nhathuocankhang.com/ban-tin-suc-khoe/huong-dan-cach-pha-thuoc-oresol-cho-tre-em-dung-cach-1518546", "Nhà thuốc"),
                new("WHO – Tài liệu bù dịch Oresol (Diarrhoeal disease)", "https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease", "Quốc tế")
            }),

        new(9, "Omeprazol DHG 20mg", "Omeprazole", "Viên nang kháng dịch vị",
            "Ức chế bơm proton giúp giảm tiết acid dạ dày trong viêm dạ dày cấp và trào ngược dạ dày – thực quản.",
            "Chống chỉ định nếu quá mẫn với Omeprazole hoặc các thuốc ức chế bơm proton (PPI) khác.",
            "Không tự ý dùng kéo dài để tránh che lấp triệu chứng cảnh báo nặng như nôn ra máu hoặc sụt cân bất thường.",
            true,
            new[] { "omeprazol", "omeprazole", "ppi" },
            "Đau đầu, buồn nôn, tiêu chảy, táo bón, nổi ban dị ứng hoặc rất hiếm gặp viêm thận kẽ cấp do quá mẫn PPI.",
            "Người có bệnh lý gan nặng cần được bác sĩ điều chỉnh theo dõi vì Omeprazole chuyển hóa chủ yếu qua gan.",
            new[] { "gan", "suy gan" },
            "DHG Pharma · FPT Long Châu · An Khang · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Omeprazol DHG (Trang chính hãng)", "https://dhgpharma.com.vn/vi/san-pham/tieu-hoa-gan-mat/omeprazol-dhg", "Hãng dược VN"),
                new("Nhà thuốc FPT Long Châu – Omeprazol DHG 20mg (3x10)", "https://nhathuoclongchau.com.vn/thuoc/omeprazol-20mg-dhg-3x10-19324.html", "Nhà thuốc"),
                new("Nhà thuốc An Khang – Hoạt chất Omeprazole", "https://www.nhathuocankhang.com/hoat-chat/omeprazole", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Omeprazole", "https://medlineplus.gov/druginfo/meds/a693050.html", "Quốc tế")
            }),

        new(10, "Loratadin 10mg", "Loratadine", "Viên nén",
            "Kháng histamin H1 thế hệ 2 hỗ trợ giảm ngứa, nổi mề đay cấp, phát ban dị ứng và viêm mũi dị ứng.",
            "Không dùng cho người mẫn cảm với Loratadine; thận trọng và cần điều chỉnh liều ở người suy gan hoặc suy thận nặng.",
            "Ít gây buồn ngủ hơn thế hệ cũ nhưng vẫn nên theo dõi đáp ứng cơ thể khi lái xe.",
            false,
            new[] { "loratadin", "loratadine" },
            "Đau đầu, khô miệng, mệt mỏi nhẹ, rất hiếm gặp phát ban quá mẫn hoặc rối loạn nhịp tim khi dùng quá liều.",
            "Người suy gan nặng giảm khả năng thải trừ Loratadine nên cần tham vấn bác sĩ về giãn cách liều.",
            new[] { "gan", "suy gan" },
            "DHG Pharma · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Clanoz (Loratadin 10mg)", "https://dhgpharma.com.vn/vi/san-pham/ho-hap/clanoz", "Hãng dược VN"),
                new("Nhà thuốc FPT Long Châu – Loratadin 10mg An Thiên", "https://nhathuoclongchau.com.vn/thuoc/a-t-loratadin-10-mg-an-thien-10-x10.html", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Loratadine", "https://medlineplus.gov/druginfo/meds/a697038.html", "Quốc tế")
            }),

        new(11, "Amlodipin 5mg", "Amlodipine besylate", "Viên nén / viên nang",
            "Thuốc chẹn kênh canxi nhóm dihydropyridin hỗ trợ điều trị tăng huyết áp và dự phòng đau thắt ngực ổn định.",
            "Chống chỉ định nếu quá mẫn với Amlodipin hoặc nhóm dihydropyridin, tụt huyết áp nặng hoặc sốc tim.",
            "Thuốc kê đơn: không tự ý ngừng thuốc đột ngột hay thay đổi liều lượng khi chưa hỏi ý kiến bác sĩ tim mạch.",
            true,
            new[] { "amlodipin", "amlodipine" },
            "Phù cổ chân, đỏ bừng mặt, đau đầu, chóng mặt nhẹ hoặc hồi hộp.",
            "Người suy gan, hẹp van động mạch chủ nặng hoặc suy tim cần được bác sĩ theo dõi chặt chẽ.",
            new[] { "gan", "tim mạch", "huyết áp" },
            "DHG Pharma · FPT Long Châu · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Apitim 5 (Amlodipin 5mg)", "https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/apitim-5", "Hãng dược VN"),
                new("Dược thư Quốc gia – Amlodipin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/amlodipin", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Amlodipine", "https://nhathuoclongchau.com.vn/thanh-phan/amlodipine", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Amlodipine", "https://medlineplus.gov/druginfo/meds/a692044.html", "Quốc tế")
            }),

        new(12, "Atorvastatin 20mg", "Atorvastatin calcium", "Viên nén bao phim",
            "Nhóm Statin giúp giảm LDL-cholesterol, triglycerid và làm chậm tiến triển xơ vữa động mạch trong bệnh tim mạch.",
            "Chống chỉ định ở người bệnh gan tiến triển, tăng men gan không rõ nguyên nhân, phụ nữ có thai hoặc đang cho con bú.",
            "Thuốc kê đơn: thông báo ngay cho bác sĩ nếu thấy đau nhức cơ bất thường hoặc nước tiểu sẫm màu.",
            true,
            new[] { "atorvastatin", "statin" },
            "Đau mỏi cơ, tăng men gan thoáng qua, rối loạn tiêu hóa nhẹ hoặc phát ban quá mẫn hiếm gặp.",
            "Người có bệnh lý gan mạn tính, uống nhiều rượu bia hoặc suy giáp cần theo dõi men gan và cơ định kỳ.",
            new[] { "gan", "suy gan" },
            "DHG Pharma · An Khang · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Lipvar 20 (Atorvastatin 20mg)", "https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/lipvar-20", "Hãng dược VN"),
                new("Dược thư Quốc gia – Atorvastatin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/atorvastatin", "Dược thư VN"),
                new("Nhà thuốc An Khang – Hoạt chất Atorvastatin", "https://www.nhathuocankhang.com/hoat-chat/atorvastatin", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Atorvastatin", "https://nhathuoclongchau.com.vn/thanh-phan/atorvastatin", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Atorvastatin", "https://medlineplus.gov/druginfo/meds/a600045.html", "Quốc tế")
            }),

        new(13, "Aspirin 81mg (Liều thấp)", "Acetylsalicylic acid", "Viên nén bao phim tan trong ruột",
            "Chống kết tập tiểu cầu liều thấp dùng theo đơn bác sĩ để dự phòng thứ phát huyết khối, bệnh mạch vành hoặc đột quỵ thiếu máu não.",
            "CHỐNG CHỈ ĐỊNH ở người dị ứng Aspirin/NSAID, loét dạ dày tiến triển, xuất huyết tiêu hóa hoặc nguy cơ chảy máu cao.",
            "Thuốc kê đơn: không tự ý dùng để phòng ngừa nếu chưa xác định rõ nguy cơ xuất huyết não hay dạ dày.",
            true,
            new[] { "aspirin", "salicylate", "nsaid" },
            "Kích ứng dạ dày, ợ nóng, dễ bầm tím, chảy máu chân răng hoặc co thắt phế quản ở người hen nhạy cảm Aspirin.",
            "Người có tiền sử loét dạ dày – tá tràng, hen suyễn, rối loạn đông máu hoặc suy gan/thận nặng dễ gặp biến chứng xuất huyết.",
            new[] { "dạ dày", "tá tràng", "loét", "hen suyễn", "gan", "thận" },
            "FPT Long Châu · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Aspirin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/aspirin", "Dược thư VN"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Acetylsalicylic acid (Aspirin)", "https://nhathuoclongchau.com.vn/thanh-phan/acetylsalicylic-acid", "Nhà thuốc"),
                new("NIH MedlinePlus – Aspirin (Acetylsalicylic acid)", "https://medlineplus.gov/druginfo/meds/a682878.html", "Quốc tế")
            }),

        new(14, "Metformin 500mg", "Metformin hydrochloride", "Viên nén bao phim / phóng thích kéo dài",
            "Thuốc điều trị đái tháo đường týp 2 nhóm Biguanid giúp cải thiện độ nhạy insulin và ổn định đường huyết.",
            "Chống chỉ định ở người suy thận nặng, nhiễm toan chuyển hóa cấp, suy tim mất bù hoặc suy hô hấp thiếu oxy.",
            "Thuốc kê đơn: uống trong hoặc ngay sau bữa ăn để giảm khó chịu tiêu hóa và tuân thủ lịch xét nghiệm định kỳ.",
            true,
            new[] { "metformin", "glucophage" },
            "Buồn nôn nhẹ, đầy bụng, tiêu chảy thoáng qua thời gian đầu; rất hiếm gặp nhiễm toan lactic nếu suy thận.",
            "Người có bệnh lý thận, gan hoặc chuẩn bị chụp cản quang cần báo trước với bác sĩ để điều chỉnh.",
            new[] { "thận", "gan", "suy tim" },
            "DHG Pharma · An Khang · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Glumeform 500 (Metformin 500mg)", "https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/glumeform-500", "Hãng dược VN"),
                new("Dược thư Quốc gia – Metformin (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/metformin", "Dược thư VN"),
                new("Nhà thuốc An Khang – Hoạt chất Metformin", "https://www.nhathuocankhang.com/hoat-chat/metformin", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Metformin", "https://nhathuoclongchau.com.vn/thanh-phan/metformin", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Metformin", "https://medlineplus.gov/druginfo/meds/a696005.html", "Quốc tế")
            }),

        new(15, "Allopurinol 300mg", "Allopurinol", "Viên nén",
            "Ức chế tổng hợp acid uric giúp kiểm soát bệnh gout mạn tính và phòng ngừa sỏi thận do urat.",
            "Chống chỉ định nếu quá mẫn với Allopurinol; không khởi trị ngay trong cơn gout cấp khi chưa phối hợp bác sĩ.",
            "Thuốc kê đơn: cần uống nhiều nước hằng ngày và ngừng thuốc khám ngay nếu xuất hiện phát ban da bất thường.",
            true,
            new[] { "allopurinol", "zyloprim" },
            "Phát ban da (cần đặc biệt cảnh giác phản ứng quá mẫn nặng), rối loạn tiêu hóa nhẹ hoặc tăng men gan.",
            "Người suy thận hoặc suy gan cần được bác sĩ điều chỉnh liều khởi đầu thấp để hạn chế quá mẫn.",
            new[] { "thận", "gan" },
            "DHG Pharma · An Khang · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Angut (Allopurinol 300mg)", "https://dhgpharma.com.vn/vi/san-pham/co-xuong-khop/angut", "Hãng dược VN"),
                new("Dược thư Quốc gia – Allopurinol (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/allopurinol", "Dược thư VN"),
                new("Nhà thuốc An Khang – Hoạt chất Allopurinol", "https://www.nhathuocankhang.com/hoat-chat/allopurinol", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Allopurinol", "https://nhathuoclongchau.com.vn/thanh-phan/allopurinol", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Allopurinol", "https://medlineplus.gov/druginfo/meds/a682673.html", "Quốc tế")
            }),

        new(16, "Celecoxib 200mg", "Celecoxib", "Viên nang cứng",
            "Thuốc chống viêm không steroid ức chế chọn lọc COX-2 giúp giảm đau và viêm trong thoái hóa khớp, gout cấp hoặc đau cột sống.",
            "Chống chỉ định nếu dị ứng sulfonamid, dị ứng Aspirin/NSAID, loét dạ dày tiến triển hoặc suy tim sung huyết nặng.",
            "Thuốc kê đơn: không dùng kéo dài ở liều cao khi có bệnh tim mạch hoặc tăng huyết áp chưa kiểm soát.",
            true,
            new[] { "celecoxib", "celebrex", "sulfonamid", "nsaid" },
            "Đau thượng vị, khó tiêu, giữ nước nhẹ, tăng huyết áp hoặc phát ban dị ứng sulfonamid.",
            "Người có bệnh tim mạch, tăng huyết áp, loét dạ dày – tá tràng hoặc suy thận cần tham vấn bác sĩ trước khi dùng.",
            new[] { "tim mạch", "huyết áp", "dạ dày", "loét", "thận" },
            "An Khang · FPT Long Châu · Dược thư QG · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Celecoxib (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/celecoxib", "Dược thư VN"),
                new("Nhà thuốc An Khang – Hoạt chất Celecoxib", "https://www.nhathuocankhang.com/hoat-chat/celecoxib", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Celecoxib", "https://nhathuoclongchau.com.vn/thanh-phan/celecoxib", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Celecoxib", "https://medlineplus.gov/druginfo/meds/a699022.html", "Quốc tế")
            }),

        new(17, "Smecta 3g", "Diosmectite", "Gói bột pha hỗn dịch uống",
            "Bao phủ niêm mạc đường tiêu hóa giúp giảm triệu chứng tiêu chảy cấp và rối loạn chức năng ruột (IBS).",
            "Không dùng cho người quá mẫn với Diosmectite hoặc người không dung nạp fructose (với dạng chứa sorbitol).",
            "Pha uống cách các thuốc khác ít nhất 2 giờ để tránh làm giảm hấp thu thuốc dùng kèm; luôn bù nước khi tiêu chảy.",
            false,
            new[] { "smecta", "diosmectite" },
            "Táo bón nhẹ, hiếm gặp đầy hơi hoặc quá mẫn phát ban.",
            "Người tiêu chảy kèm sốt cao hoặc đi ngoài ra máu cần đi khám ngay thay vì chỉ dùng thuốc cầm tiêu chảy.",
            new[] { "dạ dày", "tiêu hóa" },
            "Dược thư QG · WHO", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Dược thư Quốc gia – Diosmectit / Smecta (Trung tâm Thuốc)", "https://trungtamthuoc.com/hoat-chat/diosmectite", "Dược thư VN"),
                new("WHO – Hướng dẫn xử trí tiêu chảy (Diarrhoeal disease)", "https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease", "Quốc tế")
            }),

        new(18, "Acyclovir 800mg", "Acyclovir", "Viên nén",
            "Thuốc kháng virus hỗ trợ điều trị sớm Zona thần kinh (Herpes zoster) giúp rút ngắn thời gian nổi mụn nước và giảm đau dây thần kinh.",
            "Chống chỉ định với người quá mẫn với Acyclovir hoặc Valacyclovir.",
            "Thuốc kê đơn: hiệu quả tốt nhất khi dùng sớm trong 72 giờ đầu khởi phát phát ban; uống đủ nước để bảo vệ thận.",
            true,
            new[] { "acyclovir", "valacyclovir" },
            "Buồn nôn, nhức đầu nhẹ, mệt mỏi hoặc ảnh hưởng chức năng thận nếu mất nước.",
            "Người có bệnh lý thận mạn tính hoặc người cao tuổi cần bác sĩ hiệu chỉnh liều theo độ thanh thải.",
            new[] { "thận" },
            "DHG Pharma · An Khang · FPT Long Châu · MedlinePlus", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("DHG Pharma – Medskin Clovir (Acyclovir)", "https://dhgpharma.com.vn/vi/san-pham/da-lieu-cham-soc-sac-dep/medskin-clovir", "Hãng dược VN"),
                new("Nhà thuốc An Khang – Hoạt chất Acyclovir", "https://www.nhathuocankhang.com/hoat-chat/acyclovir", "Nhà thuốc"),
                new("Nhà thuốc FPT Long Châu – Hoạt chất Acyclovir", "https://nhathuoclongchau.com.vn/thanh-phan/acyclovir", "Nhà thuốc"),
                new("NIH MedlinePlus – Hoạt chất Acyclovir", "https://medlineplus.gov/druginfo/meds/a681045.html", "Quốc tế")
            })
    };

    private static readonly BacSiGoiYItem[] BacSi =
    {
        // ==================== BAC SI TU VAN TRUC TUYEN (CO CA RANH & BAN DE LOC) ====================
        // Cac truong chua co thong tin (SDT, CCHN) de trong de UI hien thi "Chua co du lieu", khong gan so mau.
        new(99, "Bác sĩ Hô hấp", "Hô hấp",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        new(100, "Bác sĩ Tiêu hóa – Gan mật", "Tiêu hóa – Gan mật",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        new(101, "Bác sĩ Tim mạch", "Tim mạch",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        new(102, "Bác sĩ Cơ xương khớp", "Cơ xương khớp",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        new(103, "Bác sĩ Da liễu", "Da liễu",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        new(104, "Bác sĩ Thần kinh – Đột quỵ", "Thần kinh – Đột quỵ",
            "Bác sĩ tiếp nhận phiếu khảo sát & tư vấn trực tuyến",
            "Hệ thống Tra cứu Sức khỏe", "",
            "", false, "28/11/2026", "Quản trị viên hệ thống",
            "https://moh.gov.vn/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: true, CoSoCchnCongKhai: false),

        // ==================== DANH BA BAC SI CHUYEN KHOA TP.HCM & HA NOI (RA SOAT DUNG BENH & HO SO CA NHAN) ====================
        // Ho hap (Noi Ho hap & Tai Mui Hong)
        new(1, "TS.BS Đặng Thị Mai Khuê", "Hô hấp",
            "Bác sĩ Nội Hô hấp · Khoa Nội tổng hợp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/dang-thi-mai-khue/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 1, 3, 4, 5, 18 }),

        new(2, "BS.CKII Mã Thanh Phong", "Hô hấp",
            "Trưởng Đơn vị Hô hấp · Khoa Nội tổng hợp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/ma-thanh-phong/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 1, 3, 4, 5, 18 }),

        new(27, "PGS.TS.BS Trần Phan Chung Thủy", "Hô hấp",
            "Giám đốc Trung tâm Tai Mũi Họng",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/tran-phan-chung-thuy/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 2, 6, 7, 17 }),

        new(28, "ThS.BS.CKII Trương Tấn Phát", "Hô hấp",
            "Trưởng chuyên khoa Tai Mũi Họng",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/truong-tan-phat/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 2, 6, 7, 17 }),

        // Tieu hoa - Gan mat (Chuyen sau Da day, Ruot & Noi soi Tieu hoa)
        new(5, "ThS.BS.CKII Lê Thanh Quỳnh Ngân", "Tiêu hóa – Gan mật",
            "Trưởng khoa Nội tiêu hóa · TT Nội soi & Phẫu thuật Nội soi Tiêu hóa",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/le-thanh-quynh-ngan/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 8, 9, 10, 11, 19 }),

        new(30, "TS.BS Trần Thanh Bình", "Tiêu hóa – Gan mật",
            "Bác sĩ Nội tiêu hóa · TT Nội soi & Phẫu thuật Nội soi Tiêu hóa",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/tran-thanh-binh/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 8, 9, 10, 11, 19 }),

        new(29, "BS.CKII Phạm Hữu Tùng", "Tiêu hóa – Gan mật",
            "Phó Giám đốc TT Nội soi & PTNS Tiêu hóa · Trưởng khoa Nội soi tiêu hóa",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/pham-huu-tung/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 9, 10, 11, 19 }),

        new(6, "TS.BS Đỗ Minh Hùng", "Tiêu hóa – Gan mật",
            "Giám đốc TT Nội soi & Phẫu thuật Nội soi Tiêu hóa",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", false, "01/12/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/do-minh-hung/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 11 }),

        // Da lieu (TP.HCM - ho so ca nhan truc tiep)
        new(7, "TS.BS.CKII Đặng Thị Ngọc Bích", "Da liễu",
            "Trưởng chuyên khoa Da liễu – Thẩm mỹ Da",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/dang-thi-ngoc-bich/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13, 20 }),

        new(8, "BS.CKI Võ Thị Tường Duy", "Da liễu",
            "Bác sĩ Chuyên khoa Da liễu – Thẩm mỹ Da",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", false, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/vo-thi-tuong-duy/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13, 20 }),

        new(13, "BSNT.CKI Lê Thảo Phúc", "Da liễu",
            "Bác sĩ Chuyên khoa Da liễu – Thẩm mỹ Da",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/le-thao-phuc/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13, 20 }),

        // Toan than: Truyen nhiem / Noi tong hop / Noi tiet / Huyet hoc
        new(9, "BS.CKII Bùi Trọng Hợp", "Nội tổng hợp – Truyền nhiễm",
            "Chuyên gia Bệnh Truyền nhiễm · Khoa Nội tổng hợp (~40 năm kinh nghiệm)",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/bui-trong-hop/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 14 }),

        new(34, "TTƯT.PGS.TS.BS Trần Quang Bính", "Nội tổng hợp – Truyền nhiễm",
            "Giám đốc Chuyên môn · Chuyên sâu Bệnh Truyền nhiễm & Bệnh Nhiệt đới",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/tran-quang-binh/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 14 }),

        new(10, "BS.CKII Phạm Thị Thanh Tâm", "Nội tổng hợp",
            "Trưởng chuyên khoa Nội Tổng hợp (Cơ sở Tân Hưng) · Phó Trưởng khoa Nội Tổng hợp · Nội thận, Tim mạch – Chuyển hóa",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/pham-thi-thanh-tam/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 15, 21 }),

        new(31, "TS.BS Lâm Văn Hoàng", "Nội tiết – Đái tháo đường",
            "Trưởng khoa Nội tiết – Đái tháo đường",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/lam-van-hoang/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 21 }),

        new(24, "BS.CKII Trương Thị Vành Khuyên", "Nội tiết – Đái tháo đường",
            "Bác sĩ Chuyên khoa Nội tiết – Đái tháo đường (>26 năm kinh nghiệm)",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/truong-thi-vanh-khuyen/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 21 }),

        new(32, "BS.CKII Nguyễn Quốc Thành", "Huyết học – Nội tổng hợp",
            "Trưởng đơn vị Huyết học lâm sàng · Khoa Nội tổng hợp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/nguyen-quoc-thanh/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 22 }),

        new(33, "BS.CKI Lê Thị Phương Thảo", "Huyết học – Nội tổng hợp",
            "Bác sĩ Đơn vị Huyết học lâm sàng · Khoa Nội tổng hợp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/le-thi-phuong-thao-2/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 22 }),

        // Tim mach (TP.HCM - ho so ca nhan truc tiep)
        new(11, "PGS.TS.BS Phạm Nguyễn Vinh", "Tim mạch",
            "Giám đốc Trung tâm Tim mạch",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/pham-nguyen-vinh/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 15, 23, 24 }),

        new(12, "TTND.GS.TS.BS Võ Thành Nhân", "Tim mạch",
            "Giám đốc TT Tim mạch Can thiệp (nguyên Trưởng khoa BV Chợ Rẫy)",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/vo-thanh-nhan/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 23 }),

        new(14, "BS.CKII Huỳnh Ngọc Long", "Tim mạch",
            "Phó Giám đốc Trung tâm Tim mạch · Thông tim can thiệp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/huynh-ngoc-long/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 23 }),

        new(15, "ThS.BS.CKII Huỳnh Thanh Kiều", "Tim mạch",
            "Trưởng khoa Nội Tim mạch 1 · Trung tâm Tim mạch",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/huynh-thanh-kieu/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 15, 23, 24 }),

        // Than kinh - Dot quy (TP.HCM - ho so ca nhan truc tiep)
        new(17, "TS.BS Lê Văn Tuấn", "Thần kinh – Đột quỵ",
            "Chuyên gia Nội Thần kinh (từng công tác BV Chợ Rẫy, ĐH Y Dược)",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/le-van-tuan/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25, 26 }),

        new(18, "TTƯT.TS.BS Nguyễn Thị Minh Đức", "Thần kinh – Đột quỵ",
            "Trưởng khoa Nội Thần kinh",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/nguyen-thi-minh-duc/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25, 26 }),

        new(19, "BS.CKII Thân Thị Minh Trung", "Thần kinh – Đột quỵ",
            "Bác sĩ Khoa Nội Thần kinh",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/than-thi-minh-trung/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25, 26 }),

        // Co xuong khop (TP.HCM - ho so ca nhan truc tiep)
        new(21, "ThS.BS Phạm Thị Xuân Thư", "Cơ xương khớp",
            "Bác sĩ Nội Cơ Xương Khớp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/pham-thi-xuan-thu/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 27, 28, 29 }),

        new(22, "ThS.BS Nguyễn Văn Tú", "Cơ xương khớp",
            "Bác sĩ Nội Cơ Xương Khớp",
            "Bệnh viện Đa khoa Tâm Anh TP.HCM", "028 7102 6789 (Tổng đài BV)",
            "Không có dữ liệu", true, "28/11/2026", "tamanhhospital.vn",
            "https://tamanhhospital.vn/chuyen-gia/nguyen-van-tu/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 27, 28, 29 }),

        // ==================== DANH BA BAC SI CAC BENH VIEN CONG LAP & TUYEN CUOI (CHUAN HOA HO SO CA NHAN 01/12/2026) ====================
        new(35, "PGS.TS.BS Phan Thu Phương", "Hô hấp",
            "Viện trưởng Viện Hô hấp · Chuyên sâu Hen suyễn, COPD, Viêm phổi",
            "Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/75e71fce-dffb-44e6-8e08-f8bd7fc6b25f",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 3, 4, 5, 18 }),

        new(36, "ThS.BS Hoàng Minh", "Hô hấp",
            "Bác sĩ Khoa Hô hấp · Bệnh lý phổi & đường thở",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/hoang-minh-id-2085",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 1, 3, 4, 5, 18 }),

        new(37, "PGS.TS.BS.CKII Lê Trần Quang Minh", "Hô hấp",
            "Giám đốc Bệnh viện · Chuyên gia đầu ngành Tai Mũi Họng",
            "Bệnh viện Tai Mũi Họng TP.HCM", "(028) 3931 7068 · (028) 3931 7381 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "taimuihongtphcm.vn",
            "https://taimuihongtphcm.vn/ban-giam-doc/ts-bs-ckii-le-tran-quang-minh/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 2, 6, 7, 17 }),

        new(39, "PGS.TS.BS Võ Duy Thông", "Tiêu hóa – Gan mật",
            "Trưởng Khoa Tiêu hóa · Chuyên sâu Dạ dày, GERD, IBS & Nội soi",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/vo-duy-thong-id-1856",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 8, 9, 10, 11, 19 }),

        new(41, "PGS.TS.BS Nguyễn Công Long", "Tiêu hóa – Gan mật",
            "Viện trưởng Viện Tiêu hóa · Chuyên gia đầu ngành Nội Tiêu hóa & Nội soi",
            "Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/321a2062-6549-caaf-eeb5-4d9bb43d5ea8",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 9, 10, 11, 19 }),

        new(42, "BS.CKII Võ Thị Đoan Phượng", "Da liễu",
            "Trưởng khoa Lâm sàng 3 · Chuyên sâu Viêm da cơ địa, Mề đay & Zona",
            "Bệnh viện Da Liễu TP.HCM", "028 3930 8131 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdl.org.vn",
            "https://benhvaynen.bvdl.org.vn/doctor/bsckii-vo-thi-doan-phuong/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13, 20 }),

        new(43, "BS.CKII Vũ Thị Phương Thảo", "Da liễu",
            "Trưởng khoa Lâm sàng 1 · Chuyên gia bệnh da viêm mạn tính & dị ứng",
            "Bệnh viện Da Liễu TP.HCM", "028 3930 8131 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdl.org.vn",
            "https://benhvaynen.bvdl.org.vn/doctor/bsckii-vu-thi-phuong-thao/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13 }),

        new(44, "BS.CKII Phan Vĩnh Thọ", "Nội tổng hợp – Truyền nhiễm",
            "Trưởng khoa Nhiễm D · Chuyên sâu điều trị Sốt xuất huyết Dengue",
            "Bệnh viện Bệnh Nhiệt đới TP.HCM", "1900 2115 · (028) 3923 8704 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvbnd.vn",
            "https://bvbnd.vn/khoa-nhiem-d/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 14 }),

        new(45, "PGS.TS.BS Nguyễn Thị Cẩm Hường", "Nội tổng hợp – Truyền nhiễm",
            "Trưởng khoa Nhiễm C · Chuyên sâu Sốt xuất huyết Dengue người lớn & truyền nhiễm",
            "Bệnh viện Bệnh Nhiệt đới TP.HCM", "1900 2115 · (028) 3923 8704 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvbnd.vn",
            "https://bvbnd.vn/khoa-nhiem-c/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 14 }),

        new(48, "BS.CKII Phan Quang Hòa", "Huyết học – Nội tổng hợp",
            "Trưởng khoa Bệnh máu lành tính 1 · Chuyên sâu Thiếu máu thiếu sắt",
            "Viện Huyết học – Truyền máu Trung ương", "1900 96 96 70 · (024) 3782 1895 (Tổng đài Viện)",
            "Không có dữ liệu", true, "01/12/2026", "vienhuyethoc.vn",
            "https://vienhuyethoc.vn/chuyen_gia/bsckii-phan-quang-hoa/",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 22 }),

        new(49, "TS.BS Nguyễn Quốc Thái", "Tim mạch",
            "Phó Viện trưởng · Trưởng khoa Tim mạch can thiệp (chuyên sâu Bệnh mạch vành)",
            "Viện Tim mạch Quốc gia – Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/b5c1b3f4-8a1d-4802-9799-7c69809487ae",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 15, 23 }),

        new(50, "TS.BS Phạm Trần Linh", "Tim mạch",
            "Trưởng khoa Rối loạn nhịp & Điện sinh lý · Viện Tim mạch Quốc gia",
            "Viện Tim mạch Quốc gia – Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/4f2a04ea-76d4-4925-aaf8-2129dd79acbf",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 24 }),

        new(54, "PGS.TS.BS Cao Thanh Ngọc", "Cơ xương khớp",
            "Trưởng Khoa Nội Cơ xương khớp · Chuyên sâu Thoái hóa khớp & Bệnh Gout",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/cao-thanh-ngoc-id-1685",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 27, 28 }),

        new(55, "TS.BS Lê Hoàng Bảo", "Nội tiết – Đái tháo đường",
            "Bác sĩ Khoa Nội tiết · Quản lý & Điều trị Đái tháo đường típ 2",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/le-hoang-bao-id-137",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 21 }),

        new(56, "ThS.BS Nguyễn Đinh Tuấn", "Nội tiết – Đái tháo đường",
            "Bác sĩ Khoa Nội tiết · Quản lý & Điều trị Đái tháo đường típ 2",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/nguyen-dinh-tuan-id-161",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 21 }),

        new(57, "TS.BS Nguyễn Bá Thắng", "Thần kinh – Đột quỵ",
            "Trưởng TT Khoa học Thần kinh · Trưởng khoa Thần kinh (Chuyên sâu Đột quỵ)",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/nguyen-ba-thang-id-1824",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 25 }),

        new(58, "ThS.BS Lê Thị Ngọc Sương", "Thần kinh – Đột quỵ",
            "Bác sĩ Khoa Thần kinh · Chuyên sâu Đột quỵ, Chóng mặt & Tiền đình",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/le-thi-ngoc-suong-id-1821",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25 }),

        new(59, "PGS.TS.BS Võ Hồng Khôi", "Thần kinh – Đột quỵ",
            "Viện trưởng Viện Thần kinh · Chuyên sâu Đột quỵ não, Đau đầu & Đau thần kinh tọa",
            "Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/51f8d8a2-492e-e2fa-81a1-34dc6dbe1b94",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25, 26, 29 }),

        new(60, "TS.BS Trịnh Tiến Lực", "Thần kinh – Đột quỵ",
            "Bác sĩ Viện Thần kinh · Chuyên sâu Đột quỵ não, Đau đầu – Chóng mặt & Đau thần kinh tọa",
            "Bệnh viện Bạch Mai", "1900 888 866 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bachmai.gov.vn",
            "https://bachmai.gov.vn/doi-ngu-bac-si/9c347d04-6786-177e-8482-1e17b109b64a",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 16, 25, 26, 29 }),

        new(61, "TS.BS Lý Xuân Quang", "Hô hấp",
            "Bác sĩ Khoa Tai Mũi Họng · Chuyên sâu Viêm xoang, Dây thanh & Amidan",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/ly-xuan-quang-id-1791",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 2, 6, 7, 17 }),

        new(62, "TS.BS Lê Minh Tâm", "Hô hấp",
            "Bác sĩ Khoa Tai Mũi Họng · Chuyên sâu Bệnh lý Mũi Xoang",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/le-minh-tam-id-1783",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 6, 17 }),

        new(63, "PGS.TS.BS Lê Thái Vân Thanh", "Da liễu",
            "Trưởng khoa Da liễu – Thẩm mỹ Da · Chuyên sâu Viêm da dị ứng & Mề đay",
            "Bệnh viện Đại học Y Dược TP.HCM", "1900 2827 · (028) 3855 4269 (Tổng đài BV)",
            "Không có dữ liệu", true, "01/12/2026", "bvdaihoc.com.vn",
            "https://bvdaihoc.com.vn/bac-si/le-thai-van-thanh-id-1",
            "https://tracuu.medinet.org.vn",
            IsPublished: true, LaBacSiAoHeThong: false, CoSoCchnCongKhai: false,
            BenhPhuHopIds: new[] { 12, 13 })
    };

    private static readonly BenhLyItem[] BenhLy =
    {
        new(1, "hohap", "Hô hấp", "Cảm cúm", "J11", "Rất thường gặp", 95, new DateTime(2026, 11, 27),
            "Nhiễm virus đường hô hấp cấp tính, lây qua giọt bắn khi ho hoặc hắt hơi. Phần lớn trường hợp nhẹ hồi phục sau nghỉ ngơi và bù nước.",
            "Do các chủng virus cúm A, B hoặc C xâm nhập niêm mạc mũi họng.",
            "Tiêm vaccine cúm hằng năm, đeo khẩu trang nơi đông người, rửa tay thường xuyên.",
            "Sốt cao liên tục trên 3 ngày, khó thở, đau tức ngực, lơ mơ hoặc người có bệnh nền nặng.",
            3, new[] { 1, 2, 3, 4, 20 }, new[] { 1, 2 }, "Hô hấp", "WHO / CDC / Bộ Y tế / MSD Manual", "27/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Seasonal Influenza Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/influenza-(seasonal)", "Quốc tế"),
                new("CDC – Respiratory Illnesses", "https://www.cdc.gov/respiratory-viruses/index.html", "Quốc tế"),
                new("Cổng thông tin Bộ Y tế Việt Nam", "https://moh.gov.vn/", "Bộ Y tế"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(2, "hohap", "Hô hấp", "Viêm họng cấp", "J02", "Rất thường gặp", 90, new DateTime(2026, 11, 25),
            "Tình trạng viêm niêm mạc và tổ chức bạch huyết vùng hầu họng, thường khởi phát khi thay đổi thời tiết hoặc nhiễm virus.",
            "Virus đường hô hấp (Adenovirus, Rhinovirus) hoặc vi khuẩn liên cầu nhóm A.",
            "Giữ ấm vùng cổ họng, súc miệng nước muối sinh lý, uống đủ nước ấm.",
            "Nuốt đau dữ dội không uống được nước, sốt cao kéo dài, nổi hạch cổ sưng to hoặc khó thở.",
            3, new[] { 1, 2, 3, 20 }, new[] { 1, 5 }, "Hô hấp", "Bộ Y tế / Cleveland Clinic / MSD Manual", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Sore Throat (Pharyngitis)", "https://my.clevelandclinic.org/health/diseases/8274-sore-throat-pharyngitis", "Quốc tế"),
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(3, "hohap", "Hô hấp", "Viêm phổi", "J18", "Thường gặp", 77, new DateTime(2026, 11, 26),
            "Nhiễm trùng gây tổn thương các phế nang ở một hoặc hai bên phổi, làm túi khí chứa dịch hoặc mủ gây ho đờm, sốt và khó thở.",
            "Vi khuẩn (phế cầu), virus hô hấp hoặc nấm tấn công đường hô hấp dưới.",
            "Giữ ấm cơ thể, bỏ thuốc lá, tiêm vaccine phế cầu và cúm định kỳ.",
            "Khó thở, thở nhanh nông, đau tức ngực khi hít sâu, môi tím tái hoặc sốt rét run không hạ.",
            4, new[] { 1, 2, 5, 6, 9 }, new[] { 1, 3, 5 }, "Hô hấp", "WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Pneumonia Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/pneumonia", "Quốc tế"),
                new("Cleveland Clinic – Pneumonia", "https://my.clevelandclinic.org/health/diseases/4471-pneumonia", "Quốc tế"),
                new("Bệnh viện Chợ Rẫy", "https://bvchoray.vn/", "Bệnh viện")
            }),

        new(4, "hohap", "Hô hấp", "Hen suyễn", "J45", "Thường gặp", 72, new DateTime(2026, 11, 24),
            "Bệnh lý viêm mạn tính đường thở làm tăng nhạy cảm phế quản, gây các cơn khò khè, tức ngực và khó thở tái diễn.",
            "Cơ địa dị ứng kết hợp phấn hoa, khói bụi, lông thú, không khí lạnh.",
            "Tránh dị nguyên kích phát cơn hen, tuân thủ thuốc dự phòng theo bác sĩ chuyên khoa.",
            "Cơn khó thở tăng nhanh không đáp ứng thuốc cắt cơn, nói không thành câu hoặc tím môi.",
            3, new[] { 1, 5, 6 }, new[] { 4, 5 }, "Hô hấp", "WHO / Bộ Y tế / MSD Manual", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Asthma Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/asthma", "Quốc tế"),
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(5, "hohap", "Hô hấp", "Viêm phế quản cấp", "J20", "Rất thường gặp", 82, new DateTime(2026, 11, 22),
            "Viêm niêm mạc ống phế quản dẫn khí vào phổi gây ho nhiều, kèm khạc đờm trắng đục hoặc vàng xanh.",
            "Thường nối tiếp sau nhiễm virus cảm lạnh, cúm hoặc tiếp xúc khói bụi kích ứng.",
            "Tránh khói thuốc lá, đeo khẩu trang lọc bụi mịn, giữ ấm đường thở.",
            "Ho kéo dài trên 3 tuần, sốt tái phát, khạc đờm lẫn máu hoặc khó thở tăng dần.",
            3, new[] { 1, 9, 20 }, new[] { 3, 7 }, "Hô hấp", "Bệnh viện Chợ Rẫy / MSD Manual", "22/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Bệnh viện Chợ Rẫy", "https://bvchoray.vn/", "Bệnh viện"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế"),
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế")
            }),

        new(6, "hohap", "Hô hấp", "Viêm mũi dị ứng", "J30", "Rất thường gặp", 85, new DateTime(2026, 11, 21),
            "Phản ứng quá mẫn của niêm mạc mũi trước các dị nguyên không khí gây hắt hơi liên tục, ngứa và chảy mũi nước trong.",
            "Bụi nhà, mạt bụi, phấn hoa, lông động vật hoặc thay đổi nhiệt độ đột ngột.",
            "Vệ sinh không gian sống thoáng sạch, rửa mũi nước muối sinh lý sau khi ra ngoài.",
            "Nghẹt mũi kéo dài hai bên kèm đau nhức xoang trán, chảy dịch mũi vàng xanh.",
            2, new[] { 4, 7 }, new[] { 6, 10 }, "Hô hấp", "WHO / Cleveland Clinic / MSD Manual", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Allergic Rhinitis (Hay Fever)", "https://my.clevelandclinic.org/health/diseases/8622-allergic-rhinitis-hay-fever", "Quốc tế"),
                new("WHO Health Topics", "https://www.who.int/health-topics", "Quốc tế"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(7, "hohap", "Hô hấp", "Viêm thanh quản cấp", "J04", "Thường gặp", 68, new DateTime(2026, 11, 18),
            "Viêm niêm mạc dây thanh quản làm khàn giọng hoặc mất giọng tạm thời kèm cảm giác khô rát họng.",
            "Lạm dụng giọng nói hoặc nhiễm virus đường hô hấp trên.",
            "Hạn chế nói to, uống nước ấm, tránh khói thuốc và đồ uống quá lạnh.",
            "Khàn tiếng kéo dài quá 2 tuần hoặc kèm thở rít, khó thở ở trẻ nhỏ.",
            2, new[] { 3, 8 }, new[] { 1 }, "Hô hấp", "Bộ Y tế / Cleveland Clinic", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế"),
                new("Cleveland Clinic – Laryngitis", "https://my.clevelandclinic.org/health/diseases/22268-laryngitis", "Quốc tế")
            }),

        new(8, "tieuhoa", "Tiêu hóa", "Ngộ độc thực phẩm", "A05", "Thường gặp", 80, new DateTime(2026, 11, 26),
            "Rối loạn tiêu hóa cấp xảy ra sau khi ăn uống thực phẩm nhiễm khuẩn hoặc độc tố, thường kèm buồn nôn, ói, đau bụng và tiêu chảy.",
            "Vi khuẩn, virus hoặc độc tố sinh học trong thực phẩm bảo quản chưa đảm bảo.",
            "Ăn chín uống sôi, bảo quản thực phẩm lạnh đúng cách, rửa tay trước khi ăn.",
            "Nôn liên tục không bù được nước, đi ngoài phân có máu, sốt cao hoặc dấu hiệu mất nước nặng.",
            3, new[] { 10, 11, 12, 2 }, new[] { 8 }, "Tiêu hóa – Gan mật", "Bộ Y tế / WHO / MSD Manual", "26/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Diarrhoeal Disease & Rehydration", "https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease", "Quốc tế"),
                new("Cẩm nang MSD Manual – Rối loạn Tiêu hóa", "https://www.msdmanuals.com/vi/home/digestive-disorders", "Quốc tế"),
                new("Cổng thông tin Bộ Y tế Việt Nam", "https://moh.gov.vn/", "Bộ Y tế")
            }),

        new(9, "tieuhoa", "Tiêu hóa", "Viêm dạ dày cấp", "K29", "Rất thường gặp", 88, new DateTime(2026, 11, 27),
            "Tình trạng viêm cấp tính niêm mạc dạ dày gây đau tức thượng vị, buồn nôn, ợ chua và đầy bụng sau ăn.",
            "Nhiễm HP, dùng thuốc giảm đau chống viêm kéo dài, ăn uống thất thường hoặc căng thẳng.",
            "Ăn đúng bữa, hạn chế đồ chua cay và rượu bia, không tự ý lạm dụng thuốc giảm đau.",
            "Nôn ra máu, đi ngoài phân đen như bã cà phê, đau bụng dữ dội hoặc sụt cân nhanh.",
            5, new[] { 10, 11, 13, 14, 15 }, new[] { 9 }, "Tiêu hóa – Gan mật", "MSD Manual / BV Tâm Anh", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cẩm nang MSD Manual – Rối loạn Tiêu hóa", "https://www.msdmanuals.com/vi/home/digestive-disorders", "Quốc tế"),
                new("Chuyên khoa Tiêu hóa – BV Tâm Anh", "https://tamanhhospital.vn/benh-tieu-hoa/", "Bệnh viện")
            }),

        new(10, "tieuhoa", "Tiêu hóa", "Rối loạn tiêu hóa", "K30", "Rất thường gặp", 86, new DateTime(2026, 11, 20),
            "Nhóm triệu chứng đường tiêu hóa như đầy hơi, chướng bụng, buồn nôn nhẹ hoặc thay đổi thói quen đại tiện.",
            "Chế độ ăn thay đổi đột ngột, căng thẳng tâm lý hoặc mất cân bằng hệ vi sinh đường ruột.",
            "Ăn chậm nhai kỹ, tăng chất xơ hòa tan và uống đủ nước hằng ngày.",
            "Đau bụng kéo dài trên 3 ngày, sốt kèm tiêu chảy mất nước hoặc sụt cân.",
            3, new[] { 10, 11, 12, 14 }, new[] { 8 }, "Tiêu hóa – Gan mật", "Bộ Y tế / BV Tâm Anh / MSD Manual", "20/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Chuyên khoa Tiêu hóa – BV Tâm Anh", "https://tamanhhospital.vn/benh-tieu-hoa/", "Bệnh viện"),
                new("Cẩm nang MSD Manual – Rối loạn Tiêu hóa", "https://www.msdmanuals.com/vi/home/digestive-disorders", "Quốc tế"),
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế")
            }),

        new(11, "tieuhoa", "Tiêu hóa", "Trào ngược dạ dày – thực quản", "K21", "Thường gặp", 78, new DateTime(2026, 11, 23),
            "Acid dịch vị trào ngược lên thực quản gây ợ chua, nóng rát sau xương ức và đầy hơi sau bữa ăn.",
            "Suy yếu cơ thắt thực quản dưới, thói quen nằm ngay sau ăn no hoặc thừa cân.",
            "Chia nhỏ bữa ăn, không nằm trong 2–3 giờ sau ăn, kê cao đầu giường khi ngủ.",
            "Nuốt nghẹn tiến triển, nôn ra máu hoặc đau tức ngực cần loại trừ nguyên nhân tim mạch.",
            3, new[] { 13, 14, 10 }, new[] { 9 }, "Tiêu hóa – Gan mật", "MSD Manual / BV Tâm Anh", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cẩm nang MSD Manual – Rối loạn Tiêu hóa", "https://www.msdmanuals.com/vi/home/digestive-disorders", "Quốc tế"),
                new("Chuyên khoa Tiêu hóa – BV Tâm Anh", "https://tamanhhospital.vn/benh-tieu-hoa/", "Bệnh viện")
            }),

        new(12, "dalieu", "Da liễu", "Viêm da dị ứng", "L20", "Thường gặp", 74, new DateTime(2026, 11, 19),
            "Bệnh da viêm mạn tính hoặc tái phát từng đợt gây mẩn đỏ, khô tróc vảy và ngứa kéo dài.",
            "Cơ địa nhạy cảm kết hợp dị nguyên môi trường, hóa chất tẩy rửa hoặc thời tiết hanh khô.",
            "Dưỡng ẩm da đều đặn, tránh xà phòng kiềm mạnh và hạn chế gãi gây trầy xước bội nhiễm.",
            "Vùng da sưng nóng chảy dịch mủ, sốt hoặc lan rộng nhanh toàn thân.",
            3, new[] { 16, 17, 19 }, new[] { 10 }, "Da liễu", "Bệnh viện Da Liễu TP.HCM / MSD Manual", "19/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Bệnh viện Da Liễu TP.HCM", "https://bvdl.org.vn/", "Bệnh viện"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(13, "dalieu", "Da liễu", "Mề đay cấp", "L50", "Thường gặp", 70, new DateTime(2026, 11, 25),
            "Phản ứng nổi sẩn phù gồ trên bề mặt da rất ngứa, các mảng sẩn có thể di chuyển và thay đổi trong 24 giờ.",
            "Dị ứng thức ăn, thuốc, côn trùng cắn hoặc thay đổi thời tiết.",
            "Ghi nhận tác nhân nghi ngờ gây dị ứng vào Hồ sơ sức khỏe để tránh tiếp xúc lặp lại.",
            "Sưng phù môi, mi mắt, khàn tiếng hoặc khó thở — cần đến ngay bệnh viện gần nhất.",
            3, new[] { 16, 17, 18 }, new[] { 10 }, "Da liễu", "BV Da Liễu TP.HCM / MSD Manual", "25/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Bệnh viện Da Liễu TP.HCM", "https://bvdl.org.vn/", "Bệnh viện"),
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế")
            }),

        new(14, "toanthan", "Toàn thân", "Sốt xuất huyết Dengue", "A97", "Thường gặp", 81, new DateTime(2026, 11, 28),
            "Bệnh truyền nhiễm cấp tính lây qua muỗi vằn, đặc trưng bởi sốt cao đột ngột, đau đầu, nhức hốc mắt, đau nhức cơ khớp và phát ban.",
            "Do virus Dengue truyền qua muỗi vằn Aedes aegypti.",
            "Diệt lăng quăng, ngủ màn và dọn vệ sinh nơi chứa nước đọng.",
            "Vật vã lừ đừ, đau bụng vùng gan, nôn nhiều, chảy máu cam hoặc chân răng — cần nhập viện ngay.",
            4, new[] { 2, 21, 24, 16, 11 }, new[] { 1, 8 }, "Nội tổng hợp – Truyền nhiễm", "WHO / CDC / Bộ Y tế", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Dengue Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/dengue", "Quốc tế"),
                new("CDC – Diseases & Conditions", "https://www.cdc.gov/diseasesconditions/", "Quốc tế"),
                new("Cổng thông tin Bộ Y tế Việt Nam", "https://moh.gov.vn/", "Bộ Y tế")
            }),

        new(15, "timmach", "Tim mạch", "Tăng huyết áp", "I10", "Rất thường gặp", 89, new DateTime(2026, 11, 27),
            "Áp lực máu lên thành động mạch tăng cao kéo dài, làm tăng gánh nặng tim mạch; có thể kèm nhức đầu vùng chẩm, chóng mặt hoặc hồi hộp.",
            "Yếu tố tim mạch, di truyền, ăn mặn, ít vận động hoặc căng thẳng kéo dài.",
            "Đo huyết áp định kỳ, giảm muối trong khẩu phần, vận động vừa sức và kiểm soát cân nặng.",
            "Huyết áp tăng cao kèm đau tức ngực, khó thở, tê yếu nửa người hoặc nhìn mờ — đến ngay bệnh viện gần nhất.",
            3, new[] { 33, 21, 22, 23, 6 }, new[] { 11 }, "Tim mạch", "WHO / BV Tâm Anh", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Hypertension Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/hypertension", "Quốc tế"),
                new("Chuyên khoa Tim mạch – BV Đa khoa Tâm Anh", "https://tamanhhospital.vn/benh-tim-mach/", "Bệnh viện")
            }),

        new(16, "thankinh", "Thần kinh – Đột quỵ", "Rối loạn tiền đình & Đau đầu", "H81", "Thường gặp", 75, new DateTime(2026, 11, 24),
            "Rối loạn thăng bằng vùng tiền đình hoặc đau đầu căng thẳng thần kinh, gây chóng mặt xoay tròn, buồn nôn và mệt mỏi.",
            "Thiếu ngủ, căng thẳng thần kinh, rối loạn tuần hoàn hoặc bệnh lý tai trong.",
            "Ngủ đủ giấc, tránh đổi tư thế đứng dậy quá đột ngột, hạn chế nhìn màn hình quá lâu.",
            "Chóng mặt kèm yếu liệt tay chân, nói ngọng, méo miệng hoặc đau đầu dữ dội đột ngột — đến ngay bệnh viện gần nhất.",
            3, new[] { 21, 22, 20, 11 }, new[] { 1 }, "Thần kinh – Đột quỵ", "MSD Manual / BV Chợ Rẫy / BV Tâm Anh", "24/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cẩm nang MSD Manual Tiếng Việt", "https://www.msdmanuals.com/vi/", "Quốc tế"),
                new("Bệnh viện Chợ Rẫy", "https://bvchoray.vn/", "Bệnh viện"),
                new("Bệnh viện Đa khoa Tâm Anh", "https://tamanhhospital.vn/", "Bệnh viện")
            }),

        // Mo rong benh ly pho bien cac khoa cu & 3 khoa moi (17..29)
        new(17, "hohap", "Hô hấp", "Viêm xoang mạn tính", "J32", "Thường gặp", 76, new DateTime(2026, 11, 27),
            "Tình trạng sưng viêm niêm mạc các hốc xoang quanh mũi kéo dài trên 12 tuần gây nghẹt mũi, đau nhức mặt và chảy dịch mũi.",
            "Viêm mũi dị ứng kéo dài, nhiễm khuẩn đường hô hấp trên hoặc lệch vách ngăn mũi.",
            "Rửa mũi nước muối sinh lý, giữ ẩm không khí phòng và tránh khói bụi kích ứng.",
            "Đau nhức vùng trán dữ dội, sưng quanh mắt hoặc sốt cao kéo dài.",
            3, new[] { 4, 26, 21, 7 }, new[] { 1, 6 }, "Hô hấp", "Cleveland Clinic / Bộ Y tế", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Sinusitis", "https://my.clevelandclinic.org/health/diseases/17701-sinusitis", "Quốc tế"),
                new("Cục Quản lý Khám, chữa bệnh – Bộ Y tế", "https://kcb.vn", "Bộ Y tế")
            }),

        new(18, "hohap", "Hô hấp", "Bệnh phổi tắc nghẽn mạn tính (COPD)", "J44", "Thường gặp", 73, new DateTime(2026, 11, 27),
            "Bệnh phổi mạn tính gây cản trở luồng khí thở ra tăng dần theo thời gian, thường biểu hiện ho khạc đờm kéo dài và khó thở khi gắng sức.",
            "Phơi nhiễm lâu dài khói thuốc lá, bụi nghề nghiệp hoặc khói bếp than.",
            "Ngưng hút thuốc lá hoàn toàn, tiêm vaccine cúm và phế cầu hằng năm.",
            "Đợt cấp khó thở tăng nhanh, đờm đổi màu mủ hoặc tím tái đầu chi — đến ngay bệnh viện gần nhất.",
            3, new[] { 1, 5, 9, 25 }, new[] { 3, 4, 7 }, "Hô hấp", "WHO / Cleveland Clinic / BV Chợ Rẫy", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – COPD Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/chronic-obstructive-pulmonary-disease-(copd)", "Quốc tế"),
                new("Cleveland Clinic – COPD", "https://my.clevelandclinic.org/health/diseases/8709-chronic-obstructive-pulmonary-disease-copd", "Quốc tế"),
                new("Bệnh viện Chợ Rẫy TP.HCM", "https://bvchoray.vn/", "Bệnh viện")
            }),

        new(19, "tieuhoa", "Tiêu hóa", "Hội chứng ruột kích thích (IBS)", "K58", "Rất thường gặp", 83, new DateTime(2026, 11, 26),
            "Rối loạn tương tác trục não – ruột gây đau quặn bụng tái diễn kèm đầy hơi và thay đổi thói quen đại tiện (tiêu chảy, táo bón hoặc xen kẽ).",
            "Nhạy cảm nội tạng đường tiêu hóa, căng thẳng tâm lý hoặc rối loạn nhu động ruột.",
            "Điều chỉnh chế độ ăn giàu chất xơ phù hợp, hạn chế đồ kích thích và kiểm soát căng thẳng.",
            "Sụt cân nhanh, đi ngoài phân có máu, thiếu máu hoặc đau bụng đánh thức ban đêm.",
            3, new[] { 10, 14, 12, 27 }, new[] { 17, 8 }, "Tiêu hóa – Gan mật", "Cleveland Clinic / BV Tâm Anh", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Irritable Bowel Syndrome (IBS)", "https://my.clevelandclinic.org/health/diseases/4342-irritable-bowel-syndrome-ibs", "Quốc tế"),
                new("Cleveland Clinic – Gut-Brain Interaction", "https://my.clevelandclinic.org/health/diseases/disorders-of-gut-brain-interaction-dgbi", "Quốc tế"),
                new("Chuyên khoa Tiêu hóa – BV Tâm Anh", "https://tamanhhospital.vn/benh-tieu-hoa/", "Bệnh viện")
            }),

        new(20, "dalieu", "Da liễu", "Zona thần kinh (Herpes Zoster)", "B02", "Thường gặp", 75, new DateTime(2026, 11, 27),
            "Tái hoạt động của virus Varicella-Zoster (thủy đậu) gây chùm mụn nước đau rát bỏng mọc dọc theo một bên đường dây thần kinh.",
            "Tái hoạt virus Varicella-Zoster khi suy giảm miễn dịch hoặc tuổi cao.",
            "Không tự ý đắp lá lên vết mụn nước, giữ sạch khô vùng da tổn thương và tham khảo tiêm vaccine phòng Zona.",
            "Tổn thương lan lên vùng mắt, trán, sốt cao hoặc đau rát dữ dội — đi khám sớm trong 72 giờ đầu.",
            3, new[] { 28, 16, 17, 20 }, new[] { 18, 1 }, "Da liễu", "Cleveland Clinic / BV Da Liễu TP.HCM", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Shingles (Herpes Zoster)", "https://my.clevelandclinic.org/health/diseases/11036-shingles", "Quốc tế"),
                new("Bệnh viện Da Liễu TP.HCM", "https://bvdl.org.vn/", "Bệnh viện")
            }),

        new(21, "toanthan", "Toàn thân", "Đái tháo đường týp 2", "E11", "Rất thường gặp", 87, new DateTime(2026, 11, 28),
            "Rối loạn chuyển hóa glucose kéo dài do kháng insulin, biểu hiện khát nước nhiều, tiểu nhiều và mệt mỏi.",
            "Kháng insulin kết hợp yếu tố di truyền, thừa cân, ít vận động.",
            "Kiểm soát cân nặng, dinh dưỡng cân bằng đường bột, vận động đều đặn và khám tầm soát đường huyết định kỳ.",
            "Đường huyết tăng quá cao gây lơ mơ, nôn ói, thở nhanh sâu hoặc vết loét bàn chân lâu lành.",
            3, new[] { 29, 20, 22 }, new[] { 14 }, "Nội tiết – Đái tháo đường", "WHO / Cleveland Clinic / Bộ Y tế", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("WHO – Diabetes Fact Sheet", "https://www.who.int/news-room/fact-sheets/detail/diabetes", "Quốc tế"),
                new("Cleveland Clinic – Type 2 Diabetes", "https://my.clevelandclinic.org/health/diseases/21501-type-2-diabetes", "Quốc tế"),
                new("Cổng thông tin Bộ Y tế Việt Nam", "https://moh.gov.vn/", "Bộ Y tế")
            }),

        new(22, "toanthan", "Toàn thân", "Thiếu máu thiếu sắt", "D50", "Thường gặp", 73, new DateTime(2026, 11, 26),
            "Tình trạng thiếu hụt sắt làm giảm tạo hemoglobin và hồng cầu, khiến người bệnh mệt mỏi, da xanh xao và hoa mắt khi đứng lên.",
            "Thiếu sắt trong khẩu phần, mất máu rỉ rả đường tiêu hóa hoặc nhu cầu tăng cao.",
            "Bổ sung thực phẩm giàu sắt kết hợp vitamin C và tìm nguyên nhân mất máu nền.",
            "Khó thở nhiều khi gắng sức, ngất xỉu, đau tức ngực hoặc đi ngoài phân đen.",
            3, new[] { 30, 20, 22, 23 }, new[] { 1 }, "Huyết học – Nội tổng hợp", "Cleveland Clinic / Bộ Y tế", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Iron-Deficiency Anemia", "https://my.clevelandclinic.org/health/diseases/22824-iron-deficiency-anemia", "Quốc tế"),
                new("Cổng thông tin Bộ Y tế Việt Nam", "https://moh.gov.vn/", "Bộ Y tế")
            }),

        new(23, "timmach", "Tim mạch", "Bệnh mạch vành (Đau thắt ngực)", "I25", "Thường gặp", 76, new DateTime(2026, 11, 28),
            "Xơ vữa gây hẹp lòng động mạch vành nuôi tim, dẫn đến cơn đau thắt ngực khi gắng sức có thể lan lên vai trái, cổ hoặc hàm.",
            "Mảng xơ vữa động mạch liên quan rối loạn mỡ máu, tăng huyết áp, đái tháo đường và hút thuốc lá.",
            "Kiểm soát tốt huyết áp, mỡ máu, đường huyết và bỏ thuốc lá.",
            "Đau thắt ngực dữ dội kéo dài trên 15 phút, vã mồ hôi lạnh hoặc khó thở — đến ngay khoa cấp cứu bệnh viện gần nhất.",
            3, new[] { 31, 6, 25, 23 }, new[] { 12, 13, 11 }, "Tim mạch", "Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Coronary Artery Disease", "https://my.clevelandclinic.org/health/diseases/16898-coronary-artery-disease", "Quốc tế"),
                new("WHO – Cardiovascular Diseases (CVDs)", "https://www.who.int/news-room/fact-sheets/detail/cardiovascular-diseases-(cvds)", "Quốc tế"),
                new("Bệnh viện Chợ Rẫy TP.HCM", "https://bvchoray.vn/", "Bệnh viện"),
                new("Bệnh viện Quân y 175 TP.HCM", "https://benhvien175.vn/", "Bệnh viện")
            }),

        new(24, "timmach", "Tim mạch", "Rối loạn nhịp tim", "I49", "Thường gặp", 71, new DateTime(2026, 11, 27),
            "Tình trạng xung điện điều hòa nhịp tim hoạt động bất thường khiến tim đập quá nhanh, quá chậm hoặc bỏ nhịp kèm hồi hộp.",
            "Bệnh mạch vành, tăng huyết áp, rối loạn điện giải, cường giáp hoặc lạm dụng chất kích thích.",
            "Hạn chế caffeine, rượu bia, ngủ đủ giấc và khám kiểm tra điện tâm đồ định kỳ.",
            "Hồi hộp kèm chóng mặt dữ dội, ngất xỉu, đau tức ngực hoặc khó thở — đến ngay cơ sở y tế gần nhất.",
            3, new[] { 23, 22, 32, 6 }, new[] { 11 }, "Tim mạch", "Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Arrhythmia", "https://my.clevelandclinic.org/health/diseases/16749-arrhythmia", "Quốc tế"),
                new("Bệnh viện Nhân dân 115 TP.HCM", "https://benhviennhandan115.com/", "Bệnh viện"),
                new("Chuyên khoa Tim mạch – BV Đa khoa Tâm Anh", "https://tamanhhospital.vn/benh-tim-mach/", "Bệnh viện")
            }),

        new(25, "thankinh", "Thần kinh – Đột quỵ", "Đột quỵ (Tai biến mạch máu não)", "I64", "Thường gặp", 78, new DateTime(2026, 11, 28),
            "Gián đoạn đột ngột nguồn cung cấp máu lên não (nhồi máu não hoặc xuất huyết não), nhận biết sớm theo dấu hiệu méo miệng, yếu tay chân và nói ngọng.",
            "Tắc mạch não do cục máu đông/xơ vữa hoặc vỡ mạch máu não liên quan tăng huyết áp.",
            "Kiểm soát chặt huyết áp, mỡ máu, đường huyết và khám định kỳ mạch máu não nếu có yếu tố nguy cơ.",
            "Khởi phát đột ngột méo miệng, nói ngọng hoặc yếu tê nửa người — đưa ngay tới bệnh viện có đơn vị Đột quỵ gần nhất.",
            3, new[] { 34, 35, 22, 21 }, new[] { 13, 12 }, "Thần kinh – Đột quỵ", "Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Stroke", "https://my.clevelandclinic.org/health/diseases/5601-stroke", "Quốc tế"),
                new("Bệnh viện Nhân dân 115 TP.HCM", "https://benhviennhandan115.com/", "Bệnh viện"),
                new("Bệnh viện Chợ Rẫy TP.HCM", "https://bvchoray.vn/", "Bệnh viện")
            }),

        new(26, "thankinh", "Thần kinh – Đột quỵ", "Đau nửa đầu (Migraine)", "G43", "Rất thường gặp", 84, new DateTime(2026, 11, 26),
            "Chứng đau đầu nguyên phát thường gây đau nhói theo nhịp mạch một bên đầu, có thể kèm buồn nôn và nhạy cảm ánh sáng, tiếng ồn.",
            "Yếu tố thần kinh – mạch máu kết hợp stress, thiếu ngủ, thay đổi nội tiết hoặc ánh sáng chói.",
            "Duy trì giờ ngủ ổn định, tránh bỏ bữa và ghi nhật ký yếu tố kích phát cơn đau.",
            "Đau đầu sét đánh đột ngột dữ dội nhất từ trước tới nay, kèm sốt, cứng gáy hoặc yếu liệt chi.",
            3, new[] { 36, 21, 11, 22 }, new[] { 1 }, "Thần kinh – Đột quỵ", "Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Migraine Headaches", "https://my.clevelandclinic.org/health/diseases/5005-migraine-headaches", "Quốc tế"),
                new("Bệnh viện Quân y 175 TP.HCM", "https://benhvien175.vn/", "Bệnh viện")
            }),

        new(27, "coxuongkhop", "Cơ xương khớp", "Thoái hóa khớp gối", "M17", "Rất thường gặp", 83, new DateTime(2026, 11, 27),
            "Tổn thương bào mòn sụn khớp theo tuổi hoặc quá tải cơ học, gây đau khớp khi đi lại, tiếng lạo xạo và cứng khớp nhẹ buổi sáng.",
            "Lão hóa sụn khớp, thừa cân, chấn thương khớp cũ hoặc lao động mang vác nặng.",
            "Kiểm soát cân nặng, tập cơ tứ đầu đùi nhẹ nhàng và tránh ngồi xổm lâu.",
            "Khớp sưng nóng đỏ tấy kèm sốt hoặc mất khả năng chịu lực hoàn toàn.",
            3, new[] { 37, 24 }, new[] { 16, 1 }, "Cơ xương khớp", "Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Osteoarthritis", "https://my.clevelandclinic.org/health/diseases/5599-osteoarthritis", "Quốc tế"),
                new("Bệnh viện Chợ Rẫy TP.HCM", "https://bvchoray.vn/", "Bệnh viện"),
                new("Viện Y Dược học Dân tộc TP.HCM", "http://vienydhdt.gov.vn/vn/bac-si-chuyen-gia/noi-co-xuong-khop/le-ngoc-thanh/", "Bệnh viện")
            }),

        new(28, "coxuongkhop", "Cơ xương khớp", "Bệnh Gout (Thống phong)", "M10", "Thường gặp", 74, new DateTime(2026, 11, 27),
            "Viêm khớp do lắng đọng tinh thể urat khi acid uric máu tăng cao, điển hình là cơn sưng nóng đỏ đau dữ dội khớp ngón chân cái.",
            "Tăng acid uric máu liên quan chuyển hóa, chế độ ăn giàu purin và sử dụng rượu bia.",
            "Hạn chế nội tạng động vật, hải sản giàu purin, kiêng rượu bia và uống đủ nước.",
            "Sốt cao kèm sưng nóng đỏ nhiều khớp hoặc xuất hiện hạt tophi vỡ chảy dịch.",
            2, new[] { 38, 24 }, new[] { 15, 16 }, "Cơ xương khớp", "Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Gout", "https://my.clevelandclinic.org/health/diseases/4755-gout", "Quốc tế"),
                new("Bệnh viện Quân y 175 TP.HCM", "https://benhvien175.vn/", "Bệnh viện")
            }),

        new(29, "coxuongkhop", "Cơ xương khớp", "Thoát vị đĩa đệm / Đau thần kinh tọa", "M51", "Thường gặp", 76, new DateTime(2026, 11, 28),
            "Nhân nhầy đĩa đệm cột sống thoát ra chèn ép rễ thần kinh, gây đau vùng thắt lưng lan xuống mông, đùi và cẳng chân kèm tê bì.",
            "Thoái hóa đĩa đệm, sai tư thế khi bê vác vật nặng hoặc chấn thương cột sống.",
            "Giữ tư thế lưng thẳng khi nâng vật nặng, tập vật lý trị liệu cột sống theo hướng dẫn.",
            "Tê yếu chân tiến triển nhanh hoặc rối loạn tiêu tiểu — cần đến ngay bệnh viện kiểm tra cấp cứu cột sống.",
            3, new[] { 39, 40, 24 }, new[] { 16, 1 }, "Cơ xương khớp", "Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM", "28/11/2026",
            new NguonThamKhaoUrl[]
            {
                new("Cleveland Clinic – Herniated Disk", "https://my.clevelandclinic.org/health/diseases/12768-herniated-disk", "Quốc tế"),
                new("Bệnh viện Quân y 175 TP.HCM", "https://benhvien175.vn/", "Bệnh viện"),
                new("Viện Y Dược học Dân tộc TP.HCM", "http://vienydhdt.gov.vn/vn/bac-si-chuyen-gia/noi-co-xuong-khop/le-ngoc-thanh/", "Bệnh viện")
            })
    };

    private static readonly DanhBaBenhVienItem[] DanhBaBenhVien =
    {
        // ==================== MIEN NAM (TP.HCM & MIEN TAY) ====================
        new(1, "Bệnh viện Chợ Rẫy", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Hô hấp · Tiêu hóa", "Miền Nam", "028 3855 4137", "https://bvchoray.vn/"),
        new(2, "Bệnh viện Đại học Y Dược TP.HCM", "Đa khoa · Tim mạch · Tiêu hóa · Hô hấp · Cơ xương khớp", "Miền Nam", "1900 7178", "https://www.bvdaihoc.com.vn/"),
        new(3, "Bệnh viện Nhân dân 115", "Đa khoa · Thần kinh – Đột quỵ · Tim mạch · Cơ xương khớp", "Miền Nam", "028 3865 2368", "https://benhviennhandan115.com/"),
        new(4, "Bệnh viện Nhân dân Gia Định", "Đa khoa · Tim mạch · Tiêu hóa · Hô hấp · Thần kinh – Đột quỵ", "Miền Nam", "028 3841 2692", "https://bvndgiadinh.org.vn/"),
        new(5, "Viện Tim TP.HCM", "Tim mạch", "Miền Nam", "028 3865 1586", "https://vientimtphcm.vn/"),
        new(6, "Bệnh viện Phạm Ngọc Thạch", "Hô hấp", "Miền Nam", "028 3855 0207", "https://bvpnt.org.vn/"),
        new(7, "Bệnh viện Chấn thương Chỉnh hình TP.HCM", "Cơ xương khớp", "Miền Nam", "028 3923 5791", "https://benhvienchanthuongchinhhinh.vn/"),
        new(8, "Bệnh viện Da liễu TP.HCM", "Da liễu", "Miền Nam", "028 3930 8131", "https://www.bvdl.org.vn/"),
        new(9, "Bệnh viện Bệnh Nhiệt đới TP.HCM", "Đa khoa · Hô hấp · Da liễu · Truyền nhiễm", "Miền Nam", "028 3923 5804", "https://bvbnd.vn/"),
        new(10, "Bệnh viện Bình Dân TP.HCM", "Tiêu hóa · Ngoại tổng quát", "Miền Nam", "1900 7123", "https://bvbinhdan.com.vn/"),
        new(11, "Bệnh viện Tai Mũi Họng TP.HCM", "Hô hấp · Tai Mũi Họng", "Miền Nam", "028 3931 7381", "https://taimuihongtphcm.vn/"),
        new(12, "Bệnh viện Quân y 175", "Đa khoa · Cơ xương khớp · Tim mạch · Thần kinh – Đột quỵ", "Miền Nam", "1900 1175", "https://benhvien175.vn/"),
        new(13, "Bệnh viện Thống Nhất TP.HCM", "Đa khoa · Tim mạch · Hô hấp · Cơ xương khớp", "Miền Nam", "028 3864 2142", "https://bvtn.org.vn/"),
        new(14, "Bệnh viện Từ Dũ", "Nhi – Sản", "Miền Nam", "028 5404 2829", "https://tudu.com.vn/"),
        new(15, "Bệnh viện Nhi Đồng 1", "Nhi – Sản · Hô hấp · Tiêu hóa", "Miền Nam", "1900 7289", "https://nhidong.org.vn/"),
        new(16, "Bệnh viện Đa khoa Tâm Anh TP.HCM", "Đa khoa · Tim mạch · Tiêu hóa · Cơ xương khớp · Da liễu", "Miền Nam", "028 7102 6789", "https://tamanhhospital.vn/"),
        new(27, "Bệnh viện Đa khoa Trung ương Cần Thơ", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Hô hấp · Tiêu hóa", "Miền Nam", "1900 2115", "https://bvtwct.vn/"),
        new(28, "Bệnh viện Đa khoa TP. Cần Thơ", "Đa khoa · Tiêu hóa · Cơ xương khớp · Tim mạch", "Miền Nam", "0292 3821 236", "https://bvcantho.vn/"),
        new(29, "Bệnh viện Đa khoa Trung tâm An Giang", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Hô hấp", "Miền Nam", "0296 3852 989", "https://bvag.com.vn/"),
        new(30, "Bệnh viện Đa khoa tỉnh Kiên Giang", "Đa khoa · Tim mạch · Tiêu hóa · Nhi – Sản", "Miền Nam", "0297 8552 002", "https://bvdkkiengiang.vn/"),
        new(31, "Bệnh viện Đa khoa Đồng Tháp", "Đa khoa · Hô hấp · Tiêu hóa · Cơ xương khớp", "Miền Nam", "1900 3367", "https://bvdkdt.dongthap.gov.vn/"),
        new(32, "Bệnh viện Đa khoa tỉnh Cà Mau", "Đa khoa · Hô hấp · Tiêu hóa · Nhi – Sản", "Miền Nam", "0290 3831 015", "https://bvdkcamau.vn/"),

        // ==================== MIEN BAC (HA NOI) ====================
        new(17, "Bệnh viện Bạch Mai", "Đa khoa · Hô hấp · Tim mạch · Thần kinh – Đột quỵ · Tiêu hóa", "Miền Bắc", "1900 888 866", "https://bachmai.gov.vn/"),
        new(18, "Bệnh viện Hữu nghị Việt Đức", "Đa khoa · Cơ xương khớp · Thần kinh – Đột quỵ · Tiêu hóa", "Miền Bắc", "1900 1902", "https://benhvienvietduc.org/"),
        new(19, "Bệnh viện TW Quân đội 108", "Đa khoa · Tim mạch · Cơ xương khớp · Thần kinh – Đột quỵ", "Miền Bắc", "096 775 1616", "https://www.benhvien108.vn/"),
        new(20, "Bệnh viện Phổi Trung ương", "Hô hấp", "Miền Bắc", "1900 3463", "https://benhvienphoitrunguong.vn/"),
        new(21, "Bệnh viện Da liễu Trung ương", "Da liễu", "Miền Bắc", "1900 6951", "https://dalieu.vn/"),
        new(22, "Bệnh viện Đại học Y Hà Nội", "Đa khoa · Tim mạch · Tiêu hóa · Cơ xương khớp", "Miền Bắc", "1900 6422", "http://benhviendaihocyhanoi.com/"),

        // ==================== MIEN TRUNG ====================
        new(23, "Bệnh viện Trung ương Huế", "Đa khoa · Tim mạch · Tiêu hóa · Thần kinh – Đột quỵ", "Miền Trung", "0234 382 2325", "https://bvtwhue.com.vn/"),
        new(24, "Bệnh viện Đà Nẵng", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Hô hấp", "Miền Trung", "0236 382 1118", "https://bvdn.danang.gov.vn/"),
        new(25, "Bệnh viện Trường ĐH Y – Dược Huế", "Đa khoa · Tiêu hóa · Cơ xương khớp · Da liễu", "Miền Trung", "0234 384 7146", "https://bvydhue.vn/"),
        new(26, "Bệnh viện Phụ sản – Nhi Đà Nẵng", "Nhi – Sản · Hô hấp", "Miền Trung", "0236 395 7777", "https://phusannhidanang.org.vn/"),
        new(33, "Bệnh viện Đa khoa tỉnh Khánh Hòa", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Cơ xương khớp", "Miền Trung", "0258 3822 175", "https://benhvienkhanhhoa.org.vn/"),
        new(34, "Bệnh viện Bình Định", "Đa khoa · Tim mạch · Tiêu hóa · Nhi – Sản", "Miền Trung", "1900 969 639", "https://benhvienbinhdinh.com.vn/"),
        new(35, "Bệnh viện Hữu nghị Đa khoa Nghệ An", "Đa khoa · Tim mạch · Thần kinh – Đột quỵ · Hô hấp", "Miền Trung", "1900 8082", "https://bvnghean.vn/"),
        new(36, "Bệnh viện Đa khoa tỉnh Thanh Hóa", "Đa khoa · Tim mạch · Tiêu hóa · Cơ xương khớp", "Miền Trung", "1900 1536", "https://bvdktinhthanhhoa.com.vn/"),
        new(37, "Bệnh viện Đa khoa tỉnh Quảng Nam", "Đa khoa · Hô hấp · Tiêu hóa · Da liễu", "Miền Trung", "0235 3851 429", "https://bvdkquangnam.vn/")
    };
}
