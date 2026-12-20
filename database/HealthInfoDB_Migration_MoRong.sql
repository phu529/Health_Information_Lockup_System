/*
 * HealthInfoDB - Script SQL Migration Mở Rộng (Idempotent - Chạy nhiều lần 0 lỗi)
 * Bao gồm:
 *   1. Mở rộng dbo.Symptoms (MucNguyHiem, HuongDanSoCuu)
 *   2. Chỉ mục dbo.Sessions tối ưu truy vấn TOP 30–50
 *   3. Bảng mới: QuickSurveys (6 phần A–F), TuDongNghia, BacSi, TinNhan,
 *      ThongBao, ThongBao_DaDoc (DaAn), NhacNho (2 phía), BaoLoi, FAQ
 *   4. Góc sức khỏe: dbo.BaiViet & dbo.BaiViet_DaDoc (khóa chính kép,
 *      chỉ mục (TrangThai, ThoiGianDang), SYSDATETIME())
 * Lưu ý: Không tạo bảng Dashboard.
 */

USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Dừng để tránh tạo đối tượng nhầm nơi.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* =========================================================================
       1. MỞ RỘNG BẢNG HIỆN CÓ: dbo.Symptoms (MucNguyHiem, HuongDanSoCuu)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.Symptoms', N'U') IS NOT NULL
    BEGIN
        IF COL_LENGTH(N'dbo.Symptoms', N'MucNguyHiem') IS NULL
        BEGIN
            EXEC(N'
                ALTER TABLE dbo.Symptoms
                ADD MucNguyHiem nvarchar(30) NOT NULL
                    CONSTRAINT CK_Symptoms_MucNguyHiem CHECK (MucNguyHiem IN (N''Thấp'', N''Trung bình'', N''Cao'', N''Khẩn cấp''))
                    CONSTRAINT DF_Symptoms_MucNguyHiem DEFAULT N''Thấp'' WITH VALUES;
            ');
        END;

        IF COL_LENGTH(N'dbo.Symptoms', N'HuongDanSoCuu') IS NULL
        BEGIN
            EXEC(N'
                ALTER TABLE dbo.Symptoms
                ADD HuongDanSoCuu nvarchar(max) NULL;
            ');
        END;
    END;

    /* =========================================================================
       2. CHỈ MỤC TỐI ƯU SESSIONS TOP 30–50
       ========================================================================= */
    IF OBJECT_ID(N'dbo.Sessions', N'U') IS NOT NULL
    BEGIN
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.Sessions')
              AND name = N'IX_Sessions_User_TaoLuc'
        )
        BEGIN
            EXEC(N'
                CREATE NONCLUSTERED INDEX IX_Sessions_User_TaoLuc
                ON dbo.Sessions (UserID, TaoLuc DESC)
                INCLUDE (HetHanLuc, ThuHoiLuc, ClientIP, UserAgent);
            ');
        END;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.Sessions')
              AND name = N'IX_Sessions_TaoLuc_Top'
        )
        BEGIN
            EXEC(N'
                CREATE NONCLUSTERED INDEX IX_Sessions_TaoLuc_Top
                ON dbo.Sessions (TaoLuc DESC)
                INCLUDE (UserID, HetHanLuc, ThuHoiLuc, ClientIP);
            ');
        END;
    END;

    /* =========================================================================
       3. dbo.QuickSurveys (ĐỦ 6 PHẦN A–F)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.QuickSurveys', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.QuickSurveys (
            SurveyID            int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID              int NOT NULL,
            -- Phần A: Thông tin chung & Triệu chứng hiện tại
            PhanA_TrieuChung    nvarchar(max) NOT NULL,
            -- Phần B: Tiền sử bệnh lý & Dị ứng
            PhanB_TienSu        nvarchar(max) NULL,
            -- Phần C: Thói quen sinh hoạt (giấc ngủ, hút thuốc, rượu bia)
            PhanC_SinhHoat      nvarchar(max) NULL,
            -- Phần D: Dinh dưỡng & Vận động
            PhanD_DinhDuong     nvarchar(max) NULL,
            -- Phần E: Sức khỏe tinh thần & Căng thẳng
            PhanE_TamLy         nvarchar(max) NULL,
            -- Phần F: Mục tiêu & Nhu cầu tư vấn
            PhanF_MucTieu       nvarchar(max) NULL,
            MucDoRuiRo          nvarchar(30) NOT NULL
                CONSTRAINT DF_QuickSurveys_MucDoRuiRo DEFAULT N'Thấp'
                CONSTRAINT CK_QuickSurveys_MucDoRuiRo CHECK (MucDoRuiRo IN (N'Thấp', N'Trung bình', N'Cao', N'Cần khám ngay')),
            KetQuaTomTat        nvarchar(2000) NULL,
            NgayThucHien        datetime2(3) NOT NULL
                CONSTRAINT DF_QuickSurveys_NgayThucHien DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT FK_QuickSurveys_Users
                FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.QuickSurveys')
          AND name = N'IX_QuickSurveys_User_Ngay'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_QuickSurveys_User_Ngay
            ON dbo.QuickSurveys (UserID, NgayThucHien DESC);
        ');
    END;

    /* =========================================================================
       4. dbo.TuDongNghia (Từ đồng nghĩa hỗ trợ tra cứu)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.TuDongNghia', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.TuDongNghia (
            TuDongNghiaID   int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TuKhoaGoc       nvarchar(200) NOT NULL,
            TuDongNghia     nvarchar(200) NOT NULL,
            LoaiDoiTuong    varchar(30) NOT NULL
                CONSTRAINT DF_TuDongNghia_Loai DEFAULT 'General'
                CONSTRAINT CK_TuDongNghia_Loai CHECK (LoaiDoiTuong IN ('General', 'Disease', 'Symptom', 'Medicine')),
            IsActive        bit NOT NULL CONSTRAINT DF_TuDongNghia_IsActive DEFAULT (1),
            NgayTao         datetime2(3) NOT NULL CONSTRAINT DF_TuDongNghia_NgayTao DEFAULT (SYSUTCDATETIME())
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.TuDongNghia')
          AND name = N'UX_TuDongNghia_CapTu'
    )
    BEGIN
        EXEC(N'
            CREATE UNIQUE NONCLUSTERED INDEX UX_TuDongNghia_CapTu
            ON dbo.TuDongNghia (TuKhoaGoc, TuDongNghia);
        ');
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.TuDongNghia')
          AND name = N'IX_TuDongNghia_TuDongNghia'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_TuDongNghia_TuDongNghia
            ON dbo.TuDongNghia (TuDongNghia)
            INCLUDE (TuKhoaGoc, LoaiDoiTuong)
            WHERE IsActive = 1;
        ');
    END;

    /* =========================================================================
       5. dbo.BacSi (Danh bạ bác sĩ tư vấn)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.BacSi', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.BacSi (
            BacSiID         int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID          int NULL,
            HoTen           nvarchar(100) NOT NULL,
            ChuyenKhoa      nvarchar(150) NOT NULL,
            HocVi           nvarchar(50) NULL,
            BenhVien        nvarchar(200) NULL,
            SoDienThoai     varchar(20) NULL,
            Email           nvarchar(100) NULL,
            KinhNghiemNam   int NULL CONSTRAINT CK_BacSi_KinhNghiem CHECK (KinhNghiemNam IS NULL OR KinhNghiemNam >= 0),
            MoTa            nvarchar(max) NULL,
            TrangThai       nvarchar(30) NOT NULL
                CONSTRAINT DF_BacSi_TrangThai DEFAULT N'Sẵn sàng'
                CONSTRAINT CK_BacSi_TrangThai CHECK (TrangThai IN (N'Sẵn sàng', N'Bận', N'Tạm nghỉ')),
            IsActive        bit NOT NULL CONSTRAINT DF_BacSi_IsActive DEFAULT (1),
            NgayTao         datetime2(3) NOT NULL CONSTRAINT DF_BacSi_NgayTao DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT FK_BacSi_Users
                FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.BacSi')
          AND name = N'IX_BacSi_ChuyenKhoa'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_BacSi_ChuyenKhoa
            ON dbo.BacSi (ChuyenKhoa, IsActive);
        ');
    END;

    /* =========================================================================
       6. dbo.TinNhan (Nhắn tin tư vấn giữa Người dùng & Bác sĩ)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.TinNhan', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.TinNhan (
            TinNhanID       bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            NguoiGuiID      int NOT NULL,
            NguoiNhanID     int NOT NULL,
            BacSiID         int NULL,
            NoiDung         nvarchar(max) NOT NULL,
            DaDoc           bit NOT NULL CONSTRAINT DF_TinNhan_DaDoc DEFAULT (0),
            ThoiGianGui     datetime2(3) NOT NULL CONSTRAINT DF_TinNhan_ThoiGianGui DEFAULT (SYSUTCDATETIME()),
            ThoiGianDoc     datetime2(3) NULL,

            CONSTRAINT FK_TinNhan_NguoiGui  FOREIGN KEY (NguoiGuiID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_TinNhan_NguoiNhan FOREIGN KEY (NguoiNhanID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_TinNhan_BacSi     FOREIGN KEY (BacSiID) REFERENCES dbo.BacSi(BacSiID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.TinNhan')
          AND name = N'IX_TinNhan_HoiThoai'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_TinNhan_HoiThoai
            ON dbo.TinNhan (NguoiGuiID, NguoiNhanID, ThoiGianGui DESC);
        ');
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.TinNhan')
          AND name = N'IX_TinNhan_NguoiNhan_ChuaDoc'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_TinNhan_NguoiNhan_ChuaDoc
            ON dbo.TinNhan (NguoiNhanID, DaDoc, ThoiGianGui DESC);
        ');
    END;

    /* =========================================================================
       7. dbo.ThongBao & dbo.ThongBao_DaDoc (có DaAn)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.ThongBao', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ThongBao (
            ThongBaoID      int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TieuDe          nvarchar(200) NOT NULL,
            NoiDung         nvarchar(max) NOT NULL,
            LoaiThongBao    varchar(30) NOT NULL
                CONSTRAINT DF_ThongBao_Loai DEFAULT 'HeThong'
                CONSTRAINT CK_ThongBao_Loai CHECK (LoaiThongBao IN ('HeThong', 'CanhBao', 'NhacNho', 'BaiViet', 'Khac')),
            NguoiTaoID      int NULL,
            DoiTuongNhan    varchar(20) NOT NULL
                CONSTRAINT DF_ThongBao_DoiTuong DEFAULT 'All'
                CONSTRAINT CK_ThongBao_DoiTuong CHECK (DoiTuongNhan IN ('All', 'User', 'Admin')),
            TargetUserID    int NULL,
            IsActive        bit NOT NULL CONSTRAINT DF_ThongBao_IsActive DEFAULT (1),
            NgayTao         datetime2(3) NOT NULL CONSTRAINT DF_ThongBao_NgayTao DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT FK_ThongBao_NguoiTao   FOREIGN KEY (NguoiTaoID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_ThongBao_TargetUser FOREIGN KEY (TargetUserID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF OBJECT_ID(N'dbo.ThongBao_DaDoc', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ThongBao_DaDoc (
            ThongBaoID      int NOT NULL,
            UserID          int NOT NULL,
            DaDoc           bit NOT NULL CONSTRAINT DF_ThongBaoDaDoc_DaDoc DEFAULT (1),
            DaAn            bit NOT NULL CONSTRAINT DF_ThongBaoDaDoc_DaAn DEFAULT (0),
            ThoiGianDoc     datetime2(3) NOT NULL CONSTRAINT DF_ThongBaoDaDoc_ThoiGianDoc DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT PK_ThongBao_DaDoc PRIMARY KEY (ThongBaoID, UserID),
            CONSTRAINT FK_ThongBaoDaDoc_ThongBao FOREIGN KEY (ThongBaoID) REFERENCES dbo.ThongBao(ThongBaoID),
            CONSTRAINT FK_ThongBaoDaDoc_Users    FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF COL_LENGTH(N'dbo.ThongBao_DaDoc', N'DaAn') IS NULL
    BEGIN
        EXEC(N'
            ALTER TABLE dbo.ThongBao_DaDoc
            ADD DaAn bit NOT NULL
                CONSTRAINT DF_ThongBaoDaDoc_DaAn_Upgrade DEFAULT (0) WITH VALUES;
        ');
    END;

    /* =========================================================================
       8. dbo.NhacNho (Nhắc nhở 2 phía: Người tạo <-> Người nhận)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.NhacNho', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.NhacNho (
            NhacNhoID           int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            NguoiTaoID          int NOT NULL,
            NguoiNhanID         int NOT NULL,
            BacSiID             int NULL,
            TieuDe              nvarchar(200) NOT NULL,
            NoiDung             nvarchar(1000) NULL,
            LoaiNhacNho         varchar(30) NOT NULL
                CONSTRAINT DF_NhacNho_Loai DEFAULT 'UongThuoc'
                CONSTRAINT CK_NhacNho_Loai CHECK (LoaiNhacNho IN ('UongThuoc', 'TaiKham', 'DoChiSo', 'SinhHoat', 'Khac')),
            ThoiGianNhac        datetime2(3) NOT NULL,
            LapLai              varchar(20) NOT NULL
                CONSTRAINT DF_NhacNho_LapLai DEFAULT 'MotLan'
                CONSTRAINT CK_NhacNho_LapLai CHECK (LapLai IN ('MotLan', 'HangNgay', 'HangTuan', 'HangThang')),
            TrangThai           nvarchar(30) NOT NULL
                CONSTRAINT DF_NhacNho_TrangThai DEFAULT N'Chờ nhắc'
                CONSTRAINT CK_NhacNho_TrangThai CHECK (TrangThai IN (N'Chờ nhắc', N'Đã gửi', N'Đã xác nhận', N'Bỏ qua', N'Đã hủy')),
            PhanHoiNguoiNhan    nvarchar(500) NULL,
            ThoiGianXacNhan     datetime2(3) NULL,
            NgayTao             datetime2(3) NOT NULL CONSTRAINT DF_NhacNho_NgayTao DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT FK_NhacNho_NguoiTao  FOREIGN KEY (NguoiTaoID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_NhacNho_NguoiNhan FOREIGN KEY (NguoiNhanID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_NhacNho_BacSi     FOREIGN KEY (BacSiID) REFERENCES dbo.BacSi(BacSiID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.NhacNho')
          AND name = N'IX_NhacNho_NguoiNhan_ThoiGian'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_NhacNho_NguoiNhan_ThoiGian
            ON dbo.NhacNho (NguoiNhanID, TrangThai, ThoiGianNhac);
        ');
    END;

    /* =========================================================================
       9. dbo.BaoLoi (Báo lỗi hệ thống / nội dung y khoa)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.BaoLoi', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.BaoLoi (
            BaoLoiID            int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID              int NULL,
            TieuDe              nvarchar(200) NOT NULL,
            MoTa                nvarchar(max) NOT NULL,
            LoaiLoi             varchar(30) NOT NULL
                CONSTRAINT DF_BaoLoi_Loai DEFAULT 'KyThuat'
                CONSTRAINT CK_BaoLoi_Loai CHECK (LoaiLoi IN ('KyThuat', 'DuLieuBenh', 'DuLieuThuoc', 'GiaoDien', 'Khac')),
            DoiTuongLienQuan    nvarchar(200) NULL,
            TrangThai           nvarchar(30) NOT NULL
                CONSTRAINT DF_BaoLoi_TrangThai DEFAULT N'Mới'
                CONSTRAINT CK_BaoLoi_TrangThai CHECK (TrangThai IN (N'Mới', N'Đang xử lý', N'Đã khắc phục', N'Từ chối')),
            NguoiXuLyID         int NULL,
            GhiChuXuLy          nvarchar(1000) NULL,
            NgayTao             datetime2(3) NOT NULL CONSTRAINT DF_BaoLoi_NgayTao DEFAULT (SYSUTCDATETIME()),
            NgayCapNhat         datetime2(3) NULL,

            CONSTRAINT FK_BaoLoi_Users     FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID),
            CONSTRAINT FK_BaoLoi_NguoiXuLy FOREIGN KEY (NguoiXuLyID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.BaoLoi')
          AND name = N'IX_BaoLoi_TrangThai_Ngay'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_BaoLoi_TrangThai_Ngay
            ON dbo.BaoLoi (TrangThai, NgayTao DESC);
        ');
    END;

    -- Bổ sung 3 cột tệp đính kèm cho phép NULL để tương thích chức năng upload báo lỗi
    IF COL_LENGTH(N'dbo.BaoLoi', N'TenTep') IS NULL
        EXEC(N'ALTER TABLE dbo.BaoLoi ADD TenTep nvarchar(260) NULL;');
    IF COL_LENGTH(N'dbo.BaoLoi', N'TongByte') IS NULL
        EXEC(N'ALTER TABLE dbo.BaoLoi ADD TongByte bigint NULL CONSTRAINT DF_BaoLoi_TongByte DEFAULT (0);');
    IF COL_LENGTH(N'dbo.BaoLoi', N'DuongDanTep') IS NULL
        EXEC(N'ALTER TABLE dbo.BaoLoi ADD DuongDanTep nvarchar(500) NULL;');

    /* =========================================================================
       9b. dbo.EmergencyAlerts (Tín hiệu khẩn cấp 115)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.EmergencyAlerts', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.EmergencyAlerts (
            AlertID     bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID      int NOT NULL,
            TrieuChung  nvarchar(300) NOT NULL,
            Muc         tinyint NOT NULL,
            TrangThai   varchar(20) NOT NULL CONSTRAINT DF_EmergencyAlerts_TrangThai DEFAULT 'Pending',
            ThoiGianBao datetime2(3) NOT NULL CONSTRAINT DF_EmergencyAlerts_ThoiGianBao DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT FK_EmergencyAlerts_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    /* =========================================================================
       10. dbo.FAQ (Câu hỏi thường gặp)
       ========================================================================= */
    IF OBJECT_ID(N'dbo.FAQ', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.FAQ (
            FaqID           int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            DanhMuc         nvarchar(100) NOT NULL CONSTRAINT DF_FAQ_DanhMuc DEFAULT N'Chung',
            CauHoi          nvarchar(500) NOT NULL,
            CauTraLoi       nvarchar(max) NOT NULL,
            ThuTu           int NOT NULL CONSTRAINT DF_FAQ_ThuTu DEFAULT (0),
            IsActive        bit NOT NULL CONSTRAINT DF_FAQ_IsActive DEFAULT (1),
            NgayTao         datetime2(3) NOT NULL CONSTRAINT DF_FAQ_NgayTao DEFAULT (SYSUTCDATETIME()),
            NgayCapNhat     datetime2(3) NULL
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.FAQ')
          AND name = N'IX_FAQ_DanhMuc_ThuTu'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_FAQ_DanhMuc_ThuTu
            ON dbo.FAQ (IsActive, DanhMuc, ThuTu);
        ');
    END;

    /* =========================================================================
       11. GÓC SỨC KHỎE: dbo.BaiViet & dbo.BaiViet_DaDoc
           - Khóa chính kép (BaiVietID, UserID) trên BaiViet_DaDoc
           - Chỉ mục (TrangThai, ThoiGianDang DESC) trên BaiViet
           - Dùng SYSDATETIME() cho thời gian đăng & mặc định
       ========================================================================= */
    IF OBJECT_ID(N'dbo.BaiViet', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.BaiViet (
            BaiVietID       int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            CategoryID      int NULL,
            TieuDe          nvarchar(300) NOT NULL,
            TomTat          nvarchar(1000) NULL,
            NoiDung         nvarchar(max) NOT NULL,
            ChuDe           nvarchar(100) NULL,
            AnhBiaUrl       nvarchar(500) NULL,
            Nguon           nvarchar(500) NULL,
            TacGiaID        int NULL,
            TrangThai       nvarchar(20) NOT NULL
                CONSTRAINT DF_BaiViet_TrangThai DEFAULT N'Nháp'
                CONSTRAINT CK_BaiViet_TrangThai CHECK (TrangThai IN (N'Nháp', N'Chờ đăng', N'Đã đăng', N'Đã ẩn')),
            ThoiGianDang    datetime2(3) NULL,
            NgayTao         datetime2(3) NOT NULL CONSTRAINT DF_BaiViet_NgayTao DEFAULT (SYSDATETIME()),
            NgayCapNhat     datetime2(3) NOT NULL CONSTRAINT DF_BaiViet_NgayCapNhat DEFAULT (SYSDATETIME()),

            CONSTRAINT FK_BaiViet_Categories FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID),
            CONSTRAINT FK_BaiViet_TacGia     FOREIGN KEY (TacGiaID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.BaiViet')
          AND name = N'IX_BaiViet_TrangThai_ThoiGianDang'
    )
    BEGIN
        EXEC(N'
            CREATE NONCLUSTERED INDEX IX_BaiViet_TrangThai_ThoiGianDang
            ON dbo.BaiViet (TrangThai, ThoiGianDang DESC)
            INCLUDE (TieuDe, TomTat, ChuDe, CategoryID, TacGiaID);
        ');
    END;

    IF OBJECT_ID(N'dbo.BaiViet_DaDoc', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.BaiViet_DaDoc (
            BaiVietID       int NOT NULL,
            UserID          int NOT NULL,
            ThoiGianDoc     datetime2(3) NOT NULL CONSTRAINT DF_BaiVietDaDoc_ThoiGianDoc DEFAULT (SYSDATETIME()),

            CONSTRAINT PK_BaiViet_DaDoc PRIMARY KEY (BaiVietID, UserID),
            CONSTRAINT FK_BaiVietDaDoc_BaiViet FOREIGN KEY (BaiVietID) REFERENCES dbo.BaiViet(BaiVietID),
            CONSTRAINT FK_BaiVietDaDoc_Users   FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    -- Chuyển cột dbo.AuditLogs.HanhDong sang nvarchar(60) để lưu đầy đủ Unicode tiếng Việt
    IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NOT NULL
       AND EXISTS (
           SELECT 1
           FROM sys.columns AS c
           INNER JOIN sys.types AS ty ON c.system_type_id = ty.user_type_id
           WHERE c.object_id = OBJECT_ID(N'dbo.AuditLogs')
             AND c.name = N'HanhDong'
             AND ty.name = N'varchar'
       )
    BEGIN
        EXEC(N'ALTER TABLE dbo.AuditLogs ALTER COLUMN HanhDong nvarchar(60) NOT NULL;');
    END;

    -- Bổ sung từ đồng nghĩa y khoa tiếng Việt mặc định (idempotent) vào dbo.TuDongNghia
    IF OBJECT_ID(N'dbo.TuDongNghia', N'U') IS NOT NULL
    BEGIN
        DECLARE @SynSeed TABLE (
            TuKhoaGoc nvarchar(200) NOT NULL,
            TuDongNghia nvarchar(200) NOT NULL,
            LoaiDoiTuong varchar(30) NOT NULL
        );

        INSERT INTO @SynSeed (TuKhoaGoc, TuDongNghia, LoaiDoiTuong)
        VALUES
            (N'Đau rát họng', N'đau họng', 'Symptom'),
            (N'Đau rát họng', N'rát họng', 'Symptom'),
            (N'Đau rát họng', N'ngứa họng', 'Symptom'),
            (N'Đau họng, nuốt đau', N'nuốt đau', 'Symptom'),
            (N'Ho khan, ho có đờm', N'ho đờm', 'Symptom'),
            (N'Ho khan, ho có đờm', N'ho có đờm', 'Symptom'),
            (N'Ho khan, ho có đờm', N'ho khan', 'Symptom'),
            (N'Ho khan, ho có đờm', N'ho ra đờm', 'Symptom'),
            (N'Ho kéo dài', N'ho lâu ngày', 'Symptom'),
            (N'Khạc đờm xanh hoặc vàng', N'khạc đờm', 'Symptom'),
            (N'Sổ mũi, nghẹt mũi', N'sổ mũi', 'Symptom'),
            (N'Sổ mũi, nghẹt mũi', N'chảy nước mũi', 'Symptom'),
            (N'Sổ mũi, nghẹt mũi', N'nghẹt mũi', 'Symptom'),
            (N'Sổ mũi, nghẹt mũi', N'tắc mũi', 'Symptom'),
            (N'Khó thở, thở khò khè', N'khó thở', 'Symptom'),
            (N'Khó thở, thở khò khè', N'thở khò khè', 'Symptom'),
            (N'Khó thở, thở khò khè', N'hụt hơi', 'Symptom'),
            (N'Khó thở, thở khò khè', N'thở gấp', 'Symptom'),
            (N'Khàn tiếng, mất tiếng', N'khàn giọng', 'Symptom'),
            (N'Khàn tiếng, mất tiếng', N'mất giọng', 'Symptom'),
            (N'Hắt hơi liên tục', N'nhảy mũi', 'Symptom'),
            (N'Sốt cao', N'sốt', 'Symptom'),
            (N'Sốt cao', N'nóng sốt', 'Symptom'),
            (N'Sốt cao', N'ớn lạnh', 'Symptom'),
            (N'Mệt mỏi, suy nhược', N'mệt mỏi', 'Symptom'),
            (N'Mệt mỏi, suy nhược', N'uể oải', 'Symptom'),
            (N'Mệt mỏi, suy nhược', N'suy nhược', 'Symptom'),
            (N'Đau bụng', N'đau dạ dày', 'Symptom'),
            (N'Đau bụng', N'đau bao tử', 'Symptom'),
            (N'Đau bụng', N'đau thượng vị', 'Symptom'),
            (N'Buồn nôn, nôn', N'buồn nôn', 'Symptom'),
            (N'Buồn nôn, nôn', N'mắc ói', 'Symptom'),
            (N'Buồn nôn, nôn', N'nôn ói', 'Symptom'),
            (N'Tiêu chảy', N'đi ngoài', 'Symptom'),
            (N'Tiêu chảy', N'đi phân lỏng', 'Symptom'),
            (N'Ợ chua, ợ nóng', N'trào ngược', 'Symptom'),
            (N'Vàng da, vàng mắt', N'vàng da', 'Symptom'),
            (N'Đau đầu, nhức mỏi cơ khớp', N'đau đầu', 'Symptom'),
            (N'Đau đầu, nhức mỏi cơ khớp', N'nhức đầu', 'Symptom'),
            (N'Chóng mặt', N'hoa mắt', 'Symptom'),
            (N'Chóng mặt', N'choáng váng', 'Symptom'),
            (N'Đau tức ngực', N'tức ngực', 'Symptom'),
            (N'Đau tức ngực', N'đau ngực', 'Symptom'),
            (N'Hồi hộp, đánh trống ngực', N'tim đập nhanh', 'Symptom'),
            (N'Phát ban, nổi mẩn', N'phát ban', 'Symptom'),
            (N'Phát ban, nổi mẩn', N'nổi mẩn đỏ', 'Symptom'),
            (N'Phát ban, nổi mẩn', N'mề đay', 'Symptom'),
            (N'Ngứa da', N'ngứa ngáy', 'Symptom'),
            (N'Đau khớp', N'nhức khớp', 'Symptom'),
            (N'Đau khớp', N'mỏi khớp', 'Symptom'),
            (N'Đau lưng', N'nhức lưng', 'Symptom'),
            (N'Cảm cúm mùa', N'cúm', 'Disease'),
            (N'Viêm họng cấp', N'viêm họng', 'Disease'),
            (N'Viêm xoang cấp', N'viêm xoang', 'Disease'),
            (N'Trào ngược dạ dày thực quản (GERD)', N'đau bao tử', 'Disease'),
            (N'Paracetamol', N'thuốc hạ sốt', 'Medicine'),
            (N'Paracetamol', N'thuốc giảm đau', 'Medicine');

        INSERT INTO dbo.TuDongNghia (TuKhoaGoc, TuDongNghia, LoaiDoiTuong, IsActive)
        SELECT s.TuKhoaGoc, s.TuDongNghia, s.LoaiDoiTuong, 1
        FROM @SynSeed AS s
        WHERE NOT EXISTS (
            SELECT 1
            FROM dbo.TuDongNghia AS t
            WHERE t.TuKhoaGoc = s.TuKhoaGoc
              AND t.TuDongNghia = s.TuDongNghia
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO