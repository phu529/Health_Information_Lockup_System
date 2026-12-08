-- =========================================================================
-- MIGRATION NÂNG CẤP SCHEMA HealthInfoDB (KHÔNG XÓA BẢNG / DỮ LIỆU CŨ)
-- Bổ sung cột mở rộng cho 5 bảng nền và tạo 7 bảng mở rộng:
--   SymptomSynonyms, ReferenceLinks, Doctors, QuickSurveys,
--   ThongBao, TinNhan, EmergencyAlerts
-- Yêu cầu đã chạy database/HealthInfoDB.sql trước khi chạy tệp này.
-- =========================================================================

USE master;
GO
IF DB_ID(N'HealthInfoDB') IS NULL
    THROW 51000, N'Chưa có CSDL HealthInfoDB. Hãy chạy database/HealthInfoDB.sql trước khi chạy migration.', 1;
GO
USE HealthInfoDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Chỉ chạy trên HealthInfoDB.', 1;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Categories', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Symptoms', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Diseases', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Medicines', N'U') IS NULL
   OR OBJECT_ID(N'dbo.HealthProfiles', N'U') IS NULL
BEGIN
    THROW 51001, N'Chưa có bảng nền. Hãy chạy database/HealthInfoDB.sql trước khi chạy migration.', 1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Cột mở rộng cho dbo.Categories
    IF COL_LENGTH(N'dbo.Categories', N'MaDanhMuc') IS NULL
        ALTER TABLE dbo.Categories ADD MaDanhMuc varchar(30) NULL;
    IF COL_LENGTH(N'dbo.Categories', N'MoTaNgan') IS NULL
        ALTER TABLE dbo.Categories ADD MoTaNgan nvarchar(300) NULL;
    IF COL_LENGTH(N'dbo.Categories', N'ThuTuHienThi') IS NULL
        ALTER TABLE dbo.Categories ADD ThuTuHienThi int NOT NULL DEFAULT 0;

    -- 2. Cột mở rộng cho dbo.Symptoms
    IF COL_LENGTH(N'dbo.Symptoms', N'CategoryID') IS NULL
        ALTER TABLE dbo.Symptoms ADD CategoryID int NULL REFERENCES dbo.Categories(CategoryID);
    IF COL_LENGTH(N'dbo.Symptoms', N'MucNguyHiem') IS NULL
        ALTER TABLE dbo.Symptoms ADD MucNguyHiem tinyint NOT NULL DEFAULT 0 CHECK (MucNguyHiem IN (0, 1, 2));
    IF COL_LENGTH(N'dbo.Symptoms', N'HuongDanSoCuu') IS NULL
        ALTER TABLE dbo.Symptoms ADD HuongDanSoCuu nvarchar(max) NULL;

    -- 3. Bảng từ đồng nghĩa triệu chứng (dbo.SymptomSynonyms)
    IF OBJECT_ID(N'dbo.SymptomSynonyms', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.SymptomSynonyms (
            SynonymID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            SymptomID int NOT NULL,
            TuDongNghia nvarchar(150) NOT NULL,
            FOREIGN KEY (SymptomID) REFERENCES dbo.Symptoms(SymptomID)
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SymptomSynonyms') AND name = N'IX_SymptomSynonyms_Keyword')
        EXEC(N'CREATE INDEX IX_SymptomSynonyms_Keyword ON dbo.SymptomSynonyms (TuDongNghia, SymptomID);');

    -- 4. Cột mở rộng cho dbo.Diseases
    IF COL_LENGTH(N'dbo.Diseases', N'SoTrieuChungDu') IS NULL
        ALTER TABLE dbo.Diseases ADD SoTrieuChungDu tinyint NOT NULL DEFAULT 3;
    IF COL_LENGTH(N'dbo.Diseases', N'ChuyenKhoa') IS NULL
        ALTER TABLE dbo.Diseases ADD ChuyenKhoa nvarchar(150) NULL;
    IF COL_LENGTH(N'dbo.Diseases', N'DiemPhoBien') IS NULL
        ALTER TABLE dbo.Diseases ADD DiemPhoBien tinyint NOT NULL DEFAULT 60;

    -- 5. Cột mở rộng cho dbo.Medicines
    IF COL_LENGTH(N'dbo.Medicines', N'TuKhoaDiUng') IS NULL
        ALTER TABLE dbo.Medicines ADD TuKhoaDiUng nvarchar(500) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'PhanUngDiUng') IS NULL
        ALTER TABLE dbo.Medicines ADD PhanUngDiUng nvarchar(1000) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'CanhBaoBenhNen') IS NULL
        ALTER TABLE dbo.Medicines ADD CanhBaoBenhNen nvarchar(1000) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'TuKhoaBenhNenCanhBao') IS NULL
        ALTER TABLE dbo.Medicines ADD TuKhoaBenhNenCanhBao nvarchar(500) NULL;

    -- 6. Bảng liên kết nguồn tham khảo y khoa (dbo.ReferenceLinks)
    IF OBJECT_ID(N'dbo.ReferenceLinks', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ReferenceLinks (
            LinkID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            EntityType varchar(20) NOT NULL CHECK (EntityType IN ('Disease','Medicine')),
            EntityID int NOT NULL,
            TenHienThi nvarchar(250) NOT NULL,
            Url nvarchar(500) NOT NULL,
            PhanLoai nvarchar(100) NOT NULL
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ReferenceLinks') AND name = N'IX_ReferenceLinks_Entity')
        EXEC(N'CREATE INDEX IX_ReferenceLinks_Entity ON dbo.ReferenceLinks (EntityType, EntityID);');

    -- 7. Bảng danh bạ bác sĩ (dbo.Doctors)
    IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Doctors (
            DoctorID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            HoTen nvarchar(150) NOT NULL,
            ChuyenKhoa nvarchar(150) NOT NULL,
            ChucVu nvarchar(200) NULL,
            NoiCongTac nvarchar(250) NOT NULL,
            SDTCongKhai nvarchar(120) NULL,
            SoCchn nvarchar(100) NULL,
            CoSoCchnCongKhai bit NOT NULL DEFAULT 0,
            DangRanh bit NOT NULL DEFAULT 1,
            IsPublished bit NOT NULL DEFAULT 1,
            LaBacSiAoHeThong bit NOT NULL DEFAULT 0,
            Nguon nvarchar(300) NULL,
            LinkDatKham nvarchar(500) NULL,
            LinkTraCuuCchn nvarchar(500) NULL,
            NgayDoiChieu nvarchar(30) NULL,
            BenhPhuHopIdsCsv nvarchar(200) NULL
        );
    END;

    -- 8. Cột mở rộng cho dbo.HealthProfiles
    IF COL_LENGTH(N'dbo.HealthProfiles', N'NhomMau') IS NULL
        ALTER TABLE dbo.HealthProfiles ADD NhomMau varchar(10) NULL;
    IF COL_LENGTH(N'dbo.HealthProfiles', N'ThuocDangDung') IS NULL
        ALTER TABLE dbo.HealthProfiles ADD ThuocDangDung nvarchar(1000) NULL;
    IF COL_LENGTH(N'dbo.HealthProfiles', N'SoDienThoaiNguoiThan') IS NULL
        ALTER TABLE dbo.HealthProfiles ADD SoDienThoaiNguoiThan nvarchar(100) NULL;
    IF COL_LENGTH(N'dbo.HealthProfiles', N'LienHeKhanCap') IS NULL
        ALTER TABLE dbo.HealthProfiles ADD LienHeKhanCap nvarchar(200) NULL;
    IF COL_LENGTH(N'dbo.HealthProfiles', N'DiaChiHienTai') IS NULL
        ALTER TABLE dbo.HealthProfiles ADD DiaChiHienTai nvarchar(500) NULL;

    -- 9. Bảng phiếu khảo sát nhanh 6 phần A-F (dbo.QuickSurveys)
    IF OBJECT_ID(N'dbo.QuickSurveys', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.QuickSurveys (
            SurveyID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NOT NULL,
            GioiTinh nvarchar(20) NOT NULL,
            NamSinh int NOT NULL,
            ChieuCaoCm decimal(5,2) NULL,
            CanNangKg decimal(5,2) NULL,
            DangMangThaiChoConBu bit NULL,
            MaNhomCoQuan varchar(30) NOT NULL,
            TenNhomCoQuan nvarchar(100) NOT NULL,
            TrieuChungIdsCsv varchar(500) NOT NULL,
            NhietDoC decimal(4,1) NULL,
            ThoiGianKeoDai nvarchar(50) NOT NULL,
            MucDoKhoChiu nvarchar(30) NOT NULL,
            BenhNen nvarchar(1000) NULL,
            TienSuPhauThuat nvarchar(500) NULL,
            ThuocDangDung nvarchar(1000) NULL,
            DiUngThuoc nvarchar(500) NULL,
            DiUngKhac nvarchar(500) NULL,
            HutThuocLa nvarchar(50) NULL,
            RuouBia nvarchar(50) NULL,
            GhiChuThem nvarchar(2000) NULL,
            GoiYThamKhao nvarchar(max) NULL,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    -- 10. Bảng thông báo hệ thống (dbo.ThongBao)
    IF OBJECT_ID(N'dbo.ThongBao', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ThongBao (
            ThongBaoID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            Loai varchar(30) NOT NULL,
            TieuDe nvarchar(250) NOT NULL,
            NoiDung nvarchar(max) NOT NULL,
            UuTienCao bit NOT NULL DEFAULT 0,
            NguoiGuiID int NULL,
            ThoiGianPhat datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (NguoiGuiID) REFERENCES dbo.Users(UserID)
        );
    END;

    -- 11. Bảng tin nhắn tư vấn bác sĩ (dbo.TinNhan)
    IF OBJECT_ID(N'dbo.TinNhan', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.TinNhan (
            TinNhanID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TuUserID int NOT NULL,
            DoctorID int NOT NULL,
            SurveyID bigint NULL,
            NoiDung nvarchar(2000) NOT NULL,
            TrangThai varchar(20) NOT NULL DEFAULT 'Sent',
            ThoiGianGui datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (TuUserID) REFERENCES dbo.Users(UserID),
            FOREIGN KEY (DoctorID) REFERENCES dbo.Doctors(DoctorID),
            FOREIGN KEY (SurveyID) REFERENCES dbo.QuickSurveys(SurveyID)
        );
    END;

    -- 12. Bảng cảnh báo khẩn cấp 115 (dbo.EmergencyAlerts)
    IF OBJECT_ID(N'dbo.EmergencyAlerts', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.EmergencyAlerts (
            AlertID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NOT NULL,
            TrieuChung nvarchar(300) NOT NULL,
            Muc tinyint NOT NULL,
            TrangThai varchar(20) NOT NULL DEFAULT 'Pending',
            ThoiGianBao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    COMMIT TRANSACTION;
    PRINT N'Nâng cấp schema HealthInfoDB (cột mở rộng & 7 bảng mới) thành công!';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
