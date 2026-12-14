/*
 * Bước 3.5 | GĐ3 (Cuối kỳ) - Seed dữ liệu Nhóm bệnh DA LIỄU & Danh mục THUỐC tham khảo
 * File: database/04_Seed_DaLieu_Thuoc.sql
 * Nguồn chính: Cục Quản lý Dược - Bộ Y tế (dichvucong.dav.gov.vn), WHO (who.int / icd.who.int),
 *              MedlinePlus (medlineplus.gov).
 * Lưu ý: Đầy đủ hoạt chất, công dụng/chỉ định, chống chỉ định/cảnh báo, URL nguồn;
 *        KHÔNG ghi liều dùng. Script idempotent (chạy lại nhiều lần 0 lỗi).
 */

USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Dừng để tránh chèn dữ liệu nhầm nơi.', 1;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    /* =========================================================================
       1. DANH MỤC: DA LIỄU
       ========================================================================= */
    IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE TenDanhMuc = N'Da liễu')
    BEGIN
        INSERT INTO dbo.Categories (TenDanhMuc, MoTa, IsActive)
        VALUES (
            N'Da liễu',
            N'Nhóm bệnh lý về da, niêm mạc, tóc, móng và các rối loạn dị ứng, nhiễm trùng ngoài da.',
            1
        );
    END;

    DECLARE @CatDaLieuID int = (SELECT CategoryID FROM dbo.Categories WHERE TenDanhMuc = N'Da liễu');
    DECLARE @NgayTruyCap date = '2026-12-14';

    /* =========================================================================
       2. TRIỆU CHỨNG DA LIỄU THƯỜNG GẶP (dbo.Symptoms)
       ========================================================================= */
    DECLARE @SymptomsSeed TABLE (
        TenTrieuChung nvarchar(200) NOT NULL,
        MoTa nvarchar(max) NULL,
        Nguon nvarchar(1000) NULL
    );

    INSERT INTO @SymptomsSeed (TenTrieuChung, MoTa, Nguon)
    VALUES
        (N'Ngứa da', N'Cảm giác khó chịu khiến người bệnh muốn gãi, thường tăng về đêm hoặc khi tiếp xúc dị nguyên.', N'https://medlineplus.gov/eczema.html'),
        (N'Da khô bong vảy', N'Bề mặt da mất ẩm, nứt nẻ hoặc xuất hiện mảng vảy trắng bạc, dễ bong tróc.', N'https://medlineplus.gov/psoriasis.html'),
        (N'Ban đỏ sưng nề', N'Vùng da chuyển màu đỏ, có thể kèm phù nề, rỉ dịch hoặc nóng rát tại chỗ.', N'https://medlineplus.gov/ency/article/000869.htm'),
        (N'Mụn nước hoặc bọng nước', N'Các nốt phồng chứa dịch trong hoặc đục trên nền da đỏ, dễ vỡ gây trợt loét.', N'https://medlineplus.gov/skinhairandnails.html'),
        (N'Sẩn phù mề đay', N'Các mảng sưng gồ trên bề mặt da có ranh giới rõ, màu đỏ hoặc hồng, thay đổi vị trí nhanh và rất ngứa.', N'https://medlineplus.gov/druginfo/meds/a623043.html'),
        (N'Mụn đầu đen, mụn mủ', N'Nang lông bị bít tắc bởi bã nhờn và tế bào chết, có thể viêm đỏ hoặc chứa mủ.', N'https://medlineplus.gov/acne.html'),
        (N'Tổn thương hình vòng ranh giới rõ', N'Mảng da đỏ hình tròn hoặc hình khuyên, bờ nổi rõ hơn vùng trung tâm, thường gặp trong nhiễm nấm nông.', N'https://medlineplus.gov/skinhairandnails.html'),
        (N'Đau rát theo dải dây thần kinh', N'Cảm giác bỏng rát, châm chích khu trú một bên cơ thể trước hoặc cùng lúc với nổi mụn nước.', N'https://medlineplus.gov/skinhairandnails.html');

    INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, Nguon, NgayTruyCap, IsActive)
    SELECT s.TenTrieuChung, s.MoTa, s.Nguon, @NgayTruyCap, 1
    FROM @SymptomsSeed AS s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Symptoms AS t WHERE t.TenTrieuChung = s.TenTrieuChung);

    /* =========================================================================
       3. BỆNH DA LIỄU (dbo.Diseases)
       ========================================================================= */
    DECLARE @DiseasesSeed TABLE (
        TenBenh nvarchar(200) NOT NULL,
        MaICD varchar(20) NULL,
        TongQuan nvarchar(max) NOT NULL,
        NguyenNhan nvarchar(max) NULL,
        PhongNgua nvarchar(max) NULL,
        CanhBao nvarchar(max) NULL,
        MucDoPhoBien nvarchar(30) NOT NULL,
        Nguon nvarchar(1000) NULL
    );

    INSERT INTO @DiseasesSeed (TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon)
    VALUES
        (
            N'Viêm da cơ địa (Chàm thể tạng)',
            'L20',
            N'Bệnh viêm da mạn tính tái phát gây khô da, ngứa nhiều và phát ban đỏ ở mặt, nếp gấp khuỷu tay, khoeo chân hoặc bàn tay, bàn chân. Bệnh không lây nhiễm.',
            N'Chưa xác định nguyên nhân đơn lẻ; liên quan chặt chẽ đến yếu tố di truyền, rối loạn hàng rào bảo vệ da, đáp ứng miễn dịch và tác nhân môi trường.',
            N'Dưỡng ẩm da thường xuyên; tránh xà phòng mạnh, hóa chất gây kích ứng, căng thẳng và các dị nguyên đã biết (phấn hoa, lông thú, thực phẩm).',
            N'Đi khám nếu vùng da sưng nóng, chảy mủ, đóng vảy vàng (nghi bội nhiễm vi khuẩn) hoặc ngứa kéo dài ảnh hưởng giấc ngủ.',
            N'Rất thường gặp',
            N'https://medlineplus.gov/eczema.html'
        ),
        (
            N'Bệnh vảy nến',
            'L40',
            N'Bệnh lý tự miễn mạn tính làm chu kỳ tăng sinh tế bào da diễn ra quá nhanh, tạo nên các mảng da dày, đỏ, phủ vảy trắng bạc ở da đầu, khuỷu tay, đầu gối hoặc lưng dưới.',
            N'Rối loạn hệ miễn dịch kết hợp yếu tố di truyền; đợt bùng phát thường bị kích hoạt bởi nhiễm trùng, căng thẳng, da khô hoặc một số thuốc.',
            N'Giữ ẩm da, hạn chế stress, tránh cào gãi làm tổn thương da (hiện tượng Koebner) và tuân thủ theo dõi định kỳ.',
            N'Khám chuyên khoa ngay khi có sưng đau khớp (viêm khớp vảy nến), đỏ da toàn thân hoặc xuất hiện mụn mủ lan rộng.',
            N'Thường gặp',
            N'https://medlineplus.gov/psoriasis.html'
        ),
        (
            N'Mụn trứng cá',
            'L70',
            N'Tình trạng viêm đơn vị nang lông tuyến bã phổ biến ở vùng mặt, cổ, lưng, ngực và vai, biểu hiện bằng mụn đầu đen, mụn đầu trắng, sẩn viêm hoặc mụn mủ.',
            N'Nang lông bị bít tắc bởi bã nhờn dư thừa và tế bào chết, liên quan thay đổi nội tiết tố (tuổi dậy thì, thai kỳ) và vi khuẩn trên da.',
            N'Rửa mặt nhẹ nhàng, tránh tự ý nặn mụn gây sẹo, bảo vệ da trước ánh nắng và chọn sản phẩm không gây bít tắc lỗ chân lông.',
            N'Cần khám bác sĩ da liễu nếu xuất hiện mụn bọc, nang sâu đau nhức hoặc có nguy cơ để lại sẹo thâm, sẹo rỗ.',
            N'Rất thường gặp',
            N'https://medlineplus.gov/acne.html'
        ),
        (
            N'Viêm da tiếp xúc',
            'L23-L25',
            N'Phản ứng viêm da xảy ra khi da tiếp xúc trực tiếp với chất gây kích ứng (xà phòng, dung môi, axit/kiềm) hoặc dị nguyên gây dị ứng (niken, mỹ phẩm, nước hoa, cao su).',
            N'Gồm 2 cơ chế chính: viêm da tiếp xúc kích ứng (do ma sát/hóa chất làm tổn thương lớp sừng) và viêm da tiếp xúc dị ứng (quá mẫn miễn dịch muộn).',
            N'Nhận diện và tránh tiếp xúc với hóa chất, kim loại hoặc mỹ phẩm nghi ngờ; mang găng tay bảo hộ khi làm việc với chất tẩy rửa.',
            N'Tìm kiếm chăm sóc y tế khẩn cấp nếu phát ban lan nhanh kèm khó thở, sưng môi/mắt hoặc nổi bọng nước diện rộng.',
            N'Thường gặp',
            N'https://medlineplus.gov/ency/article/000869.htm'
        ),
        (
            N'Mề đay (Mày đay)',
            'L50',
            N'Tình trạng xuất hiện các sẩn phù gồ trên mặt da, màu đỏ hoặc hồng, ngứa dữ dội và thường tự lặn trong vòng 24 giờ ở từng vị trí nhưng có thể tái nổi chỗ khác.',
            N'Giải phóng histamin và chất trung gian hóa học do dị ứng thức ăn, thuốc, côn trùng đốt, nhiễm trùng, yếu tố vật lý hoặc tự phát.',
            N'Tránh tác nhân khởi phát đã xác định, mặc quần áo thoáng mát và tránh gãi mạnh làm trầy xước da.',
            N'Cấp cứu ngay lập tức nếu mề đay đi kèm khò khè, khó thở, khàn tiếng, chóng mặt hoặc phù mặt/thanh quản (dấu hiệu sốc phản vệ).',
            N'Thường gặp',
            N'https://medlineplus.gov/druginfo/meds/a623043.html'
        ),
        (
            N'Bệnh ghẻ',
            'B86',
            N'Bệnh ký sinh trùng ngoài da do cái ghẻ (Sarcoptes scabiei var. hominis) đào hang trong lớp thượng bì, gây ngứa dữ dội (đặc biệt về đêm) và nổi sẩn mụn nước ở kẽ ngón tay, cổ tay, nách.',
            N'Lây truyền trực tiếp qua tiếp xúc da kề da kéo dài hoặc gián tiếp qua chăn màn, quần áo dùng chung với người mắc bệnh.',
            N'Điều trị đồng thời cho người tiếp xúc gần; giặt giũ, phơi nắng hoặc sấy nóng quần áo, ga trải giường để diệt ký sinh trùng.',
            N'Khám y tế nếu xuất hiện vết loét chảy mủ do gãi (nguy cơ nhiễm khuẩn thứ phát như liên cầu, tụ cầu).',
            N'Thường gặp',
            N'https://www.who.int/news-room/fact-sheets/detail/scabies'
        ),
        (
            N'Nấm da (Hắc lào / Nấm thân)',
            'B35',
            N'Nhiễm nấm nông ở lớp sừng của da, tóc hoặc móng do nhóm vi nấm sợi (dermatophytes), thường tạo mảng đỏ hình vòng, bờ có mụn nước nhỏ và rất ngứa.',
            N'Môi trường nóng ẩm, đổ mồ hôi nhiều, vệ sinh kém hoặc tiếp xúc trực tiếp với người, vật nuôi mang bào tử nấm.',
            N'Giữ da khô thoáng, không dùng chung khăn tắm/quần áo và vệ sinh kỹ vùng kẽ da sau khi vận động.',
            N'Không tự ý bôi thuốc chứa corticosteroid đơn thuần vì có thể làm nấm lan rộng và che lấp triệu chứng.',
            N'Thường gặp',
            N'https://medlineplus.gov/skinhairandnails.html'
        ),
        (
            N'Zona thần kinh',
            'B02',
            N'Bệnh nhiễm trùng da và thần kinh cấp tính biểu hiện bằng các chùm mụn nước mọc dọc theo một bên dây thần kinh, kèm đau rát hoặc châm chích.',
            N'Sự tái hoạt động của virus Varicella-Zoster (virus gây thủy đậu) nằm tiềm ẩn trong hạch thần kinh cảm giác khi miễn dịch suy giảm.',
            N'Giữ vùng tổn thương sạch khô, tránh làm vỡ mụn nước; tiêm vắc-xin phòng zona theo khuyến cáo y tế cho nhóm nguy cơ.',
            N'Cần khám sớm (đặc biệt trong 72 giờ đầu) hoặc khám khẩn nếu tổn thương xuất hiện gần mắt, trán, mũi hoặc ở người suy giảm miễn dịch.',
            N'Ít gặp',
            N'https://medlineplus.gov/skinhairandnails.html'
        );

    INSERT INTO dbo.Diseases
        (CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap, IsPublished)
    SELECT
        @CatDaLieuID, d.TenBenh, d.MaICD, d.TongQuan, d.NguyenNhan, d.PhongNgua, d.CanhBao, d.MucDoPhoBien, d.Nguon, @NgayTruyCap, 1
    FROM @DiseasesSeed AS d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Diseases AS t WHERE t.TenBenh = d.TenBenh);

    /* =========================================================================
       4. LIÊN KẾT BỆNH - TRIỆU CHỨNG (dbo.DiseaseSymptoms)
       ========================================================================= */
    DECLARE @LinkSymptom TABLE (
        TenBenh nvarchar(200),
        TenTrieuChung nvarchar(200),
        MucDoLienQuan tinyint,
        MoTa nvarchar(1000),
        Nguon nvarchar(1000)
    );

    INSERT INTO @LinkSymptom VALUES
        (N'Viêm da cơ địa (Chàm thể tạng)', N'Ngứa da', 5, N'Triệu chứng nổi bật, thường tăng vào ban đêm.', N'https://medlineplus.gov/eczema.html'),
        (N'Viêm da cơ địa (Chàm thể tạng)', N'Da khô bong vảy', 4, N'Da khô ráp, dễ nứt nẻ và dày sừng khi mạn tính.', N'https://medlineplus.gov/eczema.html'),
        (N'Viêm da cơ địa (Chàm thể tạng)', N'Ban đỏ sưng nề', 4, N'Thường gặp ở nếp gấp khuỷu tay, khoeo chân hoặc má trẻ nhỏ.', N'https://medlineplus.gov/eczema.html'),
        (N'Bệnh vảy nến', N'Da khô bong vảy', 5, N'Mảng đỏ giới hạn rõ phủ vảy trắng bạc dễ bong.', N'https://medlineplus.gov/psoriasis.html'),
        (N'Bệnh vảy nến', N'Ngứa da', 3, N'Có thể kèm cảm giác ngứa hoặc đau rát nhẹ tại mảng tổn thương.', N'https://medlineplus.gov/psoriasis.html'),
        (N'Mụn trứng cá', N'Mụn đầu đen, mụn mủ', 5, N'Tổn thương đặc trưng ở mặt, ngực và lưng.', N'https://medlineplus.gov/acne.html'),
        (N'Viêm da tiếp xúc', N'Ban đỏ sưng nề', 5, N'Xuất hiện tại vùng da tiếp xúc trực tiếp với dị nguyên hoặc hóa chất.', N'https://medlineplus.gov/ency/article/000869.htm'),
        (N'Viêm da tiếp xúc', N'Ngứa da', 4, N'Ngứa hoặc nóng rát ngay vùng tiếp xúc.', N'https://medlineplus.gov/ency/article/000869.htm'),
        (N'Mề đay (Mày đay)', N'Sẩn phù mề đay', 5, N'Sẩn phù gồ trên da, thay đổi vị trí nhanh.', N'https://medlineplus.gov/druginfo/meds/a623043.html'),
        (N'Mề đay (Mày đay)', N'Ngứa da', 5, N'Ngứa dữ dội đi kèm sẩn phù.', N'https://medlineplus.gov/druginfo/meds/a623043.html'),
        (N'Bệnh ghẻ', N'Ngứa da', 5, N'Ngứa nhiều về đêm, hay gặp ở kẽ ngón tay, cổ tay, nếp lằn.', N'https://www.who.int/news-room/fact-sheets/detail/scabies'),
        (N'Bệnh ghẻ', N'Mụn nước hoặc bọng nước', 4, N'Mụn nước nhỏ kèm đường hầm cái ghẻ.', N'https://www.who.int/news-room/fact-sheets/detail/scabies'),
        (N'Nấm da (Hắc lào / Nấm thân)', N'Tổn thương hình vòng ranh giới rõ', 5, N'Bờ mảng nấm nổi gờ, có thể có mụn nước nhỏ xung quanh.', N'https://medlineplus.gov/skinhairandnails.html'),
        (N'Nấm da (Hắc lào / Nấm thân)', N'Ngứa da', 4, N'Ngứa tăng khi ra mồ hôi hoặc trời nóng ẩm.', N'https://medlineplus.gov/skinhairandnails.html'),
        (N'Zona thần kinh', N'Đau rát theo dải dây thần kinh', 5, N'Thường khởi phát trước hoặc cùng lúc nổi mụn nước một bên cơ thể.', N'https://medlineplus.gov/skinhairandnails.html'),
        (N'Zona thần kinh', N'Mụn nước hoặc bọng nước', 5, N'Mụn nước mọc thành chùm trên nền da đỏ.', N'https://medlineplus.gov/skinhairandnails.html');

    INSERT INTO dbo.DiseaseSymptoms (DiseaseID, SymptomID, MoTa, MucDoLienQuan, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, s.SymptomID, ls.MoTa, ls.MucDoLienQuan, ls.Nguon, @NgayTruyCap
    FROM @LinkSymptom AS ls
    JOIN dbo.Diseases AS d ON d.TenBenh = ls.TenBenh
    JOIN dbo.Symptoms AS s ON s.TenTrieuChung = ls.TenTrieuChung
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseSymptoms AS ds
        WHERE ds.DiseaseID = d.DiseaseID AND ds.SymptomID = s.SymptomID
    );

    /* =========================================================================
       5. DANH MỤC THUỐC THAM KHẢO DA LIỄU (dbo.Medicines)
          - Đầy đủ Hoạt chất, Công dụng (ChiDinh), Chống chỉ định, Cảnh báo, URL
          - TUYỆT ĐỐI KHÔNG GHI LIỀU DÙNG
       ========================================================================= */
    DECLARE @MedicinesSeed TABLE (
        TenThuoc nvarchar(200) NOT NULL,
        HoatChat nvarchar(500) NULL,
        DangBaoChe nvarchar(200) NULL,
        ChiDinh nvarchar(max) NULL,
        ChongChiDinh nvarchar(max) NULL,
        TacDungPhu nvarchar(max) NULL,
        CanhBao nvarchar(max) NULL,
        CanKeDon bit NOT NULL,
        Nguon nvarchar(1000) NULL
    );

    INSERT INTO @MedicinesSeed (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon)
    VALUES
        (
            N'Hydrocortisone (bôi ngoài da)',
            N'Hydrocortisone',
            N'Kem bôi da / Thuốc mỡ / Dung dịch dùng ngoài',
            N'Giảm đỏ, sưng, ngứa và khó chịu trong các tình trạng viêm da không nhiễm trùng như chàm, viêm da cơ địa, viêm da tiếp xúc.',
            N'Không dùng khi mẫn cảm với thành phần thuốc; không bôi lên mắt, miệng hoặc vùng da nhiễm nấm, virus, vi khuẩn chưa được điều trị đặc hiệu; không băng kín vùng bôi trừ khi có chỉ định bác sĩ.',
            N'Bỏng rát, ngứa, khô da tại chỗ, nổi mụn trứng cá, rậm lông khu trú, thay đổi sắc tố da hoặc phát ban quanh miệng.',
            N'Chỉ dùng ngoài da; thận trọng ở trẻ nhỏ (không quấn tã chật lên vùng bôi), người đái tháo đường, hội chứng Cushing, phụ nữ mang thai hoặc cho con bú.',
            0,
            N'https://medlineplus.gov/druginfo/meds/a682793.html'
        ),
        (
            N'Betamethasone valerate (kem bôi da)',
            N'Betamethasone valerate',
            N'Kem bôi ngoài da',
            N'Điều trị đáp ứng nhanh các dạng chàm, viêm da cơ địa, viêm da tiếp xúc, lichen phẳng và vảy nến khu trú mức độ vừa đến nặng.',
            N'Quá mẫn với thành phần thuốc; bệnh trứng cá đỏ (rosacea), mụn trứng cá, viêm da quanh miệng, ngứa hậu môn/sinh dục; tổn thương da do lao, virus (herpes simplex, thủy đậu) hoặc nhiễm nấm/vi khuẩn đơn thuần; trẻ em dưới 1 tuổi.',
            N'Teo da, rạn da, giãn mạch tại chỗ hoặc ức chế trục dưới đồi - tuyến yên - tuyến thượng thận (HPA) nếu dùng diện rộng kéo dài.',
            N'Tránh dùng liên tục dài ngày hoặc trên da mặt/trẻ em quá giới hạn an toàn; dùng trên bệnh nhân vảy nến cần theo dõi chặt do nguy cơ tái phát dội ngược hoặc vảy nến mụn mủ.',
            1,
            N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cben-tre%5C1300337479%5CHOSO_20200113_150213%5Ctepdinhkem%5CToa-BETAPROSONE-CREAM-0%252c05%2525_30242_20200114_084730.pdf'
        ),
        (
            N'Clotrimazole (bôi ngoài da)',
            N'Clotrimazole',
            N'Kem bôi da / Dung dịch dùng ngoài',
            N'Điều trị các bệnh nhiễm nấm da nông như nấm thân (hắc lào), nấm bẹn, nấm kẽ chân (nước ăn chân) do vi nấm nhạy cảm.',
            N'Mẫn cảm với clotrimazole hoặc bất kỳ tá dược nào của thuốc; không dùng cho mắt hoặc đường uống.',
            N'Kích ứng da nhẹ, ban đỏ, cảm giác châm chích, nóng rát hoặc bong da tại vị trí bôi.',
            N'Chỉ sử dụng ngoài da; ngừng thuốc và báo bác sĩ nếu xuất hiện sưng đỏ, phồng rộp hoặc kích ứng tăng lên.',
            0,
            N'https://medlineplus.gov/druginfo/meds/a618059.html'
        ),
        (
            N'Benzoyl Peroxide (bôi ngoài da)',
            N'Benzoyl peroxide',
            N'Gel bôi da / Kem / Sữa rửa mặt dùng ngoài',
            N'Hỗ trợ điều trị mụn trứng cá mức độ nhẹ đến trung bình nhờ tác dụng tiêu sừng nhẹ và giảm vi khuẩn gây mụn trên da.',
            N'Mẫn cảm với benzoyl peroxide hoặc tá dược; tránh tiếp xúc với mắt, mũi, miệng và vùng da trầy xước; thận trọng không tự ý dùng cho trẻ dưới 12 tuổi khi chưa có tư vấn bác sĩ.',
            N'Khô da, bong tróc, cảm giác ấm, châm chích nhẹ; hiếm gặp phản ứng quá mẫn nặng (sưng mặt, khó thở, phồng rộp).',
            N'Chỉ dùng ngoài da; tránh để thuốc dính vào tóc hoặc vải màu vì có thể gây tẩy bạc màu; hạn chế dùng đồng thời các sản phẩm bôi gây kích ứng khác nếu không có chỉ định.',
            0,
            N'https://medlineplus.gov/druginfo/meds/a601026.html'
        ),
        (
            N'Cetirizine (đường uống)',
            N'Cetirizine hydrochloride',
            N'Viên nén / Viên nang / Siro uống',
            N'Kháng histamin H1 giúp giảm triệu chứng dị ứng và mày đay (mề đay): ngứa da, sẩn phù, hắt hơi, chảy mũi.',
            N'Mẫn cảm với cetirizine hoặc hydroxyzine; không dùng thay thế thuốc cấp cứu (epinephrine) trong phản vệ hoặc dùng tự ý cho mề đay có bọng nước, bầm tím, không ngứa.',
            N'Buồn ngủ, mệt mỏi, khô miệng; hiếm gặp ngứa dữ dội sau khi ngừng thuốc đột ngột nếu đã dùng kéo dài nhiều tháng/năm.',
            N'Thận trọng ở người suy gan, suy thận, phụ nữ mang thai/cho con bú; tránh uống rượu và thận trọng khi lái xe hoặc vận hành máy móc.',
            0,
            N'https://medlineplus.gov/druginfo/meds/a623043.html'
        ),
        (
            N'Acyclovir (bôi ngoài da)',
            N'Acyclovir',
            N'Kem bôi da / Thuốc mỡ dùng ngoài',
            N'Kháng virus tại chỗ giúp hỗ trợ giảm triệu chứng và rút ngắn thời gian lành tổn thương do virus Herpes simplex trên da/môi.',
            N'Mẫn cảm với acyclovir, valacyclovir hoặc tá dược; không bôi lên mắt, bên trong miệng, mũi hoặc vùng da lành xung quanh.',
            N'Khô môi/da, bong vảy, châm chích, nóng rát hoặc đỏ nhẹ tại chỗ bôi.',
            N'Thuốc không chữa khỏi hoàn toàn virus tiềm ẩn và không ngăn lây truyền; rửa sạch tay trước và sau khi bôi, không băng kín nếu không có chỉ định.',
            1,
            N'https://medlineplus.gov/druginfo/meds/a606001.html'
        ),
        (
            N'Mupirocin (thuốc mỡ bôi da)',
            N'Mupirocin',
            N'Thuốc mỡ bôi ngoài da',
            N'Kháng sinh tại chỗ điều trị chốc lở và các nhiễm khuẩn da nông do vi khuẩn nhạy cảm (không có tác dụng với nấm hoặc virus).',
            N'Quá mẫn với mupirocin hoặc tá dược; không bôi vào mắt, mũi (trừ dạng dùng riêng cho mũi), miệng hoặc lên vết bỏng diện rộng khi chưa có chỉ định.',
            N'Nóng rát, châm chích, đau, ngứa hoặc phát ban tại vùng bôi.',
            N'Chỉ dùng ngoài da; thận trọng khi mang thai hoặc cho con bú; nếu triệu chứng nhiễm khuẩn không cải thiện sau đợt điều trị cần đi khám lại.',
            1,
            N'https://medlineplus.gov/druginfo/meds/a688004.html'
        ),
        (
            N'Crotamiton (kem bôi da)',
            N'Crotamiton',
            N'Kem bôi ngoài da',
            N'Giảm ngứa, kích ứng da trong dị ứng mề đay, viêm da, chàm khô, vết côn trùng cắn và hỗ trợ điều trị bệnh ghẻ.',
            N'Mẫn cảm với crotamiton hoặc bất kỳ thành phần nào của thuốc; không bôi lên mắt, niêm mạc hoặc vùng da đang chảy dịch cấp tính.',
            N'Có thể gây kích ứng da hoặc phản ứng dị ứng tiếp xúc nhẹ tại vùng bôi.',
            N'Thuốc dùng ngoài da; để xa tầm tay trẻ em; trong điều trị ghẻ cần vệ sinh đồng bộ chăn màn, quần áo theo hướng dẫn chuyên môn.',
            1,
            N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cha-noi%5C0500391400%5CHOSO_20200725_212558%5Ctepdinhkem%5CHDSD_32_20200725_212308.pdf'
        );

    INSERT INTO @MedicinesSeed (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon)
    SELECT TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon
    FROM @MedicinesSeed WHERE 1 = 0; -- no-op guard

    INSERT INTO dbo.Medicines
        (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon, NgayTruyCap, IsActive)
    SELECT
        m.TenThuoc, m.HoatChat, m.DangBaoChe, m.ChiDinh, m.ChongChiDinh, m.TacDungPhu, m.CanhBao, m.CanKeDon, m.Nguon, @NgayTruyCap, 1
    FROM @MedicinesSeed AS m
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Medicines AS t WHERE t.TenThuoc = m.TenThuoc);

    /* =========================================================================
       6. LIÊN KẾT BỆNH DA LIỄU - THUỐC THAM KHẢO (dbo.DiseaseMedicines)
          - Chỉ ghi vai trò tham khảo, KHÔNG ghi liều dùng
       ========================================================================= */
    DECLARE @LinkMedicine TABLE (
        TenBenh nvarchar(200),
        TenThuoc nvarchar(200),
        GhiChu nvarchar(2000),
        Nguon nvarchar(1000)
    );

    INSERT INTO @LinkMedicine VALUES
        (N'Viêm da cơ địa (Chàm thể tạng)', N'Hydrocortisone (bôi ngoài da)', N'Tham khảo giảm viêm, ngứa tại chỗ trong đợt bùng phát nhẹ.', N'https://medlineplus.gov/druginfo/meds/a682793.html'),
        (N'Viêm da cơ địa (Chàm thể tạng)', N'Betamethasone valerate (kem bôi da)', N'Tham khảo kiểm soát viêm da mức độ vừa-nặng theo chỉ định bác sĩ.', N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cben-tre%5C1300337479%5CHOSO_20200113_150213%5Ctepdinhkem%5CToa-BETAPROSONE-CREAM-0%252c05%2525_30242_20200114_084730.pdf'),
        (N'Bệnh vảy nến', N'Betamethasone valerate (kem bôi da)', N'Tham khảo bôi khu trú theo theo dõi chặt chẽ của bác sĩ da liễu.', N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cben-tre%5C1300337479%5CHOSO_20200113_150213%5Ctepdinhkem%5CToa-BETAPROSONE-CREAM-0%252c05%2525_30242_20200114_084730.pdf'),
        (N'Mụn trứng cá', N'Benzoyl Peroxide (bôi ngoài da)', N'Tham khảo hỗ trợ giảm mụn trứng cá nhẹ đến trung bình.', N'https://medlineplus.gov/druginfo/meds/a601026.html'),
        (N'Viêm da tiếp xúc', N'Hydrocortisone (bôi ngoài da)', N'Tham khảo làm dịu ban đỏ, ngứa do tiếp xúc kích ứng/dị ứng.', N'https://medlineplus.gov/druginfo/meds/a682793.html'),
        (N'Mề đay (Mày đay)', N'Cetirizine (đường uống)', N'Tham khảo kháng histamin giảm ngứa và sẩn phù mề đay.', N'https://medlineplus.gov/druginfo/meds/a623043.html'),
        (N'Mề đay (Mày đay)', N'Crotamiton (kem bôi da)', N'Tham khảo hỗ trợ giảm ngứa ngoài da.', N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cha-noi%5C0500391400%5CHOSO_20200725_212558%5Ctepdinhkem%5CHDSD_32_20200725_212308.pdf'),
        (N'Bệnh ghẻ', N'Crotamiton (kem bôi da)', N'Tham khảo điều trị bệnh ghẻ và giảm ngứa theo chỉ định.', N'https://dichvucong.dav.gov.vn/File/GoToViewTaiLieu?url=TT89%5Cha-noi%5C0500391400%5CHOSO_20200725_212558%5Ctepdinhkem%5CHDSD_32_20200725_212308.pdf'),
        (N'Nấm da (Hắc lào / Nấm thân)', N'Clotrimazole (bôi ngoài da)', N'Tham khảo kháng nấm tại chỗ cho nhiễm nấm da nông.', N'https://medlineplus.gov/druginfo/meds/a618059.html');

    INSERT INTO dbo.DiseaseMedicines (DiseaseID, MedicineID, GhiChu, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, m.MedicineID, lm.GhiChu, lm.Nguon, @NgayTruyCap
    FROM @LinkMedicine AS lm
    JOIN dbo.Diseases AS d ON d.TenBenh = lm.TenBenh
    JOIN dbo.Medicines AS m ON m.TenThuoc = lm.TenThuoc
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseMedicines AS dm
        WHERE dm.DiseaseID = d.DiseaseID AND dm.MedicineID = m.MedicineID
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO