using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text.Json;
using HealthClient.Network;
using HealthShared;

namespace HealthClient.Services;

// ==================== DTO & STORE NOI BO PHIA CLIENT (KHONG SUA HEALTHSHARED) ====================

public sealed record LichSuPhienItem(
    string SessionId,
    DateTime ThoiGianDangNhap,
    string TenMay,
    string HeDieuHanh,
    string DiaChiIP,
    string TrangThai,
    bool LaThietBiNay);

public sealed record TaiKhoanPhienAdminItem(
    int UserId,
    string TenDangNhap,
    string HoTen,
    string VaiTro,
    DateTime HoatDongGanNhat,
    List<SessionInfoPayload> PhienOnline);

public sealed record DoctorSlotAdminItem(
    int BacSiId,
    string HoTen,
    string ChuyenKhoa,
    int? AssignedUserId,
    string AssignedUsername,
    string AssignedHoTen,
    string TrangThai);

public sealed record AuditLogClientItem(
    DateTime ThoiGian,
    string NguoiThucHien,
    string HanhDong,
    string DoiTuong,
    bool ThanhCong);

public sealed record LichNhacTaiKhamItem(
    long Id,
    DateTime ThoiGian,
    string TieuDe,
    string DiaDiem,
    bool DaThongBao,
    bool DaHoanThanh,
    string UserTenDangNhap = "",
    string HoTenUser = "",
    string CreatedByUsername = "",
    string NguonTao = "TuTao",
    string TenBacSi = "",
    string TrangThai = "SapToi",
    DateTime UpdatedAtUtc = default,
    bool DaBaoDenGio = false,
    bool DaBaoQuaGio = false,
    bool TatNhac = false);

public enum LoaiThongBaoCaNhan
{
    LichNhacMoi,
    DenGioTaiKham,
    BaoMatThietBi,
    HoSoSucKhoe,
    BaoLoiHoTro,
    TinNhanTuVan,
    KhanCap115
}

public sealed record ThongBaoCaNhanItem(
    string Id,
    string UserTenDangNhap,
    LoaiThongBaoCaNhan Loai,
    string TieuDe,
    string NoiDung,
    string? TenBacSi,
    DateTime ThoiGian,
    bool ChuaDoc,
    long? ReminderId = null,
    bool QuaGioHen = false,
    string? MaHanhDong = null);

public sealed record BaoDong115Item(
    long AlertId,
    int UserId,
    string TenDangNhap,
    string HoTen,
    string TrieuChung,
    int Muc,
    DateTime ThoiGian,
    string? NhomMau,
    string? DiUng,
    string? BenhNen,
    string? ThuocDangDung,
    string? SoDienThoaiNguoiThan,
    string? LienHeKhanCap,
    string? DiaChiHienTai,
    bool DaXuLy,
    string? PhanHoiAdmin = null,
    DateTime? ThoiGianPhanHoi = null);

public sealed record HoSoKhanCapUserItem(
    string TenDangNhap,
    string HoTen,
    string? NhomMau,
    string? DiUng,
    string? BenhNen,
    string? ThuocDangDung,
    string? SoDienThoaiNguoiThan,
    string? LienHeKhanCap,
    string? DiaChiHienTai,
    DateTime CapNhatLanCuoi);

public static class KhoHoSoKhanCapUser
{
    private static readonly Dictionary<string, HoSoKhanCapUserItem> _store = new(StringComparer.OrdinalIgnoreCase);

    static KhoHoSoKhanCapUser()
    {
        lock (_store)
        {
            if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo && !_store.ContainsKey("nguyenvana"))
            {
                _store["nguyenvana"] = new HoSoKhanCapUserItem(
                    "nguyenvana",
                    "Nguyễn Văn A",
                    "O+",
                    "Penicillin",
                    "Viêm dạ dày",
                    "Omeprazol 20mg",
                    "0901 234 567 (Mẹ)",
                    "0908 765 432",
                    "120 Nguyễn Văn Cừ, Q.5, TP.HCM",
                    DateTime.Now);
            }
        }
    }

    public static void LuuHoSo(HoSoKhanCapUserItem item)
    {
        if (string.IsNullOrWhiteSpace(item.TenDangNhap)) return;
        lock (_store)
        {
            _store[item.TenDangNhap.Trim()] = item;
        }
    }

    public static HoSoKhanCapUserItem? LayHoSo(string? tenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap)) return null;
        lock (_store)
        {
            return _store.TryGetValue(tenDangNhap.Trim(), out var item) ? item : null;
        }
    }

    public static bool XoaHoSo(string? tenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap)) return false;
        lock (_store)
        {
            return _store.Remove(tenDangNhap.Trim());
        }
    }

    public static bool CoThongTinLienHe(HoSoKhanCapUserItem? h) =>
        h != null &&
        (!string.IsNullOrWhiteSpace(h.SoDienThoaiNguoiThan) ||
         !string.IsNullOrWhiteSpace(h.LienHeKhanCap) ||
         !string.IsNullOrWhiteSpace(h.DiaChiHienTai));

    public static string CheThongTin(string? val, bool laSdt)
    {
        if (string.IsNullOrWhiteSpace(val)) return "Chưa có dữ liệu";
        string s = val.Trim();
        if (laSdt)
        {
            string digits = new string(s.Where(char.IsDigit).ToArray());
            if (digits.Length >= 7)
                return $"{digits[..4]}***{digits[^3..]}";
            if (s.Length >= 7)
                return $"{s[..4]}***{s[^3..]}";
        }
        return "***";
    }
}

public sealed record BaoLoiHoTroItem(
    long Id,
    string NguoiGui,
    string PhanLoai,
    string MoTa,
    string TenTep,
    string KichThuocText,
    DateTime ThoiGian,
    bool DaSua,
    string? DuongDanTep = null,
    string? PhanHoiAdmin = null,
    DateTime? ThoiGianPhanHoi = null);

public sealed record FaqHeThongItem(
    int Id,
    string Nhom,
    string CauHoi,
    string CauTraLoi,
    bool DongBoTrangDau = true);

public sealed record TinNhanTuVanItem(
    long Id,
    int DoctorId,
    string NguoiGui,
    bool TuBenhNhan,
    string NoiDung,
    DateTime ThoiGian,
    bool TinCho,
    PhieuKhaoSatNhanh? PhieuDinhKem = null);

public sealed record HoiThoaiBenhNhanItem(
    int UserId,
    string TenBenhNhan,
    string TenDangNhap,
    int DoctorId,
    string ChuyenKhoa,
    PhieuKhaoSatNhanh? PhieuKhaoSat,
    List<TinNhanTuVanItem> TinNhan,
    string? TaiKhoanBacSiPhuTrach = null);

public sealed record KetQuaGuiBaoLoi(
    bool ThanhCong,
    string ThongBao,
    bool TuServer);

public sealed record KetQuaAdminCrud(
    bool ThanhCong,
    string ThongBao,
    bool TuServer,
    int RecordId = 0);

// ==================== KHO TRANG THAI PHIEN CLIENT ====================

public sealed class KhoNhacTaiKham
{
    private readonly object _lock = new();
    private readonly List<LichNhacTaiKhamItem> _ds = new();
    private long _nextId = 1;
    private bool _cheDoDemo;

    public event Action? ThayDoi;

    public KhoNhacTaiKham(bool napDuLieuDemo)
    {
        _cheDoDemo = napDuLieuDemo;
        lock (_lock)
        {
            if (napDuLieuDemo)
                NapDuLieuMau_NoLock();
        }
    }

    public IReadOnlyList<LichNhacTaiKhamItem> DanhSach
    {
        get
        {
            lock (_lock)
            {
                return _ds.OrderBy(x => x.ThoiGian).ToList();
            }
        }
    }

    public void DatCheDoDemo(bool napDemo)
    {
        lock (_lock)
        {
            _cheDoDemo = napDemo;
            _ds.Clear();
            if (napDemo) NapDuLieuMau_NoLock();
        }
        ThayDoi?.Invoke();
    }

    public bool DongBoNeuCoThayDoiTuBenNgoai() => false;

    private void NapDuLieuMau_NoLock()
    {
        DateTime now = DateTime.Now;
        _ds.Add(new LichNhacTaiKhamItem(
            _nextId++, now.Date.AddDays(1).AddHours(8).AddMinutes(30),
            "Tái khám Nội tổng quát", "Bệnh viện Chợ Rẫy",
            false, false,
            "nguyenvana", "Nguyễn Văn A", "nguyenvana", "TuTao", "", "SapToi"));
        _ds.Add(new LichNhacTaiKhamItem(
            _nextId++, now.Date.AddDays(7).AddHours(9),
            "Kiểm tra lại dạ dày", "BV Đại học Y Dược TP.HCM",
            false, false,
            "nguyenvana", "Nguyễn Văn A", "bacsi01", "BacSiDat", "Bác sĩ tư vấn", "SapToi"));
    }

    public void ApDungPushTuServer(string action, LichNhacTaiKhamItem item)
    {
        if (item == null) return;
        DateTime tgLocal = UserProfileHistoryService.ChuanHoaGioDiaPhuong(item.ThoiGian);
        var normalized = item with { ThoiGian = tgLocal };
        lock (_lock)
        {
            int idx = _ds.FindIndex(x =>
                x.Id == normalized.Id ||
                (string.Equals(x.UserTenDangNhap, normalized.UserTenDangNhap, StringComparison.OrdinalIgnoreCase) &&
                 string.Equals(x.TieuDe, normalized.TieuDe, StringComparison.OrdinalIgnoreCase) &&
                 Math.Abs((x.ThoiGian - tgLocal).TotalMinutes) < 2 &&
                 !string.Equals(action, "Update", StringComparison.OrdinalIgnoreCase)));

            if (string.Equals(action, "Cancel", StringComparison.OrdinalIgnoreCase))
            {
                if (idx >= 0)
                    _ds[idx] = _ds[idx] with { DaThongBao = true, TrangThai = "DaHuy", UpdatedAtUtc = DateTime.UtcNow };
                else
                    _ds.Insert(0, normalized with { DaThongBao = true, TrangThai = "DaHuy" });
            }
            else if (idx >= 0)
            {
                _ds[idx] = normalized;
            }
            else
            {
                _ds.Insert(0, normalized);
            }

            if (normalized.Id >= _nextId) _nextId = normalized.Id + 1;
        }
        ThayDoi?.Invoke();
    }

    public void DongBoTuServer(IEnumerable<LichNhacTaiKhamItem> items, string? currentUsername, bool laBacSi)
    {
        if (items == null) return;
        var list = items.ToList();
        lock (_lock)
        {
            if (laBacSi)
            {
                _ds.RemoveAll(x => LaDoBacSiDat(x.NguonTao));
            }
            else if (!string.IsNullOrWhiteSpace(currentUsername))
            {
                string u = currentUsername.Trim();
                _ds.RemoveAll(x => string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) && x.Id >= 10_000);
            }

            foreach (var raw in list)
            {
                DateTime tgLocal = UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGian);
                var item = raw with { ThoiGian = tgLocal };
                if (laBacSi && !LaDoBacSiDat(item.NguonTao))
                    continue;
                if (!laBacSi && !string.IsNullOrWhiteSpace(currentUsername) &&
                    !string.Equals(item.UserTenDangNhap, currentUsername.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                int idx = _ds.FindIndex(x =>
                    x.Id == item.Id ||
                    (string.Equals(x.UserTenDangNhap, item.UserTenDangNhap, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(x.TieuDe, item.TieuDe, StringComparison.OrdinalIgnoreCase) &&
                     Math.Abs((x.ThoiGian - tgLocal).TotalMinutes) < 2));
                if (idx >= 0)
                    _ds[idx] = item;
                else
                    _ds.Add(item);
                if (item.Id >= _nextId) _nextId = item.Id + 1;
            }
            if (laBacSi)
                _ds.RemoveAll(x => !LaDoBacSiDat(x.NguonTao));
        }
        ThayDoi?.Invoke();
    }

    public static bool LaDoBacSiDat(string? nguonTao) =>
        string.Equals(nguonTao, "BacSi", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(nguonTao, "BacSiDat", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(nguonTao, "DoBacSiDat", StringComparison.OrdinalIgnoreCase);

    public List<LichNhacTaiKhamItem> LayTheoUser(string? userTenDangNhap)
    {
        lock (_lock)
        {
            IEnumerable<LichNhacTaiKhamItem> q;
            if (string.IsNullOrWhiteSpace(userTenDangNhap))
            {
                q = _ds;
            }
            else
            {
                string u = userTenDangNhap.Trim();
                q = _ds.Where(x => string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) ||
                                   (_cheDoDemo && string.IsNullOrEmpty(x.UserTenDangNhap)));
            }
            return q
                .OrderByDescending(x => x.UpdatedAtUtc == default ? DateTime.MinValue.AddTicks(x.Id) : x.UpdatedAtUtc)
                .ThenByDescending(x => x.Id)
                .ToList();
        }
    }

    public List<LichNhacTaiKhamItem> LayDoBacSiDat(string? doctorUsername)
    {
        lock (_lock)
        {
            string doc = doctorUsername?.Trim() ?? string.Empty;
            return _ds
                .Where(x => LaDoBacSiDat(x.NguonTao) &&
                            (string.IsNullOrEmpty(doc) ||
                             string.Equals(x.CreatedByUsername, doc, StringComparison.OrdinalIgnoreCase) ||
                             (_cheDoDemo && string.Equals(x.CreatedByUsername, "bacsi01", StringComparison.OrdinalIgnoreCase) && doc.StartsWith("bacsi", StringComparison.OrdinalIgnoreCase))))
                .OrderBy(x => x.ThoiGian)
                .ToList();
        }
    }

    public LichNhacTaiKhamItem Them(DateTime thoiGian, string tieuDe, string diaDiem) =>
        ThemChoUser(string.Empty, string.Empty, string.Empty, thoiGian, tieuDe, diaDiem, "TuTao", string.Empty);

    public LichNhacTaiKhamItem ThemChoUser(
        string userTenDangNhap,
        string hoTenUser,
        string createdByUsername,
        DateTime thoiGian,
        string tieuDe,
        string diaDiem,
        string nguonTao = "TuTao",
        string tenBacSi = "",
        long? fixedId = null)
    {
        LichNhacTaiKhamItem item;
        string nguon = LaDoBacSiDat(nguonTao)
            ? "BacSiDat"
            : (string.IsNullOrWhiteSpace(nguonTao) ? "TuTao" : nguonTao.Trim());
        lock (_lock)
        {
            long maxId = fixedId is > 0
                ? fixedId.Value
                : Math.Max(_nextId, (_ds.Count > 0 ? _ds.Max(x => x.Id) : 0) + 1);
            _nextId = Math.Max(_nextId, maxId + 1);
            item = new LichNhacTaiKhamItem(
                maxId,
                thoiGian,
                string.IsNullOrWhiteSpace(tieuDe) ? "Lịch tái khám" : tieuDe.Trim(),
                string.IsNullOrWhiteSpace(diaDiem) ? "Chưa có dữ liệu" : diaDiem.Trim(),
                false,
                false,
                userTenDangNhap?.Trim() ?? string.Empty,
                hoTenUser?.Trim() ?? string.Empty,
                createdByUsername?.Trim() ?? string.Empty,
                nguon,
                tenBacSi?.Trim() ?? string.Empty,
                "SapToi",
                UpdatedAtUtc: DateTime.UtcNow);
            int existIdx = _ds.FindIndex(x => x.Id == item.Id);
            if (existIdx >= 0) _ds[existIdx] = item;
            else _ds.Add(item);
        }
        ThayDoi?.Invoke();
        return item;
    }

    public bool CapNhatGioHen(long id, DateTime thoiGianMoi, string? tieuDeMoi = null, string? diaDiemMoi = null)
    {
        bool changed = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.Id == id);
            if (idx >= 0)
            {
                var cur = _ds[idx];
                DateTime tgLocal = thoiGianMoi.Kind switch
                {
                    DateTimeKind.Utc => thoiGianMoi.ToLocalTime(),
                    DateTimeKind.Local => thoiGianMoi,
                    _ => DateTime.SpecifyKind(thoiGianMoi, DateTimeKind.Local)
                };
                _ds[idx] = cur with
                {
                    ThoiGian = tgLocal,
                    TieuDe = string.IsNullOrWhiteSpace(tieuDeMoi) ? cur.TieuDe : tieuDeMoi.Trim(),
                    DiaDiem = string.IsNullOrWhiteSpace(diaDiemMoi) ? cur.DiaDiem : diaDiemMoi.Trim(),
                    DaThongBao = false,
                    DaBaoDenGio = false,
                    DaBaoQuaGio = false,
                    DaHoanThanh = false,
                    TrangThai = "SapToi",
                    UpdatedAtUtc = DateTime.UtcNow
                };
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
        return changed;
    }

    public void Xoa(long id)
    {
        bool changed;
        lock (_lock)
        {
            changed = _ds.RemoveAll(x => x.Id == id) > 0;
        }
        if (changed) ThayDoi?.Invoke();
    }

    public List<long> XoaTatCaCuaUser(string? userTenDangNhap)
    {
        var removedIds = new List<long>();
        lock (_lock)
        {
            for (int i = _ds.Count - 1; i >= 0; i--)
            {
                var x = _ds[i];
                if (LaDoBacSiDat(x.NguonTao))
                    continue; // Lich bac si dat chi bac si moi duoc huy/sua
                bool match = string.IsNullOrWhiteSpace(userTenDangNhap)
                    || string.Equals(x.UserTenDangNhap, userTenDangNhap.Trim(), StringComparison.OrdinalIgnoreCase)
                    || (_cheDoDemo && string.IsNullOrEmpty(x.UserTenDangNhap));
                if (match)
                {
                    removedIds.Add(x.Id);
                    _ds.RemoveAt(i);
                }
            }
        }
        if (removedIds.Count > 0) ThayDoi?.Invoke();
        return removedIds;
    }

    public void DatTatNhac(long id, bool tatNhac)
    {
        bool changed = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.Id == id);
            if (idx >= 0 && _ds[idx].TatNhac != tatNhac)
            {
                _ds[idx] = _ds[idx] with { TatNhac = tatNhac };
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public void DanhDauHoanThanh(long id) => DanhDauDaKham(id);

    public void DanhDauDaKham(long id)
    {
        bool changed = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.Id == id);
            if (idx >= 0)
            {
                _ds[idx] = _ds[idx] with { DaHoanThanh = true, DaThongBao = true, TrangThai = "DaKham" };
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public void HuyLich(long id)
    {
        bool changed = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.Id == id);
            if (idx >= 0)
            {
                _ds[idx] = _ds[idx] with { DaThongBao = true, TrangThai = "DaHuy" };
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public List<LichNhacTaiKhamItem> LayNhacDenHanVaDanhDau(DateTime now) =>
        LayNhacDenHanVaDanhDauTheoUser(null, now);

    public List<LichNhacTaiKhamItem> LayNhacDenHanVaDanhDauTheoUser(string? userTenDangNhap, DateTime now) =>
        LayNhacCanThongBaoTheoUser(userTenDangNhap, now).Select(x => x.Item).ToList();

    public List<(LichNhacTaiKhamItem Item, bool QuaGio)> LayNhacCanThongBaoTheoUser(string? userTenDangNhap, DateTime now)
    {
        var ketQua = new List<(LichNhacTaiKhamItem, bool)>();
        lock (_lock)
        {
            string u = userTenDangNhap?.Trim() ?? string.Empty;
            for (int i = 0; i < _ds.Count; i++)
            {
                var x = _ds[i];
                bool thuocUser = string.IsNullOrEmpty(u) ||
                                 string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) ||
                                 (_cheDoDemo && string.IsNullOrEmpty(x.UserTenDangNhap));
                if (!thuocUser || x.DaHoanThanh || x.TatNhac) continue;
                if (string.Equals(x.TrangThai, "DaHuy", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.TrangThai, "DaKham", StringComparison.OrdinalIgnoreCase))
                    continue;

                double phut = (now - x.ThoiGian).TotalMinutes;
                if (phut >= 0 && phut <= 15 && !x.DaBaoDenGio)
                {
                    var updated = x with { DaBaoDenGio = true, DaThongBao = true };
                    _ds[i] = updated;
                    ketQua.Add((updated, false));
                }
                else if (phut > 15 && !x.DaBaoQuaGio)
                {
                    var updated = x with { DaBaoQuaGio = true, DaThongBao = true };
                    _ds[i] = updated;
                    ketQua.Add((updated, true));
                }
            }
        }
        if (ketQua.Count > 0) ThayDoi?.Invoke();
        return ketQua;
    }
}

public sealed class KhoThongBaoCaNhan
{
    private readonly object _lock = new();
    private readonly List<ThongBaoCaNhanItem> _ds = new();
    private readonly HashSet<string> _dismissedIds = new(StringComparer.Ordinal);

    public event Action? ThayDoi;

    public KhoThongBaoCaNhan(bool napDuLieuDemo)
    {
        lock (_lock)
        {
            if (napDuLieuDemo)
            {
                _ds.Add(new ThongBaoCaNhanItem(
                    "cn-demo-1",
                    "nguyenvana",
                    LoaiThongBaoCaNhan.LichNhacMoi,
                    "Bác sĩ tư vấn vừa đặt lịch nhắc tái khám mới",
                    "Lịch hẹn: Kiểm tra lại dạ dày tại BV Đại học Y Dược TP.HCM lúc 09:00 ngày " + DateTime.Now.Date.AddDays(7).ToString("dd/MM/yyyy") + ".",
                    "Bác sĩ tư vấn",
                    DateTime.Now.AddMinutes(-20),
                    true,
                    2));
            }
        }
    }

    public bool DongBoNeuCoThayDoiTuBenNgoai() => false;

    public ThongBaoCaNhanItem Them(
        string userTenDangNhap,
        LoaiThongBaoCaNhan loai,
        string tieuDe,
        string noiDung,
        string? tenBacSi = null,
        DateTime? thoiGian = null,
        long? reminderId = null,
        bool quaGioHen = false,
        string? maHanhDong = null,
        string? fixedId = null)
    {
        var item = new ThongBaoCaNhanItem(
            string.IsNullOrWhiteSpace(fixedId) ? $"cn-{Guid.NewGuid():N}" : fixedId.Trim(),
            userTenDangNhap?.Trim() ?? string.Empty,
            loai,
            tieuDe,
            noiDung,
            string.IsNullOrWhiteSpace(tenBacSi) ? null : tenBacSi.Trim(),
            thoiGian ?? DateTime.Now,
            true,
            reminderId,
            quaGioHen,
            string.IsNullOrWhiteSpace(maHanhDong) ? null : maHanhDong.Trim());
        lock (_lock)
        {
            if (!string.IsNullOrWhiteSpace(fixedId) && _dismissedIds.Contains($"{item.UserTenDangNhap}:{item.Id}"))
                return item;
            DateTime tgItem = item.ThoiGian;
            bool daTonTai = _ds.Any(x =>
                string.Equals(x.UserTenDangNhap, item.UserTenDangNhap, StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(x.Id, item.Id, StringComparison.Ordinal) ||
                 (string.Equals(x.TieuDe, item.TieuDe, StringComparison.OrdinalIgnoreCase) &&
                  string.Equals(x.NoiDung, item.NoiDung, StringComparison.OrdinalIgnoreCase) &&
                  Math.Abs((x.ThoiGian - tgItem).TotalSeconds) <= 4)));
            if (daTonTai)
                return item;
            _ds.Insert(0, item);
        }
        ThayDoi?.Invoke();
        return item;
    }

    public void NapDongBoTuServer(IEnumerable<ThongBaoCaNhanItem> serverItems, string? currentUsername)
    {
        if (serverItems == null || string.IsNullOrWhiteSpace(currentUsername)) return;
        string u = currentUsername.Trim();
        bool changed = false;
        lock (_lock)
        {
            foreach (var raw in serverItems)
            {
                DateTime tgLocal = UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGian);
                var item = raw with { UserTenDangNhap = u, ThoiGian = tgLocal };
                if (_dismissedIds.Contains($"{u}:{item.Id}"))
                    continue;
                bool exists = _ds.Any(x =>
                    string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) &&
                    (string.Equals(x.Id, item.Id, StringComparison.Ordinal) ||
                     (string.Equals(x.TieuDe, item.TieuDe, StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(x.NoiDung, item.NoiDung, StringComparison.OrdinalIgnoreCase) &&
                      Math.Abs((x.ThoiGian - tgLocal).TotalSeconds) <= 10)));
                if (exists) continue;
                _ds.Add(item);
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public List<ThongBaoCaNhanItem> LayTheoUser(string? userTenDangNhap)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(userTenDangNhap))
                return new List<ThongBaoCaNhanItem>();
            string u = userTenDangNhap.Trim();
            return _ds
                .Where(x => string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.ThoiGian)
                .ToList();
        }
    }

    public int DemChuaDoc(string? userTenDangNhap)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(userTenDangNhap)) return 0;
            string u = userTenDangNhap.Trim();
            return _ds.Count(x => x.ChuaDoc && string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase));
        }
    }

    public void DanhDauDaDoc(string id)
    {
        bool changed = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.Id == id && x.ChuaDoc);
            if (idx >= 0)
            {
                _ds[idx] = _ds[idx] with { ChuaDoc = false };
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public void DanhDauDaDocTheoReminder(long reminderId)
    {
        bool changed = false;
        lock (_lock)
        {
            for (int i = 0; i < _ds.Count; i++)
            {
                if (_ds[i].ReminderId == reminderId && _ds[i].ChuaDoc)
                {
                    _ds[i] = _ds[i] with { ChuaDoc = false };
                    changed = true;
                }
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public void DanhDauTatCaDaDoc(string? userTenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(userTenDangNhap)) return;
        string u = userTenDangNhap.Trim();
        bool changed = false;
        lock (_lock)
        {
            for (int i = 0; i < _ds.Count; i++)
            {
                if (_ds[i].ChuaDoc && string.Equals(_ds[i].UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase))
                {
                    _ds[i] = _ds[i] with { ChuaDoc = false };
                    changed = true;
                }
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public bool Xoa(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        bool removed = false;
        lock (_lock)
        {
            foreach (var x in _ds.Where(x => string.Equals(x.Id, id, StringComparison.Ordinal)))
                _dismissedIds.Add($"{x.UserTenDangNhap}:{x.Id}");
            int count = _ds.RemoveAll(x => string.Equals(x.Id, id, StringComparison.Ordinal));
            if (count > 0)
                removed = true;
        }
        if (removed) ThayDoi?.Invoke();
        return removed;
    }

    public int XoaTatCaTheoUser(string? userTenDangNhap)
    {
        if (string.IsNullOrWhiteSpace(userTenDangNhap)) return 0;
        string u = userTenDangNhap.Trim();
        int removed = 0;
        lock (_lock)
        {
            foreach (var x in _ds.Where(x => string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase)))
                _dismissedIds.Add($"{u}:{x.Id}");
            removed = _ds.RemoveAll(x => string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase));
        }
        if (removed > 0) ThayDoi?.Invoke();
        return removed;
    }

    public bool CoMaHanhDong(string? userTenDangNhap, string maHanhDong)
    {
        if (string.IsNullOrWhiteSpace(userTenDangNhap) || string.IsNullOrWhiteSpace(maHanhDong))
            return false;
        string u = userTenDangNhap.Trim();
        string code = maHanhDong.Trim();
        lock (_lock)
        {
            return _ds.Any(x =>
                string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.MaHanhDong, code, StringComparison.OrdinalIgnoreCase));
        }
    }

    public int XoaTheoMaHanhDong(string? userTenDangNhap, string maHanhDong)
    {
        if (string.IsNullOrWhiteSpace(userTenDangNhap) || string.IsNullOrWhiteSpace(maHanhDong))
            return 0;
        string u = userTenDangNhap.Trim();
        string code = maHanhDong.Trim();
        int removed = 0;
        lock (_lock)
        {
            removed = _ds.RemoveAll(x =>
                string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.MaHanhDong, code, StringComparison.OrdinalIgnoreCase));
        }
        if (removed > 0) ThayDoi?.Invoke();
        return removed;
    }

    public List<ThongBaoCaNhanItem> LayNhacDenGioChuaXem(string? userTenDangNhap)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(userTenDangNhap)) return new List<ThongBaoCaNhanItem>();
            string u = userTenDangNhap.Trim();
            return _ds
                .Where(x => x.ChuaDoc &&
                            x.Loai == LoaiThongBaoCaNhan.DenGioTaiKham &&
                            string.Equals(x.UserTenDangNhap, u, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.ThoiGian)
                .ToList();
        }
    }
}

