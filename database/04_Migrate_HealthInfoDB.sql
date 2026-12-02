USE master;
GO
IF DB_ID(N'HealthInfoDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE HealthInfoDB;');
    ALTER DATABASE HealthInfoDB SET RECOVERY SIMPLE;
END;
GO
USE HealthInfoDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Chỉ chạy trên HealthInfoDB.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Users (
            UserID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TenDangNhap nvarchar(50) NOT NULL UNIQUE,
            MatKhauBam nvarchar(64) NOT NULL,
            Salt nvarchar(32) NOT NULL,
            SoVongLap int NOT NULL DEFAULT 600000 CHECK (SoVongLap >= 600000),
            ThuatToanBam varchar(30) NOT NULL DEFAULT 'PBKDF2-HMAC-SHA256' CHECK (ThuatToanBam = 'PBKDF2-HMAC-SHA256'),
            HoTen nvarchar(100) NOT NULL,
            Email nvarchar(100) NOT NULL,
            VaiTro varchar(20) NOT NULL DEFAULT 'User' CHECK (VaiTro IN ('User','ContentAdmin','SystemAdmin')),
            IsActive bit NOT NULL DEFAULT 1,
            SoLanSai int NOT NULL DEFAULT 0 CHECK (SoLanSai >= 0),
            KhoaDenNgay datetime2(3) NULL,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            LanDangNhapCuoi datetime2(3) NULL,
            RowVersion rowversion NOT NULL
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'UX_Users_Email')
        EXEC(N'CREATE UNIQUE NONCLUSTERED INDEX UX_Users_Email ON dbo.Users (Email);');

    IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Categories (
            CategoryID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TenDanhMuc nvarchar(150) NOT NULL UNIQUE,
            MoTa nvarchar(1000) NULL,
            MaDanhMuc varchar(30) NULL,
            MoTaNgan nvarchar(300) NULL,
            ThuTuHienThi int NOT NULL DEFAULT 0,
            IsActive bit NOT NULL DEFAULT 1,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
        );
    END;

    IF COL_LENGTH(N'dbo.Categories', N'MaDanhMuc') IS NULL
        ALTER TABLE dbo.Categories ADD MaDanhMuc varchar(30) NULL;
    IF COL_LENGTH(N'dbo.Categories', N'MoTaNgan') IS NULL
        ALTER TABLE dbo.Categories ADD MoTaNgan nvarchar(300) NULL;
    IF COL_LENGTH(N'dbo.Categories', N'ThuTuHienThi') IS NULL
        ALTER TABLE dbo.Categories ADD ThuTuHienThi int NOT NULL DEFAULT 0;

    IF OBJECT_ID(N'dbo.Symptoms', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Symptoms (
            SymptomID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TenTrieuChung nvarchar(200) NOT NULL UNIQUE,
            MoTa nvarchar(max) NULL,
            CategoryID int NULL,
            MucNguyHiem tinyint NOT NULL DEFAULT 0 CHECK (MucNguyHiem IN (0, 1, 2)),
            HuongDanSoCuu nvarchar(max) NULL,
            Nguon nvarchar(1000) NULL,
            NgayTruyCap date NULL,
            IsActive bit NOT NULL DEFAULT 1,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID)
        );
    END;

    IF COL_LENGTH(N'dbo.Symptoms', N'CategoryID') IS NULL
        ALTER TABLE dbo.Symptoms ADD CategoryID int NULL REFERENCES dbo.Categories(CategoryID);
    IF COL_LENGTH(N'dbo.Symptoms', N'MucNguyHiem') IS NULL
        ALTER TABLE dbo.Symptoms ADD MucNguyHiem tinyint NOT NULL DEFAULT 0 CHECK (MucNguyHiem IN (0, 1, 2));
    IF COL_LENGTH(N'dbo.Symptoms', N'HuongDanSoCuu') IS NULL
        ALTER TABLE dbo.Symptoms ADD HuongDanSoCuu nvarchar(max) NULL;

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

    IF OBJECT_ID(N'dbo.Diseases', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Diseases (
            DiseaseID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            CategoryID int NOT NULL,
            TenBenh nvarchar(200) NOT NULL UNIQUE,
            MaICD varchar(20) NULL,
            TongQuan nvarchar(max) NOT NULL,
            NguyenNhan nvarchar(max) NULL,
            PhongNgua nvarchar(max) NULL,
            CanhBao nvarchar(max) NULL,
            MucDoPhoBien nvarchar(30) NOT NULL DEFAULT N'Chưa xác định' CHECK (MucDoPhoBien IN (N'Chưa xác định', N'Hiếm gặp', N'Ít gặp', N'Thường gặp', N'Rất thường gặp')),
            SoTrieuChungDu tinyint NOT NULL DEFAULT 3,
            ChuyenKhoa nvarchar(150) NULL,
            DiemPhoBien tinyint NOT NULL DEFAULT 60,
            Nguon nvarchar(1000) NULL,
            NgayTruyCap date NULL,
            IsPublished bit NOT NULL DEFAULT 0,
            NguoiCapNhat int NULL,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            NgayCapNhat datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            RowVersion rowversion NOT NULL,
            FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID),
            FOREIGN KEY (NguoiCapNhat) REFERENCES dbo.Users(UserID)
        );
    END;

    IF COL_LENGTH(N'dbo.Diseases', N'SoTrieuChungDu') IS NULL
        ALTER TABLE dbo.Diseases ADD SoTrieuChungDu tinyint NOT NULL DEFAULT 3;
    IF COL_LENGTH(N'dbo.Diseases', N'ChuyenKhoa') IS NULL
        ALTER TABLE dbo.Diseases ADD ChuyenKhoa nvarchar(150) NULL;
    IF COL_LENGTH(N'dbo.Diseases', N'DiemPhoBien') IS NULL
        ALTER TABLE dbo.Diseases ADD DiemPhoBien tinyint NOT NULL DEFAULT 60;

    IF OBJECT_ID(N'dbo.DiseaseSymptoms', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DiseaseSymptoms (
            DiseaseID int NOT NULL,
            SymptomID int NOT NULL,
            MoTa nvarchar(1000) NULL,
            MucDoLienQuan tinyint NOT NULL DEFAULT 1 CHECK (MucDoLienQuan BETWEEN 1 AND 5),
            Nguon nvarchar(1000) NULL,
            NgayTruyCap date NULL,
            PRIMARY KEY (DiseaseID, SymptomID),
            FOREIGN KEY (DiseaseID) REFERENCES dbo.Diseases(DiseaseID),
            FOREIGN KEY (SymptomID) REFERENCES dbo.Symptoms(SymptomID)
        );
    END;

    IF OBJECT_ID(N'dbo.Medicines', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Medicines (
            MedicineID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            TenThuoc nvarchar(200) NOT NULL UNIQUE,
            HoatChat nvarchar(500) NULL,
            DangBaoChe nvarchar(200) NULL,
            ChiDinh nvarchar(max) NULL,
            ChongChiDinh nvarchar(max) NULL,
            TacDungPhu nvarchar(max) NULL,
            CanhBao nvarchar(max) NULL,
            CanKeDon bit NOT NULL DEFAULT 1,
            TuKhoaDiUng nvarchar(500) NULL,
            PhanUngDiUng nvarchar(1000) NULL,
            CanhBaoBenhNen nvarchar(1000) NULL,
            TuKhoaBenhNenCanhBao nvarchar(500) NULL,
            Nguon nvarchar(1000) NULL,
            NgayTruyCap date NULL,
            IsActive bit NOT NULL DEFAULT 1,
            NgayTao datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
        );
    END;

    IF COL_LENGTH(N'dbo.Medicines', N'TuKhoaDiUng') IS NULL
        ALTER TABLE dbo.Medicines ADD TuKhoaDiUng nvarchar(500) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'PhanUngDiUng') IS NULL
        ALTER TABLE dbo.Medicines ADD PhanUngDiUng nvarchar(1000) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'CanhBaoBenhNen') IS NULL
        ALTER TABLE dbo.Medicines ADD CanhBaoBenhNen nvarchar(1000) NULL;
    IF COL_LENGTH(N'dbo.Medicines', N'TuKhoaBenhNenCanhBao') IS NULL
        ALTER TABLE dbo.Medicines ADD TuKhoaBenhNenCanhBao nvarchar(500) NULL;

    IF OBJECT_ID(N'dbo.DiseaseMedicines', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DiseaseMedicines (
            DiseaseID int NOT NULL,
            MedicineID int NOT NULL,
            GhiChu nvarchar(2000) NULL,
            Nguon nvarchar(1000) NULL,
            NgayTruyCap date NULL,
            PRIMARY KEY (DiseaseID, MedicineID),
            FOREIGN KEY (DiseaseID) REFERENCES dbo.Diseases(DiseaseID),
            FOREIGN KEY (MedicineID) REFERENCES dbo.Medicines(MedicineID)
        );
    END;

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

    IF OBJECT_ID(N'dbo.HealthProfiles', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.HealthProfiles (
            HealthProfileID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NOT NULL UNIQUE,
            NgaySinh date NULL,
            GioiTinh varchar(10) NULL CHECK (GioiTinh IN ('Nam','Nu','Khac')),
            ChieuCaoCm decimal(5,2) NULL CHECK (ChieuCaoCm > 0 AND ChieuCaoCm <= 300),
            CanNangKg decimal(5,2) NULL CHECK (CanNangKg > 0 AND CanNangKg <= 700),
            NhomMau varchar(10) NULL,
            DiUng nvarchar(2000) NULL,
            BenhNen nvarchar(2000) NULL,
            ThuocDangDung nvarchar(1000) NULL,
            SoDienThoaiNguoiThan nvarchar(100) NULL,
            LienHeKhanCap nvarchar(200) NULL,
            DiaChiHienTai nvarchar(500) NULL,
            GhiChu nvarchar(2000) NULL,
            NgayCapNhat datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            RowVersion rowversion NOT NULL,
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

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

    IF OBJECT_ID(N'dbo.SearchHistory', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.SearchHistory (
            SearchHistoryID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NULL,
            TuKhoa nvarchar(500) NOT NULL,
            DiseaseID int NULL,
            SoKetQua int NOT NULL DEFAULT 0 CHECK (SoKetQua >= 0),
            ClientIP varchar(45) NULL,
            RequestID uniqueidentifier NULL,
            ThoiGianTim datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID),
            FOREIGN KEY (DiseaseID) REFERENCES dbo.Diseases(DiseaseID)
        );
    END;

    IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.AuditLogs (
            AuditLogID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NULL,
            HanhDong varchar(60) NOT NULL,
            TenBang sysname NULL,
            DoiTuongID nvarchar(128) NULL,
            ThanhCong bit NOT NULL,
            ChiTiet nvarchar(2000) NULL,
            ClientIP varchar(45) NULL,
            RequestID uniqueidentifier NULL,
            ThoiGian datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
        );
    END;

    IF OBJECT_ID(N'dbo.Sessions', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Sessions (
            SessionID uniqueidentifier NOT NULL DEFAULT NEWID() PRIMARY KEY,
            UserID int NOT NULL,
            TokenHash binary(32) NOT NULL UNIQUE,
            TaoLuc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            HetHanLuc datetime2(3) NOT NULL,
            ThuHoiLuc datetime2(3) NULL,
            ClientIP varchar(45) NULL,
            UserAgent nvarchar(500) NULL,
            FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID),
            CHECK (HetHanLuc > TaoLuc),
            CHECK (ThuHoiLuc IS NULL OR ThuHoiLuc >= TaoLuc)
        );
    END;

    IF OBJECT_ID(N'dbo.PasswordResetRequests', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.PasswordResetRequests (
            RequestID bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            UserID int NOT NULL,
            OtpHash varbinary(32) NOT NULL,
            OtpExpiresAt datetime2(3) NOT NULL,
            FailedAttempts int NOT NULL CONSTRAINT DF_PwdReset_FailedAttempts DEFAULT (0),
            ResetTokenHash varbinary(32) NULL,
            ResetTokenExpiresAt datetime2(3) NULL,
            UsedAt datetime2(3) NULL,
            RevokedAt datetime2(3) NULL,
            CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_PwdReset_CreatedAt DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT FK_PasswordResetRequests_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID),
            CONSTRAINT CK_PwdReset_FailedAttempts CHECK (FailedAttempts >= 0 AND FailedAttempts <= 5)
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_PwdReset_User_DangMo' AND object_id = OBJECT_ID(N'dbo.PasswordResetRequests'))
        EXEC(N'CREATE UNIQUE NONCLUSTERED INDEX UQ_PwdReset_User_DangMo ON dbo.PasswordResetRequests (UserID) WHERE UsedAt IS NULL AND RevokedAt IS NULL;');

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PwdReset_TokenHash' AND object_id = OBJECT_ID(N'dbo.PasswordResetRequests'))
        EXEC(N'CREATE NONCLUSTERED INDEX IX_PwdReset_TokenHash ON dbo.PasswordResetRequests (ResetTokenHash) WHERE ResetTokenHash IS NOT NULL;');

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SearchHistory') AND name = N'IX_SearchHistory_UserTime')
        EXEC(N'CREATE INDEX IX_SearchHistory_UserTime ON dbo.SearchHistory (UserID, ThoiGianTim DESC);');

    EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_RecordLoginResult
    @UserID int,
    @PasswordValid bit,
    @ClientIP varchar(45) = NULL,
    @RequestID uniqueidentifier = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @PasswordValid IS NULL THROW 51010, N''PasswordValid không được NULL.'', 1;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Failed int,
            @LockUntil datetime2(3), @Active bit, @Ok bit = 0;
    BEGIN TRY
        BEGIN TRANSACTION;
        SELECT @Failed = SoLanSai, @LockUntil = KhoaDenNgay, @Active = IsActive
        FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserID = @UserID;
        IF @Active IS NULL THROW 51011, N''Tài khoản không hợp lệ.'', 1;
        IF @Active = 1 AND (@LockUntil IS NULL OR @LockUntil <= @Now)
        BEGIN
            SET @Failed = CASE WHEN @LockUntil IS NOT NULL THEN 0 ELSE @Failed END;
            IF @PasswordValid = 1
            BEGIN
                UPDATE dbo.Users SET SoLanSai = 0, KhoaDenNgay = NULL,
                    LanDangNhapCuoi = @Now WHERE UserID = @UserID;
                SET @Ok = 1;
            END
            ELSE
            BEGIN
                SET @Failed = CASE WHEN @Failed >= 5 THEN 5 ELSE @Failed + 1 END;
                UPDATE dbo.Users SET SoLanSai = @Failed,
                    KhoaDenNgay = CASE WHEN @Failed >= 5 THEN DATEADD(MINUTE, 15, @Now) ELSE NULL END
                WHERE UserID = @UserID;
            END;
        END;
        INSERT dbo.AuditLogs(UserID, HanhDong, ThanhCong, ClientIP, RequestID)
        VALUES (@UserID, ''LOGIN'', @Ok, @ClientIP, @RequestID);
        COMMIT;
        SELECT @Ok AS DangNhapThanhCong;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;');

    COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
GO
