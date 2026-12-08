-- =========================================================================
-- SCRIPT NẠP DỮ LIỆU MẪU: NHÓM BỆNH HÔ HẤP CHO HỆ THỐNG TRA CỨU SỨC KHỎE
-- Đã chuẩn hóa T-SQL (SQL Server), dùng kiểm tra chống trùng theo tên,
-- không chèn tài khoản giả vào dbo.Users.
-- =========================================================================

USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Chỉ chạy trên HealthInfoDB.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Lấy hoặc thêm danh mục chuyên khoa Hô hấp
    DECLARE @CatHoHapID INT = (
        SELECT TOP 1 CategoryID
        FROM dbo.Categories
        WHERE TenDanhMuc IN (N'Hô hấp', N'Bệnh Hô Hấp')
        ORDER BY CASE WHEN TenDanhMuc = N'Hô hấp' THEN 0 ELSE 1 END
    );

    IF @CatHoHapID IS NULL
    BEGIN
        INSERT INTO dbo.Categories (TenDanhMuc, MoTa, IsActive)
        VALUES (N'Hô hấp', N'Các bệnh lý liên quan đến đường hô hấp trên và dưới như mũi, họng, phế quản và phổi.', 1);
        SET @CatHoHapID = SCOPE_IDENTITY();
    END;

    -- 2. Thêm các triệu chứng thuộc hệ hô hấp (15 triệu chứng)
    DECLARE @SymptomsData TABLE (
        TenTrieuChung NVARCHAR(200),
        MoTa          NVARCHAR(MAX),
        Nguon         NVARCHAR(1000)
    );

    INSERT INTO @SymptomsData (TenTrieuChung, MoTa, Nguon) VALUES
    (N'Sốt cao', N'Nhiệt độ cơ thể tăng cao trên 38.5 độ C, kèm theo cảm giác ớn lạnh.', N'Bộ Y tế'),
    (N'Ho khan, ho có đờm', N'Tình trạng ho kéo dài, có thể kèm theo đờm trắng hoặc vàng xanh.', N'WHO'),
    (N'Khó thở, thở khò khè', N'Cảm giác hụt hơi, thở ngắn, phát ra tiếng rít khi thở ra hoặc hít vào.', N'Bệnh viện Chợ Rẫy'),
    (N'Đau rát họng', N'Cảm giác đau, ngứa rát vùng cổ họng khi nuốt nước bọt hoặc ăn uống.', N'MSD Manual'),
    (N'Đau tức ngực', N'Cảm giác nặng ngực, đau tức âm ỉ hoặc nhói ở vùng lồng ngực khi hít thở sâu.', N'Bệnh viện Tâm Anh'),
    (N'Sổ mũi, nghẹt mũi', N'Chảy nước mũi trong hoặc đặc, nghẹt một hoặc cả hai bên lỗ mũi.', N'Bộ Y tế'),
    (N'Đau họng, nuốt đau', N'Cảm giác vướng víu, đau rát vùng họng khi ăn uống hoặc nuốt nước bọt.', N'WHO'),
    (N'Hắt hơi liên tục', N'Các cơn hắt hơi đột ngột do kích ứng niêm mạc mũi.', N'Bệnh viện Chợ Rẫy'),
    (N'Mệt mỏi, suy nhược', N'Cảm giác kiệt sức, thiếu năng lượng toàn thân khi nhiễm trùng.', N'MSD Manual'),
    (N'Đau đầu, nhức mỏi cơ khớp', N'Đau ê ẩm vùng đầu, cơ bắp và các khớp khi bị sốt virus.', N'Bộ Y tế'),
    (N'Khạc đờm xanh hoặc vàng', N'Ho tống ra đờm có màu sắc bất thường do nhiễm khuẩn đường thở.', N'Bệnh viện Tâm Anh'),
    (N'Thở rít, thở khò khè', N'Âm thanh phát ra khi không khí đi qua đường thở bị hẹp.', N'Bệnh viện Chợ Rẫy'),
    (N'Khàn tiếng, mất tiếng', N'Tổn thương dây thanh quản gây thay đổi âm sắc giọng nói.', N'Bộ Y tế'),
    (N'Tức ngực, khó thở khi gắng sức', N'Khó thở tăng lên rõ rệt khi vận động mạnh hoặc leo cầu thang.', N'Bệnh viện Tâm Anh'),
    (N'Sụt cân không rõ nguyên nhân', N'Giảm cân nhanh trong thời gian ngắn do bệnh lý mạn tính tiêu hao.', N'WHO');

    INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, Nguon, IsActive)
    SELECT s.TenTrieuChung, s.MoTa, s.Nguon, 1
    FROM @SymptomsData s
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Symptoms existing WHERE existing.TenTrieuChung = s.TenTrieuChung
    );

    -- 3. Thêm 13 Bệnh lý Hô hấp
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
    (N'Cảm cúm', 'J11',
     N'Cảm cúm là bệnh nhiễm trùng đường hô hấp cấp tính do virus cúm gây ra, lây lan dễ dàng qua đường không khí khi người bệnh ho hoặc hắt hơi.',
     N'Do các chủng virus cúm A, cúm B hoặc cúm C xâm nhập qua đường hô hấp.',
     N'Tiêm vaccine cúm định kỳ hàng năm, đeo khẩu trang nơi công cộng, rửa tay thường xuyên bằng xà phòng.',
     N'Cẩn trọng với biến chứng viêm phổi ở trẻ em, người cao tuổi và người có bệnh nền.',
     N'Rất thường gặp', N'Bộ Y tế / WHO', '2026-03-01'),

    (N'Viêm phổi', 'J18',
     N'Viêm phổi là tình trạng nhiễm trùng làm tổn thương các túi khí ở một hoặc cả hai bên phổi, khiến túi khí chứa đầy dịch hoặc mủ gây ho, sốt và khó thở.',
     N'Do vi khuẩn (phế cầu khuẩn), virus hoặc nấm tấn công hệ hô hấp dưới.',
     N'Giữ ấm cơ thể khi thời tiết chuyển mùa, bỏ hút thuốc lá, tiêm vaccine phế cầu và cúm.',
     N'Viêm phổi nặng có thể gây suy hô hấp nguy hiểm đến tính mạng nếu không được điều trị kịp thời.',
     N'Thường gặp', N'Bệnh viện Chợ Rẫy', '2026-03-02'),

    (N'Hen suyễn', 'J45',
     N'Hen suyễn là bệnh lý viêm mạn tính đường mạn phế quản, làm tăng độ nhạy cảm và gây co thắt đường thở dẫn đến các cơn khó thở đột ngột.',
     N'Do dị ứng với phấn hoa, khói bụi, lông thú cưng, thời tiết lạnh hoặc di truyền.',
     N'Tránh tiếp xúc với các dị nguyên, giữ môi trường sống sạch sẽ, luôn mang theo thuốc cắt cơn theo chỉ định bác sĩ.',
     N'Cơn hen cấp tính nặng có thể dẫn đến ngạt thở, tím tái và tử vong nhanh chóng.',
     N'Thường gặp', N'WHO / Bệnh viện Tâm Anh', '2026-03-03'),

    (N'Viêm họng cấp', 'J02',
     N'Viêm họng cấp là tình trạng viêm niêm mạc và các tổ chức bạch huyết của họng, thường xuất hiện đột ngột khi thời tiết thay đổi.',
     N'Do virus (Adenovirus, Rhinovirus) hoặc vi khuẩn (liên cầu khuẩn nhóm A) gây ra.',
     N'Giữ ấm cổ họng, súc miệng nước muối sinh hoạt hàng ngày, tránh uống nước đá lạnh.',
     N'Biến chứng sốt thấp khớp hoặc viêm cầu thận nếu do liên cầu khuẩn nhóm A mà không điều trị.',
     N'Rất thường gặp', N'Bộ Y tế', '2026-03-04'),

    (N'Viêm phế quản cấp', 'J20',
     N'Viêm phế quản cấp là tình trạng viêm niêm mạc ống phế quản dẫn khí vào phổi, gây ho nhiều kèm đờm.',
     N'Phần lớn do virus cảm lạnh hoặc cúm tấn công sau khi nhiễm trùng đường hô hấp trên.',
     N'Bỏ hút thuốc lá, tránh khói bụi ô nhiễm, tiêm vaccine phòng cúm và phế cầu.',
     N'Có thể tiến triển thành viêm phổi nặng ở người có hệ miễn dịch suy yếu.',
     N'Rất thường gặp', N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    (N'Viêm mũi dị ứng', 'J30',
     N'Viêm mũi dị ứng là phản ứng của hệ miễn dịch khi hít phải các dị nguyên trong không khí như phấn hoa, bụi nhà.',
     N'Do cơ địa dị ứng tiếp xúc với khói bụi, lông động vật, thời tiết lạnh.',
     N'Vệ sinh nhà cửa sạch sẽ, đeo khẩu trang khi ra đường, tránh xa các tác nhân gây dị ứng.',
     N'Làm giảm chất lượng cuộc sống, dễ dẫn đến biến chứng viêm xoang mạn tính.',
     N'Rất thường gặp', N'WHO / Bệnh viện Tâm Anh', '2026-03-04'),

    (N'Viêm xoang mạn tính', 'J32',
     N'Viêm xoang mạn tính là tình trạng sưng viêm các hốc xoang xung quanh mũi kéo dài trên 12 tuần không khỏi.',
     N'Do viêm mũi dị ứng kéo dài, polyp mũi, vách ngăn mũi lệch hoặc nhiễm trùng vi khuẩn.',
     N'Điều trị dứt điểm viêm mũi, giữ độ ẩm không khí trong phòng, tránh khói thuốc.',
     N'Nhiễm trùng có thể lan sang ổ mắt hoặc màng não nếu không điều trị đúng cách.',
     N'Thường gặp', N'Bệnh viện Tâm Anh', '2026-03-04'),

    (N'Bệnh phổi tắc nghẽn mạn tính (COPD)', 'J44',
     N'COPD là bệnh lý mạn tính gây cản trở lưu thông không khí từ phổi, làm người bệnh khó thở tăng dần theo thời gian.',
     N'Hút thuốc lá lâu năm là nguyên nhân hàng đầu, ngoài ra do khói bụi nghề nghiệp, ô nhiễm.',
     N'Tuyệt đối không hút thuốc lá, tránh tiếp xúc khói bếp than, tập thể dục hô hấp đều đặn.',
     N'Gây suy hô hấp mạn tính, ảnh hưởng nghiêm trọng đến tim mạch và tuổi thọ.',
     N'Thường gặp', N'Bộ Y tế / WHO', '2026-03-04'),

    (N'Hen phế quản bội nhiễm', 'J45.9',
     N'Dạng hen phế quản có kèm theo tình trạng nhiễm khuẩn đường thở, làm tăng tiết đờm nhầy và khó thở nặng.',
     N'Do thời tiết thay đổi lạnh ẩm kết hợp vi khuẩn xâm nhập vào đường thở bị viêm sẵn.',
     N'Tuân thủ phác đồ điều trị dự phòng hen, tránh xa khói thuốc lá và dị nguyên.',
     N'Có nguy cơ cao dẫn đến cơn hen ác tính gây tử vong nếu chậm trễ cấp cứu.',
     N'Thường gặp', N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    (N'Lao phổi', 'A15',
     N'Lao phổi là bệnh truyền nhiễm nguy hiểm do trực khuẩn lao tấn công và phá hủy các mô phổi.',
     N'Do vi khuẩn Mycobacterium tuberculosis lây qua đường không khí khi người bệnh ho, khạc.',
     N'Tiêm vaccine BCG cho trẻ sơ sinh, cách ly nguồn lây, giữ nhà cửa thông thoáng nhiều ánh nắng.',
     N'Lây lan mạnh trong cộng đồng, gây ho ra máu và hoại tử mô phổi nếu không tuân thủ phác đồ dài hạn.',
     N'Ít gặp', N'Chương trình Chống lao Quốc gia / Bộ Y tế', '2026-03-04'),

    (N'Áp xe phổi', 'J85',
     N'Áp xe phổi là ổ hoại tử mủ khu trú trong nhu mô phổi hình thành do ổ nhiễm trùng nặng.',
     N'Biến chứng của viêm phổi do vi khuẩn kỵ khí hoặc do hít phải dị vật, dịch dạ dày.',
     N'Điều trị sớm và dứt điểm các ổ nhiễm trùng đường hô hấp trên và dưới.',
     N'Ổ áp xe có thể vỡ vào màng phổi gây tràn mủ màng phổi rất nguy hiểm.',
     N'Hiếm gặp', N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    (N'Tràn dịch màng phổi', 'J90',
     N'Tình trạng tích tụ dịch bất thường khoang màng phổi làm ép xẹp phổi, gây khó thở dữ dội.',
     N'Do biến chứng viêm phổi, lao màng phổi, suy tim hoặc ung thư phổi.',
     N'Khám sức khỏe định kỳ, điều trị triệt để các bệnh lý nhiễm trùng nguyên phát.',
     N'Gây chèn ép tim phổi cấp tính, suy hô hấp đe dọa tính mạng.',
     N'Ít gặp', N'Bệnh viện Tâm Anh', '2026-03-04'),

    (N'Viêm thanh quản cấp', 'J04',
     N'Viêm niêm mạc thanh quản cấp tính dẫn đến hiện tượng khàn tiếng hoặc mất giọng hoàn toàn.',
     N'Do sử dụng giọng quá mức (la hét, nói nhiều) hoặc nhiễm virus đường hô hấp trên.',
     N'Hạn chế nói to, uống nhiều nước ấm, tránh hút thuốc lá và uống rượu bia.',
     N'Có thể gây khó thở thanh quản cấp ở trẻ nhỏ (cần cấp cứu kịp thời).',
     N'Thường gặp', N'Bộ Y tế', '2026-03-04');

    INSERT INTO dbo.Diseases (CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap, IsPublished)
    SELECT @CatHoHapID, d.TenBenh, d.MaICD, d.TongQuan, d.NguyenNhan, d.PhongNgua, d.CanhBao, d.MucDoPhoBien, d.Nguon, d.NgayTruyCap, 1
    FROM @DiseasesData d
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Diseases existing WHERE existing.TenBenh = d.TenBenh
    );

    -- 4. Liên kết Bệnh lý với Triệu chứng (DiseaseSymptoms)
    DECLARE @DiseaseSymptomMap TABLE (
        TenBenh       NVARCHAR(200),
        TenTrieuChung NVARCHAR(200),
        MoTa          NVARCHAR(1000),
        MucDoLienQuan TINYINT,
        Nguon         NVARCHAR(1000),
        NgayTruyCap   DATE
    );

    INSERT INTO @DiseaseSymptomMap (TenBenh, TenTrieuChung, MoTa, MucDoLienQuan, Nguon, NgayTruyCap) VALUES
    -- Cảm cúm
    (N'Cảm cúm', N'Sốt cao', N'Sốt cao đột ngột từ 38-39 độ C', 4, N'Bộ Y tế', '2026-03-01'),
    (N'Cảm cúm', N'Ho khan, ho có đờm', N'Ho khan hoặc ho ít đờm', 3, N'Bộ Y tế', '2026-03-01'),
    (N'Cảm cúm', N'Đau rát họng', N'Đau rát họng khi nuốt', 5, N'Bộ Y tế', '2026-03-01'),

    -- Viêm phổi
    (N'Viêm phổi', N'Sốt cao', N'Sốt cao kéo dài, rét run', 5, N'Bệnh viện Chợ Rẫy', '2026-03-02'),
    (N'Viêm phổi', N'Ho khan, ho có đờm', N'Ho có đờm đặc, màu vàng hoặc xanh', 5, N'Bệnh viện Chợ Rẫy', '2026-03-02'),
    (N'Viêm phổi', N'Khó thở, thở khò khè', N'Khó thở, thở gấp, hụt hơi', 5, N'Bệnh viện Chợ Rẫy', '2026-03-02'),
    (N'Viêm phổi', N'Đau tức ngực', N'Đau tức ngực tăng lên khi ho hoặc hít sâu', 4, N'Bệnh viện Chợ Rẫy', '2026-03-02'),

    -- Hen suyễn
    (N'Hen suyễn', N'Ho khan, ho có đờm', N'Ho khan dai dẳng, nhất là về đêm hoặc sáng sớm', 3, N'Bệnh viện Tâm Anh', '2026-03-03'),
    (N'Hen suyễn', N'Khó thở, thở khò khè', N'Khó thở khò khè, nghe tiếng rít rõ rệt', 5, N'Bệnh viện Tâm Anh', '2026-03-03'),
    (N'Hen suyễn', N'Đau tức ngực', N'Cảm giác thắt chặt, tức nặng lồng ngực', 4, N'Bệnh viện Tâm Anh', '2026-03-03'),

    -- Viêm họng cấp
    (N'Viêm họng cấp', N'Đau rát họng', N'Đau rát họng tăng mạnh khi nuốt', 5, N'Bộ Y tế', '2026-03-04'),
    (N'Viêm họng cấp', N'Đau họng, nuốt đau', N'Cảm giác vướng và đau họng rõ rệt', 5, N'Bộ Y tế', '2026-03-04'),
    (N'Viêm họng cấp', N'Mệt mỏi, suy nhược', N'Mệt mỏi, uể oải', 3, N'Bộ Y tế', '2026-03-04'),

    -- Viêm phế quản cấp
    (N'Viêm phế quản cấp', N'Ho khan, ho có đờm', N'Ho khan chuyển sang ho có đờm đục', 5, N'Bệnh viện Chợ Rẫy', '2026-03-04'),
    (N'Viêm phế quản cấp', N'Mệt mỏi, suy nhược', N'Mệt mỏi toàn thân do ho nhiều', 3, N'Bệnh viện Chợ Rẫy', '2026-03-04'),
    (N'Viêm phế quản cấp', N'Khạc đờm xanh hoặc vàng', N'Khạc đờm vàng xanh', 4, N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    -- Viêm mũi dị ứng
    (N'Viêm mũi dị ứng', N'Sổ mũi, nghẹt mũi', N'Sổ mũi nước trong liên tục', 5, N'Bệnh viện Tâm Anh', '2026-03-04'),
    (N'Viêm mũi dị ứng', N'Hắt hơi liên tục', N'Hắt hơi từng tràng vào buổi sáng sớm', 5, N'Bệnh viện Tâm Anh', '2026-03-04'),

    -- Viêm xoang mạn tính
    (N'Viêm xoang mạn tính', N'Sổ mũi, nghẹt mũi', N'Nghẹt mũi, chảy dịch mũi mủ xanh', 5, N'Bệnh viện Tâm Anh', '2026-03-04'),
    (N'Viêm xoang mạn tính', N'Đau đầu, nhức mỏi cơ khớp', N'Đau nhức vùng trán và hốc mắt', 4, N'Bệnh viện Tâm Anh', '2026-03-04'),

    -- COPD
    (N'Bệnh phổi tắc nghẽn mạn tính (COPD)', N'Khó thở, thở khò khè', N'Khó thở mạn tính, tăng dần theo thời gian', 5, N'Bộ Y tế', '2026-03-04'),
    (N'Bệnh phổi tắc nghẽn mạn tính (COPD)', N'Tức ngực, khó thở khi gắng sức', N'Tức ngực, khó thở khi làm việc nặng', 5, N'Bộ Y tế', '2026-03-04'),
    (N'Bệnh phổi tắc nghẽn mạn tính (COPD)', N'Sụt cân không rõ nguyên nhân', N'Sụt cân ở giai đoạn nặng', 3, N'Bộ Y tế', '2026-03-04'),

    -- Hen phế quản bội nhiễm
    (N'Hen phế quản bội nhiễm', N'Khó thở, thở khò khè', N'Cơn khó thở khò khè đột ngột', 5, N'Bệnh viện Chợ Rẫy', '2026-03-04'),
    (N'Hen phế quản bội nhiễm', N'Khạc đờm xanh hoặc vàng', N'Ho khạc đờm đặc do bội nhiễm vi khuẩn', 4, N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    -- Lao phổi
    (N'Lao phổi', N'Ho khan, ho có đờm', N'Ho kéo dài trên 3 tuần không dứt', 5, N'Chương trình Chống lao', '2026-03-04'),
    (N'Lao phổi', N'Mệt mỏi, suy nhược', N'Sốt nhẹ về chiều, đổ mồ hôi trộm', 4, N'Chương trình Chống lao', '2026-03-04'),
    (N'Lao phổi', N'Sụt cân không rõ nguyên nhân', N'Sụt cân nhanh, gầy sút', 5, N'Chương trình Chống lao', '2026-03-04'),

    -- Áp xe phổi
    (N'Áp xe phổi', N'Sốt cao', N'Sốt cao rét run liên tục', 5, N'Bệnh viện Chợ Rẫy', '2026-03-04'),
    (N'Áp xe phổi', N'Khạc đờm xanh hoặc vàng', N'Ho khạc lượng lớn đờm mủ hôi thối', 5, N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    -- Tràn dịch màng phổi
    (N'Tràn dịch màng phổi', N'Khó thở, thở khò khè', N'Khó thở tăng dần, tức nặng một bên ngực', 5, N'Bệnh viện Tâm Anh', '2026-03-04'),
    (N'Tràn dịch màng phổi', N'Đau tức ngực', N'Đau tức ngực rõ rệt khi nằm nghiêng', 4, N'Bệnh viện Tâm Anh', '2026-03-04'),

    -- Viêm thanh quản cấp
    (N'Viêm thanh quản cấp', N'Khàn tiếng, mất tiếng', N'Khàn tiếng nặng, có khi mất giọng hoàn toàn', 5, N'Bộ Y tế', '2026-03-04'),
    (N'Viêm thanh quản cấp', N'Đau họng, nuốt đau', N'Cảm giác khô rát, vướng ở cổ họng', 3, N'Bộ Y tế', '2026-03-04');

    INSERT INTO dbo.DiseaseSymptoms (DiseaseID, SymptomID, MoTa, MucDoLienQuan, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, s.SymptomID, m.MoTa, m.MucDoLienQuan, m.Nguon, m.NgayTruyCap
    FROM @DiseaseSymptomMap m
    INNER JOIN dbo.Diseases d ON d.TenBenh = m.TenBenh
    INNER JOIN dbo.Symptoms s ON s.TenTrieuChung = m.TenTrieuChung
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseSymptoms existing
        WHERE existing.DiseaseID = d.DiseaseID AND existing.SymptomID = s.SymptomID
    );

    -- 5. Thêm các loại thuốc tham khảo từ FPT Long Châu và Pharmacity (12 thuốc)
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
    (N'Paracetamol 500mg', N'Paracetamol (Acetaminophen)', N'Viên nén', N'Giảm đau, hạ sốt từ nhẹ đến trung bình.', N'Mẫn cảm với Paracetamol, suy gan nặng.', NULL, NULL, 0, N'Nhà thuốc FPT Long Châu', '2026-03-01'),
    (N'Decolgen Forte', N'Paracetamol, Phenylephrine HCl, Chlorpheniramine maleate', N'Viên nén dài', N'Điều trị các triệu chứng cảm lạnh, nghẹt mũi, sổ mũi, sốt và đau đầu.', N'Quá mẫn với thành phần thuốc, cao huyết áp nặng, bệnh mạch vành.', NULL, NULL, 0, N'Nhà thuốc Pharmacity', '2026-03-01'),
    (N'Acetylcystein 200mg', N'Acetylcystein', N'Thuốc bột sủi bọt', N'Thuốc tiêu chất nhầy trong các bệnh viêm phế quản cấp và mạn tính.', N'Tiền sử loét dạ dày, trẻ em dưới 2 tuổi.', NULL, NULL, 0, N'Nhà thuốc FPT Long Châu', '2026-03-02'),
    (N'Ventolin Inhaler 100mcg', N'Salbutamol sulfat', N'Hít định liều dạng khí dung', N'Cắt và phòng ngừa cơn co thắt phế quản ở người bệnh hen suyễn.', N'Quá mẫn với Salbutamol, rối loạn nhịp tim nhanh.', NULL, NULL, 1, N'Nhà thuốc Pharmacity', '2026-03-03'),
    (N'Tiffy Dey', N'Paracetamol, Chlorpheniramine maleate, Phenylephrine HCl', N'Viên nén', N'Giảm nhanh các triệu chứng cảm cúm, sổ mũi, nghẹt mũi, đau đầu.', N'Quá mẫn với thành phần, suy gan thận nặng, cao huyết áp.', NULL, NULL, 0, N'Nhà thuốc Pharmacity', '2026-03-04'),
    (N'Cloramphenicol / Alpha Choay', N'Chymotrypsin / Trypsin', N'Viên nén ngậm', N'Kháng viêm giảm phù nề dạng men trong các bệnh viêm họng, viêm đường hô hấp.', N'Mẫn cảm với hoạt chất, bệnh nhân giảm huyết áp.', NULL, NULL, 0, N'Nhà thuốc FPT Long Châu', '2026-03-04'),
    (N'Bisolvon 8mg', N'Bromhexin hydroclorid', N'Viên nén', N'Thuốc làm loãng đờm trong các bệnh viêm phế quản cấp và mạn tính.', N'Loét dạ dày tiến triển, phụ nữ có thai 3 tháng đầu.', NULL, NULL, 0, N'Nhà thuốc Pharmacity', '2026-03-04'),
    (N'Clarinase', N'Loratadine, Pseudoephedrine sulfate', N'Viên nén phóng thích chậm', N'Giảm triệu chứng nghẹt mũi, hắt hơi, sổ mũi trong viêm mũi dị ứng.', N'Trẻ em dưới 12 tuổi, cao huyết áp nặng, mạch nhanh.', NULL, NULL, 1, N'Nhà thuốc FPT Long Châu', '2026-03-04'),
    (N'Seretide Diskus 50/250mcg', N'Salmeterol / Fluticasone propionate', N'Bột hít định liều', N'Điều trị thường xuyên bệnh hen phế quản và COPD.', N'Quá mẫn cảm với thành phần thuốc, cơn hen cấp tính nặng.', NULL, NULL, 1, N'Nhà thuốc Pharmacity', '2026-03-04'),
    (N'Augmentin 1g', N'Amoxicillin / Acid Clavulanic', N'Viên nén bao phim', N'Kháng sinh điều trị các nhiễm khuẩn đường hô hấp do vi khuẩn nhạy cảm.', N'Dị ứng với kháng sinh nhóm Penicillin hoặc Cephalosporin.', NULL, NULL, 1, N'Nhà thuốc FPT Long Châu', '2026-03-04'),
    (N'Medrol 16mg', N'Methylprednisolon', N'Viên nén', N'Kháng viêm mạnh, ức chế miễn dịch trong các đợt cấp hen hoặc viêm phế quản nặng.', N'Nhiễm nấm toàn thân, loét dạ dày tá tràng đang tiến triển.', NULL, NULL, 1, N'Nhà thuốc Pharmacity', '2026-03-04'),
    (N'Rhinathiol Promethazine', N'Carbocisteine, Promethazine', N'Siro ho', N'Trị ho khan, ho có đờm, viêm đường hô hấp kèm tiết dịch nhầy.', N'Trẻ em dưới 2 tuổi, suy hô hấp.', NULL, NULL, 0, N'Nhà thuốc FPT Long Châu', '2026-03-04');

    INSERT INTO dbo.Medicines (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon, NgayTruyCap, IsActive)
    SELECT m.TenThuoc, m.HoatChat, m.DangBaoChe, m.ChiDinh, m.ChongChiDinh, m.TacDungPhu, m.CanhBao, m.CanKeDon, m.Nguon, m.NgayTruyCap, 1
    FROM @MedicinesData m
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Medicines existing WHERE existing.TenThuoc = m.TenThuoc
    );

    -- 6. Liên kết Bệnh lý với Thuốc tham khảo (DiseaseMedicines - đã sửa đúng Ventolin cho Hen suyễn)
    DECLARE @DiseaseMedicineMap TABLE (
        TenBenh     NVARCHAR(200),
        TenThuoc    NVARCHAR(200),
        GhiChu      NVARCHAR(2000),
        Nguon       NVARCHAR(1000),
        NgayTruyCap DATE
    );

    INSERT INTO @DiseaseMedicineMap (TenBenh, TenThuoc, GhiChu, Nguon, NgayTruyCap) VALUES
    -- Cảm cúm
    (N'Cảm cúm', N'Paracetamol 500mg', N'Uống 1 viên/lần khi sốt cao trên 38.5 độ C, cách nhau từ 4-6 tiếng. Mua tại FPT Long Châu.', N'FPT Long Châu', '2026-03-01'),
    (N'Cảm cúm', N'Decolgen Forte', N'Uống 1 viên x 3 lần/ngày sau khi ăn giúp giảm nghẹt mũi và đau đầu. Mua tại Pharmacity.', N'Pharmacity', '2026-03-01'),

    -- Viêm phổi
    (N'Viêm phổi', N'Paracetamol 500mg', N'Hạ sốt và giảm đau nhức cơ thể theo chỉ định bác sĩ.', N'FPT Long Châu', '2026-03-02'),
    (N'Viêm phổi', N'Acetylcystein 200mg', N'Pha 1 gói với nước uống sau bữa ăn giúp loãng đờm, dễ khạc đờm.', N'FPT Long Châu', '2026-03-02'),

    -- Hen suyễn
    (N'Hen suyễn', N'Ventolin Inhaler 100mcg', N'Xịt 1-2 nhát khi có cơn khó thở cấp hoặc dùng theo chỉ định dự phòng của bác sĩ. (Thuốc kê đơn)', N'Pharmacity', '2026-03-03'),

    -- Viêm họng cấp
    (N'Viêm họng cấp', N'Cloramphenicol / Alpha Choay', N'Ngậm 1 viên x 4 lần/ngày giúp giảm sưng đau họng. Mua tại FPT Long Châu.', N'FPT Long Châu', '2026-03-04'),
    (N'Viêm họng cấp', N'Paracetamol 500mg', N'Uống hạ sốt khi sốt trên 38.5 độ C.', N'FPT Long Châu', '2026-03-04'),

    -- Viêm phế quản cấp
    (N'Viêm phế quản cấp', N'Bisolvon 8mg', N'Uống 1 viên x 3 lần/ngày giúp tiêu đờm, dễ khạc nhầy. Mua tại Pharmacity.', N'Pharmacity', '2026-03-04'),
    (N'Viêm phế quản cấp', N'Rhinathiol Promethazine', N'Uống 15ml/lần x 3 lần/ngày giảm ho đờm.', N'FPT Long Châu', '2026-03-04'),

    -- Viêm mũi dị ứng
    (N'Viêm mũi dị ứng', N'Tiffy Dey', N'Uống 1 viên/lần giúp giảm hắt hơi và sổ mũi nhanh chóng.', N'Pharmacity', '2026-03-04'),
    (N'Viêm mũi dị ứng', N'Clarinase', N'Uống 1 viên/ngày vào buổi sáng giúp kiểm soát dị ứng.', N'FPT Long Châu', '2026-03-04'),

    -- Viêm xoang mạn tính
    (N'Viêm xoang mạn tính', N'Clarinase', N'Uống 1 viên/ngày chống sung huyết mũi xoang.', N'FPT Long Châu', '2026-03-04'),

    -- COPD
    (N'Bệnh phổi tắc nghẽn mạn tính (COPD)', N'Seretide Diskus 50/250mcg', N'Hít định liều theo chỉ định cố định hàng ngày của bác sĩ chuyên khoa.', N'Pharmacity', '2026-03-04'),

    -- Hen phế quản bội nhiễm
    (N'Hen phế quản bội nhiễm', N'Augmentin 1g', N'Kháng sinh uống theo đơn bác sĩ điều trị bội nhiễm vi khuẩn.', N'FPT Long Châu', '2026-03-04'),
    (N'Hen phế quản bội nhiễm', N'Medrol 16mg', N'Uống theo đợt ngắn ngày theo chỉ định để kháng viêm cấp.', N'Pharmacity', '2026-03-04'),

    -- Lao phổi
    (N'Lao phổi', N'Augmentin 1g', N'Phối hợp kháng sinh đặc trị theo phác đồ trực tiếp nghiêm ngặt.', N'Chương trình Chống lao', '2026-03-04'),

    -- Áp xe phổi
    (N'Áp xe phổi', N'Augmentin 1g', N'Sử dụng kháng sinh liều cao đường tĩnh mạch/uống theo chỉ định bệnh viện.', N'Bệnh viện Chợ Rẫy', '2026-03-04'),

    -- Tràn dịch màng phổi
    (N'Tràn dịch màng phổi', N'Paracetamol 500mg', N'Giảm đau, hạ sốt khi có triệu chứng đi kèm.', N'Bệnh viện Tâm Anh', '2026-03-04'),

    -- Viêm thanh quản cấp
    (N'Viêm thanh quản cấp', N'Cloramphenicol / Alpha Choay', N'Ngậm viên kháng viêm giảm phù nề thanh quản.', N'FPT Long Châu', '2026-03-04');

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
    PRINT N'Nạp dữ liệu mẫu nhóm Hô hấp (chống trùng theo tên) thành công!';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