public sealed class KhoTramTruc115
{
    private readonly List<BaoDong115Item> _ds = new();
    public event Action? ThayDoi;
    public event Action<BaoDong115Item>? CoBaoDongMoi;

    public KhoTramTruc115(bool napDuLieuDemo)
    {
        if (napDuLieuDemo) NapMau();
    }

    public IReadOnlyList<BaoDong115Item> DanhSach =>
        _ds.OrderBy(x => x.DaXuLy).ThenByDescending(x => x.ThoiGian).ToList();

    public int SoChoXuLy => _ds.Count(x => !x.DaXuLy);

    public bool CoBaoDongDangMoCuaUser(int userId, string? tenDangNhap)
    {
        return _ds.Any(x => !x.DaXuLy &&
            ((userId > 0 && x.UserId == userId) ||
             (!string.IsNullOrWhiteSpace(tenDangNhap) &&
              string.Equals(x.TenDangNhap, tenDangNhap.Trim(), StringComparison.OrdinalIgnoreCase))));
    }

    public void NapMau()
    {
        if (_ds.Count > 0) return;
        _ds.Add(new BaoDong115Item(
            101,
            10,
            "nguyenvana",
            "Nguyễn Văn A",
            "Nôn ra máu",
            2,
            DateTime.Now.AddMinutes(-3),
            "O+",
            "Penicillin",
            "Viêm dạ dày",
            "Omeprazol 20mg",
            "0901 234 567 (Mẹ)",
            "0908 765 432",
            "120 Nguyễn Văn Cừ, Q.5, TP.HCM",
            false));
    }

    public void ThemTuPush(EmergencyPushPayload p)
    {
        DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(p.ThoiGian);
        var item = new BaoDong115Item(
            p.AlertId,
            p.UserId,
            p.TenDangNhap,
            p.HoTen,
            p.TrieuChung,
            p.Muc,
            local,
            p.NhomMau,
            p.DiUng,
            p.BenhNen,
            p.ThuocDangDung,
            p.SoDienThoaiNguoiThan,
            p.LienHeKhanCap,
            p.DiaChiHienTai,
            false);
        _ds.RemoveAll(x => x.AlertId == item.AlertId);
        _ds.Insert(0, item);
        KhoHoSoKhanCapUser.LuuHoSo(new HoSoKhanCapUserItem(
            item.TenDangNhap,
            item.HoTen,
            item.NhomMau,
            item.DiUng,
            item.BenhNen,
            item.ThuocDangDung,
            item.SoDienThoaiNguoiThan,
            item.LienHeKhanCap,
            item.DiaChiHienTai,
            local));
        CoBaoDongMoi?.Invoke(item);
        ThayDoi?.Invoke();
    }

    public void DanhDauDaXuLy(long alertId)
    {
        int idx = _ds.FindIndex(x => x.AlertId == alertId);
        if (idx < 0) return;
        _ds[idx] = _ds[idx] with { DaXuLy = true };
        ThayDoi?.Invoke();
    }

    public void GhiNhanPhanHoi(long alertId, string noiDung)
    {
        int idx = _ds.FindIndex(x => x.AlertId == alertId);
        if (idx < 0 || string.IsNullOrWhiteSpace(noiDung)) return;
        _ds[idx] = _ds[idx] with { PhanHoiAdmin = noiDung.Trim(), ThoiGianPhanHoi = DateTime.Now };
        ThayDoi?.Invoke();
    }

    public void DongBoTuServer(IEnumerable<BaoDong115Item> items)
    {
        if (items == null) return;
        foreach (var raw in items)
        {
            DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGian);
            DateTime? repLocal = raw.ThoiGianPhanHoi.HasValue
                ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGianPhanHoi.Value)
                : null;
            var item = raw with { ThoiGian = local, ThoiGianPhanHoi = repLocal };
            int idx = _ds.FindIndex(x => x.AlertId == item.AlertId);
            if (idx >= 0) _ds[idx] = item;
            else _ds.Add(item);

            var cu = KhoHoSoKhanCapUser.LayHoSo(item.TenDangNhap);
            var moi = new HoSoKhanCapUserItem(
                item.TenDangNhap,
                string.IsNullOrWhiteSpace(item.HoTen) ? (cu?.HoTen ?? item.TenDangNhap) : item.HoTen,
                string.IsNullOrWhiteSpace(item.NhomMau) ? cu?.NhomMau : item.NhomMau,
                string.IsNullOrWhiteSpace(item.DiUng) ? cu?.DiUng : item.DiUng,
                string.IsNullOrWhiteSpace(item.BenhNen) ? cu?.BenhNen : item.BenhNen,
                string.IsNullOrWhiteSpace(item.ThuocDangDung) ? cu?.ThuocDangDung : item.ThuocDangDung,
                string.IsNullOrWhiteSpace(item.SoDienThoaiNguoiThan) ? cu?.SoDienThoaiNguoiThan : item.SoDienThoaiNguoiThan,
                string.IsNullOrWhiteSpace(item.LienHeKhanCap) ? cu?.LienHeKhanCap : item.LienHeKhanCap,
                string.IsNullOrWhiteSpace(item.DiaChiHienTai) ? cu?.DiaChiHienTai : item.DiaChiHienTai,
                local);
            if (KhoHoSoKhanCapUser.CoThongTinLienHe(moi))
                KhoHoSoKhanCapUser.LuuHoSo(moi);
        }
        ThayDoi?.Invoke();
    }

    public void ApDungCapNhatServer(long alertId, bool daXuLy, string? phanHoi, DateTime? thoiGianPhanHoi)
    {
        int idx = _ds.FindIndex(x => x.AlertId == alertId);
        if (idx < 0) return;
        DateTime? repLocal = thoiGianPhanHoi.HasValue
            ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(thoiGianPhanHoi.Value)
            : _ds[idx].ThoiGianPhanHoi;
        _ds[idx] = _ds[idx] with
        {
            DaXuLy = daXuLy,
            PhanHoiAdmin = string.IsNullOrWhiteSpace(phanHoi) ? _ds[idx].PhanHoiAdmin : phanHoi.Trim(),
            ThoiGianPhanHoi = repLocal
        };
        ThayDoi?.Invoke();
    }
}

public sealed class KhoBaoLoiHoTro
{
    private readonly List<BaoLoiHoTroItem> _ds = new();
    private long _nextId = 1;

    public event Action? ThayDoi;

    public KhoBaoLoiHoTro(bool napDuLieuDemo)
    {
        if (napDuLieuDemo)
        {
            _ds.Add(new BaoLoiHoTroItem(_nextId++, "user01", "Báo lỗi", "Tìm từ khóa \"viêm họng\" hiển thị kết quả hơi chậm khi mới mở ứng dụng.", "anh_loi_tracuu.png", "412 KB", DateTime.Now.AddMinutes(-28), false));
            _ds.Add(new BaoLoiHoTroItem(_nextId++, "tranthib", "Ý tưởng / Góp ý", "Góp ý bổ sung thêm hướng dẫn sử dụng thẻ QR y tế cho người thân.", "Không có", "0 KB", DateTime.Now.AddHours(-2), true));
        }
    }

    public IReadOnlyList<BaoLoiHoTroItem> DanhSach =>
        _ds.OrderBy(x => x.DaSua).ThenByDescending(x => x.ThoiGian).ToList();

    public void Them(string nguoiGui, string phanLoai, string moTa, string tenTep, string kichThuocText, string? duongDan = null)
    {
        _ds.Insert(0, new BaoLoiHoTroItem(
            _nextId++,
            string.IsNullOrWhiteSpace(nguoiGui) ? "Người dùng" : nguoiGui.Trim(),
            phanLoai,
            moTa.Trim(),
            string.IsNullOrWhiteSpace(tenTep) ? "Không có" : tenTep,
            string.IsNullOrWhiteSpace(kichThuocText) ? "0 KB" : kichThuocText,
            DateTime.Now,
            false,
            duongDan));
        ThayDoi?.Invoke();
    }

    public void DanhDauDaSua(long id)
    {
        int idx = _ds.FindIndex(x => x.Id == id);
        if (idx < 0) return;
        _ds[idx] = _ds[idx] with { DaSua = true };
        ThayDoi?.Invoke();
    }

    public void GhiNhanPhanHoi(long id, string noiDung)
    {
        int idx = _ds.FindIndex(x => x.Id == id);
        if (idx < 0 || string.IsNullOrWhiteSpace(noiDung)) return;
        _ds[idx] = _ds[idx] with { PhanHoiAdmin = noiDung.Trim(), ThoiGianPhanHoi = DateTime.Now };
        ThayDoi?.Invoke();
    }

    public void ThemHoacCapNhatTuServer(BaoLoiHoTroItem raw)
    {
        if (raw == null) return;
        DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGian);
        DateTime? repLocal = raw.ThoiGianPhanHoi.HasValue
            ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGianPhanHoi.Value)
            : null;
        var item = raw with { ThoiGian = local, ThoiGianPhanHoi = repLocal };
        int idx = _ds.FindIndex(x =>
            x.Id == item.Id ||
            (string.Equals(x.NguoiGui, item.NguoiGui, StringComparison.OrdinalIgnoreCase) &&
             string.Equals(x.MoTa, item.MoTa, StringComparison.OrdinalIgnoreCase) &&
             Math.Abs((x.ThoiGian - local).TotalSeconds) <= 10));
        if (idx >= 0) _ds[idx] = item;
        else _ds.Insert(0, item);
        if (item.Id >= _nextId) _nextId = item.Id + 1;
        ThayDoi?.Invoke();
    }

    public void DongBoTuServer(IEnumerable<BaoLoiHoTroItem> items)
    {
        if (items == null) return;
        foreach (var raw in items)
        {
            DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGian);
            DateTime? repLocal = raw.ThoiGianPhanHoi.HasValue
                ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ThoiGianPhanHoi.Value)
                : null;
            var item = raw with { ThoiGian = local, ThoiGianPhanHoi = repLocal };
            int idx = _ds.FindIndex(x => x.Id == item.Id);
            if (idx >= 0) _ds[idx] = item;
            else _ds.Add(item);
            if (item.Id >= _nextId) _nextId = item.Id + 1;
        }
        ThayDoi?.Invoke();
    }
}

public sealed class KhoFaqHeThong
{
    private readonly List<FaqHeThongItem> _ds = new();
    private readonly HashSet<int> _dongBoTuServerIds = new();
    private int _nextId = 1;

    public event Action? ThayDoi;

    public KhoFaqHeThong()
    {
        NapMacDinhTheoMuc62();
    }

    public IReadOnlyList<FaqHeThongItem> DanhSach => _ds.ToList();

