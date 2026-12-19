-- =========================================================================
-- SCRIPT NẠP DỮ LIỆU MẪU: NHÓM BỆNH TIÊU HÓA & GAN MẬT
-- Chuẩn hóa T-SQL (SQL Server), kiểm tra tên CSDL, bọc TRY/CATCH và
-- chống trùng theo tên danh mục/triệu chứng/bệnh/thuốc (không cứng ID).
-- =========================================================================

USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Chỉ chạy trên HealthInfoDB.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Lấy hoặc thêm danh mục chuyên khoa Tiêu hóa & Gan mật
    DECLARE @CatTieuHoaID INT = (
        SELECT TOP 1 CategoryID
        FROM dbo.Categories
        WHERE TenDanhMuc IN (N'Tiêu hóa & Gan mật', N'Tiêu hóa')
        ORDER BY CASE WHEN TenDanhMuc = N'Tiêu hóa & Gan mật' THEN 0 ELSE 1 END
    );

    IF @CatTieuHoaID IS NULL
    BEGIN
        INSERT INTO dbo.Categories (TenDanhMuc, MoTa, IsActive)
        VALUES (
            N'Tiêu hóa & Gan mật',
            N'Các bệnh lý liên quan đến đường tiêu hóa (thực quản, dạ dày, ruột, đại tràng) và hệ gan, mật, tụy.',
            1
        );
        SET @CatTieuHoaID = SCOPE_IDENTITY();
    END;

    -- 2. Thêm các triệu chứng thuộc hệ Tiêu hóa & Gan mật (15 triệu chứng)
    DECLARE @SymptomsData TABLE (
        TenTrieuChung NVARCHAR(200),
        MoTa          NVARCHAR(MAX),
        Nguon         NVARCHAR(1000),
        NgayTruyCap   DATE
    );

    INSERT INTO @SymptomsData (TenTrieuChung, MoTa, Nguon, NgayTruyCap) VALUES
    (N'Đau thượng vị (đau vùng trên rốn)', N'Cảm giác đau âm ỉ, nóng rát hoặc quặn thắt ở vùng bụng trên rốn, dưới xương ức.', N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Ợ nóng, ợ chua, trào ngược', N'Cảm giác nóng rát lan từ thượng vị lên sau xương ức kèm dịch chua hoặc đắng lên họng.', N'Mayo Clinic (https://www.mayoclinic.org)', '2026-12-17'),
    (N'Buồn nôn, nôn ói', N'Cảm giác khó chịu ở dạ dày muốn nôn hoặc tống thức ăn, dịch vị ra ngoài.', N'BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),
    (N'Đầy hơi, chướng bụng, khó tiêu', N'Cảm giác căng tức bụng, nhanh no sau khi ăn, thường xuyên ợ hơi.', N'BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),
    (N'Tiêu chảy, đi ngoài phân lỏng', N'Đi ngoài phân lỏng hoặc toàn nước từ 3 lần trở lên trong 24 giờ.', N'WHO (https://www.who.int)', '2026-12-17'),
    (N'Táo bón', N'Đi ngoài khó khăn, phân khô cứng, tần suất ít hơn 3 lần mỗi tuần.', N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Đau bụng quặn từng cơn', N'Đau quặn ở vùng quanh rốn hoặc bụng dưới, có thể giảm tạm thời sau khi đi ngoài.', N'BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),
    (N'Vàng da, vàng mắt', N'Da và củng mạc mắt chuyển sang màu vàng do tăng bilirubin trong máu.', N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Nước tiểu sẫm màu', N'Nước tiểu chuyển sang màu vàng đậm như nước trà đặc dù uống đủ nước.', N'Mayo Clinic (https://www.mayoclinic.org)', '2026-12-17'),
    (N'Chán ăn, ăn không ngon miệng', N'Giảm cảm giác thèm ăn kéo dài, sợ mùi thức ăn đặc biệt là dầu mỡ.', N'BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),
    (N'Đau hạ sườn phải', N'Cảm giác đau tức âm ỉ hoặc đau dữ dội vùng bụng trên bên phải, dưới bờ sườn.', N'BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),
    (N'Nôn ra máu hoặc đi ngoài phân đen', N'Dấu hiệu xuất huyết tiêu hóa trên nghiêm trọng, phân đen như bã cà phê có mùi khắm.', N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Sốt kèm rét run', N'Nhiệt độ cơ thể tăng cao trên 38 độ C, thường gặp trong nhiễm trùng đường tiêu hóa hoặc đường mật.', N'WHO (https://www.who.int)', '2026-12-17'),
    (N'Đau hố chậu phải', N'Cơn đau khởi phát quanh rốn rồi khu trú và tăng dần ở vùng bụng dưới bên phải.', N'Mayo Clinic (https://www.mayoclinic.org)', '2026-12-17'),
    (N'Đi ngoài ra máu tươi, đau rát hậu môn', N'Chảy máu đỏ tươi khi đại tiện, có thể dính giấy vệ sinh hoặc nhỏ giọt kèm cảm giác rát.', N'BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17');

    INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, Nguon, NgayTruyCap, IsActive)
    SELECT s.TenTrieuChung, s.MoTa, s.Nguon, s.NgayTruyCap, 1
    FROM @SymptomsData s
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Symptoms existing WHERE existing.TenTrieuChung = s.TenTrieuChung
    );

    -- 3. Thêm 10 Bệnh lý Tiêu hóa & Gan mật phổ biến
    DECLARE @DiseasesData TABLE (
        TenBenh      NVARCHAR(200),
        MaICD        VARCHAR(20),
        TongQuan     NVARCHAR(MAX),
        NguyenNhan   NVARCHAR(MAX),
        PhongNgua    NVARCHAR(MAX),
        CanhBao      NVARCHAR(MAX),
        MucDoPhoBien NVARCHAR(30),
        Nguon        NVARCHAR(1000),
        NgayTruyCap  DATE
    );

    INSERT INTO @DiseasesData (TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap) VALUES
    (N'Viêm loét dạ dày - tá tràng', 'K25-K26',
     N'Tình trạng lớp niêm mạc bảo vệ dạ dày hoặc tá tràng bị tổn thương, ăn mòn tạo thành vết viêm hoặc ổ loét.',
     N'Chủ yếu do nhiễm vi khuẩn Helicobacter pylori (H. pylori), lạm dụng thuốc kháng viêm không steroid (NSAID), căng thẳng kéo dài, rượu bia và thuốc lá.',
     N'Ăn uống đúng giờ, hạn chế đồ cay nóng, chua, rượu bia; không tự ý dùng thuốc giảm đau nhóm NSAID kéo dài; điều trị tiệt trừ H. pylori theo phác đồ.',
     N'Đi khám khẩn cấp hoặc gọi 115 nếu nôn ra máu, đi ngoài phân đen, đau bụng dữ dội đột ngột hoặc choáng váng (nghi ngờ xuất huyết hoặc thủng dạ dày).',
     N'Rất thường gặp', N'MSD Manual (https://www.msdmanuals.com) / BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),

    (N'Trào ngược dạ dày - thực quản (GERD)', 'K21',
     N'Tình trạng dịch vị axit và thức ăn trong dạ dày trào ngược lên thực quản lặp đi lặp lại gây kích ứng niêm mạc.',
     N'Suy yếu cơ vòng thực quản dưới, thoát vị hoành, thừa cân béo phì, thói quen ăn khuya hoặc nằm ngay sau khi ăn.',
     N'Chia nhỏ bữa ăn, không nằm trong vòng 2-3 giờ sau ăn, kê cao đầu khi ngủ, giảm cân nếu thừa cân, tránh cà phê và rượu bia.',
     N'Cần đi khám nếu nuốt nghẹn, nuốt đau, sụt cân không rõ nguyên nhân, khàn tiếng kéo dài hoặc đau ngực dữ dội.',
     N'Rất thường gặp', N'Mayo Clinic (https://www.mayoclinic.org) / BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),

    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', 'A09',
     N'Tình trạng đi ngoài phân lỏng hoặc toàn nước nhiều lần trong ngày, diễn biến cấp tính dưới 14 ngày.',
     N'Do virus (Rotavirus, Norovirus), vi khuẩn (E. coli, Salmonella) hoặc ký sinh trùng qua thực phẩm, nguồn nước không đảm bảo vệ sinh.',
     N'Rửa tay bằng xà phòng trước khi ăn và sau khi đi vệ sinh, ăn chín uống sôi, bảo quản thực phẩm đúng cách.',
     N'Đi khám ngay khi có dấu hiệu mất nước nặng (mắt trũng, tiểu ít, lờ đờ), sốt cao trên 39 độ C, tiêu chảy có máu hoặc kéo dài trên 2 ngày không giảm.',
     N'Rất thường gặp', N'WHO (https://www.who.int) / MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),

    (N'Hội chứng ruột kích thích (IBS)', 'K58',
     N'Rối loạn chức năng đường tiêu hóa mạn tính gây đau bụng và thay đổi thói quen đại tiện mà không có tổn thương thực thể.',
     N'Chưa rõ hoàn toàn; liên quan đến rối loạn trục não - ruột, co bóp ruột bất thường, căng thẳng tâm lý và nhạy cảm với một số thực phẩm.',
     N'Giữ nhật ký ăn uống để tránh thực phẩm kích thích, quản lý căng thẳng, tập thể dục đều đặn và ăn đủ chất xơ hòa tan.',
     N'Cần đi khám để loại trừ bệnh lý ác tính nếu đau bụng về đêm, đi ngoài ra máu, thiếu máu, sụt cân hoặc khởi phát ở người trên 50 tuổi.',
     N'Thường gặp', N'Mayo Clinic (https://www.mayoclinic.org) / BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),

    (N'Viêm gan B mạn tính', 'B18.1',
     N'Bệnh nhiễm trùng gan mạn tính do virus viêm gan B (HBV) kéo dài trên 6 tháng, có thể tiến triển thành xơ gan hoặc ung thư gan.',
     N'Lây truyền qua đường máu, đường tình dục không an toàn và lây từ mẹ sang con trong quá trình sinh nở.',
     N'Tiêm vắc-xin phòng viêm gan B đầy đủ, không dùng chung kim tiêm/dao cạo râu, quan hệ tình dục an toàn và tầm soát định kỳ.',
     N'Đi khám chuyên khoa ngay nếu vàng da, vàng mắt, nước tiểu sẫm màu, bụng chướng to hoặc nôn ra máu.',
     N'Thường gặp', N'WHO (https://www.who.int) / BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),

    (N'Gan nhiễm mỡ không do rượu (MASLD/NAFLD)', 'K76.0',
     N'Tình trạng tích tụ mỡ vượt quá 5% trọng lượng gan ở người không uống hoặc uống rất ít rượu bia.',
     N'Liên quan mật thiết đến béo phì, đề kháng insulin, đái tháo đường tuýp 2, rối loạn mỡ máu và lối sống ít vận động.',
     N'Duy trì cân nặng hợp lý, giảm đường tinh luyện và chất béo bão hòa, tăng cường vận động tối thiểu 150 phút mỗi tuần.',
     N'Cần theo dõi men gan và siêu âm định kỳ; đi khám sớm khi mệt mỏi kéo dài, đau tức hạ sườn phải hoặc vàng da.',
     N'Rất thường gặp', N'Mayo Clinic (https://www.mayoclinic.org) / BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),

    (N'Sỏi túi mật', 'K80',
     N'Sự hình thành các viên sỏi rắn (sỏi cholesterol hoặc sỏi sắc tố mật) bên trong túi mật.',
     N'Mất cân bằng thành phần dịch mật, ứ đọng dịch mật, béo phì, giảm cân quá nhanh hoặc yếu tố di truyền.',
     N'Ăn uống cân bằng giàu chất xơ, tránh nhịn ăn kéo dài hoặc giảm cân cấp tốc, tập thể dục thường xuyên.',
     N'Đi cấp cứu ngay khi đau hạ sườn phải dữ dội kéo dài trên 2 giờ kèm sốt cao, rét run hoặc vàng da, vàng mắt.',
     N'Thường gặp', N'MSD Manual (https://www.msdmanuals.com) / BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),

    (N'Viêm tụy cấp', 'K85',
     N'Tình trạng viêm đột ngột của tuyến tụy, có thể diễn tiến nhẹ đến rất nặng đe dọa tính mạng.',
     N'Hai nguyên nhân hàng đầu là sỏi mật gây tắc ống mật - tụy và lạm dụng rượu bia; ngoài ra do tăng triglycerid máu nặng.',
     N'Hạn chế tối đa rượu bia, kiểm soát mỡ máu, điều trị sỏi mật khi có chỉ định bác sĩ.',
     N'Cấp cứu 115 ngay lập tức nếu đau bụng trên dữ dội lan ra sau lưng, nôn liên tục, mạch nhanh hoặc tụt huyết áp.',
     N'Ít gặp', N'MSD Manual (https://www.msdmanuals.com) / BV Đa khoa Tâm Anh (https://tamanhhospital.vn)', '2026-12-17'),

    (N'Viêm ruột thừa cấp', 'K35',
     N'Tình trạng viêm cấp tính của ruột thừa, là cấp cứu ngoại khoa bụng phổ biến nhất.',
     N'Do lòng ruột thừa bị tắc nghẽn bởi sỏi phân, phì đại mô bạch huyết hoặc dị vật dẫn đến nhiễm trùng.',
     N'Không có biện pháp phòng ngừa tuyệt đối; chế độ ăn giàu chất xơ có thể góp phần hỗ trợ tiêu hóa tốt hơn.',
     N'Cấp cứu ngay khi đau bụng âm ỉ quanh rốn rồi khu trú rõ ở hố chậu phải, đau tăng khi ho hoặc đi lại, kèm sốt nhẹ và buồn nôn. Không tự ý uống thuốc giảm đau.',
     N'Thường gặp', N'Mayo Clinic (https://www.mayoclinic.org) / BV ĐH Y Dược TP.HCM (https://bvdaihoc.com.vn)', '2026-12-17'),

    (N'Bệnh trĩ', 'K64',
     N'Tình trạng giãn tĩnh mạch vùng hậu môn - trực tràng tạo thành các búi trĩ nội hoặc trĩ ngoại.',
     N'Táo bón mạn tính, rặn mạnh khi đại tiện, ngồi lâu trên bồn cầu, đứng hoặc ngồi một chỗ quá lâu, phụ nữ mang thai.',
     N'Ăn nhiều rau xanh và trái cây, uống đủ 1.5-2 lít nước mỗi ngày, tập thói quen đi đại tiện đúng giờ và không rặn mạnh.',
     N'Đi khám khi chảy máu hậu môn nhiều, búi trĩ sưng đau dữ dội không tự co lên, chóng mặt hoặc mệt mỏi (nguy cơ thiếu máu).',
     N'Rất thường gặp', N'BV Đa khoa Tâm Anh (https://tamanhhospital.vn) / MSD Manual (https://www.msdmanuals.com)', '2026-12-17');

    INSERT INTO dbo.Diseases (CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap, IsPublished, NguoiCapNhat)
    SELECT @CatTieuHoaID, d.TenBenh, d.MaICD, d.TongQuan, d.NguyenNhan, d.PhongNgua, d.CanhBao, d.MucDoPhoBien, d.Nguon, d.NgayTruyCap, 1, NULL
    FROM @DiseasesData d
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Diseases existing WHERE existing.TenBenh = d.TenBenh
    );

    -- 4. Thêm liên kết Bệnh lý với Triệu chứng (DiseaseSymptoms)
    DECLARE @DiseaseSymptomMap TABLE (
        TenBenh       NVARCHAR(200),
        TenTrieuChung NVARCHAR(200),
        MoTa          NVARCHAR(1000),
        MucDoLienQuan TINYINT,
        Nguon         NVARCHAR(1000),
        NgayTruyCap   DATE
    );

    INSERT INTO @DiseaseSymptomMap (TenBenh, TenTrieuChung, MoTa, MucDoLienQuan, Nguon, NgayTruyCap) VALUES
    (N'Viêm loét dạ dày - tá tràng', N'Đau thượng vị (đau vùng trên rốn)', N'Đau nóng rát vùng thượng vị khi đói hoặc sau ăn', 5, N'MSD Manual', '2026-12-17'),
    (N'Viêm loét dạ dày - tá tràng', N'Đầy hơi, chướng bụng, khó tiêu', N'Đầy bụng, ợ hơi, khó tiêu sau bữa ăn', 4, N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Viêm loét dạ dày - tá tràng', N'Buồn nôn, nôn ói', N'Buồn nôn hoặc nôn ói khi ổ loét kích thích', 3, N'MSD Manual', '2026-12-17'),
    (N'Viêm loét dạ dày - tá tràng', N'Nôn ra máu hoặc đi ngoài phân đen', N'Biến chứng xuất huyết tiêu hóa trên nếu nôn máu hoặc phân đen', 5, N'MSD Manual', '2026-12-17'),

    (N'Trào ngược dạ dày - thực quản (GERD)', N'Ợ nóng, ợ chua, trào ngược', N'Ợ nóng sau xương ức, ợ chua đặc trưng khi nằm xuống', 5, N'Mayo Clinic', '2026-12-17'),
    (N'Trào ngược dạ dày - thực quản (GERD)', N'Đau thượng vị (đau vùng trên rốn)', N'Đau tức hoặc nóng rát vùng thượng vị', 4, N'Mayo Clinic', '2026-12-17'),
    (N'Trào ngược dạ dày - thực quản (GERD)', N'Đầy hơi, chướng bụng, khó tiêu', N'Chướng bụng, nhanh no sau ăn', 3, N'BV ĐH Y Dược TP.HCM', '2026-12-17'),

    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Tiêu chảy, đi ngoài phân lỏng', N'Đi ngoài phân lỏng hoặc toàn nước trên 3 lần/ngày', 5, N'WHO', '2026-12-17'),
    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Đau bụng quặn từng cơn', N'Đau quặn bụng từng cơn trước khi đi ngoài', 4, N'WHO', '2026-12-17'),
    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Buồn nôn, nôn ói', N'Buồn nôn, nôn ói kèm mất nước', 4, N'MSD Manual', '2026-12-17'),
    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Sốt kèm rét run', N'Sốt nhẹ hoặc sốt cao nếu nhiễm vi khuẩn', 3, N'WHO', '2026-12-17'),

    (N'Hội chứng ruột kích thích (IBS)', N'Đau bụng quặn từng cơn', N'Đau quặn bụng mạn tính liên quan đến đại tiện', 5, N'Mayo Clinic', '2026-12-17'),
    (N'Hội chứng ruột kích thích (IBS)', N'Đầy hơi, chướng bụng, khó tiêu', N'Đầy hơi, chướng bụng kéo dài', 4, N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Hội chứng ruột kích thích (IBS)', N'Tiêu chảy, đi ngoài phân lỏng', N'Tiêu chảy xen kẽ hoặc thể ưu thế tiêu chảy', 4, N'Mayo Clinic', '2026-12-17'),
    (N'Hội chứng ruột kích thích (IBS)', N'Táo bón', N'Táo bón xen kẽ hoặc thể ưu thế táo bón', 4, N'Mayo Clinic', '2026-12-17'),

    (N'Viêm gan B mạn tính', N'Vàng da, vàng mắt', N'Vàng da, vàng mắt khi gan suy giảm chức năng', 5, N'WHO', '2026-12-17'),
    (N'Viêm gan B mạn tính', N'Nước tiểu sẫm màu', N'Nước tiểu vàng sẫm màu', 4, N'WHO', '2026-12-17'),
    (N'Viêm gan B mạn tính', N'Chán ăn, ăn không ngon miệng', N'Chán ăn, mệt mỏi kéo dài', 4, N'BV ĐH Y Dược TP.HCM', '2026-12-17'),
    (N'Viêm gan B mạn tính', N'Đau hạ sườn phải', N'Đau tức nhẹ vùng hạ sườn phải', 3, N'BV ĐH Y Dược TP.HCM', '2026-12-17'),

    (N'Gan nhiễm mỡ không do rượu (MASLD/NAFLD)', N'Đau hạ sườn phải', N'Cảm giác nặng tức âm ỉ hạ sườn phải', 4, N'Mayo Clinic', '2026-12-17'),
    (N'Gan nhiễm mỡ không do rượu (MASLD/NAFLD)', N'Chán ăn, ăn không ngon miệng', N'Chán ăn, ăn nhanh ngán dầu mỡ', 3, N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Gan nhiễm mỡ không do rượu (MASLD/NAFLD)', N'Đầy hơi, chướng bụng, khó tiêu', N'Đầy bụng, chậm tiêu', 3, N'BV Đa khoa Tâm Anh', '2026-12-17'),

    (N'Sỏi túi mật', N'Đau hạ sườn phải', N'Cơn đau quặn mật dữ dội ở hạ sườn phải sau bữa ăn nhiều mỡ', 5, N'MSD Manual', '2026-12-17'),
    (N'Sỏi túi mật', N'Buồn nôn, nôn ói', N'Buồn nôn, nôn trong cơn đau', 4, N'MSD Manual', '2026-12-17'),
    (N'Sỏi túi mật', N'Vàng da, vàng mắt', N'Vàng da, vàng mắt nếu sỏi kẹt đường mật', 4, N'BV ĐH Y Dược TP.HCM', '2026-12-17'),
    (N'Sỏi túi mật', N'Sốt kèm rét run', N'Sốt kèm rét run khi có viêm túi mật cấp', 4, N'MSD Manual', '2026-12-17'),

    (N'Viêm tụy cấp', N'Đau thượng vị (đau vùng trên rốn)', N'Đau thượng vị dữ dội, đột ngột, lan ra sau lưng', 5, N'MSD Manual', '2026-12-17'),
    (N'Viêm tụy cấp', N'Buồn nôn, nôn ói', N'Nôn ói nhiều, không giảm đau sau nôn', 5, N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Viêm tụy cấp', N'Đầy hơi, chướng bụng, khó tiêu', N'Chướng bụng căng cứng', 4, N'MSD Manual', '2026-12-17'),
    (N'Viêm tụy cấp', N'Sốt kèm rét run', N'Sốt khi có biến chứng viêm nặng', 3, N'MSD Manual', '2026-12-17'),

    (N'Viêm ruột thừa cấp', N'Đau hố chậu phải', N'Đau khu trú và tăng dần ở hố chậu phải', 5, N'Mayo Clinic', '2026-12-17'),
    (N'Viêm ruột thừa cấp', N'Buồn nôn, nôn ói', N'Buồn nôn, nôn sau khi khởi phát đau bụng', 4, N'Mayo Clinic', '2026-12-17'),
    (N'Viêm ruột thừa cấp', N'Sốt kèm rét run', N'Sốt nhẹ, môi khô', 4, N'BV ĐH Y Dược TP.HCM', '2026-12-17'),
    (N'Viêm ruột thừa cấp', N'Chán ăn, ăn không ngon miệng', N'Chán ăn đột ngột', 3, N'Mayo Clinic', '2026-12-17'),

    (N'Bệnh trĩ', N'Đi ngoài ra máu tươi, đau rát hậu môn', N'Đi ngoài ra máu tươi kèm đau rát hậu môn', 5, N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Bệnh trĩ', N'Táo bón', N'Táo bón kéo dài là yếu tố khởi phát và làm nặng bệnh', 4, N'MSD Manual', '2026-12-17');

    INSERT INTO dbo.DiseaseSymptoms (DiseaseID, SymptomID, MoTa, MucDoLienQuan, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, s.SymptomID, m.MoTa, m.MucDoLienQuan, m.Nguon, m.NgayTruyCap
    FROM @DiseaseSymptomMap m
    INNER JOIN dbo.Diseases d ON d.TenBenh = m.TenBenh
    INNER JOIN dbo.Symptoms s ON s.TenTrieuChung = m.TenTrieuChung
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseSymptoms existing
        WHERE existing.DiseaseID = d.DiseaseID AND existing.SymptomID = s.SymptomID
    );

    -- 5. Thêm các thuốc tham khảo nhóm Tiêu hóa & Gan mật (10 thuốc)
    DECLARE @MedicinesData TABLE (
        TenThuoc     NVARCHAR(200),
        HoatChat     NVARCHAR(500),
        DangBaoChe   NVARCHAR(200),
        ChiDinh      NVARCHAR(MAX),
        ChongChiDinh NVARCHAR(MAX),
        TacDungPhu   NVARCHAR(MAX),
        CanhBao      NVARCHAR(MAX),
        CanKeDon     BIT,
        Nguon        NVARCHAR(1000),
        NgayTruyCap  DATE
    );

    INSERT INTO @MedicinesData (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon, NgayTruyCap) VALUES
    (N'Omeprazol 20mg', N'Omeprazol', N'Viên nang kháng dịch vị', N'Điều trị viêm loét dạ dày - tá tràng, trào ngược dạ dày - thực quản (GERD).', N'Quá mẫn với Omeprazol hoặc các thuốc ức chế bơm proton khác.', N'Đau đầu, buồn nôn, tiêu chảy hoặc táo bón nhẹ.', NULL, 1, N'Cục QLD / MedlinePlus (https://medlineplus.gov)', '2026-12-17'),
    (N'Esomeprazol 40mg', N'Esomeprazol', N'Viên nén bao tan trong ruột', N'Giảm tiết axit dạ dày trong GERD nặng và loét dạ dày - tá tràng.', N'Quá mẫn với Esomeprazol; không dùng chung với nelfinavir.', N'Đầy hơi, đau bụng nhẹ, nhức đầu.', NULL, 1, N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Gaviscon (Hỗn dịch gói)', N'Natri alginat, Natri bicarbonat, Calci carbonat', N'Hỗn dịch uống', N'Giảm nhanh triệu chứng ợ nóng, ợ chua, khó tiêu do trào ngược dạ dày.', N'Quá mẫn với thành phần thuốc; thận trọng ở bệnh nhân suy thận nặng hoặc cần kiêng muối.', N'Đầy bụng nhẹ, táo bón hiếm gặp.', NULL, 0, N'Cục QLD / MedlinePlus (https://medlineplus.gov)', '2026-12-17'),
    (N'Oresol (ORS)', N'Natri clorid, Kali clorid, Natri citrat, Glucose khan', N'Gói bột pha dung dịch uống', N'Bù nước và điện giải trong tiêu chảy cấp, nôn ói.', N'Vô niệu, tắc ruột, liệt ruột, mất nước nặng cần truyền tĩnh mạch.', N'Pha sai tỷ lệ có thể gây rối loạn điện giải.', NULL, 0, N'WHO (https://www.who.int)', '2026-12-17'),
    (N'Smecta 3g', N'Diosmectit', N'Thuốc bột pha hỗn dịch uống', N'Điều trị triệu chứng tiêu chảy cấp và mạn tính.', N'Quá mẫn với diosmectit; không dùng cho trẻ dưới 2 tuổi khi chưa có chỉ định.', N'Có thể gây táo bón nhẹ nếu dùng liều cao.', NULL, 0, N'Cục QLD / BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Loperamid 2mg', N'Loperamid hydroclorid', N'Viên nang cứng', N'Giảm nhu động ruột trong tiêu chảy cấp không do nhiễm khuẩn xâm lấn.', N'Tiêu chảy ra máu, sốt cao, viêm loét đại tràng cấp, trẻ dưới 2 tuổi.', N'Chóng mặt, buồn ngủ, táo bón, chướng bụng.', NULL, 0, N'MedlinePlus (https://medlineplus.gov)', '2026-12-17'),
    (N'Domperidon 10mg', N'Domperidon', N'Viên nén bao phim', N'Giảm triệu chứng buồn nôn, nôn, đầy hơi, chậm tiêu.', N'Xuất huyết tiêu hóa, tắc ruột, suy gan vừa - nặng, kéo dài khoảng QT.', N'Khô miệng, đau đầu, rối loạn nhịp tim hiếm gặp.', NULL, 1, N'Cục QLD / MSD Manual', '2026-12-17'),
    (N'Tenofovir disoproxil fumarat 300mg', N'Tenofovir disoproxil fumarat (TDF)', N'Viên nén bao phim', N'Thuốc kháng virus đặc trị viêm gan B mạn tính theo phác đồ bác sĩ.', N'Quá mẫn với Tenofovir; cần điều chỉnh liều ở bệnh nhân suy thận.', N'Buồn nôn, đau đầu, theo dõi chức năng thận định kỳ.', NULL, 1, N'WHO (https://www.who.int)', '2026-12-17'),
    (N'Ursodeoxycholic acid 250mg', N'Acid Ursodeoxycholic', N'Viên nang', N'Hỗ trợ làm tan sỏi mật cholesterol nhỏ và cải thiện một số bệnh gan mật.', N'Viêm túi mật cấp, tắc nghẽn đường mật, sỏi mật cản quang canxi hóa.', N'Tiêu chảy nhẹ, phân nhão.', NULL, 1, N'MSD Manual (https://www.msdmanuals.com)', '2026-12-17'),
    (N'Daflon 500mg', N'Diosmin, Hesperidin', N'Viên nén bao phim', N'Hỗ trợ điều trị các triệu chứng cơn trĩ cấp và suy tĩnh mạch mạn tính.', N'Quá mẫn với hoạt chất hoặc tá dược.', N'Rối loạn tiêu hóa nhẹ (buồn nôn, đau bụng).', NULL, 0, N'Cục QLD / MedlinePlus (https://medlineplus.gov)', '2026-12-17');

    INSERT INTO dbo.Medicines (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon, NgayTruyCap, IsActive)
    SELECT m.TenThuoc, m.HoatChat, m.DangBaoChe, m.ChiDinh, m.ChongChiDinh, m.TacDungPhu, m.CanhBao, m.CanKeDon, m.Nguon, m.NgayTruyCap, 1
    FROM @MedicinesData m
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Medicines existing WHERE existing.TenThuoc = m.TenThuoc
    );

    -- 6. Thêm liên kết Bệnh lý với Thuốc tham khảo (DiseaseMedicines)
    DECLARE @DiseaseMedicineMap TABLE (
        TenBenh     NVARCHAR(200),
        TenThuoc    NVARCHAR(200),
        GhiChu      NVARCHAR(2000),
        Nguon       NVARCHAR(1000),
        NgayTruyCap DATE
    );

    INSERT INTO @DiseaseMedicineMap (TenBenh, TenThuoc, GhiChu, Nguon, NgayTruyCap) VALUES
    (N'Viêm loét dạ dày - tá tràng', N'Omeprazol 20mg', N'Uống trước ăn sáng 30 phút theo đúng liệu trình kê đơn của bác sĩ.', N'Cục QLD / MedlinePlus', '2026-12-17'),
    (N'Viêm loét dạ dày - tá tràng', N'Esomeprazol 40mg', N'Dùng theo đơn bác sĩ, đặc biệt trong phác đồ tiệt trừ H. pylori.', N'MSD Manual', '2026-12-17'),

    (N'Trào ngược dạ dày - thực quản (GERD)', N'Omeprazol 20mg', N'Giảm tiết axit dạ dày, dùng theo hướng dẫn chuyên khoa.', N'MedlinePlus', '2026-12-17'),
    (N'Trào ngược dạ dày - thực quản (GERD)', N'Gaviscon (Hỗn dịch gói)', N'Uống sau bữa ăn và trước khi đi ngủ để cắt nhanh cơn ợ nóng.', N'Cục QLD', '2026-12-17'),
    (N'Trào ngược dạ dày - thực quản (GERD)', N'Domperidon 10mg', N'Hỗ trợ làm rỗng dạ dày nhanh hơn khi có đầy bụng, buồn nôn kèm theo.', N'MSD Manual', '2026-12-17'),

    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Oresol (ORS)', N'Pha đúng 1 gói với lượng nước theo bao bì, uống từng ngụm nhỏ để bù nước.', N'WHO', '2026-12-17'),
    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Smecta 3g', N'Uống cách xa các thuốc khác tối thiểu 2 giờ để tránh giảm hấp thu.', N'BV Đa khoa Tâm Anh', '2026-12-17'),
    (N'Tiêu chảy cấp (Viêm dạ dày ruột cấp)', N'Loperamid 2mg', N'Chỉ dùng khi không sốt cao và không có máu trong phân.', N'MedlinePlus', '2026-12-17'),

    (N'Hội chứng ruột kích thích (IBS)', N'Loperamid 2mg', N'Có thể hỗ trợ kiểm soát đợt tiêu chảy cấp dưới tư vấn của bác sĩ.', N'MedlinePlus', '2026-12-17'),

    (N'Viêm gan B mạn tính', N'Tenofovir disoproxil fumarat 300mg', N'Thuốc kháng virus kê đơn, tuyệt đối không tự ý ngưng thuốc khi chưa hỏi bác sĩ.', N'WHO', '2026-12-17'),

    (N'Sỏi túi mật', N'Ursodeoxycholic acid 250mg', N'Chỉ áp dụng cho sỏi cholesterol nhỏ khi túi mật còn chức năng và có chỉ định bác sĩ.', N'MSD Manual', '2026-12-17'),

    (N'Bệnh trĩ', N'Daflon 500mg', N'Uống trong bữa ăn theo liều hướng dẫn để giảm sưng đau, chảy máu trĩ cấp.', N'Cục QLD / MedlinePlus', '2026-12-17');

    INSERT INTO dbo.DiseaseMedicines (DiseaseID, MedicineID, GhiChu, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, med.MedicineID, dm.GhiChu, dm.Nguon, dm.NgayTruyCap
    FROM @DiseaseMedicineMap dm
    INNER JOIN dbo.Diseases d ON d.TenBenh = dm.TenBenh
    INNER JOIN dbo.Medicines med ON med.TenThuoc = dm.TenThuoc
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseMedicines existing
        WHERE existing.DiseaseID = d.DiseaseID AND existing.MedicineID = med.MedicineID
    );

    COMMIT TRANSACTION;
    PRINT N'Nạp dữ liệu mẫu nhóm Tiêu hóa & Gan mật (chống trùng theo tên) thành công!';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
