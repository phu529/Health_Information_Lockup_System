/*
 * Script bổ sung 7 chuyên khoa tư vấn trực tuyến trong dbo.BacSi (mặc định TrangThai = N'Bận')
 * và cập nhật mức độ nguy hiểm + hướng dẫn sơ cứu cho các triệu chứng Khẩn cấp 115 trong dbo.Symptoms.
 * An toàn để chạy nhiều lần (idempotent) trên SQL Server (Azure VM / cục bộ).
 */

USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Vui lòng chạy trên database HealthInfoDB.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* =========================================================================
       1. SEED 7 CHUYÊN KHOA TƯ VẤN TRỰC TUYẾN VÀO dbo.BacSi (MẶC ĐỊNH: Bận)
       ========================================================================= */
    DECLARE @VirtualDoctors TABLE (
        HoTen       nvarchar(100) NOT NULL,
        ChuyenKhoa  nvarchar(150) NOT NULL,
        HocVi       nvarchar(50)  NOT NULL,
        BenhVien    nvarchar(200) NOT NULL,
        MoTa        nvarchar(max) NOT NULL
    );

    INSERT INTO @VirtualDoctors (HoTen, ChuyenKhoa, HocVi, BenhVien, MoTa) VALUES
    (N'Bác sĩ Hô hấp',            N'Hô hấp',             N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Hô hấp'),
    (N'Bác sĩ Tiêu hóa – Gan mật', N'Tiêu hóa – Gan mật', N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Tiêu hóa – Gan mật'),
    (N'Bác sĩ Da liễu',           N'Da liễu',            N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Da liễu'),
    (N'Bác sĩ Toàn thân',         N'Toàn thân',          N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến nhóm Toàn thân / Nội tổng hợp'),
    (N'Bác sĩ Tim mạch',          N'Tim mạch',           N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Tim mạch'),
    (N'Bác sĩ Thần kinh – Đột quỵ', N'Thần kinh – Đột quỵ', N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Thần kinh – Đột quỵ'),
    (N'Bác sĩ Cơ xương khớp',     N'Cơ xương khớp',      N'Bác sĩ chuyên khoa', N'Hệ thống Tư vấn Trực tuyến', N'Tiếp nhận tư vấn trực tuyến chuyên khoa Cơ xương khớp');

    INSERT INTO dbo.BacSi (UserID, HoTen, ChuyenKhoa, HocVi, BenhVien, MoTa, TrangThai, IsActive)
    SELECT NULL, v.HoTen, v.ChuyenKhoa, v.HocVi, v.BenhVien, v.MoTa, N'Bận', 1
    FROM @VirtualDoctors v
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.BacSi b
        WHERE b.IsActive = 1
          AND b.ChuyenKhoa = v.ChuyenKhoa
    );

    /* =========================================================================
       2. CẬP NHẬT MỨC NGUY HIỂM & HƯỚNG DẪN SƠ CỨU 115 TRONG dbo.Symptoms
       CHECK CONSTRAINT dbo.Symptoms.MucNguyHiem IN (N'Thấp', N'Trung bình', N'Cao', N'Khẩn cấp')
       ========================================================================= */
    DECLARE @EmergencyUpdates TABLE (
        Pattern       nvarchar(150) NOT NULL,
        MucNguyHiem   nvarchar(30)  NOT NULL,
        HuongDanSoCuu nvarchar(max) NOT NULL
    );

    INSERT INTO @EmergencyUpdates (Pattern, MucNguyHiem, HuongDanSoCuu) VALUES
    (N'%nôn ra máu%', N'Khẩn cấp',
     N'1. Tuyệt đối KHÔNG ăn uống thêm bất cứ thứ gì (kể cả nước lọc hay thuốc) và nằm nghỉ yên tĩnh, kê đầu cao nhẹ hoặc nằm nghiêng an toàn.' + CHAR(10) +
     N'• Nếu ở một mình: Bấm gọi ngay 115 bật loa ngoài, cố gắng mở sẵn chốt cửa nhà (nếu còn sức) và nằm nghiêng tránh sặc.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân gọi ngay 115, đỡ người bệnh nằm nghiêng đầu sang một bên, giữ ấm và đưa ngay đi cấp cứu.'),

    (N'%đau thắt ngực%', N'Khẩn cấp',
     N'1. Ngừng mọi hoạt động ngay, ngồi tựa lưng 45 độ yên tĩnh, nới lỏng cổ áo/thắt lưng.' + CHAR(10) +
     N'• Nếu ở một mình: Gọi ngay 115 bật loa ngoài, mở khóa cửa chính nếu còn sức và TUYỆT ĐỐI không tự lái xe đến bệnh viện.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân gọi ngay 115 hoặc đưa khẩn cấp tới khoa cấp cứu gần nhất, chuẩn bị sẵn Thẻ QR thông tin thuốc đang dùng.'),

    (N'%vã mồ hôi lạnh%', N'Khẩn cấp',
     N'1. Cho người bệnh nằm nơi thoáng mát, nới lỏng cổ áo và kê chân cao nhẹ nếu đang choáng váng.' + CHAR(10) +
     N'• Nếu ở một mình: Không đứng dậy đột ngột hoặc tự lái xe; mở sẵn chốt cửa chính và gọi ngay 115 bật loa ngoài.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Gọi ngay 115, theo dõi nhịp thở/mạch và chuẩn bị sẵn Thẻ QR y tế khi đội cấp cứu tới.'),

    (N'%đau hố chậu phải%', N'Khẩn cấp',
     N'1. Nằm nghỉ yên ở tư thế thoải mái; TUYỆT ĐỐI không tự ý uống thuốc giảm đau mạnh, thuốc tẩy ruột hay chườm nóng lên vùng bụng.' + CHAR(10) +
     N'• Nếu ở một mình: Nhịn ăn uống hoàn toàn (đề phòng cần phẫu thuật) và đến ngay khoa cấp cứu / gọi 115 nếu đau tăng dồn hoặc sốt cao.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Đưa người bệnh đi khám cấp cứu ngoại khoa ngay trong vài giờ đầu kèm Thẻ QR y tế.'),

    (N'%méo miệng%', N'Khẩn cấp',
     N'1. Ghi nhận chính xác giờ khởi phát; TUYỆT ĐỐI không tự ý cho uống nước, ăn uống hay chích lể đầu ngón tay.' + CHAR(10) +
     N'• Nếu ở một mình: Gọi ngay 115 (dù khó nói vẫn giữ kết nối), mở chốt cửa nếu còn cử động được và nằm nghiêng nâng cao đầu 30 độ tránh sặc.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Gọi ngay 115, đặt người bệnh nằm nghiêng an toàn và chuyển khẩn cấp tới bệnh viện có đơn vị Đột quỵ gần nhất.'),

    (N'%liệt%nửa người%', N'Khẩn cấp',
     N'1. Ghi nhớ mốc giờ khởi phát (giờ vàng cấp cứu đột quỵ) và giữ người bệnh nằm yên, không đi lại tránh té ngã.' + CHAR(10) +
     N'• Nếu ở một mình: Dùng tay còn cử động được bấm gọi 115 bật loa ngoài, giữ tư thế nằm nghiêng an toàn tại chỗ.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Gọi ngay 115, giữ người bệnh nằm nghiêng nâng đầu nhẹ 30 độ và chuyển ngay tới bệnh viện gần nhất.'),

    (N'%khó thở khi nằm%', N'Cao',
     N'1. Kê cao đầu bằng 2 gối hoặc ngồi thẳng nghỉ ngơi (tránh nằm đầu thấp).' + CHAR(10) +
     N'• Nếu ở một mình: Chuẩn bị sẵn hồ sơ thuốc đang dùng trên Thẻ QR, hạn chế đi lại và gọi người thân/y tế nếu khó thở tăng đột ngột về đêm.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân kê cao chân nhẹ, theo dõi nhịp thở và đưa đi khám chuyên khoa Tim mạch sớm tại bệnh viện.'),

    (N'%phù hai chi dưới%', N'Cao',
     N'1. Kê cao đầu khi nghỉ, kê nhẹ hai chân và hạn chế ăn mặn hoặc vận động nặng.' + CHAR(10) +
     N'• Nếu ở một mình: Theo dõi nhịp thở khi nằm, chuẩn bị sẵn Thẻ QR và liên hệ y tế nếu sưng phù tăng nhanh.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Hỗ trợ người bệnh đi khám chuyên khoa Tim mạch – Thận sớm, gọi 115 ngay nếu kèm khó thở nhiều.'),

    (N'%khó thở khi gắng sức%', N'Cao',
     N'1. Ngưng gắng sức ngay, ngồi nghỉ hơi cúi người ra trước đặt tay lên đùi để dễ thở.' + CHAR(10) +
     N'• Nếu ở một mình: Mở cửa thông gió, tuyệt đối không cố leo cầu thang hay tự lái xe; gọi 115 hoặc người thân nếu hụt hơi kéo dài.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân nới lỏng trang phục chật, hỗ trợ đưa tới cơ sở y tế khám chuyên khoa Hô hấp/Tim mạch sớm.'),

    (N'%khó thở%', N'Cao',
     N'1. Ngồi thẳng người hoặc hơi nghiêng ra trước, nới lỏng cổ áo và hít thở chậm đều (tránh nơi khói bụi).' + CHAR(10) +
     N'• Nếu ở một mình: Mở thông thoáng cửa phòng/cửa chính, giữ điện thoại bật sẵn 115 loa ngoài và đến ngay cơ sở y tế.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân hỗ trợ mở cửa thoáng khí, chuẩn bị thuốc cắt cơn (nếu có) và gọi 115 ngay nếu tím tái.'),

    (N'%thở rít%', N'Cao',
     N'1. Ngồi thẳng người, giữ bình tĩnh hít thở chậm đều và tránh hoàn toàn khói bụi kích ứng.' + CHAR(10) +
     N'• Nếu ở một mình: Mở cửa thoáng khí, giữ điện thoại bật sẵn 115 loa ngoài và đến ngay cơ sở y tế gần nhất.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Theo dõi thanh quản và nhịp thở, gọi ngay 115 nếu tiếng rít tăng nhanh hoặc khó nói thành câu.'),

    (N'%đau tức ngực%', N'Cao',
     N'1. Ngừng mọi vận động ngay lập tức, ngồi hoặc nằm nửa ngồi nghỉ ngơi yên tĩnh.' + CHAR(10) +
     N'• Nếu ở một mình: Không tự lái xe; mở sẵn chốt cửa chính và gọi ngay 115 / người thân nếu đau tăng dần hoặc lan lên vai, cổ, hàm.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người bên cạnh nới lỏng quần áo chật, theo dõi nhịp thở, gọi ngay 115 và xuất trình Thẻ QR y tế.'),

    (N'%hồi hộp%', N'Cao',
     N'1. Ngừng hoạt động, ngồi hoặc nằm nghỉ yên tĩnh và hít thở sâu chậm đều.' + CHAR(10) +
     N'• Nếu ở một mình: Uống ngụm nước lọc nhỏ, đo huyết áp (nếu có máy), chuẩn bị sẵn Thẻ QR và gọi ngay 115 nếu kèm chóng mặt hoặc đau ngực.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân kiểm tra mạch/huyết áp, báo 115 nếu tình trạng không giảm sau 10 phút.'),

    (N'%huyết áp tăng cao%', N'Cao',
     N'1. Ngồi nghỉ yên tĩnh nơi thoáng mát, nhắm mắt thư giãn và không tự ý uống gấp đôi liều thuốc hạ áp.' + CHAR(10) +
     N'• Nếu ở một mình: Đo lại huyết áp sau 5–10 phút; nếu vẫn rất cao hoặc kèm mờ mắt/đau ngực thì gọi ngay 115 và mở sẵn cửa chính.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân theo dõi huyết áp và đưa đi khám cấp cứu kịp thời.'),

    (N'%tê yếu chân%', N'Cao',
     N'1. Nằm nghỉ yên trên mặt phẳng vừa phải, không xoay vặn mạnh cột sống hay tự ý đắp/nắn bóp mạnh.' + CHAR(10) +
     N'• Nếu ở một mình: Không cố gắng khuân vác hay đi cầu thang; gọi người thân/115 nếu xuất hiện tê liệt hoặc bí tiểu đột ngột.' + CHAR(10) +
     N'• Nếu có người bên cạnh: Nhờ người thân dìu nằm nghỉ thẳng lưng, hỗ trợ đưa tới bệnh viện khám chuyên khoa Cơ xương khớp / Thần kinh sớm.');

    UPDATE s
    SET s.MucNguyHiem = CASE
            WHEN s.MucNguyHiem IN (N'Thấp', N'Trung bình') OR s.MucNguyHiem IS NULL THEN e.MucNguyHiem
            ELSE s.MucNguyHiem
        END,
        s.HuongDanSoCuu = CASE
            WHEN NULLIF(LTRIM(RTRIM(s.HuongDanSoCuu)), N'') IS NULL THEN e.HuongDanSoCuu
            ELSE s.HuongDanSoCuu
        END
    FROM dbo.Symptoms s
    CROSS APPLY (
        SELECT TOP 1 u.MucNguyHiem, u.HuongDanSoCuu
        FROM @EmergencyUpdates u
        WHERE LOWER(s.TenTrieuChung) LIKE LOWER(u.Pattern)
        ORDER BY CASE u.MucNguyHiem WHEN N'Khẩn cấp' THEN 1 ELSE 2 END
    ) e
    WHERE s.IsActive = 1
      AND (
          s.MucNguyHiem IN (N'Thấp', N'Trung bình')
          OR s.MucNguyHiem IS NULL
          OR NULLIF(LTRIM(RTRIM(s.HuongDanSoCuu)), N'') IS NULL
      );

    COMMIT TRANSACTION;
    PRINT N'Seed 7 chuyên khoa dbo.BacSi và cập nhật triệu chứng Khẩn cấp 115 thành công.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* Kiểm tra nhanh kết quả sau khi chạy */
SELECT BacSiID, UserID, HoTen, ChuyenKhoa, TrangThai, IsActive
FROM dbo.BacSi
WHERE IsActive = 1
ORDER BY BacSiID;

SELECT SymptomID, TenTrieuChung, MucNguyHiem, LEFT(ISNULL(HuongDanSoCuu, N''), 60) AS SoCuuTomTat
FROM dbo.Symptoms
WHERE IsActive = 1 AND MucNguyHiem IN (N'Cao', N'Khẩn cấp')
ORDER BY CASE MucNguyHiem WHEN N'Khẩn cấp' THEN 1 ELSE 2 END, SymptomID;
GO