    private void NapMacDinhTheoMuc62()
    {
        const string TaiKhoan = "Tài khoản";
        const string TraCuu = "Tra cứu";
        const string BaoMat = "Bảo mật";
        const string KhanCap = "Khẩn cấp";
        const string LienHe = "Liên hệ - Góp ý";

        void Them(string nhom, string hoi, string dap) =>
            _ds.Add(new FaqHeThongItem(_nextId++, nhom, hoi, dap, true));

        Them(TaiKhoan, "Tôi có bắt buộc phải tạo tài khoản trước khi sử dụng không?",
            "Có. Lịch sử tra cứu và hồ sơ sức khỏe được lưu riêng theo từng tài khoản cá nhân nên bạn cần đăng ký và đăng nhập để sử dụng đầy đủ chức năng.");
        Them(TaiKhoan, "Nếu quên mật khẩu thì tôi khôi phục bằng cách nào?",
            "Tại màn hình Đăng nhập, nhấn vào \"Quên mật khẩu?\". Bạn nhập đúng Tên đăng nhập và Email đã đăng ký để nhận mã OTP 6 chữ số qua email đã đăng ký (có nút Dán mã nhanh), sau đó xác minh mã và đặt mật khẩu mới.");
        Them(TaiKhoan, "Mã OTP khôi phục mật khẩu có hiệu lực bao lâu và nhập sai nhiều lần thì sao?",
            "Mã OTP có hiệu lực 15 phút (có thể yêu cầu gửi lại sau 60 giây). Nếu nhập sai mã OTP đủ 5 lần, hệ thống tự hủy mã và tạm khóa yêu cầu xin mã mới trong 15 phút để bảo vệ tài khoản.");
        Them(TaiKhoan, "Một tài khoản được đăng nhập tối đa mấy thiết bị cùng lúc?",
            "Một tài khoản được đăng nhập đồng thời tối đa 5 thiết bị. Khi có máy mới đăng nhập, các máy đang mở sẽ nhận cảnh báo để bạn xác nhận hoặc đăng xuất thiết bị lạ; thiết bị thứ 6 sẽ bị từ chối cho tới khi bạn đăng xuất bớt một máy.");
        Them(TaiKhoan, "Tôi có thể xóa lịch sử tra cứu của mình không?",
            "Có. Bạn vào mục Lịch sử trên thanh menu trái sau khi đăng nhập để xem lại hoặc bấm \"Xóa lịch sử tra cứu\".");
        Them(TaiKhoan, "Tại sao khi đăng nhập lại báo \"Không kết nối được tới máy chủ\"?",
            "Lỗi này xảy ra khi máy chủ chưa khởi động hoặc kết nối mạng đang gián đoạn. Hãy kiểm tra lại đường truyền mạng và thử lại.");

        Them(TraCuu, "Làm thế nào để bỏ riêng từng điều kiện lọc khi tra cứu?",
            "Ngay bên dưới thanh bộ lọc, hệ thống luôn hiển thị rõ từng thẻ điều kiện đang áp dụng kèm dấu ✕ (ví dụ [Hô hấp ✕] [Sốt ✕]). Bạn chỉ cần bấm dấu ✕ trên thẻ muốn gỡ hoặc bấm \"Xóa lọc\" để bỏ toàn bộ.");
        Them(TraCuu, "Khảo sát sức khỏe nhanh có tự bật làm phiền khi tôi mới vào Tra cứu không?",
            "Không. Hệ thống không tự bật đè hộp thoại khi vào Tra cứu. Chỉ khi bạn tự bấm mục \"Khảo sát nhanh\" trên menu trái thì màn hình khảo sát 6 phần mới mở ra.");
        Them(TraCuu, "Bác sĩ có tự động thấy thông tin Khảo sát sức khỏe nhanh của tôi không?",
            "Không tự động gửi lén. Phiếu tóm tắt khảo sát nhanh chỉ được gửi tới bác sĩ khi bạn chủ động nhắn tin với bác sĩ hệ thống và để ô tích \"Đính kèm phiếu khảo sát nhanh\" ở trạng thái bật.");
        Them(TraCuu, "Dữ liệu bệnh lý và thuốc trong hệ thống lấy từ nguồn nào?",
            "Nội dung tham khảo được tổng hợp từ các tài liệu y khoa công khai uy tín như WHO, Bộ Y tế Việt Nam, MSD Manual và Cleveland Clinic, luôn ghi rõ nguồn và ngày truy cập.");
        Them(TraCuu, "Thông tin tra cứu và đối chiếu thuốc có thay thế kết luận của bác sĩ không?",
            "Không. Mọi kết quả chỉ là gợi ý tham khảo. Khi thiếu thông tin dị ứng trong hồ sơ, hệ thống luôn hiển thị \"Chưa có dữ liệu\" (tuyệt đối không tự kết luận an toàn).");

        Them(BaoMat, "Vì sao tôi bị tự động đăng xuất khi không sử dụng?",
            "Để bảo vệ tài khoản khi rời máy mà quên đăng xuất, ứng dụng đếm ngược 30 giây hỏi xác nhận sau thời gian nhàn rỗi bạn đã cài đặt (mặc định 15 phút, chỉnh được từ 1 phút đến 5 giờ trong Cài đặt).");
        Them(BaoMat, "Mật khẩu và thông tin đăng nhập được bảo vệ như thế nào?",
            "Mật khẩu được kiểm tra độ mạnh (8–64 ký tự, có chữ và số) và bảo vệ an toàn trước khi lưu. Khi dùng máy tính công cộng hoặc dùng chung, bạn nên bỏ tích \"Nhớ trên máy này\" để tự đăng xuất khi đóng ứng dụng.");
        Them(BaoMat, "Lịch sử tra cứu của tôi có bị chia sẻ cho bên thứ ba không?",
            "Không. Dữ liệu chỉ phục vụ trực tiếp cho trải nghiệm tra cứu của bạn trong ứng dụng và không chia sẻ cho bên thứ ba.");

        Them(KhanCap, "Hệ thống có tự động gọi cấp cứu 115 thay tôi không?",
            "Không. Hệ thống không tự quay số 115 và không định vị người dùng. Nút Khẩn cấp 115 chỉ mở hướng dẫn sơ cứu cơ bản, cung cấp mã QR thông tin y tế và gửi tín hiệu cảnh báo tới quản trị viên (tối đa 1 lần/phút) để bạn tự dùng điện thoại gọi 115.");
        Them(KhanCap, "Thẻ QR y tế chứa những thông tin gì?",
            "Thẻ QR y tế chỉ chứa các thông tin cấp cứu bạn tự chọn (Nhóm máu, Tiền sử dị ứng, Bệnh nền, Thuốc đang dùng / Liên hệ khẩn cấp) để nhân viên y tế quét nhanh, tuyệt đối không chứa tên đăng nhập hay mật khẩu.");

        Them(LienHe, "Tôi đang ngoại tuyến (offline) thì có nhận được thông báo hệ thống từ Admin không?",
            "Có. Thông báo quan trọng từ quản trị viên được lưu lại trên máy chủ và sẽ tự động hiển thị ngay sau khi bạn đăng nhập lại.");
        Them(LienHe, "Làm thế nào để gửi góp ý, báo lỗi hoặc đính kèm ảnh chụp màn hình?",
            "Sau khi đăng nhập, bạn bấm nút \"Báo lỗi\" ở góc trên bên phải hoặc thẻ \"Báo lỗi & Góp ý\" để chọn phân loại, nhập mô tả chi tiết và đính kèm ảnh chụp màn hình hoặc tài liệu (tối đa 5 MB).");
        Them(LienHe, "Tôi phát hiện thông tin bệnh lý hoặc thuốc chưa chính xác thì báo ở đâu?",
            "Bạn vui lòng mở mục Báo lỗi / Góp ý, chọn \"Khiếu nại nội dung\", ghi rõ tên bệnh hoặc thuốc và đính kèm tài liệu tham khảo (nếu có) để quản trị viên rà soát.");
        Them(LienHe, "Yêu cầu góp ý hoặc báo lỗi được tiếp nhận như thế nào?",
            "Mọi báo lỗi gửi từ ứng dụng được truyền an toàn tới mục Hỗ trợ hệ thống của Quản trị viên để theo dõi và cập nhật trạng thái xử lý.");

        // 6 FAQ mới giới thiệu các chức năng nâng cấp/bổ sung để demo
        Them(TraCuu, "Bác sĩ Tổng và Bác sĩ Chuyên khoa khác nhau thế nào khi nhắn tư vấn?",
            "Bác sĩ Tổng tiếp nhận các câu hỏi Tư vấn chung (tự động bật trạng thái Rảnh khi đăng nhập). Bác sĩ Chuyên khoa mặc định Bận khi hệ thống khởi động, tự bật Rảnh/Bận khi trực và chỉ xem được hội thoại thuộc đúng chuyên khoa của mình.");
        Them(TraCuu, "Mức độ khớp Ít/Vừa/Đủ và Cảnh báo Mức 0/1/2 khi tra cứu được tính ra sao?",
            "Tỷ lệ khớp r = x/y (x là số triệu chứng khớp, y là số triệu chứng của bệnh kẹp từ 1 đến 5) dùng để xếp nhóm Ít (< 50%), Vừa (50%–< 100%) và Đủ (≥ 100%). Riêng Cảnh báo Mức 0/1/2 lấy theo mức nguy hiểm cao nhất của triệu chứng liên quan (1 = cam đi khám sớm, 2 = đỏ cấp cứu).");
        Them(TaiKhoan, "Lịch tái khám do bác sĩ đặt và lịch nhắc tự tạo khác nhau điểm nào?",
            "Lịch tái khám do bác sĩ tạo để nhắc người bệnh theo lịch hẹn chuyên môn (chỉ bác sĩ sửa/hủy được); còn lịch nhắc cá nhân do chính người dùng tự đặt để tự ghi nhớ và toàn quyền chỉnh sửa hoặc tắt riêng trên tài khoản của mình.");
        Them(BaoMat, "Quản trị viên dùng Đăng xuất cưỡng bức thiết bị từ xa như thế nào?",
            "Trong mục Phiên toàn hệ thống, Quản trị viên xác thực bước 2 (mã PIN và lý do) rồi bấm Đăng xuất cưỡng bức. Máy chủ gửi thông báo FORCED_LOGOUT_NOTICE, ngắt socket TCP ngay lập tức và lưu lại vào Nhật ký thao tác (Audit Log).");
        Them(LienHe, "Chức năng hẹn giờ đăng bài ở Góc sức khỏe hoạt động ra sao?",
            "Bác sĩ hoặc Quản trị viên chọn Hẹn giờ đăng (chọn chính xác tới từng phút) kèm link nguồn https:// hợp lệ. Máy chủ chạy nền kiểm tra bài đến hạn mỗi 10 giây, tự chuyển sang Đã đăng và đẩy realtime cho mọi người dùng đang mở app.");
        Them(BaoMat, "Ứng dụng kết nối qua Internet tới máy chủ Azure có đảm bảo an toàn không?",
            "Có. Toàn bộ luồng giao tiếp TCP cổng 5000 giữa Client và máy chủ Azure được mã hóa bằng TLS 1.2/1.3 (SslStream) kèm ghim dấu vân tay chứng chỉ, còn SQL Server đóng kín cổng 1433 nội bộ trên máy ảo.");
    }

    public FaqHeThongItem ThemMoi(string nhom, string cauHoi, string cauTraLoi, bool dongBoTrangDau = true)
    {
        var item = new FaqHeThongItem(_nextId++, nhom.Trim(), cauHoi.Trim(), cauTraLoi.Trim(), dongBoTrangDau);
        _ds.Insert(0, item);
        ThayDoi?.Invoke();
        return item;
    }

    public bool CapNhat(int id, string nhom, string cauHoi, string cauTraLoi, bool dongBoTrangDau)
    {
        int idx = _ds.FindIndex(x => x.Id == id);
        if (idx < 0) return false;
        _ds[idx] = new FaqHeThongItem(id, nhom.Trim(), cauHoi.Trim(), cauTraLoi.Trim(), dongBoTrangDau);
        ThayDoi?.Invoke();
        return true;
    }

    public bool Xoa(int id)
    {
        int removed = _ds.RemoveAll(x => x.Id == id);
        if (removed > 0) ThayDoi?.Invoke();
        return removed > 0;
    }

    public void ApDungDongBoServer(IEnumerable<FaqHeThongItem>? upserts, IEnumerable<int>? deletedIds)
    {
        bool changed = false;
        if (deletedIds != null)
        {
            var delSet = new HashSet<int>(deletedIds);
            if (delSet.Count > 0 && _ds.RemoveAll(x => delSet.Contains(x.Id)) > 0)
                changed = true;
        }
        if (upserts != null)
        {
            foreach (var item in upserts)
            {
                string normQ = item.CauHoi.Trim();
                int sameQIdx = _ds.FindIndex(x => string.Equals(x.CauHoi.Trim(), normQ, StringComparison.OrdinalIgnoreCase));
                int sameIdIdx = _ds.FindIndex(x => x.Id == item.Id);

                if (sameIdIdx >= 0 && sameIdIdx != sameQIdx)
                {
                    var displaced = _ds[sameIdIdx];
                    if (sameQIdx < 0 && _dongBoTuServerIds.Contains(item.Id))
                    {
                        _ds[sameIdIdx] = item;
                        _dongBoTuServerIds.Add(item.Id);
                        if (item.Id >= _nextId) _nextId = item.Id + 1;
                        changed = true;
                        continue;
                    }

                    // Tránh đè mất câu FAQ mặc định cục bộ khi ID trên DB khác thứ tự.
                    int reassignedId = _nextId++;
                    _ds[sameIdIdx] = displaced with { Id = reassignedId };
                }

                if (sameQIdx >= 0)
                    _ds[sameQIdx] = item;
                else
                    _ds.Insert(0, item);

                _dongBoTuServerIds.Add(item.Id);
                if (item.Id >= _nextId) _nextId = item.Id + 1;
                changed = true;
            }
        }
        if (changed) ThayDoi?.Invoke();
    }
}

public sealed class KhoChatBacSi
{
    private readonly object _lock = new();
    private readonly List<HoiThoaiBenhNhanItem> _hopThuBacSiAdmin = new();
    private long _nextMsgId = 1;

    public bool TrangThaiBacSiCuaToiRanh { get; set; } = false;
    public event Action? ThayDoi;

    public KhoChatBacSi(bool napDuLieuDemo)
    {
        lock (_lock)
        {
            if (napDuLieuDemo)
                NapDuLieuDemo();
        }
    }

    public bool DongBoNeuCoThayDoiTuBenNgoai() => false;

    private void NapDuLieuDemo()
    {
        var phieuMau = new PhieuKhaoSatNhanh
        {
            SurveyId = 1,
            GioiTinh = "Nam",
            NamSinh = 1998,
            ChieuCaoCm = 168,
            CanNangKg = 62,
            MaNhomCoQuan = "tieuhoa",
            TenNhomCoQuan = "Tiêu hóa",
            TrieuChungIds = new[] { 10, 11 },
            TenTrieuChungChon = new[] { "Đau bụng", "Buồn nôn / Ói", "Sốt" },
            NhietDoC = 38.2m,
            ThoiGianKeoDai = "1–3 ngày",
            MucDoKhoChiu = "Vừa",
            BenhNenChon = new[] { "Dạ dày – tá tràng" },
            ThuocDangDung = "Omeprazol 20mg",
            DiUngThuoc = "Penicillin",
            HutThuocLa = "Không",
            RuouBia = "Thỉnh thoảng",
            GhiChuThem = "Tối qua có ăn hải sản ở quán gần nhà.",
            GoiYThamKhao = "Ngộ độc thực phẩm (gợi ý tham khảo)",
            ThoiDiemTao = new DateTime(2026, 12, 5, 18, 20, 0)
        };

        _hopThuBacSiAdmin.Add(new HoiThoaiBenhNhanItem(
            10,
            "Nguyễn Văn A",
            "nguyenvana",
            100,
            "Tiêu hóa – Gan mật",
            phieuMau,
            new List<TinNhanTuVanItem>
            {
                new(_nextMsgId++, 100, "Nguyễn Văn A", true,
                    "Em xin hỏi triệu chứng buồn nôn và sốt nhẹ sau khi ăn hải sản có cần đi nội soi dạ dày ngay không ạ?",
                    new DateTime(2026, 12, 5, 18, 25, 0), true, phieuMau)
            },
            null));

        _hopThuBacSiAdmin.Add(new HoiThoaiBenhNhanItem(
            11,
            "Trần Thị B",
            "tranthib",
            99,
            "Hô hấp",
            null,
            new List<TinNhanTuVanItem>
            {
                new(_nextMsgId++, 99, "Trần Thị B", true,
                    "Bác sĩ cho em hỏi ho khan kéo dài 4 ngày kèm rát họng nên theo dõi dấu hiệu nào để đi khám ạ?",
                    new DateTime(2026, 12, 5, 17, 40, 0), false, null)
            },
            null));
    }

    public IReadOnlyList<TinNhanTuVanItem> LayTinVoiBacSi(int doctorId, string? userTenDangNhap = null)
    {
        lock (_lock)
        {
            string u = (userTenDangNhap ?? string.Empty).Trim();
            var conv = !string.IsNullOrEmpty(u)
                ? _hopThuBacSiAdmin.FirstOrDefault(x =>
                    x.DoctorId == doctorId &&
                    string.Equals(x.TenDangNhap, u, StringComparison.OrdinalIgnoreCase))
                : _hopThuBacSiAdmin.FirstOrDefault(x => x.DoctorId == doctorId);
            return conv != null ? conv.TinNhan.ToList() : new List<TinNhanTuVanItem>();
        }
    }

    public IReadOnlyList<HoiThoaiBenhNhanItem> LayHopThuChoBacSi(string? doctorUsername = null)
    {
        lock (_lock)
        {
            string docUser = (doctorUsername ?? string.Empty).Trim();
            return _hopThuBacSiAdmin
                .Where(x => string.IsNullOrWhiteSpace(x.TaiKhoanBacSiPhuTrach) ||
                            string.IsNullOrEmpty(docUser) ||
                            string.Equals(x.TaiKhoanBacSiPhuTrach, docUser, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.TinNhan.LastOrDefault()?.ThoiGian ?? DateTime.MinValue)
                .ToList();
        }
    }

    public void ThemTinBenhNhanGui(int doctorId, string tenBenhNhan, string noiDung, bool tinCho, PhieuKhaoSatNhanh? phieu)
        => ThemTinBenhNhanGui(doctorId, "Tư vấn chung", 0, tenBenhNhan, tenBenhNhan, noiDung, tinCho, phieu, null);

    public void ThemTinBenhNhanGui(
        int doctorId,
        string chuyenKhoa,
        int userId,
        string tenDangNhap,
        string tenBenhNhan,
        string noiDung,
        bool tinCho,
        PhieuKhaoSatNhanh? phieu,
        string? taiKhoanPhuTrach = null)
    {
        string userKey = string.IsNullOrWhiteSpace(tenDangNhap) ? tenBenhNhan.Trim() : tenDangNhap.Trim();
        string displayName = string.IsNullOrWhiteSpace(tenBenhNhan) ? userKey : tenBenhNhan.Trim();
        string specialty = string.IsNullOrWhiteSpace(chuyenKhoa) ? "Tư vấn chung" : chuyenKhoa.Trim();
        string? assignee = string.IsNullOrWhiteSpace(taiKhoanPhuTrach) ? null : taiKhoanPhuTrach.Trim();

        lock (_lock)
        {
            int idx = _hopThuBacSiAdmin.FindIndex(x =>
                x.DoctorId == doctorId &&
                string.Equals(x.TenDangNhap, userKey, StringComparison.OrdinalIgnoreCase));

            var tinMoi = new TinNhanTuVanItem(_nextMsgId++, doctorId, displayName, true, noiDung, DateTime.Now, tinCho, phieu);
            if (idx >= 0)
            {
                var cu = _hopThuBacSiAdmin[idx];
                bool trungTin = cu.TinNhan.Any(m =>
                    m.TuBenhNhan &&
                    string.Equals(m.NoiDung.Trim(), noiDung.Trim(), StringComparison.Ordinal) &&
                    Math.Abs((m.ThoiGian - tinMoi.ThoiGian).TotalSeconds) <= 8);
                var updatedMsgs = trungTin
                    ? cu.TinNhan
                    : new List<TinNhanTuVanItem>(cu.TinNhan) { tinMoi };
                _hopThuBacSiAdmin[idx] = cu with
                {
                    UserId = userId > 0 ? userId : cu.UserId,
                    TenBenhNhan = displayName,
                    ChuyenKhoa = specialty,
                    PhieuKhaoSat = phieu ?? cu.PhieuKhaoSat,
                    TinNhan = updatedMsgs,
                    TaiKhoanBacSiPhuTrach = assignee ?? cu.TaiKhoanBacSiPhuTrach
                };
            }
            else
            {
                int safeUid = userId > 0 ? userId : Math.Max(100, _hopThuBacSiAdmin.Count + 100);
                _hopThuBacSiAdmin.Insert(0, new HoiThoaiBenhNhanItem(
                    safeUid,
                    displayName,
                    userKey,
                    doctorId,
                    specialty,
                    phieu,
                    new List<TinNhanTuVanItem> { tinMoi },
                    assignee));
            }
        }
        ThayDoi?.Invoke();
    }

    public void ThemTinTuServerPush(int doctorId, string nguoiGui, string noiDung, DateTime thoiGian, string? userTenDangNhap = null) =>
        ThemHoacCapNhatTinServer(null, doctorId, "Tư vấn chung", 0, userTenDangNhap, userTenDangNhap, nguoiGui, false, noiDung, thoiGian, false, null);

    public void ThemHoacCapNhatTinServer(
        long? tinNhanId,
        int doctorId,
        string? chuyenKhoa,
        int userId,
        string? userTenDangNhap,
        string? hoTenBenhNhan,
        string nguoiGui,
        bool laBenhNhan,
        string noiDung,
        DateTime thoiGian,
        bool tinCho,
        PhieuKhaoSatNhanh? phieu)
    {
        if (string.IsNullOrWhiteSpace(noiDung)) return;
        DateTime localTime = UserProfileHistoryService.ChuanHoaGioDiaPhuong(thoiGian);
        string u = (userTenDangNhap ?? string.Empty).Trim();
        string hoTenBn = string.IsNullOrWhiteSpace(hoTenBenhNhan)
            ? (string.IsNullOrEmpty(u) ? (laBenhNhan ? nguoiGui : "Người dùng") : u)
            : hoTenBenhNhan.Trim();
        string specialty = string.IsNullOrWhiteSpace(chuyenKhoa) ? "Tư vấn chung" : chuyenKhoa.Trim();
        string cleanNoiDung = noiDung.Trim();

        lock (_lock)
        {
            int idx = !string.IsNullOrEmpty(u)
                ? _hopThuBacSiAdmin.FindIndex(x =>
                    x.DoctorId == doctorId &&
                    string.Equals(x.TenDangNhap, u, StringComparison.OrdinalIgnoreCase))
                : _hopThuBacSiAdmin.FindIndex(x => x.DoctorId == doctorId);

            if (idx < 0 && userId > 0)
            {
                idx = _hopThuBacSiAdmin.FindIndex(x => x.DoctorId == doctorId && x.UserId == userId);
            }

            long assignedId = tinNhanId is > 0 ? tinNhanId.Value : _nextMsgId++;
            if (assignedId >= _nextMsgId) _nextMsgId = assignedId + 1;
            var msg = new TinNhanTuVanItem(assignedId, doctorId, nguoiGui, laBenhNhan, cleanNoiDung, localTime, tinCho, phieu);

            if (idx >= 0)
            {
                var cu = _hopThuBacSiAdmin[idx];
                bool daCo = cu.TinNhan.Any(m =>
                    (tinNhanId is > 0 && m.Id == tinNhanId.Value) ||
                    (m.TuBenhNhan == laBenhNhan &&
                     string.Equals(m.NoiDung.Trim(), cleanNoiDung, StringComparison.Ordinal) &&
                     Math.Abs((m.ThoiGian - localTime).TotalSeconds) <= 8));
                if (!daCo)
                {
                    var updatedMsgs = new List<TinNhanTuVanItem>(cu.TinNhan) { msg };
                    updatedMsgs = updatedMsgs.OrderBy(m => m.ThoiGian).ThenBy(m => m.Id).ToList();
                    _hopThuBacSiAdmin[idx] = cu with
                    {
                        UserId = userId > 0 ? userId : cu.UserId,
                        TenBenhNhan = !string.IsNullOrWhiteSpace(hoTenBenhNhan) ? hoTenBn : cu.TenBenhNhan,
                        ChuyenKhoa = cu.ChuyenKhoa == "Tư vấn chung" ? specialty : cu.ChuyenKhoa,
                        PhieuKhaoSat = phieu ?? cu.PhieuKhaoSat,
                        TinNhan = updatedMsgs
                    };
                }
                else
                {
                    if (phieu != null && cu.PhieuKhaoSat == null)
                        _hopThuBacSiAdmin[idx] = cu with { PhieuKhaoSat = phieu };
                    return;
                }
            }
            else
            {
                string userKey = string.IsNullOrEmpty(u) ? (userId > 0 ? $"uid_{userId}" : "user") : u;
                _hopThuBacSiAdmin.Insert(0, new HoiThoaiBenhNhanItem(
                    userId > 0 ? userId : 0,
                    hoTenBn,
                    userKey,
                    doctorId,
                    specialty,
                    phieu,
                    new List<TinNhanTuVanItem> { msg },
                    null));
            }
        }
        ThayDoi?.Invoke();
    }

    public void DongBoDanhSachTuServer(IEnumerable<(long TinNhanId, int DoctorId, string ChuyenKhoa, int UserId, string TenDangNhap, string HoTenBenhNhan, string NguoiGui, bool LaBenhNhan, string NoiDung, DateTime ThoiGian, bool TinCho, PhieuKhaoSatNhanh? Phieu)> items)
    {
        if (items == null) return;
        bool anyAdded = false;
        lock (_lock)
        {
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.NoiDung)) continue;
                DateTime localTime = UserProfileHistoryService.ChuanHoaGioDiaPhuong(it.ThoiGian);
                string u = (it.TenDangNhap ?? string.Empty).Trim();
                int idx = _hopThuBacSiAdmin.FindIndex(x =>
                    x.DoctorId == it.DoctorId &&
                    (string.Equals(x.TenDangNhap, u, StringComparison.OrdinalIgnoreCase) || (it.UserId > 0 && x.UserId == it.UserId)));

                long id = it.TinNhanId > 0 ? it.TinNhanId : _nextMsgId++;
                if (id >= _nextMsgId) _nextMsgId = id + 1;
                string cleanNoiDung = it.NoiDung.Trim();
                var msg = new TinNhanTuVanItem(id, it.DoctorId, it.NguoiGui, it.LaBenhNhan, cleanNoiDung, localTime, it.TinCho, it.Phieu);

                if (idx >= 0)
                {
                    var cu = _hopThuBacSiAdmin[idx];
                    bool daCo = cu.TinNhan.Any(m =>
                        (it.TinNhanId > 0 && m.Id == it.TinNhanId) ||
                        (m.TuBenhNhan == it.LaBenhNhan &&
                         string.Equals(m.NoiDung.Trim(), cleanNoiDung, StringComparison.Ordinal) &&
                         Math.Abs((m.ThoiGian - localTime).TotalSeconds) <= 8));
                    if (daCo) continue;
                    var updated = new List<TinNhanTuVanItem>(cu.TinNhan) { msg }
                        .OrderBy(m => m.ThoiGian)
                        .ThenBy(m => m.Id)
                        .ToList();
                    _hopThuBacSiAdmin[idx] = cu with
                    {
                        UserId = it.UserId > 0 ? it.UserId : cu.UserId,
                        TenBenhNhan = string.IsNullOrWhiteSpace(it.HoTenBenhNhan) ? cu.TenBenhNhan : it.HoTenBenhNhan,
                        ChuyenKhoa = string.IsNullOrWhiteSpace(it.ChuyenKhoa) ? cu.ChuyenKhoa : it.ChuyenKhoa,
                        PhieuKhaoSat = it.Phieu ?? cu.PhieuKhaoSat,
                        TinNhan = updated
                    };
                    anyAdded = true;
                }
                else
                {
                    string userKey = string.IsNullOrEmpty(u) ? $"uid_{it.UserId}" : u;
                    _hopThuBacSiAdmin.Insert(0, new HoiThoaiBenhNhanItem(
                        it.UserId,
                        string.IsNullOrWhiteSpace(it.HoTenBenhNhan) ? userKey : it.HoTenBenhNhan,
                        userKey,
                        it.DoctorId,
                        string.IsNullOrWhiteSpace(it.ChuyenKhoa) ? "Tư vấn chung" : it.ChuyenKhoa,
                        it.Phieu,
                        new List<TinNhanTuVanItem> { msg },
                        null));
                    anyAdded = true;
                }
            }
        }
        if (anyAdded) ThayDoi?.Invoke();
    }

    public void BacSiTraLoiBenhNhan(int userId, string tenBacSi, string noiDung)
    {
        lock (_lock)
        {
            int idx = _hopThuBacSiAdmin.FindIndex(x => x.UserId == userId);
            if (idx < 0) return;
            var cu = _hopThuBacSiAdmin[idx];
            DateTime now = DateTime.Now;
            if (cu.TinNhan.Any(m => !m.TuBenhNhan && string.Equals(m.NoiDung.Trim(), noiDung.Trim(), StringComparison.Ordinal) && Math.Abs((m.ThoiGian - now).TotalSeconds) <= 8))
                return;
            var updatedMsgs = new List<TinNhanTuVanItem>(cu.TinNhan)
            {
                new(_nextMsgId++, cu.DoctorId, tenBacSi, false, noiDung, now, false, null)
            };
            _hopThuBacSiAdmin[idx] = cu with { TinNhan = updatedMsgs };
        }
        ThayDoi?.Invoke();
    }

    public void BacSiTraLoiBenhNhan(string userTenDangNhap, int doctorId, string tenBacSi, string noiDung)
    {
        lock (_lock)
        {
            string u = (userTenDangNhap ?? string.Empty).Trim();
            int idx = _hopThuBacSiAdmin.FindIndex(x =>
                x.DoctorId == doctorId &&
                string.Equals(x.TenDangNhap, u, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
                idx = _hopThuBacSiAdmin.FindIndex(x => string.Equals(x.TenDangNhap, u, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return;
            var cu = _hopThuBacSiAdmin[idx];
            DateTime now = DateTime.Now;
            if (cu.TinNhan.Any(m => !m.TuBenhNhan && string.Equals(m.NoiDung.Trim(), noiDung.Trim(), StringComparison.Ordinal) && Math.Abs((m.ThoiGian - now).TotalSeconds) <= 8))
                return;
            var updatedMsgs = new List<TinNhanTuVanItem>(cu.TinNhan)
            {
                new(_nextMsgId++, cu.DoctorId, tenBacSi, false, noiDung, now, false, null)
            };
            _hopThuBacSiAdmin[idx] = cu with { TinNhan = updatedMsgs };
        }
        ThayDoi?.Invoke();
    }
}

// ==================== DICH VU MANG CLIENT MO RONG ====================

public sealed class SessionClientService
{
    public bool LanCuoiBiMatPhien { get; private set; }

    private readonly List<LichSuPhienItem> _lichSuPhien = new();
    private readonly List<AuditLogClientItem> _auditLogs = new();
    private readonly List<AuditLogClientItem> _unsyncedAuditLogs = new();
    private readonly object _auditLock = new();
    private readonly List<TaiKhoanPhienAdminItem> _dsAdminMau = new();

    public SessionClientService()
    {
        DamBaoDuLieuMauNeuBatDemo();
    }

    private void DamBaoDuLieuMauNeuBatDemo()
    {
        if (!HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo || _dsAdminMau.Count > 0)
            return;

        _auditLogs.Add(new AuditLogClientItem(DateTime.Now.AddMinutes(-42), "admin01", "Đăng xuất cưỡng bức", "nguyenvana - PC-TRAM-02", true));
        _auditLogs.Add(new AuditLogClientItem(DateTime.Now.AddHours(-2), "admin01", "Gửi thông báo hệ thống", "Cảnh báo thời tiết giao mùa", true));

        _dsAdminMau.Add(new TaiKhoanPhienAdminItem(
            10, "nguyenvana", "Nguyễn Văn A", "User", DateTime.Now.AddMinutes(-2),
            new List<SessionInfoPayload>
            {
                new("sess-1", Environment.MachineName, "Windows 11", "192.168.1.20", DateTime.Now.AddHours(-1), false),
                new("sess-2", "PC-TRAM-02", "Windows 10", "192.168.1.35", DateTime.Now.AddMinutes(-12), false)
            }));
        _dsAdminMau.Add(new TaiKhoanPhienAdminItem(
            11, "tranthib", "Trần Thị B", "User", DateTime.Now.AddMinutes(-18),
            new List<SessionInfoPayload>
            {
                new("sess-3", "LAPTOP-TRANG", "Windows 11", "192.168.1.41", DateTime.Now.AddMinutes(-18), false)
            }));
        _dsAdminMau.Add(new TaiKhoanPhienAdminItem(
            12, "lepvc", "Lê Phước Vĩnh C", "User", DateTime.Now.AddDays(-1),
            new List<SessionInfoPayload>()));
    }

    public void GhiNhanPhienDangNhapHienTai(string tenMay, string os, string ip = "127.0.0.1")
    {
        _lichSuPhien.RemoveAll(x => x.LaThietBiNay);
        _lichSuPhien.Insert(0, new LichSuPhienItem(
            "current",
            DateTime.Now,
            tenMay,
            ChuanHoaOs(os),
            ip,
            "Đang hoạt động",
            true));
    }

    public void GhiNhanDangXuatHienTai()
    {
        for (int i = 0; i < _lichSuPhien.Count; i++)
        {
            if (_lichSuPhien[i].LaThietBiNay)
                _lichSuPhien[i] = _lichSuPhien[i] with { TrangThai = "Đã thoát", LaThietBiNay = false };
        }
    }

    public static string ChuanHoaOs(string? os)
    {
        if (string.IsNullOrWhiteSpace(os)) return "Windows";
        if (os.Contains("10.0.2", StringComparison.Ordinal)) return "Windows 11";
        if (os.Contains("10.0.1", StringComparison.Ordinal)) return "Windows 10";
        return os.Trim();
    }

    // Quản lý phiên: hỏi Server danh sách thiết bị đang online (LIST_SESSIONS: User xem máy mình, Admin xem mọi máy).
    public async Task<(bool TuServer, string ThongBao, List<SessionInfoPayload> DanhSach)> LayDanhSachPhienAsync(
        int? targetUserId = null, bool cheDoCapture = false, int toiDaThietBi = 5, CancellationToken ct = default)
    {
        if (!cheDoCapture && !HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo && TcpClientHelper.Shared.DangNoi)
        {
            string? payload = targetUserId.HasValue
                ? ProtocolHelper.SerializeData(new ListSessionsRequestPayload(targetUserId.Value))
                : null;
            // Chuyển ListSessionsRequestPayload thành JSON (nếu Admin xem tài khoản khác) rồi gửi LIST_SESSIONS qua TCP/TLS.
            BaseResponse? resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
                SessionCommands.ListSessions, payload, ct, TimeSpan.FromSeconds(4));

            if (resp != null)
            {
                if (resp.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(resp.Payload))
                {
                    try
                    {
                        var list = ProtocolHelper.DeserializeData<List<SessionInfoPayload>>(resp.Payload);
                        if (list != null)
                            return (true, resp.Message, list);
                    }
                    catch (JsonException) { }
                }
                string msgErr = resp.Status == ErrorCode.Unauthorized
                    ? "Phiên làm việc hiện tại cần xác thực lại."
                    : (string.IsNullOrWhiteSpace(resp.Message) ? "Không tải được danh sách thiết bị." : resp.Message);
                return (false, msgErr, TaoDanhSachMau(targetUserId, toiDaThietBi));
            }
        }

        string fallbackMsg = HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo
            ? "Hiển thị danh sách thiết bị mô phỏng trên máy."
            : "Hiển thị thông tin thiết bị hiện tại trên máy.";
        return (false, fallbackMsg, TaoDanhSachMau(targetUserId, toiDaThietBi));
    }

    private static List<SessionInfoPayload> TaoDanhSachMau(int? targetUserId, int toiDaThietBi)
    {
        if (!HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
        {
            if (targetUserId.HasValue)
                return new List<SessionInfoPayload>();

            return new List<SessionInfoPayload>
            {
                new("sess-local", Environment.MachineName, ChuanHoaOs(Environment.OSVersion.ToString()), "127.0.0.1", DateTime.Now, true)
            };
        }

        var list = targetUserId == 0
            ? new List<SessionInfoPayload>
            {
                new("sess-1", Environment.MachineName, "Windows 11", "192.168.1.20", DateTime.Now.AddHours(-1), true),
                new("sess-2", "PC-TRAM-02", "Windows 10", "192.168.1.35", DateTime.Now.AddMinutes(-15), false),
                new("sess-3", "LAPTOP-PHU", "Windows 11", "192.168.1.41", DateTime.Now.AddMinutes(-5), false)
            }
            : new List<SessionInfoPayload>
            {
                new("sess-local", Environment.MachineName, ChuanHoaOs(Environment.OSVersion.ToString()), "192.168.1.20", DateTime.Now.AddHours(-1), true),
                new("sess-tram02", "PC-TRAM-02", "Windows 10", "192.168.1.35", DateTime.Now.AddMinutes(-24), false),
                new("sess-phu", "LAPTOP-PHU", "Windows 11", "192.168.1.41", DateTime.Now.AddMinutes(-9), false)
            };

        return targetUserId.HasValue ? list : list.Take(Math.Clamp(toiDaThietBi, 1, 5)).ToList();
    }

    // Quản lý phiên: yêu cầu Server ép đăng xuất và ngắt kết nối socket của 1 thiết bị từ xa (FORCE_LOGOUT).
    public async Task<(bool ThanhCong, string ThongBao)> DangXuatPhienAsync(
        string sessionId, string? lyDo = null, bool cheDoCapture = false, bool laThaoTacAdmin = false, CancellationToken ct = default)
    {
        LanCuoiBiMatPhien = false;
        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
        {
            _auditLogs.Insert(0, new AuditLogClientItem(DateTime.Now, "admin01", "Đăng xuất cưỡng bức", sessionId, true));
            return (true, "Đã đăng xuất thiết bị khỏi tài khoản (chế độ xem trước giao diện).");
        }

        if (!TcpClientHelper.Shared.DangNoi)
            return (false, "Không kết nối được tới máy chủ để đăng xuất thiết bị.");

        try
        {
            // Chuyển ForceLogoutPayload thành JSON rồi gửi FORCE_LOGOUT qua TcpClientHelper.Shared.SendAsync.
            var resp = await TcpClientHelper.Shared.SendAsync(
                SessionCommands.ForceLogout,
                ProtocolHelper.SerializeData(new ForceLogoutPayload(sessionId, lyDo)),
                ct,
                TimeSpan.FromSeconds(4));

            if (SupportAdminClientService.LaLoiLenhChuaHoTro(resp))
            {
                SupportAdminClientService.DanhDauChuaHoTro(SessionCommands.ForceLogout);
                return (false, SupportAdminClientService.ThongBaoChoHoanThienServer(
                    laThaoTacAdmin ? "Đăng xuất cưỡng bức thiết bị từ xa" : "Đăng xuất thiết bị từ xa"));
            }

            SupportAdminClientService.DanhDauCoHoTro(SessionCommands.ForceLogout);
            if (resp.Status == ErrorCode.NotFound)
                return (false, "Phiên thiết bị này đã ngoại tuyến hoặc vừa đăng xuất rồi. Vui lòng bấm Làm mới.");
            if (resp.Status == ErrorCode.Success)
                return (true, resp.Message);

            if (laThaoTacAdmin)
            {
                if (resp.Status == ErrorCode.Unauthorized)
                {
                    LanCuoiBiMatPhien = true;
                    return (false,
                        "Phiên làm việc hiện tại của tài khoản Quản trị với máy chủ đã hết hạn. Vui lòng Đăng xuất rồi Đăng nhập lại bằng tài khoản Quản trị.");
                }
                if (resp.Status == ErrorCode.Forbidden)
                {
                    return (false,
                        "Máy chủ chưa xác nhận quyền Quản trị hệ thống cho phiên hiện tại để đăng xuất tài khoản khác.");
                }
            }
            else if (resp.Status == ErrorCode.Unauthorized)
            {
                LanCuoiBiMatPhien = true;
                return (false,
                    "Phiên làm việc hiện tại với máy chủ đã bị ngắt. Vui lòng Đăng xuất rồi Đăng nhập lại.");
            }

            return (false, resp.Message);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return (false, "Không kết nối được tới máy chủ để đăng xuất thiết bị.");
        }
    }

    // Quản lý phiên: đăng xuất đồng loạt mọi thiết bị khác, giữ lại đúng phiên hiện tại đang dùng (FORCE_LOGOUT_OTHERS).
    public async Task<(bool ThanhCong, string ThongBao)> DangXuatTatCaPhienKhacAsync(
        bool cheDoCapture = false, CancellationToken ct = default)
    {
        LanCuoiBiMatPhien = false;
        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã đăng xuất tất cả thiết bị khác (chế độ xem trước giao diện).");

        if (!TcpClientHelper.Shared.DangNoi)
            return (false, "Không kết nối được tới máy chủ.");

        try
        {
            var resp = await TcpClientHelper.Shared.SendAsync(
                SessionCommands.ForceLogoutOthers, null, ct, TimeSpan.FromSeconds(4));
            if (SupportAdminClientService.LaLoiLenhChuaHoTro(resp))
            {
                SupportAdminClientService.DanhDauChuaHoTro(SessionCommands.ForceLogoutOthers);
                return (false, SupportAdminClientService.ThongBaoChoHoanThienServer("Đăng xuất tất cả thiết bị khác"));
            }
            SupportAdminClientService.DanhDauCoHoTro(SessionCommands.ForceLogoutOthers);
            if (resp.Status == ErrorCode.Success)
                return (true, resp.Message);
            if (resp.Status == ErrorCode.Unauthorized)
            {
                LanCuoiBiMatPhien = true;
                return (false,
                    "Phiên làm việc hiện tại với máy chủ đã bị ngắt. Vui lòng Đăng xuất rồi Đăng nhập lại.");
            }
            return (false, resp.Message);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return (false, "Không kết nối được tới máy chủ.");
        }
    }

    public async Task<List<LichSuPhienItem>> LayLichSuPhienAsync(
        bool cheDoCapture = false, int toiDaThietBi = 5, CancellationToken ct = default)
    {
        var (_, _, activeSessions) = await LayDanhSachPhienAsync(null, cheDoCapture, toiDaThietBi, ct);
        var result = new List<LichSuPhienItem>();

        foreach (var s in activeSessions)
        {
            DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(s.ThoiGianDangNhap);
            result.Add(new LichSuPhienItem(
                s.SessionId,
                local,
                s.TenMay,
                ChuanHoaOs(s.HeDieuHanh),
                s.DiaChiIP,
                "Đang hoạt động",
                s.LaThietBiNay));
        }

        foreach (var item in _lichSuPhien)
        {
            if (!result.Any(x => x.TenMay == item.TenMay && x.TrangThai == item.TrangThai))
                result.Add(item);
        }

        if ((cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) && result.Count < 3)
        {
            result.Add(new LichSuPhienItem("hist-1", DateTime.Now.AddDays(-1).AddHours(-2), "PC-TRAM-02", "Windows 10", "192.168.1.35", "Bị đăng xuất", false));
            result.Add(new LichSuPhienItem("hist-2", DateTime.Now.AddDays(-2).AddHours(-1), "LAPTOP-PHU", "Windows 11", "192.168.1.41", "Đã thoát", false));
        }

        return result.OrderByDescending(x => x.ThoiGianDangNhap).ToList();
    }

    public List<TaiKhoanPhienAdminItem> LayDanhSachTaiKhoanAdmin(
        List<SessionInfoPayload> phienTuServer,
        string? currentUsername = null,
        string? currentHoTen = null,
        string? currentVaiTro = null,
        int currentUserId = 0)
    {
        DamBaoDuLieuMauNeuBatDemo();
        bool demoMode = HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo;

        // Dong bo cac tai khoan Quan tri (kể ca tai khoan moi cap trong CauHinhCucBo) len dau danh sach
        var result = new List<TaiKhoanPhienAdminItem>();
        foreach (var qt in CauHinhCucBo.LayDanhSachTaiKhoanQuanTri())
        {
            var existing = _dsAdminMau.FirstOrDefault(x =>
                string.Equals(x.TenDangNhap, qt.TenDangNhap, StringComparison.OrdinalIgnoreCase));
            result.Add(new TaiKhoanPhienAdminItem(
                qt.UserId,
                qt.TenDangNhap,
                qt.HoTen,
                qt.VaiTro,
                existing?.HoatDongGanNhat ?? qt.NgayCap,
                existing != null ? new List<SessionInfoPayload>(existing.PhienOnline) : new List<SessionInfoPayload>()));
        }

        if (demoMode)
        {
            foreach (var item in _dsAdminMau)
            {
                if (result.Any(x => string.Equals(x.TenDangNhap, item.TenDangNhap, StringComparison.OrdinalIgnoreCase)))
                    continue;
                result.Add(item with { PhienOnline = new List<SessionInfoPayload>(item.PhienOnline) });
            }
        }
        else if (!string.IsNullOrWhiteSpace(currentUsername))
        {
            string curUser = currentUsername.Trim();
            int curIdx = result.FindIndex(x => string.Equals(x.TenDangNhap, curUser, StringComparison.OrdinalIgnoreCase));
            var curSessions = phienTuServer.Count > 0
                ? new List<SessionInfoPayload>(phienTuServer)
                : new List<SessionInfoPayload>
                {
                    new("sess-local", Environment.MachineName, ChuanHoaOs(Environment.OSVersion.ToString()), "127.0.0.1", DateTime.Now, true)
                };
            DateTime lastAct = curSessions.Max(p => p.ThoiGianDangNhap);

            if (curIdx >= 0)
            {
                result[curIdx] = result[curIdx] with
                {
                    PhienOnline = curSessions,
                    HoatDongGanNhat = lastAct
                };
            }
            else
            {
                result.Insert(0, new TaiKhoanPhienAdminItem(
                    currentUserId > 0 ? currentUserId : 1,
                    curUser,
                    string.IsNullOrWhiteSpace(currentHoTen) ? curUser : currentHoTen.Trim(),
                    string.IsNullOrWhiteSpace(currentVaiTro) ? "SystemAdmin" : currentVaiTro.Trim(),
                    lastAct,
                    curSessions));
            }
        }

        if (demoMode && phienTuServer.Count > 0 && result.Count > 0)
        {
            int userIdx = result.FindIndex(x => string.Equals(x.VaiTro, "User", StringComparison.OrdinalIgnoreCase));
            int targetIdx = userIdx >= 0 ? userIdx : 0;
            result[targetIdx] = result[targetIdx] with
            {
                PhienOnline = phienTuServer,
                HoatDongGanNhat = phienTuServer.Max(p => p.ThoiGianDangNhap)
            };
        }

        return result;
    }

    public void ThemTaiKhoanAdminLocal(TaiKhoanQuanTriItem tk, string nguoiThucHien, string lyDo)
    {
        if (!_dsAdminMau.Any(x => string.Equals(x.TenDangNhap, tk.TenDangNhap, StringComparison.OrdinalIgnoreCase)))
        {
            _dsAdminMau.Insert(0, new TaiKhoanPhienAdminItem(
                tk.UserId,
                tk.TenDangNhap,
                tk.HoTen,
                tk.VaiTro,
                tk.NgayCap,
                new List<SessionInfoPayload>()));
        }
        ThemAuditLogLocal(nguoiThucHien, "Cấp tài khoản Quản trị", $"{tk.TenDangNhap} ({tk.VaiTro}) · {lyDo}");
    }

    public IReadOnlyList<AuditLogClientItem> LayAuditLogs()
    {
        lock (_auditLock)
            return _auditLogs.OrderByDescending(x => x.ThoiGian).ToList();
    }

    public void ThemAuditLogLocal(string nguoiThucHien, string hanhDong, string doiTuong)
    {
        var entry = new AuditLogClientItem(DateTime.Now, nguoiThucHien, hanhDong, doiTuong, true);
        lock (_auditLock)
        {
            _auditLogs.Insert(0, entry);
            _unsyncedAuditLogs.Insert(0, entry);
            if (_unsyncedAuditLogs.Count > 200)
                _unsyncedAuditLogs.RemoveRange(200, _unsyncedAuditLogs.Count - 200);
        }
        if (!HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo &&
            TcpClientHelper.Shared.DangNoi &&
            !SupportAdminClientService.DaBietChuaHoTro("ADMIN_AUDIT_APPEND"))
        {
            _ = DongBoMotAuditLogLenServerAsync(entry);
        }
    }

    private async Task DongBoMotAuditLogLenServerAsync(AuditLogClientItem entry)
    {
        var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
            "ADMIN_AUDIT_APPEND",
            ProtocolHelper.SerializeData(new
            {
                HanhDong = entry.HanhDong,
                TenBang = "Client",
                DoiTuongID = "-",
                ChiTiet = entry.DoiTuong,
                ThanhCong = entry.ThanhCong
            }),
            CancellationToken.None,
            TimeSpan.FromSeconds(4));
        if (resp?.Status == ErrorCode.Success)
        {
            lock (_auditLock)
                _unsyncedAuditLogs.Remove(entry);
        }
    }

    public async Task<bool> GhiAuditLogAsync(
        string nguoiThucHien, string hanhDong, string tenBang, string doiTuongId, string chiTiet,
        bool thanhCong = true, CancellationToken ct = default)
    {
        string displayTarget = string.Join(" · ",
            new[] { string.IsNullOrWhiteSpace(doiTuongId) || doiTuongId == "-" ? tenBang : $"{tenBang}#{doiTuongId}", chiTiet }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
        var entry = new AuditLogClientItem(DateTime.Now, nguoiThucHien, hanhDong, displayTarget, thanhCong);
        lock (_auditLock)
        {
            _auditLogs.Insert(0, entry);
            _unsyncedAuditLogs.Insert(0, entry);
        }

        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return false;

        var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync(
            "ADMIN_AUDIT_APPEND",
            ProtocolHelper.SerializeData(new
            {
                HanhDong = hanhDong,
                TenBang = tenBang,
                DoiTuongID = doiTuongId,
                ChiTiet = chiTiet,
                ThanhCong = thanhCong
            }),
            ct,
            TimeSpan.FromSeconds(4));
        if (resp?.Status == ErrorCode.Success)
        {
            lock (_auditLock)
                _unsyncedAuditLogs.Remove(entry);
            return true;
        }
        return false;
    }

    public bool DoiVaiTroContentAdminLocal(int userId, string vaiTroMoi, string nguoiThucHien, string lyDo)
    {
        int idx = _dsAdminMau.FindIndex(x => x.UserId == userId);
        if (idx < 0)
        {
            var qt = CauHinhCucBo.LayDanhSachTaiKhoanQuanTri().FirstOrDefault(x => x.UserId == userId);
            if (qt == null) return false;
            CauHinhCucBo.CapNhatVaiTroQuanTri(qt.TenDangNhap, vaiTroMoi);
            ThemAuditLogLocal(nguoiThucHien,
                string.Equals(vaiTroMoi, "ContentAdmin", StringComparison.OrdinalIgnoreCase) ? "Cấp quyền ContentAdmin" : "Thu hồi quyền ContentAdmin",
                $"{qt.TenDangNhap} ({qt.VaiTro} → {vaiTroMoi}) · {lyDo}");
            return true;
        }
        var cu = _dsAdminMau[idx];
        _dsAdminMau[idx] = cu with { VaiTro = vaiTroMoi };
        CauHinhCucBo.CapNhatVaiTroQuanTri(cu.TenDangNhap, vaiTroMoi);
        string hanhDong = string.Equals(vaiTroMoi, "ContentAdmin", StringComparison.OrdinalIgnoreCase)
            ? "Cấp quyền ContentAdmin"
            : "Thu hồi quyền ContentAdmin";
        ThemAuditLogLocal(nguoiThucHien, hanhDong, $"{cu.TenDangNhap} ({cu.VaiTro} → {vaiTroMoi}) · {lyDo}");
        return true;
    }

    public void DuyetCapQuyenTheoTen(string tenDangNhap, string vaiTroMoi, string nguoiThucHien, string lyDo)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap)) return;
        string user = tenDangNhap.Trim();
        var qt = CauHinhCucBo.LayDanhSachTaiKhoanQuanTri().FirstOrDefault(x =>
            string.Equals(x.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
        if (qt != null)
        {
            DoiVaiTroContentAdminLocal(qt.UserId, vaiTroMoi, nguoiThucHien, lyDo);
            return;
        }

        int idx = _dsAdminMau.FindIndex(x => string.Equals(x.TenDangNhap, user, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            _dsAdminMau[idx] = _dsAdminMau[idx] with { VaiTro = vaiTroMoi };
        ThemAuditLogLocal(nguoiThucHien, $"Duyệt cấp quyền {vaiTroMoi}", $"{user} · {lyDo}");
    }

    /// <summary>
    /// Tra cứu TOP N lịch sử đăng nhập cơ bản của một User cho SystemAdmin hỗ trợ kiểm tra sự cố.
    /// Chỉ trả thời gian, máy, OS, IP và trạng thái (tuyệt đối không trả TokenHash/bí mật).
    /// </summary>
    public Task<List<LichSuPhienItem>> LayLichSuPhienCuaUserAsync(
        int userId,
        string tenDangNhap,
        IReadOnlyList<SessionInfoPayload>? phienHienTai = null,
        int gioiHan = 30,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        int maxRows = Math.Clamp(gioiHan, 1, 50);
        var result = new List<LichSuPhienItem>();

        if (phienHienTai != null)
        {
            foreach (var s in phienHienTai)
            {
                DateTime local = UserProfileHistoryService.ChuanHoaGioDiaPhuong(s.ThoiGianDangNhap);
                result.Add(new LichSuPhienItem(
                    s.SessionId,
                    local,
                    s.TenMay,
                    ChuanHoaOs(s.HeDieuHanh),
                    s.DiaChiIP,
                    "Đang hoạt động",
                    s.LaThietBiNay));
            }
        }

        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
        {
            if (string.Equals(tenDangNhap, "nguyenvana", StringComparison.OrdinalIgnoreCase) || userId == 10)
            {
                var lichSuMau = new (int HoursAgo, string May, string Os, string Ip, string TrangThai)[]
                {
                    (3, "NGUYEN", "Windows 11", "192.168.1.20", "Đã thoát bình thường"),
                    (19, "PC-TRAM-02", "Windows 10", "192.168.1.35", "Bị đăng xuất cưỡng bức"),
                    (28, "LAPTOP-PHU", "Windows 11", "192.168.1.41", "Hết hạn phiên"),
                    (52, "NGUYEN", "Windows 11", "192.168.1.20", "Đã thoát bình thường"),
                    (76, "PC-THUCHANH-12", "Windows 10", "10.0.14.88", "Đã thoát bình thường"),
                    (104, "NGUYEN", "Windows 11", "192.168.1.20", "Đã thoát bình thường")
                };
                for (int i = 0; i < lichSuMau.Length; i++)
                {
                    var m = lichSuMau[i];
                    result.Add(new LichSuPhienItem(
                        $"hist-u{userId}-{i + 1}",
                        DateTime.Now.AddHours(-m.HoursAgo),
                        m.May,
                        m.Os,
                        m.Ip,
                        m.TrangThai,
                        false));
                }
            }
            else
            {
                result.Add(new LichSuPhienItem(
                    $"hist-u{userId}-1",
                    DateTime.Now.AddHours(-6),
                    Environment.MachineName,
                    ChuanHoaOs(Environment.OSVersion.VersionString),
                    "127.0.0.1",
                    "Đã thoát bình thường",
                    false));
            }
        }

        return Task.FromResult(result
            .OrderByDescending(x => x.ThoiGianDangNhap)
            .Take(maxRows)
            .ToList());
    }

    public async Task<(bool TuServer, List<TaiKhoanPhienAdminItem> DanhSach)> LayDanhSachTaiKhoanVaPhienServerAsync(
        CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (false, new List<TaiKhoanPhienAdminItem>());

        var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync("ADMIN_USERS_LIST", null, ct, TimeSpan.FromSeconds(5));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
            return (false, new List<TaiKhoanPhienAdminItem>());
        try
        {

            using var doc = JsonDocument.Parse(resp.Payload);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return (false, new List<TaiKhoanPhienAdminItem>());

            var result = new List<TaiKhoanPhienAdminItem>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                int uid = item.TryGetProperty("UserId", out var pUid) ? pUid.GetInt32() : 0;
                string uname = item.TryGetProperty("TenDangNhap", out var pUname) ? (pUname.GetString() ?? string.Empty) : string.Empty;
                string hoTen = item.TryGetProperty("HoTen", out var pHt) ? (pHt.GetString() ?? uname) : uname;
                string vaiTro = item.TryGetProperty("VaiTro", out var pVt) ? (pVt.GetString() ?? "User") : "User";
                DateTime hoatDong = item.TryGetProperty("HoatDongGanNhat", out var pHd) && pHd.TryGetDateTime(out var dt)
                    ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(dt)
                    : DateTime.Now;

                var phien = new List<SessionInfoPayload>();
                if (item.TryGetProperty("PhienOnline", out var pSess) && pSess.ValueKind == JsonValueKind.Array)
                {
                    foreach (var s in pSess.EnumerateArray())
                    {
                        var dto = ProtocolHelper.DeserializeData<SessionInfoPayload>(s.GetRawText());
                        if (dto != null)
                        {
                            phien.Add(dto with
                            {
                                ThoiGianDangNhap = UserProfileHistoryService.ChuanHoaGioDiaPhuong(dto.ThoiGianDangNhap)
                            });
                        }
                    }
                }

                if (item.TryGetProperty("HoSoKhanCap", out var pKc) && pKc.ValueKind == JsonValueKind.Object)
                {
                    var hs = JsonSerializer.Deserialize<HoSoKhanCapUserItem>(pKc.GetRawText());
                    if (hs != null && !string.IsNullOrWhiteSpace(hs.TenDangNhap) && KhoHoSoKhanCapUser.CoThongTinLienHe(hs))
                        KhoHoSoKhanCapUser.LuuHoSo(hs);
                }

                if (!string.IsNullOrWhiteSpace(uname))
                    result.Add(new TaiKhoanPhienAdminItem(uid, uname, hoTen, vaiTro, hoatDong, phien));
            }
            return (true, result);
        }
        catch
        {
            return (false, new List<TaiKhoanPhienAdminItem>());
        }
    }

    public async Task<(bool ThanhCong, string ThongBao)> DoiVaiTroServerAsync(
        int userId, string? tenDangNhap, string vaiTroMoi, string lyDo, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã cập nhật phân quyền trong chế độ xem trước giao diện.");

        var res = await SupportAdminClientService.GuiLenhThucThiAsync(
            "ADMIN_USER_SET_ROLE",
            ProtocolHelper.SerializeData(new { UserId = userId, TenDangNhap = tenDangNhap, VaiTroMoi = vaiTroMoi, LyDo = lyDo }),
            "Phân quyền tài khoản",
            ct,
            TimeSpan.FromSeconds(5));
        return (res.ThanhCong, res.ThongBao);
    }

    public async Task<(bool ThanhCong, string ThongBao, int NewUserId)> TaoTaiKhoanNoiBoServerAsync(
        string username, string hoTen, string email, string vaiTro, string matKhau, string lyDo,
        string? chuyenKhoa = null, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã tạo tài khoản trong chế độ xem trước giao diện.", 0);

        var res = await SupportAdminClientService.GuiLenhThucThiAsync(
            "ADMIN_USER_CREATE",
            ProtocolHelper.SerializeData(new
            {
                TenDangNhap = username,
                HoTen = hoTen,
                Email = email,
                VaiTro = vaiTro,
                MatKhau = matKhau,
                LyDo = lyDo,
                ChuyenKhoa = chuyenKhoa
            }),
            "Cấp tài khoản nội bộ",
            ct,
            TimeSpan.FromSeconds(6));
        int uid = 0;
        if (res.ThanhCong && res.Response != null && !string.IsNullOrWhiteSpace(res.Response.Payload))
        {
            try
            {
                using var doc = JsonDocument.Parse(res.Response.Payload);
                if (doc.RootElement.TryGetProperty("UserId", out var pUid))
                    uid = pUid.GetInt32();
            }
            catch { }
        }
        return (res.ThanhCong, res.ThongBao, uid);
    }

    public async Task<bool> LayAuditLogServerAsync(CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return false;
        if (!TcpClientHelper.Shared.DangNoi || SupportAdminClientService.DaBietChuaHoTro("ADMIN_AUDIT_LIST")) return false;
        try
        {
            if (!SupportAdminClientService.DaBietChuaHoTro("ADMIN_AUDIT_APPEND"))
            {
                List<AuditLogClientItem> pendingCopy;
                lock (_auditLock)
                    pendingCopy = _unsyncedAuditLogs.ToList();
                foreach (var p in pendingCopy)
                {
                    if (SupportAdminClientService.DaBietChuaHoTro("ADMIN_AUDIT_APPEND")) break;
                    await DongBoMotAuditLogLenServerAsync(p);
                }
            }

            var resp = await SupportAdminClientService.GuiLenhNenNeuCoAsync("ADMIN_AUDIT_LIST", null, ct, TimeSpan.FromSeconds(5));
            if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                return false;
            var list = JsonSerializer.Deserialize<List<AuditLogClientItem>>(resp.Payload);
            if (list == null) return false;

            var merged = list.Select(item => item with
            {
                ThoiGian = UserProfileHistoryService.ChuanHoaGioDiaPhuong(item.ThoiGian)
            }).ToList();

            lock (_auditLock)
            {
                foreach (var u in _unsyncedAuditLogs)
                {
                    bool dup = merged.Any(m =>
                        string.Equals(m.NguoiThucHien, u.NguoiThucHien, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(m.HanhDong, u.HanhDong, StringComparison.OrdinalIgnoreCase) &&
                        (m.DoiTuong.Contains(u.DoiTuong, StringComparison.OrdinalIgnoreCase) ||
                         u.DoiTuong.Contains(m.DoiTuong, StringComparison.OrdinalIgnoreCase)) &&
                        Math.Abs((m.ThoiGian - u.ThoiGian).TotalSeconds) <= 15);
                    if (!dup)
                        merged.Add(u);
                }

                _auditLogs.Clear();
                _auditLogs.AddRange(merged.OrderByDescending(x => x.ThoiGian));
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}

public sealed class SupportAdminClientService
{
    private static readonly ConcurrentDictionary<string, byte> _lenhChuaHoTro = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, byte> _lenhDaHoTro = new(StringComparer.OrdinalIgnoreCase);

    internal static bool DaBietChuaHoTro(string command) =>
        !string.IsNullOrWhiteSpace(command) && _lenhChuaHoTro.ContainsKey(command);

    internal static bool DaBietCoHoTro(string command) =>
        !string.IsNullOrWhiteSpace(command) && _lenhDaHoTro.ContainsKey(command);

    internal static bool LaLoiLenhChuaHoTro(BaseResponse? resp) =>
        resp is not null &&
        resp.Status == ErrorCode.NotFound &&
        !string.IsNullOrWhiteSpace(resp.Message) &&
        resp.Message.Contains("Lệnh không được hỗ trợ", StringComparison.OrdinalIgnoreCase);

    internal static void DanhDauChuaHoTro(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        _lenhDaHoTro.TryRemove(command, out _);
        _lenhChuaHoTro[command] = 1;
    }

    internal static void DanhDauCoHoTro(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        _lenhChuaHoTro.TryRemove(command, out _);
        _lenhDaHoTro[command] = 1;
    }

    internal static void XoaBoDemLenhServer()
    {
        _lenhChuaHoTro.Clear();
        _lenhDaHoTro.Clear();
    }

    private static bool LaLenhCongKhaiTuKetNoi(string command) => command switch
    {
        "CATALOG_GET" or
        "CATALOG_EXTRAS_GET" or
        "SEARCH_SYMPTOMS" or
        "GET_DETAIL" or
        "GET_MEDICINE" or
        "FAQ_LIST" or
        "HEALTH_CORNER_LIST" or
        "BROADCAST_LIST" => true,
        _ => false
    };

    // Kết nối TCP/TLS: cầu nối lấy kết nối nền TcpClientHelper.Shared đang mở để chuyển tiếp lệnh + payload JSON lên Server.
    internal static async Task<BaseResponse?> GuiLenhNenNeuCoAsync(
        string command, string? payload, CancellationToken ct, TimeSpan timeout)
    {
        if (DaBietChuaHoTro(command))
            return null;
        if (!TcpClientHelper.Shared.DangNoi &&
            (!LaLenhCongKhaiTuKetNoi(command) || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo))
        {
            return null;
        }
        try
        {
            var resp = await TcpClientHelper.Shared.SendAsync(command, payload, ct, timeout);
            if (LaLoiLenhChuaHoTro(resp))
            {
                DanhDauChuaHoTro(command);
                return null;
            }
            DanhDauCoHoTro(command);
            return resp;
        }
        catch
        {
            return null;
        }
    }

    internal static async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao, BaseResponse? Response)> GuiLenhThucThiAsync(
        string command, string? payload, string tenChucNang, CancellationToken ct, TimeSpan timeout)
    {
        try
        {
            var resp = await TcpClientHelper.Shared.SendAsync(command, payload, ct, timeout);
            if (LaLoiLenhChuaHoTro(resp))
            {
                DanhDauChuaHoTro(command);
                return (false, true, ThongBaoChoHoanThienServer(tenChucNang), resp);
            }
            DanhDauCoHoTro(command);
            if (resp.Status == ErrorCode.Success)
                return (true, false, resp.Message, resp);
            if (resp.Status == ErrorCode.Unauthorized)
                return (false, false, "Phiên kết nối tới máy chủ đã hết hạn. Vui lòng đăng nhập lại.", resp);
            return (false, false, string.IsNullOrWhiteSpace(resp.Message) ? "Máy chủ không xử lý được yêu cầu." : resp.Message, resp);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return (false, false, "Không kết nối được tới máy chủ.", null);
        }
    }

    public static string ThongBaoChoHoanThienServer(string tenChucNang, string? _ = null) =>
        $"Chức năng \"{tenChucNang}\" hiện mới có giao diện, chưa kết nối luồng xử lý máy chủ.";

    public const int MaxAttachmentBytes = 5 * 1024 * 1024;
    public const int RawChunkSizeBytes = 32 * 1024; // <= 32 KiB thô -> Base64 ~43.7 KiB < 64 KiB

    private readonly KhoBaoLoiHoTro _khoBaoLoi;

    public SupportAdminClientService(KhoBaoLoiHoTro khoBaoLoi)
    {
        _khoBaoLoi = khoBaoLoi;
    }

    // Thông báo hệ thống: Bác sĩ/Admin gửi bản tin thông báo toàn hệ thống qua TCP/TLS (BROADCAST_SEND).
    public async Task<(bool ThanhCong, string ThongBao, BroadcastItemDto? TinMoi)> GuiThongBaoHeThongAsync(
        string loai, string tieuDe, string noiDung, bool uuTienCao, bool cheDoCapture = false, CancellationToken ct = default)
    {
        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
        {
            var localDto = new BroadcastItemDto(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                loai,
                tieuDe.Trim(),
                noiDung.Trim(),
                uuTienCao,
                DateTime.Now);
            return (true, "Đã hiển thị thông báo trên chế độ xem trước giao diện.", localDto);
        }

        // Chuyển BroadcastSendPayload thành JSON rồi gửi BROADCAST_SEND qua TCP/TLS.
        var res = await GuiLenhThucThiAsync(
            LookupCommands.BroadcastSend,
            ProtocolHelper.SerializeData(new BroadcastSendPayload(loai, tieuDe.Trim(), noiDung.Trim(), uuTienCao)),
            "Phát thông báo toàn hệ thống (Broadcast)",
            ct,
            TimeSpan.FromSeconds(5));

        if (res.ThanhCong)
        {
            var dto = res.Response != null && !string.IsNullOrWhiteSpace(res.Response.Payload)
                ? ProtocolHelper.DeserializeData<BroadcastItemDto>(res.Response.Payload)
                : null;
            return (true, res.ThongBao, dto);
        }
        if (res.Response?.Status == ErrorCode.Forbidden)
            return (false, string.IsNullOrWhiteSpace(res.Response.Message) ? "Bạn không có quyền phát thông báo này." : res.Response.Message, null);
        return (false, res.ThongBao, null);
    }

    // Báo lỗi chia mảnh: tải tệp đính kèm chia mảnh (Chunked Upload — do giới hạn gói TCP tối đa 64 KiB).
    public async Task<KetQuaGuiBaoLoi> GuiBaoLoiKemTepAsync(
        string nguoiGui,
        string phanLoai,
        string moTa,
        string? duongDanTep,
        bool cheDoCapture = false,
        Action<int>? onProgress = null,
        CancellationToken ct = default)
    {
        string tenTep = "Không có";
        string kichThuocText = "0 KB";
        byte[]? bytes = null;

        if (!string.IsNullOrWhiteSpace(duongDanTep))
        {
            var info = new FileInfo(duongDanTep);
            if (!info.Exists)
                return new KetQuaGuiBaoLoi(false, "Tệp đính kèm không tồn tại.", false);

            string ext = info.Extension.ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg" or ".pdf"))
                return new KetQuaGuiBaoLoi(false, "Chỉ hỗ trợ đính kèm ảnh PNG/JPG hoặc tài liệu PDF.", false);

            // Kiểm định dạng hợp lệ và dung lượng <= 5 MB trước khi đọc tệp.
            if (info.Length > MaxAttachmentBytes)
                return new KetQuaGuiBaoLoi(false, "Dung lượng tệp vượt quá giới hạn tối đa 5 MB.", false);

            bytes = await File.ReadAllBytesAsync(duongDanTep, ct);
            tenTep = info.Name;
            kichThuocText = DinhDangKichThuoc(bytes.LongLength);
        }

        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
        {
            onProgress?.Invoke(100);
            _khoBaoLoi.Them(nguoiGui, phanLoai, moTa, tenTep, kichThuocText, duongDanTep);
            return new KetQuaGuiBaoLoi(true, "Đã ghi nhận góp ý / báo lỗi trên chế độ xem trước giao diện.", false);
        }

        if (!TcpClientHelper.Shared.DangNoi)
            return new KetQuaGuiBaoLoi(false, "Chưa kết nối được tới máy chủ để gửi báo lỗi.", false);

        try
        {
            string fileId = Guid.NewGuid().ToString("N")[..12];
            int tongKhoi = bytes == null || bytes.Length == 0
                ? 0
                : (int)Math.Ceiling(bytes.Length / (double)RawChunkSizeBytes);

            // Bước 1: Gửi UPLOAD_BEGIN xin Server mở phiên tạm và kiểm giới hạn tối đa 3 phiên/user.
            var beginResp = await TcpClientHelper.Shared.SendAsync(
                "UPLOAD_BEGIN",
                ProtocolHelper.SerializeData(new
                {
                    FileId = fileId,
                    TenFile = bytes == null ? null : tenTep,
                    TongByte = bytes?.LongLength ?? 0,
                    SoKhoi = tongKhoi,
                    PhanLoai = phanLoai,
                    MoTa = moTa.Trim()
                }),
                ct,
                TimeSpan.FromSeconds(5));

            if (LaLoiLenhChuaHoTro(beginResp))
            {
                DanhDauChuaHoTro("UPLOAD_BEGIN");
                return new KetQuaGuiBaoLoi(false, ThongBaoChoHoanThienServer("Gửi báo lỗi / góp ý kèm tệp đính kèm"), false);
            }

            DanhDauCoHoTro("UPLOAD_BEGIN");
            if (beginResp.Status != ErrorCode.Success)
                return new KetQuaGuiBaoLoi(false, beginResp.Message, true);

            // Bước 2: Cắt tệp thành từng mảnh <= 32 KiB dữ liệu gốc, mã hóa Base64 gửi tuần tự (UPLOAD_CHUNK).
            for (int i = 0; i < tongKhoi; i++)
            {
                int offset = i * RawChunkSizeBytes;
                int len = Math.Min(RawChunkSizeBytes, bytes!.Length - offset);
                string b64 = Convert.ToBase64String(bytes, offset, len);

                var chunkResp = await TcpClientHelper.Shared.SendAsync(
                    "UPLOAD_CHUNK",
                    ProtocolHelper.SerializeData(new
                    {
                        FileId = fileId,
                        ChiSo = i,
                        DuLieuBase64 = b64
                    }),
                    ct,
                    TimeSpan.FromSeconds(5));

                if (chunkResp.Status != ErrorCode.Success)
                    return new KetQuaGuiBaoLoi(false, chunkResp.Message, true);

                onProgress?.Invoke((int)Math.Round(((i + 1) * 90.0) / Math.Max(1, tongKhoi)));
            }

            // Bước 3: Gửi UPLOAD_END báo Server kiểm đủ mảnh, ghép tệp và lưu phiếu hỗ trợ.
            var endResp = await TcpClientHelper.Shared.SendAsync(
                "UPLOAD_END",
                ProtocolHelper.SerializeData(new { FileId = fileId }),
                ct,
                TimeSpan.FromSeconds(5));

            if (endResp.Status != ErrorCode.Success)
                return new KetQuaGuiBaoLoi(false, endResp.Message, true);

            onProgress?.Invoke(100);
            BaoLoiHoTroItem? serverTicket = null;
            if (!string.IsNullOrWhiteSpace(endResp.Payload))
            {
                try { serverTicket = JsonSerializer.Deserialize<BaoLoiHoTroItem>(endResp.Payload); }
                catch { }
            }
            if (serverTicket != null)
                _khoBaoLoi.ThemHoacCapNhatTuServer(serverTicket with { DuongDanTep = duongDanTep ?? serverTicket.DuongDanTep });
            else
                _khoBaoLoi.Them(nguoiGui, phanLoai, moTa, tenTep, kichThuocText, duongDanTep);
            return new KetQuaGuiBaoLoi(true, endResp.Message, true);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return new KetQuaGuiBaoLoi(false, "Không kết nối được tới máy chủ để gửi báo lỗi.", false);
        }
    }

    public async Task<(bool ThanhCong, string ThongBao)> CapNhatTrangThaiBacSiAsync(
        bool dangRanh, bool cheDoCapture = false, int doctorId = 0, CancellationToken ct = default)
    {
        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã cập nhật trạng thái bác sĩ trong chế độ xem trước giao diện.");

        object payloadObj = doctorId > 0
            ? new { DoctorId = doctorId, TrangThai = dangRanh ? "Ranh" : "Ban" }
            : new { TrangThai = dangRanh ? "Ranh" : "Ban" };

        var res = await GuiLenhThucThiAsync(
            "DOCTOR_STATUS",
            ProtocolHelper.SerializeData(payloadObj),
            "Cập nhật trạng thái trực tuyến của bác sĩ",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.ThongBao);
    }

    public async Task<KetQuaAdminCrud> GuiLenhAdminCrudAsync(
        string hanhDong, string doiTuong, object duLieu, bool cheDoCapture = false, bool phatThongBao = false, CancellationToken ct = default)
    {
        if (cheDoCapture || HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return new KetQuaAdminCrud(true, "Đã lưu thay đổi nội dung trong chế độ xem trước giao diện.", false);

        string cmd = hanhDong switch
        {
            "CREATE" => "ADMIN_CRUD_CREATE",
            "UPDATE" => "ADMIN_CRUD_UPDATE",
            _ => "ADMIN_CRUD_DELETE"
        };

        var res = await GuiLenhThucThiAsync(
            cmd,
            ProtocolHelper.SerializeData(new { DoiTuong = doiTuong, DuLieu = duLieu, PhatThongBao = phatThongBao }),
            "Quản trị danh mục nội dung (CRUD)",
            ct,
            TimeSpan.FromSeconds(4));

        if (res.ThanhCong)
        {
            int recId = 0;
            if (res.Response != null && !string.IsNullOrWhiteSpace(res.Response.Payload))
            {
                try
                {
                    using var doc = JsonDocument.Parse(res.Response.Payload);
                    if (doc.RootElement.TryGetProperty("RecordId", out var pId) && pId.ValueKind == JsonValueKind.Number)
                        recId = pId.GetInt32();
                }
                catch { }
            }
            return new KetQuaAdminCrud(true, res.ThongBao, true, recId);
        }
        if (res.Response?.Status == ErrorCode.Forbidden)
            return new KetQuaAdminCrud(false, "Bạn không có quyền quản trị nội dung.", true);
        return new KetQuaAdminCrud(false, res.ThongBao, !res.KhongHoTro && res.Response != null);
    }

    public static string DinhDangKichThuoc(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        double kb = bytes / 1024.0;
        if (kb < 1024) return $"{kb:0.#} KB";
        return $"{kb / 1024.0:0.##} MB";
    }

    // ==================== DONG BO REALTIME CLIENT <-> SERVER (GĐ 2–3) ====================

    // Chat tư vấn: bác sĩ gửi phản hồi trực tiếp cho đúng bệnh nhân đang chọn (CHAT_REPLY).
    public async Task<(bool ThanhCong, ErrorCode Status, string ThongBao, long TinNhanId)> GuiTraLoiTuVanAsync(
        int targetUserId, string targetUsername, int doctorId, string noiDung, string? tenBacSiHienThi = null, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, ErrorCode.Success, "Đã gửi phản hồi tư vấn trong chế độ xem trước giao diện.", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

        try
        {
            // Chuyển nội dung phản hồi bác sĩ thành JSON rồi gửi CHAT_REPLY qua TcpClientHelper.Shared.SendAsync.
            var resp = await TcpClientHelper.Shared.SendAsync(
                "CHAT_REPLY",
                ProtocolHelper.SerializeData(new
                {
                    TargetUserId = targetUserId,
                    TargetUsername = targetUsername,
                    DoctorId = doctorId,
                    NoiDung = noiDung.Trim(),
                    TenBacSiHienThi = string.IsNullOrWhiteSpace(tenBacSiHienThi) ? null : tenBacSiHienThi.Trim()
                }),
                ct,
                TimeSpan.FromSeconds(5));

            if (LaLoiLenhChuaHoTro(resp))
            {
                DanhDauChuaHoTro("CHAT_REPLY");
                return (false, ErrorCode.NotFound, ThongBaoChoHoanThienServer("Tư vấn trực tuyến với bệnh nhân"), 0);
            }
            DanhDauCoHoTro("CHAT_REPLY");

            long msgId = 0;
            if (resp.Status == ErrorCode.Success && !string.IsNullOrWhiteSpace(resp.Payload))
            {
                using var doc = JsonDocument.Parse(resp.Payload);
                if (doc.RootElement.TryGetProperty("TinNhanId", out var pId))
                    msgId = pId.GetInt64();
            }
            return (resp.Status == ErrorCode.Success, resp.Status, resp.Message, msgId);
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException)
        {
            return (false, ErrorCode.InternalServerError, "Không kết nối được tới máy chủ.", 0);
        }
    }

    // Chat tư vấn: đồng bộ lịch sử hội thoại và tin chờ từ Server (CHAT_SYNC) khi mở hộp thư hoặc đăng nhập lại.
    public async Task DongBoChatTuServerAsync(KhoChatBacSi khoChat, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return;
        var resp = await GuiLenhNenNeuCoAsync("CHAT_SYNC", null, ct, TimeSpan.FromSeconds(5));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            using var doc = JsonDocument.Parse(resp.Payload);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;

            var parsed = new List<(long TinNhanId, int DoctorId, string ChuyenKhoa, int UserId, string TenDangNhap, string HoTenBenhNhan, string NguoiGui, bool LaBenhNhan, string NoiDung, DateTime ThoiGian, bool TinCho, PhieuKhaoSatNhanh? Phieu)>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                long id = el.TryGetProperty("TinNhanId", out var p1) ? p1.GetInt64() : 0;
                int docId = el.TryGetProperty("DoctorId", out var p2) ? p2.GetInt32() : 99;
                string ck = el.TryGetProperty("ChuyenKhoa", out var p3) ? (p3.GetString() ?? "Tư vấn chung") : "Tư vấn chung";
                int uid = el.TryGetProperty("UserId", out var p4) ? p4.GetInt32() : 0;
                string uname = el.TryGetProperty("TenDangNhap", out var p5) ? (p5.GetString() ?? string.Empty) : string.Empty;
                string hoTenBn = el.TryGetProperty("HoTenBenhNhan", out var p6) ? (p6.GetString() ?? uname) : uname;
                string nguoiGui = el.TryGetProperty("NguoiGui", out var p7) ? (p7.GetString() ?? hoTenBn) : hoTenBn;
                bool laBn = !el.TryGetProperty("LaBenhNhan", out var p8) || p8.GetBoolean();
                string nd = el.TryGetProperty("NoiDung", out var p9) ? (p9.GetString() ?? string.Empty) : string.Empty;
                DateTime tg = el.TryGetProperty("ThoiGian", out var p10) && p10.TryGetDateTime(out var dt) ? dt : DateTime.Now;
                bool tinCho = el.TryGetProperty("TinCho", out var p11) && p11.GetBoolean();
                PhieuKhaoSatNhanh? phieu = null;
                if (el.TryGetProperty("PhieuKhaoSat", out var pKs) && pKs.ValueKind == JsonValueKind.Object)
                {
                    var dto = ProtocolHelper.DeserializeData<QuickSurveyDto>(pKs.GetRawText());
                    if (dto != null) phieu = ChuyenQuickSurvey(dto);
                }
                parsed.Add((id, docId, ck, uid, uname, hoTenBn, nguoiGui, laBn, nd, tg, tinCho, phieu));
            }
            khoChat.DongBoDanhSachTuServer(parsed);
        }
        catch
        {
        }
    }

    public async Task<(int BacSiId, string ChuyenKhoa, bool LaBacSiTong)> LayChuyenKhoaBacSiHienTaiAsync(CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (0, "Đa khoa", true);

        var resp = await GuiLenhNenNeuCoAsync("DOCTOR_SPECIALTY_GET", null, ct, TimeSpan.FromSeconds(4));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
            return (0, "Đa khoa", true);

        try
        {
            using var doc = JsonDocument.Parse(resp.Payload);
            var root = doc.RootElement;
            int bacSiId = root.TryGetProperty("BacSiId", out var pBid) && pBid.ValueKind == JsonValueKind.Number
                ? pBid.GetInt32()
                : 0;
            string ck = root.TryGetProperty("ChuyenKhoa", out var pCk) ? (pCk.GetString() ?? "Đa khoa") : "Đa khoa";
            bool laTong = !root.TryGetProperty("LaBacSiTong", out var pTong) || pTong.GetBoolean();
            return (bacSiId, string.IsNullOrWhiteSpace(ck) ? "Đa khoa" : ck.Trim(), laTong);
        }
        catch
        {
            return (0, "Đa khoa", true);
        }
    }

    public async Task<List<DoctorSlotAdminItem>> LayDanhSachSlotBacSiAdminAsync(CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return new List<DoctorSlotAdminItem>();

        var resp = await GuiLenhNenNeuCoAsync("ADMIN_DOCTOR_SLOTS_LIST", null, ct, TimeSpan.FromSeconds(5));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
            return new List<DoctorSlotAdminItem>();

        try
        {
            return JsonSerializer.Deserialize<List<DoctorSlotAdminItem>>(resp.Payload) ?? new List<DoctorSlotAdminItem>();
        }
        catch
        {
            return new List<DoctorSlotAdminItem>();
        }
    }

    public async Task<(bool ThanhCong, string ThongBao)> GanChuyenKhoaBacSiAdminAsync(
        int userId, int bacSiId, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã cập nhật phân công chuyên khoa trong chế độ xem trước.");

        var res = await GuiLenhThucThiAsync(
            "ADMIN_DOCTOR_ASSIGN_SPECIALTY",
            ProtocolHelper.SerializeData(new { UserId = userId, BacSiId = bacSiId }),
            "Gán chuyên khoa phụ trách cho bác sĩ",
            ct,
            TimeSpan.FromSeconds(5));
        return (res.ThanhCong, res.ThongBao);
    }

    public static PhieuKhaoSatNhanh ChuyenQuickSurvey(QuickSurveyDto dto) => new()
    {
        SurveyId = dto.SurveyId,
        GioiTinh = dto.GioiTinh,
        NamSinh = dto.NamSinh,
        ChieuCaoCm = dto.ChieuCaoCm,
        CanNangKg = dto.CanNangKg,
        DangMangThaiChoConBu = dto.DangMangThaiChoConBu,
        MaNhomCoQuan = dto.MaNhomCoQuan,
        TenNhomCoQuan = dto.TenNhomCoQuan,
        TrieuChungIds = dto.TrieuChungIds,
        TenTrieuChungChon = dto.TenTrieuChungChon,
        NhietDoC = dto.NhietDoC,
        ThoiGianKeoDai = dto.ThoiGianKeoDai,
        MucDoKhoChiu = dto.MucDoKhoChiu,
        BenhNenChon = dto.BenhNenChon,
        TienSuPhauThuat = dto.TienSuPhauThuat,
        ThuocDangDung = dto.ThuocDangDung,
        DiUngThuoc = dto.DiUngThuoc,
        DiUngKhac = dto.DiUngKhac,
        HutThuocLa = dto.HutThuocLa,
        RuouBia = dto.RuouBia,
        GhiChuThem = dto.GhiChuThem,
        GoiYThamKhao = dto.GoiYThamKhao,
        ThoiDiemTao = UserProfileHistoryService.ChuanHoaGioDiaPhuong(dto.NgayTao)
    };

    private static DateTime ChuanHoaGuiServerUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Local).ToUniversalTime()
    };

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao, LichNhacTaiKhamItem? DuLieu)> TaoLichNhacServerAsync(
        string userTenDangNhap, string hoTenUser, string createdByUsername,
        DateTime thoiGian, string tieuDe, string diaDiem, string nguonTao, string tenBacSi,
        CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã tạo lịch nhắc trong chế độ xem trước giao diện.", null);

        var res = await GuiLenhThucThiAsync(
            "REMINDER_CREATE",
            ProtocolHelper.SerializeData(new
            {
                UserTenDangNhap = userTenDangNhap,
                HoTenUser = hoTenUser,
                CreatedByUsername = createdByUsername,
                ThoiGian = ChuanHoaGuiServerUtc(thoiGian),
                TieuDe = tieuDe,
                DiaDiem = diaDiem,
                NguonTao = nguonTao,
                TenBacSi = tenBacSi
            }),
            "Đặt lịch nhắc tái khám",
            ct,
            TimeSpan.FromSeconds(4));

        if (!res.ThanhCong || res.Response == null || string.IsNullOrWhiteSpace(res.Response.Payload))
            return (res.ThanhCong, res.KhongHoTro, res.ThongBao, null);

        try
        {
            var parsed = JsonSerializer.Deserialize<LichNhacTaiKhamItem>(res.Response.Payload);
            var item = parsed == null ? null : parsed with { ThoiGian = UserProfileHistoryService.ChuanHoaGioDiaPhuong(parsed.ThoiGian) };
            return (true, false, res.ThongBao, item);
        }
        catch
        {
            return (true, false, res.ThongBao, null);
        }
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> CapNhatLichNhacServerAsync(
        long id, string userTenDangNhap, DateTime thoiGianMoi, string? tieuDeMoi, string? diaDiemMoi, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã cập nhật lịch nhắc trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "REMINDER_UPDATE",
            ProtocolHelper.SerializeData(new
            {
                Id = id,
                UserTenDangNhap = userTenDangNhap,
                ThoiGian = ChuanHoaGuiServerUtc(thoiGianMoi),
                TieuDe = tieuDeMoi,
                DiaDiem = diaDiemMoi
            }),
            "Cập nhật lịch nhắc tái khám",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> DanhDauDaKhamServerAsync(long id, string userTenDangNhap, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã đánh dấu hoàn thành lịch nhắc.");

        var res = await GuiLenhThucThiAsync(
            "REMINDER_UPDATE",
            ProtocolHelper.SerializeData(new
            {
                Id = id,
                UserTenDangNhap = userTenDangNhap,
                TrangThai = "DaKham"
            }),
            "Cập nhật lịch nhắc tái khám",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> HuyLichNhacServerAsync(long id, string userTenDangNhap, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã hủy lịch nhắc trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "REMINDER_CANCEL",
            ProtocolHelper.SerializeData(new { Id = id, UserTenDangNhap = userTenDangNhap }),
            "Hủy lịch nhắc tái khám",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task TaiLichNhacServerAsync(KhoNhacTaiKham khoNhac, string? username, bool laBacSi, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return;
        var resp = await GuiLenhNenNeuCoAsync("REMINDER_LIST", null, ct, TimeSpan.FromSeconds(4));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            var items = JsonSerializer.Deserialize<List<LichNhacTaiKhamItem>>(resp.Payload);
            if (items != null) khoNhac.DongBoTuServer(items, username, laBacSi);
        }
        catch
        {
        }
    }

    public async Task DongBoTramTruc115Async(KhoTramTruc115 kho115, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return;
        var resp = await GuiLenhNenNeuCoAsync("EMERGENCY_LIST", null, ct, TimeSpan.FromSeconds(5));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            var items = JsonSerializer.Deserialize<List<BaoDong115Item>>(resp.Payload);
            if (items != null) kho115.DongBoTuServer(items);
        }
        catch
        {
        }
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> CapNhatCa115Async(
        long alertId, int targetUserId, string targetUsername, bool? daXuLy, string? phanHoi, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã cập nhật ca 115 trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "EMERGENCY_UPDATE",
            ProtocolHelper.SerializeData(new
            {
                AlertId = alertId,
                TargetUserId = targetUserId,
                TargetUsername = targetUsername,
                DaXuLy = daXuLy,
                PhanHoiAdmin = phanHoi
            }),
            "Xử lý cảnh báo khẩn cấp 115",
            ct,
            TimeSpan.FromSeconds(5));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task<(bool ThanhCong, string ThongBao, HoSoKhanCapUserItem? HoSo)> LayHoSoKhanCapTuServerAsync(
        int targetUserId, string username, string hoTen, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đang dùng dữ liệu xem trước giao diện.", KhoHoSoKhanCapUser.LayHoSo(username));

        var res = await GuiLenhThucThiAsync(
            "EMERGENCY_CONTACT_VIEW",
            ProtocolHelper.SerializeData(new { TargetUserId = targetUserId }),
            "Mở khóa thông tin cứu hộ 115",
            ct,
            TimeSpan.FromSeconds(5));
        if (!res.ThanhCong || res.Response == null || string.IsNullOrWhiteSpace(res.Response.Payload))
            return (res.ThanhCong, res.ThongBao, null);

        try
        {
            using var doc = JsonDocument.Parse(res.Response.Payload);
            var root = doc.RootElement;
            string? GetStr(string prop) =>
                root.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.String
                    ? p.GetString()
                    : null;

            string uname = GetStr("TenDangNhap") ?? username;
            string full = GetStr("HoTen") ?? hoTen;
            var cu = KhoHoSoKhanCapUser.LayHoSo(uname);
            var hs = new HoSoKhanCapUserItem(
                uname,
                string.IsNullOrWhiteSpace(full) ? (cu?.HoTen ?? uname) : full,
                GetStr("NhomMau") ?? cu?.NhomMau,
                GetStr("DiUng") ?? cu?.DiUng,
                GetStr("BenhNen") ?? cu?.BenhNen,
                GetStr("ThuocDangDung") ?? cu?.ThuocDangDung,
                GetStr("SoDienThoaiNguoiThan") ?? cu?.SoDienThoaiNguoiThan,
                GetStr("LienHeKhanCap") ?? cu?.LienHeKhanCap,
                GetStr("DiaChiHienTai") ?? cu?.DiaChiHienTai,
                DateTime.Now);

            if (KhoHoSoKhanCapUser.CoThongTinLienHe(hs))
                KhoHoSoKhanCapUser.LuuHoSo(hs);

            return (true, res.ThongBao, hs);
        }
        catch
        {
            return (false, "Không đọc được dữ liệu hồ sơ khẩn cấp từ máy chủ.", null);
        }
    }

    public async Task DongBoBaoLoiAsync(CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return;
        var resp = await GuiLenhNenNeuCoAsync("SUPPORT_LIST", null, ct, TimeSpan.FromSeconds(4));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            var items = JsonSerializer.Deserialize<List<BaoLoiHoTroItem>>(resp.Payload);
            if (items != null) _khoBaoLoi.DongBoTuServer(items);
        }
        catch
        {
        }
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> CapNhatBaoLoiAsync(long ticketId, bool? daSua, string? phanHoi, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã cập nhật trạng thái báo lỗi trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "SUPPORT_UPDATE",
            ProtocolHelper.SerializeData(new { TicketId = ticketId, DaSua = daSua, PhanHoiAdmin = phanHoi }),
            "Cập nhật trạng thái xử lý báo lỗi",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task<(bool ThanhCong, string TenFile, byte[]? Bytes, string ThongBao)> TaiTepDinhKemBaoLoiAsync(
        long ticketId, string? duongDanCucBo, CancellationToken ct = default)
    {
        if (!HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo &&
            TcpClientHelper.Shared.DangNoi &&
            !DaBietChuaHoTro("SUPPORT_ATTACHMENT_GET"))
        {
            try
            {
                using var ms = new MemoryStream();
                string fileName = string.Empty;
                int totalChunks = 1;
                bool biChuaHoTro = false;
                for (int i = 0; i < totalChunks; i++)
                {
                    var resp = await TcpClientHelper.Shared.SendAsync(
                        "SUPPORT_ATTACHMENT_GET",
                        ProtocolHelper.SerializeData(new { TicketId = ticketId, ChunkIndex = i }),
                        ct,
                        TimeSpan.FromSeconds(5));
                    if (LaLoiLenhChuaHoTro(resp) && i == 0)
                    {
                        DanhDauChuaHoTro("SUPPORT_ATTACHMENT_GET");
                        biChuaHoTro = true;
                        break;
                    }
                    DanhDauCoHoTro("SUPPORT_ATTACHMENT_GET");
                    if (resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload))
                        return (false, fileName, null, resp.Message);

                    using var doc = JsonDocument.Parse(resp.Payload);
                    var root = doc.RootElement;
                    if (i == 0 && root.TryGetProperty("FileName", out var pFn))
                        fileName = pFn.GetString() ?? string.Empty;
                    if (root.TryGetProperty("TotalChunks", out var pTc))
                        totalChunks = Math.Max(1, pTc.GetInt32());
                    string b64 = root.TryGetProperty("DataBase64", out var pB) ? (pB.GetString() ?? string.Empty) : string.Empty;
                    if (!string.IsNullOrEmpty(b64))
                    {
                        byte[] part = Convert.FromBase64String(b64);
                        ms.Write(part, 0, part.Length);
                    }
                }
                if (!biChuaHoTro)
                    return (true, fileName, ms.ToArray(), "Đã tải tệp đính kèm.");
            }
            catch (Exception ex)
            {
                return (false, string.Empty, null, ex.Message);
            }
        }

        if (!string.IsNullOrWhiteSpace(duongDanCucBo) && File.Exists(duongDanCucBo))
        {
            try
            {
                return (true, Path.GetFileName(duongDanCucBo), await File.ReadAllBytesAsync(duongDanCucBo, ct), "Đã đọc tệp cục bộ.");
            }
            catch (Exception ex)
            {
                return (false, string.Empty, null, ex.Message);
            }
        }
        return (false, string.Empty, null, "Chưa có dữ liệu tệp đính kèm.");
    }

    public async Task DongBoThongBaoCaNhanAsync(KhoThongBaoCaNhan khoCaNhan, string? currentUsername, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo || string.IsNullOrWhiteSpace(currentUsername)) return;
        var resp = await GuiLenhNenNeuCoAsync("PERSONAL_NOTICE_LIST", null, ct, TimeSpan.FromSeconds(4));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            using var doc = JsonDocument.Parse(resp.Payload);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;

            var list = new List<ThongBaoCaNhanItem>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                string id = el.TryGetProperty("Id", out var pId) ? (pId.GetString() ?? $"pn-{Guid.NewGuid():N}") : $"pn-{Guid.NewGuid():N}";
                string loaiStr = el.TryGetProperty("Loai", out var pLo) ? (pLo.GetString() ?? "HoSoSucKhoe") : "HoSoSucKhoe";
                if (!Enum.TryParse<LoaiThongBaoCaNhan>(loaiStr, true, out var loai))
                    loai = LoaiThongBaoCaNhan.HoSoSucKhoe;
                string tieuDe = el.TryGetProperty("TieuDe", out var pTd) ? (pTd.GetString() ?? string.Empty) : string.Empty;
                string noiDung = el.TryGetProperty("NoiDung", out var pNd) ? (pNd.GetString() ?? string.Empty) : string.Empty;
                string? tenBs = el.TryGetProperty("TenBacSi", out var pBs) && pBs.ValueKind == JsonValueKind.String ? pBs.GetString() : null;
                DateTime tg = el.TryGetProperty("ThoiGian", out var pTg) && pTg.TryGetDateTime(out var dt) ? dt : DateTime.Now;
                long? rid = el.TryGetProperty("ReminderId", out var pRid) && pRid.ValueKind == JsonValueKind.Number ? pRid.GetInt64() : null;
                string? action = el.TryGetProperty("MaHanhDong", out var pAct) && pAct.ValueKind == JsonValueKind.String ? pAct.GetString() : null;
                if (!string.IsNullOrWhiteSpace(tieuDe))
                {
                    list.Add(new ThongBaoCaNhanItem(id, currentUsername.Trim(), loai, tieuDe, noiDung, tenBs, tg, true, rid, false, action));
                }
            }
            khoCaNhan.NapDongBoTuServer(list, currentUsername);
        }
        catch { }
    }

    public async Task DongBoGocSucKhoeAsync(KhoGocSucKhoe kho, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo) return;
        var resp = await GuiLenhNenNeuCoAsync("HEALTH_CORNER_LIST", null, ct, TimeSpan.FromSeconds(4));
        if (resp is null || resp.Status != ErrorCode.Success || string.IsNullOrWhiteSpace(resp.Payload)) return;
        try
        {
            using var doc = JsonDocument.Parse(resp.Payload);
            var root = doc.RootElement;
            var articles = new List<HealthCornerArticle>();
            if (root.TryGetProperty("Articles", out var pArr) && pArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in pArr.EnumerateArray())
                {
                    var parsed = JsonSerializer.Deserialize<HealthCornerArticle>(a.GetRawText());
                    if (parsed != null) articles.Add(parsed);
                }
            }
            var deletedIds = new List<long>();
            if (root.TryGetProperty("DeletedIds", out var pDel) && pDel.ValueKind == JsonValueKind.Array)
            {
                foreach (var d in pDel.EnumerateArray())
                    if (d.TryGetInt64(out long lid)) deletedIds.Add(lid);
            }
            kho.ApDungDongBoServer(articles, deletedIds);
        }
        catch
        {
        }
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao, HealthCornerArticle? DuLieu)> LuuBaiGocSucKhoeAsync(
        HealthCornerArticle article, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã lưu bài viết trong chế độ xem trước giao diện.", article);

        var dto = new
        {
            ArticleId = article.ArticleId >= 100000 ? 0L : article.ArticleId,
            article.Title,
            article.Category,
            article.Summary,
            article.Content,
            article.Source,
            article.ImagePath,
            article.AuthorName,
            article.AuthorRole,
            PublishedAt = article.PublishedAt.HasValue ? ChuanHoaGuiServerUtc(article.PublishedAt.Value) : (DateTime?)null,
            ScheduledAt = article.ScheduledAt.HasValue ? ChuanHoaGuiServerUtc(article.ScheduledAt.Value) : (DateTime?)null,
            Status = (int)article.Status,
            article.ImagePaths,
            article.AuthorUsername,
            article.ImageSource
        };

        var res = await GuiLenhThucThiAsync(
            "HEALTH_CORNER_UPSERT",
            ProtocolHelper.SerializeData(dto),
            "Đăng / chỉnh sửa bài viết Góc sức khỏe",
            ct,
            TimeSpan.FromSeconds(5));

        if (!res.ThanhCong || res.Response == null || string.IsNullOrWhiteSpace(res.Response.Payload))
            return (res.ThanhCong, res.KhongHoTro, res.ThongBao, null);

        try
        {
            var parsed = JsonSerializer.Deserialize<HealthCornerArticle>(res.Response.Payload);
            if (parsed == null) return (true, false, res.ThongBao, null);
            var mapped = parsed with
            {
                PublishedAt = parsed.PublishedAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(parsed.PublishedAt.Value) : null,
                ScheduledAt = parsed.ScheduledAt.HasValue ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(parsed.ScheduledAt.Value) : null
            };
            return (true, false, res.ThongBao, mapped);
        }
        catch
        {
            return (true, false, res.ThongBao, null);
        }
    }

    public async Task<(bool ThanhCong, bool KhongHoTro, string ThongBao)> XoaBaiGocSucKhoeAsync(
        long articleId, string? title = null, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, false, "Đã xóa bài viết trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "HEALTH_CORNER_DELETE",
            ProtocolHelper.SerializeData(new { ArticleId = articleId, Title = title ?? string.Empty }),
            "Xóa bài viết Góc sức khỏe",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.KhongHoTro, res.ThongBao);
    }

    public async Task<(bool ThanhCong, string ThongBao)> XoaThongBaoHeThongAsync(long thongBaoId, CancellationToken ct = default)
    {
        if (HealthClient.UIToiGian.ThanhThongBaoHeThong.CheDoDuLieuMauDemo)
            return (true, "Đã gỡ thông báo trong chế độ xem trước giao diện.");

        var res = await GuiLenhThucThiAsync(
            "BROADCAST_DELETE",
            ProtocolHelper.SerializeData(new { ThongBaoId = thongBaoId }),
            "Gỡ thông báo toàn hệ thống",
            ct,
            TimeSpan.FromSeconds(4));
        return (res.ThanhCong, res.ThongBao);
    }
}

public enum HealthCornerStatus
{
    Published,
    Scheduled
}

public sealed record HealthCornerArticle(
    long ArticleId,
    string Title,
    string Category,
    string Summary,
    string Content,
    string Source,
    string? ImagePath,
    byte[]? ImageBytes,
    string AuthorName,
    string AuthorRole,
    DateTime? PublishedAt,
    DateTime? ScheduledAt,
    HealthCornerStatus Status,
    IReadOnlyList<string>? ImagePaths = null,
    IReadOnlyList<byte[]>? ImageBytesList = null,
    string AuthorUsername = "",
    string? ImageSource = null);

public sealed class KhoGocSucKhoe
{
    private static readonly string[] _chuDeMacDinh =
    {
        "Phòng bệnh",
        "Cảnh báo y tế",
        "Lịch sử y học",
        "Kiến thức y khoa",
        "Sống khỏe",
        "Bệnh lý thường gặp"
    };

    private readonly object _lock = new();
    private readonly List<HealthCornerArticle> _ds = new();
    private readonly HashSet<long> _removedArticleIds = new();
    private readonly Dictionary<long, HealthCornerArticle> _removedArticles = new();
    private readonly HashSet<long> _lockedRemovedWarnIds = new();
    private long _nextId = 200000;

    public event Action? ThayDoi;
    public event Action<long, string>? BaiVietBiGo;

    public static (string AuthorName, string AuthorRole) LayTenHienThiAnDanh(string? username, bool laSystemAdmin) =>
        laSystemAdmin
            ? ("Ban biên tập Y tế", "Quản trị viên")
            : ("Cố vấn y khoa", "Bác sĩ");

    public KhoGocSucKhoe()
    {
        _ds.Add(new HealthCornerArticle(
            100001,
            "29% người trưởng thành tại Việt Nam mắc tăng huyết áp: Diễn biến âm thầm và cách theo dõi chuẩn WHO",
            "Phòng bệnh",
            "Báo cáo WHO 2025 ghi nhận 29% người 30–79 tuổi tại Việt Nam và gần 1,4 tỉ người toàn cầu có huyết áp cao; theo dõi định kỳ 3 ngày (sáng 2 lần, tối 2 lần) giúp phát hiện sớm.",
            "Theo Báo cáo Toàn cầu về Tăng huyết áp (WHO Global Report on Hypertension 2025), khoảng 29% người trưởng thành từ 30–79 tuổi tại Việt Nam có huyết áp cao, và gần 1,4 tỉ người trên toàn thế giới đang mắc tăng huyết áp.\n\n" +
            "• Diễn biến âm thầm: Tăng huyết áp là một trong những yếu tố nguy cơ tim mạch phổ biến nhất, thường không có triệu chứng và có thể dẫn đến nhồi máu cơ tim, đột quỵ hoặc suy thận nếu không được phát hiện, kiểm soát kịp thời.\n\n" +
            "• Theo dõi huyết áp định kỳ theo WHO: Để đánh giá chính xác huyết áp thường xuyên và phát hiện sớm nguy cơ, cần đo huyết áp ít nhất 3 ngày, mỗi ngày 2 lần vào buổi sáng và 2 lần vào buổi tối.",
            "https://www.who.int/publications/i/item/9789240081062",
            "asset:health_corner_ha_1.png",
            null,
            "Ban biên tập Y tế",
            "Quản trị viên",
            new DateTime(2026, 12, 5, 19, 30, 0),
            null,
            HealthCornerStatus.Published,
            new[]
            {
                "asset:health_corner_ha_1.png",
                "asset:health_corner_ha_2.png",
                "asset:health_corner_ha_3.png"
            },
            null,
            "admin01",
            null));

        _ds.Add(new HealthCornerArticle(
            100002,
            "Từ diệt muỗi đến tiêm chủng: Mở rộng chiến lược phòng bệnh đa tầng đối với sốt xuất huyết Dengue",
            "Cảnh báo y tế",
            "10 tháng đầu năm 2026 Việt Nam ghi nhận hơn 170.000 ca SXHD (21 tử vong), >50% ở người lớn; kiểm soát véc-tơ là nền tảng kết hợp cùng tiêm chủng và theo dõi sớm.",
            "• Thực trạng và mức độ nguy hiểm: Theo Bộ Y tế, trong 10 tháng đầu năm 2026 cả nước ghi nhận hơn 170.000 ca mắc sốt xuất huyết Dengue (SXHD), trong đó 21 trường hợp tử vong; bệnh lưu hành quanh năm. Năm 2025, SXHD thuộc nhóm bệnh truyền nhiễm có tỷ lệ mắc cao nhất và tỷ lệ tử vong trên 100.000 dân cao thứ hai tại Việt Nam (chỉ sau bệnh dại).\n\n" +
            "• Đối tượng và giai đoạn dễ chuyển nặng: Hơn 50% ca mắc ghi nhận ở người trưởng thành. Từ ngày thứ 3 đến ngày thứ 7, dù có thể giảm hoặc hết sốt, người bệnh vẫn đối mặt nguy cơ sốc, xuất huyết nặng, suy đa tạng. Nguy cơ mắc SXHD nặng cao hơn 2 lần ở người tăng huyết áp, gần 3 lần ở người đái tháo đường và hơn 4 lần ở người bệnh thận.\n\n" +
            "• Phòng bệnh đa tầng: Tại Hội nghị SXHD 2026 (ngày 5–6/11 tại Hà Nội, hơn 700 chuyên gia), TTND.GS.TS Nguyễn Văn Kính nhấn mạnh SXHD chưa có thuốc điều trị đặc hiệu nên phòng bệnh giữ vai trò đặc biệt quan trọng; kiểm soát muỗi và loại bỏ nước đọng vẫn là nền tảng. Thực tiễn tại Brazil (TS.BS Rosana Richtmann chia sẻ) triển khai vắc-xin từ năm 2024 qua 2.752 đô thị với 24 triệu liều cho thấy tiêm đủ hai mũi giúp giảm ca có triệu chứng và nhập viện ở thanh thiếu niên.\n\n" +
            "Tại Việt Nam, vắc-xin phòng SXHD đã được Bộ Y tế phê duyệt lưu hành từ năm 2024; việc tiêm chủng cần căn cứ chỉ định, tình trạng sức khỏe từng người dưới tư vấn nhân viên y tế.",
            "https://moh.gov.vn/",
            "asset:health_corner_sxhd_1.png",
            null,
            "Ban biên tập Y tế",
            "Quản trị viên",
            new DateTime(2026, 12, 5, 16, 15, 0),
            null,
            HealthCornerStatus.Published,
            new[]
            {
                "asset:health_corner_sxhd_1.png",
                "asset:health_corner_sxhd_2.png",
                "asset:health_corner_sxhd_3.png"
            },
            null,
            "admin01",
            "Thông Tin Chính Phủ"));

        _ds.Add(new HealthCornerArticle(
            100003,
            "“Ông vua giải phẫu” của y học Việt Nam: Người Việt đầu tiên nhận Giải thưởng Testut danh giá",
            "Lịch sử y học",
            "GS.BS Đỗ Xuân Hợp (1906–1985) gắn bó Bộ môn Giải phẫu học Đại học Y Hà Nội từ 1932, nhận Giải Testut năm 1949 và biên soạn bộ sách Giải phẫu học gần 1.500 trang.",
            "Nhắc đến những người đặt nền móng cho ngành Giải phẫu học Việt Nam, giới chuyên môn nhắc tới GS.BS Đỗ Xuân Hợp – người được tôn vinh là \"ông vua giải phẫu\".\n\n" +
            "• Dấu ấn nghiên cứu và Giải thưởng Testut: Năm 1932, khi mới 26 tuổi, ông trở thành trợ lý giảng dạy Bộ môn Giải phẫu học tại Đại học Y Hà Nội. Suốt 10 năm nghiên cứu cùng GS Pierre Huard, hai ông thực hiện công trình Hình thái học nhân thể và giải phẫu học nghệ thuật về đặc điểm hình thái cơ thể người Việt Nam và Đông Dương. Năm 1949, công trình giúp Đỗ Xuân Hợp trở thành người Việt Nam đầu tiên nhận Giải thưởng Testut (hơn 30 năm sau mới đến GS Tôn Thất Tùng là người thứ hai).\n\n" +
            "• Di sản Việt hóa tri thức: GS Đỗ Xuân Hợp xây dựng bộ sách Giải phẫu học bằng tiếng Việt gần 1.500 trang, góp phần Việt hóa hàng chục nghìn thuật ngữ y khoa phục vụ giảng dạy và nghiên cứu tại Việt Nam trước khi qua đời năm 1985.",
            "https://hmu.edu.vn/",
            "asset:health_corner_doxuanhop.png",
            null,
            "Cố vấn y khoa",
            "Bác sĩ",
            new DateTime(2026, 12, 5, 14, 0, 0),
            null,
            HealthCornerStatus.Published,
            new[] { "asset:health_corner_doxuanhop.png" },
            null,
            "bacsi01",
            "Kiến thức Y khoa"));

        _ds.Add(new HealthCornerArticle(
            100004,
            "Tại sao bạn có thể lướt TikTok đến 3h sáng nhưng học bài 30 phút đã buồn ngủ?",
            "Sống khỏe",
            "Mỗi cú lướt sẽ nạp 1 liều dopamine nhanh trong khi việc học thì quá lâu để có kết quả — hiểu cơ chế phần thưởng của não bộ để lấy lại khả năng tập trung.",
            "Mỗi cú lướt sẽ nạp 1 liều dopamine nhanh trong khi việc học thì quá lâu để có kết quả!\n\n" +
            "Bạn định ngồi học tập, làm việc 2 tiếng, vừa mở laptop, mở sách được 5 phút đã thấy buồn ngủ ngáp ngắn ngáp dài, thế là cầm điện thoại lên lướt TikTok một chút, đến lúc nhìn lại đồng hồ thì cả tiếng đã trôi qua chưa?\n\n" +
            "Để giải thích chuyện này phải biết về dopamine, một chất dẫn truyền thần kinh tham gia vào hệ thống phần thưởng, động lực và khả năng học hỏi của não bộ.\n\n" +
            "Khi lướt video ngắn, mỗi cú vuốt lại mang đến một nội dung mới mà bạn không thể đoán trước. Có thể là một video hài hước, một cô gái xinh đẹp hoặc một câu chuyện giật gân. Chính sự mới lạ và phần thưởng khó đoán này có thể kích thích hệ thống dopamine, khiến bạn liên tục muốn xem thêm. Đáng quan ngại là não bộ có thể dần quen với việc nhận được những phần thưởng hấp dẫn mà gần như chẳng cần bỏ ra chút công sức nào.\n\n" +
            "Trong khi đó, học tập và làm việc lại đòi hỏi sự tập trung kéo dài. Bạn có thể phải đọc sách nhiều giờ mới hiểu một chương, học ngoại ngữ nhiều tháng mới giao tiếp được hoặc làm việc cả năm mới nhìn thấy thành quả. Khi quá quen với những kích thích nhanh, bạn có thể ngày càng khó chịu đựng cảm giác nhàm chán, dễ bỏ dở công việc và liên tục tìm đến điện thoại. Lâu dần, thời gian dành cho học tập, vận động, giao tiếp và cả giấc ngủ đều có nguy cơ bị thu hẹp. Một số nghiên cứu cũng ghi nhận mối liên hệ giữa việc sử dụng video ngắn quá mức với khả năng chú ý và kiểm soát hành vi kém hơn, dù chưa chứng minh được quan hệ nhân quả.\n\n" +
            "Vấn đề không phải dopamine bị phá hủy, mà là bạn có thể đang đánh đổi khả năng tập trung, sự kiên nhẫn và những mục tiêu dài hạn để lấy vài giây giải trí tức thì. Nhiều bạn lên mạng ngộ nhận mình bị ADHD, không tập trung làm gì được, trước hết hãy tập kiểm soát thời gian lướt điện thoại trước khi thói quen ấy bắt đầu kiểm soát thời gian của bạn cái đã.",
            "https://www.health.harvard.edu/",
            "asset:health_corner_dopamine_1.png",
            null,
            "Cố vấn y khoa",
            "Bác sĩ",
            new DateTime(2026, 12, 5, 11, 20, 0),
            null,
            HealthCornerStatus.Published,
            new[]
            {
                "asset:health_corner_dopamine_1.png",
                "asset:health_corner_dopamine_2.png"
            },
            null,
            "bacsi01",
            "ParentLab"));

        _ds.Add(new HealthCornerArticle(
            100005,
            "Vì sao bị tiêu chảy thường gây cảm giác nóng rát vùng hậu môn?",
            "Kiến thức y khoa",
            "Theo BOX Y Khoa, cảm giác nóng rát quanh hậu môn khi bị tiêu chảy xuất phát từ enzym tiêu hóa và acid mật đào thải quá nhanh gây kích ứng da.",
            "Khi bị tiêu chảy, thức ăn và dịch ruột di chuyển qua đường tiêu hóa với tốc độ nhanh hơn bình thường rất nhiều khiến lượng nước, enzym tiêu hóa và acid mật chưa kịp tái hấp thu hay trung hòa.\n\n" +
            "Chính lượng enzym tiêu hóa cùng acid mật bị đào thải quá nhanh này là nguyên nhân trực tiếp gây kích ứng vùng niêm mạc và vùng da mỏng quanh hậu môn, tạo cảm giác nóng rát khó chịu.\n\n" +
            "Khi gặp tình trạng này, nên ưu tiên vệ sinh nhẹ nhàng bằng nước ấm thay vì chà xát mạnh bằng giấy khô, kết hợp bù nước – điện giải đầy đủ và đi khám nếu tiêu chảy kéo dài hoặc kèm sốt, phân có máu.",
            "https://www.msdmanuals.com/",
            "asset:health_corner_boxykhoa.png",
            null,
            "Cố vấn y khoa",
            "Bác sĩ",
            new DateTime(2026, 12, 5, 9, 10, 0),
            null,
            HealthCornerStatus.Published,
            new[] { "asset:health_corner_boxykhoa.png" },
            null,
            "bacsi01",
            null));

        DateTime now = DateTime.Now;
        DateTime demoHenDang = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0).AddMinutes(5);

        _ds.Add(new HealthCornerArticle(
            100006,
            "Phân biệt cảm lạnh thông thường và cúm mùa khi thời tiết giao mùa",
            "Bệnh lý thường gặp",
            "Sốt cao đột ngột, đau nhức toàn thân là dấu hiệu điển hình của cúm mùa, trong khi cảm lạnh thường khởi phát từ từ với nghẹt mũi nhẹ.",
            "Khi thời tiết chuyển mùa, nhiều người dễ nhầm lẫn giữa cảm lạnh thông thường và cúm mùa dẫn tới tự ý dùng thuốc kháng sinh không cần thiết.\n\n" +
            "• Cảm lạnh thông thường: Thường khởi phát chậm, chủ yếu hắt hơi, nghẹt mũi, rát họng nhẹ và ít khi sốt cao.\n" +
            "• Cúm mùa (Influenza): Thường bùng phát đột ngột với sốt 38,5–39,5 °C, ớn lạnh, đau mỏi cơ bắp toàn thân, mệt mỏi kiệt sức và ho khan kéo dài.\n\n" +
            "Người có bệnh nền tim mạch, hen phế quản, người cao tuổi hoặc phụ nữ mang thai khi có dấu hiệu nghi ngờ cúm kèm khó thở nên tới cơ sở y tế thăm khám sớm trong 48 giờ đầu.",
            "https://moh.gov.vn/tin-tong-hop",
            null,
            null,
            "Ban biên tập Y tế",
            "Quản trị viên",
            null,
            demoHenDang,
            HealthCornerStatus.Scheduled,
            null,
            null,
            "admin01",
            null));
    }

    public List<HealthCornerArticle> LayTheoTrangThai(HealthCornerStatus status)
        => LayTheoTrangThaiVaQuyen(status, true, null);

    public List<HealthCornerArticle> LayTheoTrangThaiVaQuyen(HealthCornerStatus status, bool laSystemAdmin, string? username)
    {
        lock (_lock)
        {
            if (status == HealthCornerStatus.Published)
            {
                return _ds.Where(x => x.Status == HealthCornerStatus.Published)
                    .OrderByDescending(x => x.PublishedAt ?? DateTime.MaxValue)
                    .ThenByDescending(x => x.ArticleId)
                    .ToList();
            }

            IEnumerable<HealthCornerArticle> q = _ds.Where(x => x.Status == HealthCornerStatus.Scheduled);
            if (!laSystemAdmin)
            {
                string u = (username ?? string.Empty).Trim();
                q = q.Where(x => !string.IsNullOrEmpty(u) && string.Equals(x.AuthorUsername, u, StringComparison.OrdinalIgnoreCase));
            }
            return q.OrderBy(x => x.ScheduledAt ?? DateTime.MaxValue)
                .ThenByDescending(x => x.ArticleId)
                .ToList();
        }
    }

    public List<HealthCornerArticle> LayTatCa()
    {
        lock (_lock)
            return _ds.ToList();
    }

    public List<string> LayTatCaChuDe()
    {
        lock (_lock)
        {
            var result = new List<string>(_chuDeMacDinh);
            foreach (var bai in _ds)
            {
                string cat = (bai.Category ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(cat) && !result.Any(x => string.Equals(x, cat, StringComparison.OrdinalIgnoreCase)))
                    result.Add(cat);
            }
            return result;
        }
    }

    public HealthCornerArticle Them(HealthCornerArticle bai)
    {
        HealthCornerArticle moi;
        lock (_lock)
        {
            moi = bai with { ArticleId = ++_nextId };
            _ds.Insert(0, moi);
        }
        ThayDoi?.Invoke();
        return moi;
    }

    public bool CapNhat(HealthCornerArticle bai)
    {
        bool ok = false;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.ArticleId == bai.ArticleId);
            if (idx >= 0)
            {
                _ds[idx] = bai;
                ok = true;
            }
        }
        if (ok) ThayDoi?.Invoke();
        return ok;
    }

    public bool Xoa(long articleId)
    {
        bool ok = false;
        lock (_lock)
        {
            ok = _ds.RemoveAll(x => x.ArticleId == articleId) > 0;
            _removedArticleIds.Remove(articleId);
            _removedArticles.Remove(articleId);
            _lockedRemovedWarnIds.Remove(articleId);
        }
        if (ok) ThayDoi?.Invoke();
        return ok;
    }

    public bool DaBiGo(long articleId)
    {
        lock (_lock)
            return _removedArticleIds.Contains(articleId);
    }

    public bool DaKhoaThongBaoGo(long articleId)
    {
        lock (_lock)
            return _lockedRemovedWarnIds.Contains(articleId);
    }

    public void DanhDauDaKhoaThongBaoGo(long articleId)
    {
        lock (_lock)
            _lockedRemovedWarnIds.Add(articleId);
    }

    public List<HealthCornerArticle> LayBaiDaBiGoTrongPhien()
    {
        lock (_lock)
            return _removedArticles.Values.ToList();
    }

    public bool DanhDauDaBiGoTuServer(long articleId, string? title = null)
    {
        if (articleId <= 0) return false;
        string resolvedTitle = (title ?? string.Empty).Trim();
        lock (_lock)
        {
            _removedArticleIds.Add(articleId);
            var existing = _ds.FirstOrDefault(x => x.ArticleId == articleId);
            if (existing != null)
            {
                if (string.IsNullOrWhiteSpace(resolvedTitle))
                    resolvedTitle = existing.Title;
                _removedArticles[articleId] = existing;
                _ds.RemoveAll(x => x.ArticleId == articleId);
            }
            else if (!string.IsNullOrWhiteSpace(resolvedTitle) && !_removedArticles.ContainsKey(articleId))
            {
                _removedArticles[articleId] = new HealthCornerArticle(
                    articleId,
                    resolvedTitle,
                    "Kiến thức y khoa",
                    "Bài viết này đã bị quản trị viên gỡ bỏ khỏi Góc sức khỏe.",
                    string.Empty,
                    string.Empty,
                    null,
                    null,
                    "Ban biên tập Y tế",
                    "Quản trị viên",
                    DateTime.Now,
                    null,
                    HealthCornerStatus.Published);
            }
        }
        BaiVietBiGo?.Invoke(articleId, resolvedTitle);
        ThayDoi?.Invoke();
        return true;
    }

    public HealthCornerArticle? DangNgay(long articleId)
    {
        HealthCornerArticle? updated = null;
        lock (_lock)
        {
            int idx = _ds.FindIndex(x => x.ArticleId == articleId);
            if (idx >= 0)
            {
                updated = _ds[idx] with
                {
                    Status = HealthCornerStatus.Published,
                    PublishedAt = DateTime.Now,
                    ScheduledAt = null
                };
                _ds.RemoveAt(idx);
                _ds.Insert(0, updated);
            }
        }
        if (updated != null) ThayDoi?.Invoke();
        return updated;
    }

    public void NapToanBo(IEnumerable<HealthCornerArticle> danhSach)
    {
        if (danhSach == null) return;
        lock (_lock)
        {
            _ds.Clear();
            _ds.AddRange(danhSach);
            long maxId = _ds.Count > 0 ? _ds.Max(x => x.ArticleId) : 0;
            if (maxId >= _nextId) _nextId = maxId + 1;
        }
        ThayDoi?.Invoke();
    }

    public void ChenLenDau(HealthCornerArticle baiMoi)
    {
        if (baiMoi == null) return;
        lock (_lock)
        {
            _ds.RemoveAll(x => x.ArticleId == baiMoi.ArticleId);
            long id = baiMoi.ArticleId > 0 ? baiMoi.ArticleId : ++_nextId;
            if (id >= _nextId) _nextId = id + 1;
            _ds.Insert(0, baiMoi with { ArticleId = id });
        }
        ThayDoi?.Invoke();
    }

    public void UpsertTuServer(HealthCornerArticle raw)
    {
        if (raw == null) return;
        DateTime? pubLocal = raw.PublishedAt.HasValue
            ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.PublishedAt.Value)
            : null;
        DateTime? schedLocal = raw.ScheduledAt.HasValue
            ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ScheduledAt.Value)
            : null;
        var article = raw with { PublishedAt = pubLocal, ScheduledAt = schedLocal };

        lock (_lock)
        {
            _removedArticleIds.Remove(article.ArticleId);
            _removedArticles.Remove(article.ArticleId);
            _lockedRemovedWarnIds.Remove(article.ArticleId);
            int idx = _ds.FindIndex(x => x.ArticleId == article.ArticleId);
            if (idx >= 0)
            {
                var cu = _ds[idx];
                bool sameTitle = string.Equals(cu.Title.Trim(), article.Title.Trim(), StringComparison.OrdinalIgnoreCase);
                _ds[idx] = sameTitle
                    ? article with
                    {
                        ImageBytes = article.ImageBytes ?? cu.ImageBytes,
                        ImageBytesList = article.ImageBytesList ?? cu.ImageBytesList,
                        ImagePath = string.IsNullOrWhiteSpace(article.ImagePath) ? cu.ImagePath : article.ImagePath,
                        ImagePaths = (article.ImagePaths == null || article.ImagePaths.Count == 0) ? cu.ImagePaths : article.ImagePaths
                    }
                    : article;
            }
            else
            {
                _ds.Insert(0, article);
            }
            if (article.ArticleId >= _nextId) _nextId = article.ArticleId + 1;
        }
        ThayDoi?.Invoke();
    }

    public void ApDungDongBoServer(IEnumerable<HealthCornerArticle> serverArticles, IEnumerable<long> deletedIds)
    {
        bool changed = false;
        lock (_lock)
        {
            if (deletedIds != null)
            {
                var delSet = new HashSet<long>(deletedIds);
                if (delSet.Count > 0)
                {
                    foreach (long id in delSet)
                        _removedArticleIds.Add(id);
                    if (_ds.RemoveAll(x => delSet.Contains(x.ArticleId)) > 0)
                        changed = true;
                }
            }
            if (serverArticles != null)
            {
                foreach (var raw in serverArticles)
                {
                    DateTime? pubLocal = raw.PublishedAt.HasValue
                        ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.PublishedAt.Value)
                        : null;
                    DateTime? schedLocal = raw.ScheduledAt.HasValue
                        ? UserProfileHistoryService.ChuanHoaGioDiaPhuong(raw.ScheduledAt.Value)
                        : null;
                    var article = raw with { PublishedAt = pubLocal, ScheduledAt = schedLocal };
                    int idx = _ds.FindIndex(x => x.ArticleId == article.ArticleId);
                    if (idx >= 0)
                    {
                        var cu = _ds[idx];
                        bool sameTitle = string.Equals(cu.Title.Trim(), article.Title.Trim(), StringComparison.OrdinalIgnoreCase);
                        _ds[idx] = sameTitle
                            ? article with
                            {
                                ImageBytes = article.ImageBytes ?? cu.ImageBytes,
                                ImageBytesList = article.ImageBytesList ?? cu.ImageBytesList,
                                ImagePath = string.IsNullOrWhiteSpace(article.ImagePath) ? cu.ImagePath : article.ImagePath,
                                ImagePaths = (article.ImagePaths == null || article.ImagePaths.Count == 0) ? cu.ImagePaths : article.ImagePaths
                            }
                            : article;
                    }
                    else
                    {
                        _ds.Insert(0, article);
                    }
                    if (article.ArticleId >= _nextId) _nextId = article.ArticleId + 1;
                    changed = true;
                }
            }
        }
        if (changed) ThayDoi?.Invoke();
    }

    public bool CoBaiHenGioDenHan
    {
        get
        {
            lock (_lock)
            {
                DateTime now = DateTime.Now;
                return _ds.Any(x => x.Status == HealthCornerStatus.Scheduled && x.ScheduledAt.HasValue && x.ScheduledAt.Value <= now.AddMinutes(1));
            }
        }
    }
}
