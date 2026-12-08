USE HealthInfoDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Sai CSDL. Chỉ chạy trên HealthInfoDB.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- =========================================================================
    -- 1. DANH MỤC CHUYÊN KHOA (Categories) - Khớp tên danh mục chuẩn của UI
    -- =========================================================================
    IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE TenDanhMuc = N'Toàn thân')
    BEGIN
        INSERT INTO dbo.Categories (TenDanhMuc, MoTa, IsActive)
        VALUES (N'Toàn thân', N'Các bệnh lý toàn thân, nội tiết, chuyển hóa và truyền nhiễm thường gặp.', 1);
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE TenDanhMuc = N'Tim mạch')
    BEGIN
        INSERT INTO dbo.Categories (TenDanhMuc, MoTa, IsActive)
        VALUES (N'Tim mạch', N'Các bệnh lý liên quan đến tim, huyết áp và hệ thống mạch máu.', 1);
    END;

    DECLARE @CatToanThanID INT = (SELECT TOP 1 CategoryID FROM dbo.Categories WHERE TenDanhMuc = N'Toàn thân');
    DECLARE @CatTimMachID  INT = (SELECT TOP 1 CategoryID FROM dbo.Categories WHERE TenDanhMuc = N'Tim mạch');

    -- =========================================================================
    -- 2. TRIỆU CHỨNG ĐẶC TRƯNG (Symptoms) - Dùng IF NOT EXISTS chống trùng lặp
    -- =========================================================================
    DECLARE @SymptomsData TABLE (
        TenTrieuChung NVARCHAR(200),
        MoTa          NVARCHAR(MAX),
        Nguon         NVARCHAR(1000)
    );

    INSERT INTO @SymptomsData (TenTrieuChung, MoTa, Nguon) VALUES
    (N'Đau thắt ngực dữ dội sau xương ức', N'Cảm giác bóp nghẹt, đè nặng vùng ngực trái hoặc sau xương ức, có thể lan lên vai trái và cánh tay.', N'WHO / Bệnh viện Tim Tâm Đức'),
    (N'Khó thở khi nằm đầu thấp', N'Cảm giác hụt hơi tăng lên khi nằm thẳng, người bệnh phải kê cao gối mới dễ thở.', N'Bộ Y tế / MSD Manual'),
    (N'Phù hai chi dưới', N'Sưng nề vùng mắt cá chân và mu bàn chân, ấn lõm, thường rõ hơn vào cuối ngày.', N'Bệnh viện Chợ Rẫy / MSD Manual'),
    (N'Hồi hộp, đánh trống ngực', N'Cảm giác tim đập nhanh, mạnh hoặc bỏ nhịp bất thường trong lồng ngực.', N'WHO / Bệnh viện Tâm Anh'),
    (N'Chóng mặt, choáng váng khi đứng dậy', N'Hoa mắt, xây xẩm mặt mày thoáng qua khi thay đổi tư thế đột ngột từ nằm hoặc ngồi sang đứng.', N'MSD Manual / Cleveland Clinic'),
    (N'Vã mồ hôi lạnh kèm buồn nôn', N'Đổ mồ hôi lạnh đột ngột trên da kèm cảm giác buồn nôn, mệt lả người.', N'WHO / Bệnh viện Nhân dân 115'),
    (N'Sốt rét run thành cơn theo chu kỳ', N'Cơn sốt diễn tiến qua 3 giai đoạn: rét run toàn thân, sốt cao nóng bừng và vã mồ hôi hạ nhiệt.', N'Bộ Y tế / WHO'),
    (N'Sốt cao kéo dài liên tục', N'Nhiệt độ cơ thể tăng cao liên tục nhiều ngày, đáp ứng kém với thuốc hạ sốt thông thường.', N'Bộ Y tế / CDC'),
    (N'Vàng da, vàng củng mạc mắt', N'Da và lòng trắng mắt chuyển sang màu vàng do tăng bilirubin trong máu.', N'Bộ Y tế / MSD Manual'),
    (N'Nước tiểu sẫm màu như nước trà đặc', N'Nước tiểu chuyển màu vàng sậm hoặc nâu đỏ dù đã uống đủ nước.', N'Bệnh viện Bệnh Nhiệt đới / WHO'),
    (N'Phát ban mụn nước ngứa toàn thân', N'Nổi các nốt sẩn đỏ nhanh chóng tiến triển thành mụn nước trong, gây ngứa rát rải rác khắp cơ thể.', N'Bộ Y tế / CDC'),
    (N'Đau nhức cơ khớp toàn thân', N'Cảm giác đau mỏi sâu trong bắp cơ và các khớp lớn kèm uể oải toàn thân.', N'WHO / Bộ Y tế'),
    (N'Mệt mỏi kéo dài, uể oải', N'Thiếu năng lượng, giảm khả năng tập trung và dễ kiệt sức ngay cả khi làm việc nhẹ.', N'MSD Manual / Cleveland Clinic'),
    (N'Sợ lạnh, da khô, tăng cân bất thường', N'Cơ thể dễ cảm thấy lạnh, da khô ráp, tóc rụng và tăng cân dù chế độ ăn không đổi.', N'MSD Manual / Bệnh viện Nội tiết TW'),
    (N'Sụt cân nhanh dù ăn nhiều, sợ nóng', N'Giảm cân rõ rệt trong thời gian ngắn kèm cảm giác nóng bức, đổ mồ hôi nhiều.', N'WHO / Bệnh viện Nội tiết TW'),
    (N'Run tay nhẹ, dễ cáu gắt', N'Run biên độ nhỏ ở đầu ngón tay khi duỗi thẳng, kèm lo âu, bồn chồn và khó ngủ.', N'MSD Manual / Cleveland Clinic'),
    (N'Đau bụng âm ỉ vùng hạ sườn phải', N'Cảm giác tức nặng hoặc đau âm ỉ vùng dưới bờ sườn bên phải tương ứng vị trí gan.', N'Bệnh viện Bệnh Nhiệt đới / MSD Manual'),
    (N'Chán ăn, buồn nôn, rối loạn tiêu hóa', N'Ăn uống không ngon miệng, đầy bụng, buồn nôn kèm táo bón hoặc tiêu chảy.', N'Bộ Y tế / WHO');

    INSERT INTO dbo.Symptoms (TenTrieuChung, MoTa, Nguon, NgayTruyCap, IsActive)
    SELECT s.TenTrieuChung, s.MoTa, s.Nguon, '2026-12-08', 1
    FROM @SymptomsData s
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Symptoms existing WHERE existing.TenTrieuChung = s.TenTrieuChung
    );

    -- =========================================================================
    -- 3. BỆNH LÝ (Diseases) - 10 bệnh thuộc Tim mạch, Truyền nhiễm & Toàn thân
    -- =========================================================================
    DECLARE @DiseasesData TABLE (
        CategoryID   INT,
        TenBenh      NVARCHAR(200),
        MaICD        VARCHAR(20),
        TongQuan     NVARCHAR(MAX),
        NguyenNhan   NVARCHAR(MAX),
        PhongNgua    NVARCHAR(MAX),
        CanhBao      NVARCHAR(MAX),
        MucDoPhoBien NVARCHAR(30),
        Nguon        NVARCHAR(1000)
    );

    INSERT INTO @DiseasesData (CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon) VALUES
    -- Nhóm Tim mạch (4 bệnh)
    (@CatTimMachID, N'Suy tim mạn tính', 'I50',
     N'Suy tim mạn tính là tình trạng cơ tim suy yếu hoặc xơ cứng dần, không còn khả năng bơm đủ máu giàu oxy đáp ứng nhu cầu chuyển hóa của cơ thể.',
     N'Hậu quả lâu dài của bệnh mạch vành, tăng huyết áp không kiểm soát, bệnh van tim hoặc viêm cơ tim.',
     N'Kiểm soát tốt huyết áp và đường huyết, ăn nhạt giảm muối, vận động phù hợp và tuân thủ điều trị tim mạch.',
     N'Khó thở tăng nhanh khi nghỉ ngơi, phù chân lan rộng, tăng cân nhanh bất thường trong vài ngày — cần đi khám ngay.',
     N'Thường gặp', N'WHO / Bộ Y tế / Bệnh viện Chợ Rẫy'),

    (@CatTimMachID, N'Nhồi máu cơ tim cấp', 'I21',
     N'Nhồi máu cơ tim cấp là tình trạng tắc nghẽn đột ngột một hoặc nhiều nhánh động mạch vành nuôi tim, gây hoại tử vùng cơ tim thiếu máu.',
     N'Vỡ mảng xơ vữa động mạch vành hình thành cục máu đông bít tắc lòng mạch; yếu tố nguy cơ gồm hút thuốc lá, tăng huyết áp, rối loạn mỡ máu.',
     N'Bỏ thuốc lá, kiểm soát mỡ máu và huyết áp, duy trì chế độ ăn lành mạnh cho tim mạch và tập thể dục đều đặn.',
     N'CẤP CỨU Y TẾ: Đau thắt ngực dữ dội trên 15 phút, vã mồ hôi lạnh, khó thở, buồn nôn — gọi 115 ngay lập tức.',
     N'Thường gặp', N'WHO / CDC / Bệnh viện Nhân dân 115'),

    (@CatTimMachID, N'Hạ huyết áp tư thế', 'I95',
     N'Hạ huyết áp tư thế là hiện tượng huyết áp tụt giảm đột ngột khi người bệnh chuyển từ tư thế nằm hoặc ngồi sang đứng thẳng, gây giảm tưới máu não tạm thời.',
     N'Mất nước, đứng dậy quá nhanh, tác dụng phụ của thuốc hạ áp hoặc rối loạn điều hòa thần kinh tự chủ.',
     N'Uống đủ nước mỗi ngày, ngồi nghỉ vài chục giây trước khi đứng dậy hẳn, tránh đứng lâu một chỗ.',
     N'Nếu kèm ngất xỉu, đau ngực hoặc đi ngoài phân đen cần đến cơ sở y tế để loại trừ xuất huyết hoặc bệnh tim.',
     N'Thường gặp', N'MSD Manual / Cleveland Clinic'),

    (@CatTimMachID, N'Viêm cơ tim cấp', 'I40',
     N'Viêm cơ tim cấp là tình trạng tổn thương viêm các tế bào cơ tim làm suy giảm khả năng co bóp và gây rối loạn dẫn truyền điện học của tim.',
     N'Thường khởi phát sau nhiễm virus (Coxsackie, cúm, SARS-CoV-2), vi khuẩn hoặc phản ứng quá mẫn với thuốc.',
     N'Tiêm vaccine phòng cúm đầy đủ, nghỉ ngơi tuyệt đối khi đang nhiễm virus cấp và tránh gắng sức nặng khi đang sốt.',
     N'Đau ngực kèm hồi hộp trống ngực, khó thở nhanh hoặc ngất sau đợt nhiễm siêu vi — cần cấp cứu tim mạch ngay.',
     N'Ít gặp', N'WHO / MSD Manual / Bệnh viện Tâm Anh'),

    -- Nhóm Truyền nhiễm (4 bệnh - thuộc danh mục Toàn thân trên UI)
    (@CatToanThanID, N'Sốt rét', 'B54',
     N'Sốt rét là bệnh truyền nhiễm cấp tính do ký sinh trùng Plasmodium gây ra, lây truyền từ người bệnh sang người lành qua vết đốt của muỗi Anopheles.',
     N'Ký sinh trùng sốt rét (P. falciparum, P. vivax) xâm nhập máu qua muỗi Anopheles cái mang mầm bệnh.',
     N'Ngủ màn có tẩm hóa chất diệt muỗi, mặc quần áo dài tay khi đi rừng hoặc vùng lưu hành dịch, diệt loăng quăng.',
     N'Sốt cao liên tục kèm lơ mơ, co giật, vàng da hoặc tiểu ít là dấu hiệu sốt rét ác tính đe dọa tính mạng.',
     N'Ít gặp', N'WHO / Bộ Y tế / Viện Sốt rét - KST - CT'),

    (@CatToanThanID, N'Bệnh thương hàn', 'A01.0',
     N'Bệnh thương hàn là bệnh nhiễm khuẩn toàn thân cấp tính lây qua đường tiêu hóa, đặc trưng bởi sốt cao kéo dài, mệt mỏi và rối loạn tiêu hóa.',
     N'Trực khuẩn Salmonella enterica serovar Typhi xâm nhập qua thức ăn hoặc nguồn nước nhiễm bẩn.',
     N'Thực hiện ăn chín uống sôi, rửa tay bằng xà phòng trước khi ăn và sau khi đi vệ sinh, tiêm vaccine thương hàn khi cần.',
     N'Đau bụng dữ dội đột ngột hoặc đi ngoài ra máu là dấu hiệu biến chứng thủng ruột, xuất huyết tiêu hóa cần mổ cấp cứu.',
     N'Ít gặp', N'WHO / CDC / Bộ Y tế'),

    (@CatToanThanID, N'Viêm gan virus B cấp tính', 'B16',
     N'Viêm gan virus B cấp tính là tình trạng tế bào gan bị tổn thương viêm cấp trong vòng 6 tháng đầu sau khi phơi nhiễm với virus viêm gan B (HBV).',
     N'Lây truyền qua đường máu, quan hệ tình dục không an toàn hoặc từ mẹ sang con qua virus HBV.',
     N'Tiêm vaccine viêm gan B đầy đủ 3 mũi, không dùng chung kim tiêm, dao cạo râu hoặc bàn chải đánh răng.',
     N'Vàng da đậm nhanh, buồn nôn không ăn uống được, lơ mơ hoặc chảy máu bất thường cảnh báo suy gan cấp.',
     N'Thường gặp', N'WHO / Bộ Y tế / Bệnh viện Bệnh Nhiệt đới'),

    (@CatToanThanID, N'Bệnh thủy đậu', 'B01',
     N'Bệnh thủy đậu là bệnh truyền nhiễm cấp tính rất dễ lây qua đường hô hấp và tiếp xúc dịch nốt phỏng, biểu hiện bằng sốt và phát ban mụn nước toàn thân.',
     N'Do virus Varicella-Zoster (VZV) lây lan qua giọt bắn hô hấp hoặc tiếp xúc trực tiếp với dịch từ nốt mụn nước.',
     N'Tiêm vaccine phòng thủy đậu chủ động, cách ly người bệnh tại nhà cho đến khi các nốt mụn nước đóng vảy hoàn toàn.',
     N'Mụn nước sưng đỏ chảy mủ, sốt cao trở lại, khó thở hoặc đau đầu dữ dội cảnh báo bội nhiễm da hoặc viêm phổi, viêm não.',
     N'Rất thường gặp', N'CDC / Bộ Y tế / MSD Manual'),

    -- Nhóm Toàn thân / Nội tiết - Chuyển hóa (2 bệnh)
    (@CatToanThanID, N'Suy giáp', 'E03',
     N'Suy giáp là tình trạng tuyến giáp không sản xuất đủ hormone giáp, làm chậm quá trình trao đổi chất của toàn bộ cơ thể.',
     N'Viêm tuyến giáp tự miễn Hashimoto, sau phẫu thuật cắt tuyến giáp, điều trị iod phóng xạ hoặc thiếu hụt iod.',
     N'Sử dụng muối iod hợp lý trong bữa ăn hằng ngày và khám tầm soát chức năng tuyến giáp định kỳ khi có dấu hiệu nghi ngờ.',
     N'Lơ mơ, hạ thân nhiệt, nhịp tim chậm bất thường là dấu hiệu hôn mê phù niêm cần cấp cứu nội tiết ngay.',
     N'Thường gặp', N'MSD Manual / Bệnh viện Nội tiết Trung ương'),

    (@CatToanThanID, N'Cường giáp (Bệnh Basedow)', 'E05',
     N'Cường giáp là hội chứng tuyến giáp hoạt động quá mức, tiết nhiều hormone giáp vào máu khiến nhịp tim nhanh, sụt cân và tăng chuyển hóa.',
     N'Phổ biến nhất là bệnh tự miễn Basedow (Graves), ngoài ra có thể do nhân độc tuyến giáp hoặc viêm tuyến giáp giai đoạn đầu.',
     N'Khám nội tiết định kỳ, tránh tự ý bổ sung quá nhiều iod hoặc thực phẩm chức năng không rõ nguồn gốc.',
     N'Sốt cao đột ngột, tim đập trên 140 lần/phút, vật vã mê sảng cảnh báo cơn bão giáp cực kỳ nguy hiểm.',
     N'Thường gặp', N'WHO / MSD Manual / Bệnh viện Nội tiết Trung ương');

    INSERT INTO dbo.Diseases (CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, Nguon, NgayTruyCap, IsPublished)
    SELECT d.CategoryID, d.TenBenh, d.MaICD, d.TongQuan, d.NguyenNhan, d.PhongNgua, d.CanhBao, d.MucDoPhoBien, d.Nguon, '2026-12-08', 1
    FROM @DiseasesData d
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Diseases existing WHERE existing.TenBenh = d.TenBenh
    );

    -- =========================================================================
    -- 4. LIÊN KẾT BỆNH - TRIỆU CHỨNG (DiseaseSymptoms) - Quan hệ N-N động
    -- =========================================================================
    DECLARE @DiseaseSymptomMap TABLE (
        TenBenh       NVARCHAR(200),
        TenTrieuChung NVARCHAR(200),
        MucDoLienQuan TINYINT,
        MoTa          NVARCHAR(1000)
    );

    INSERT INTO @DiseaseSymptomMap (TenBenh, TenTrieuChung, MucDoLienQuan, MoTa) VALUES
    (N'Suy tim mạn tính', N'Khó thở khi nằm đầu thấp', 5, N'Triệu chứng điển hình của ứ huyết phổi trong suy tim.'),
    (N'Suy tim mạn tính', N'Phù hai chi dưới', 5, N'Ứ dịch ngoại biên gây phù mềm, ấn lõm hai cổ chân.'),
    (N'Suy tim mạn tính', N'Mệt mỏi kéo dài, uể oải', 4, N'Giảm cung lượng tim làm giảm tưới máu cơ bắp.'),

    (N'Nhồi máu cơ tim cấp', N'Đau thắt ngực dữ dội sau xương ức', 5, N'Đau bóp nghẹt kéo dài trên 15 phút, không đỡ khi nghỉ.'),
    (N'Nhồi máu cơ tim cấp', N'Vã mồ hôi lạnh kèm buồn nôn', 5, N'Phản xạ thần kinh thực vật cấp tính kèm thiếu máu cơ tim.'),
    (N'Nhồi máu cơ tim cấp', N'Khó thở khi nằm đầu thấp', 4, N'Khó thở đột ngột kèm cảm giác hụt hơi nặng.'),

    (N'Hạ huyết áp tư thế', N'Chóng mặt, choáng váng khi đứng dậy', 5, N'Xảy ra trong vòng 1-3 phút sau khi đứng dậy.'),
    (N'Hạ huyết áp tư thế', N'Mệt mỏi kéo dài, uể oải', 3, N'Cảm giác yếu sức, hoa mắt khi đứng lâu.'),

    (N'Viêm cơ tim cấp', N'Đau thắt ngực dữ dội sau xương ức', 4, N'Đau tức vùng trước tim sau đợt nhiễm siêu vi.'),
    (N'Viêm cơ tim cấp', N'Hồi hộp, đánh trống ngực', 5, N'Rối loạn nhịp tim do ổ viêm ở cơ tim.'),
    (N'Viêm cơ tim cấp', N'Mệt mỏi kéo dài, uể oải', 4, N'Kiệt sức nhanh bất thường sau nhiễm virus.'),

    (N'Sốt rét', N'Sốt rét run thành cơn theo chu kỳ', 5, N'Cơn sốt rét run đặc trưng lặp lại mỗi 48 hoặc 72 giờ.'),
    (N'Sốt rét', N'Đau nhức cơ khớp toàn thân', 4, N'Đau đầu, nhức mỏi cơ khớp dữ dội trong cơn sốt.'),
    (N'Sốt rét', N'Vã mồ hôi lạnh kèm buồn nôn', 4, N'Vã mồ hôi đầm đìa cuối mỗi cơn sốt.'),

    (N'Bệnh thương hàn', N'Sốt cao kéo dài liên tục', 5, N'Sốt tăng dần theo hình bậc thang và duy trì 39-40 độ C.'),
    (N'Bệnh thương hàn', N'Chán ăn, buồn nôn, rối loạn tiêu hóa', 4, N'Đầy bụng, chán ăn, tiêu chảy hoặc táo bón kèm theo.'),
    (N'Bệnh thương hàn', N'Mệt mỏi kéo dài, uể oải', 4, N'Li bì, mệt mỏi toàn thân rõ rệt.'),

    (N'Viêm gan virus B cấp tính', N'Vàng da, vàng củng mạc mắt', 5, N'Xuất hiện sau giai đoạn tiền triệu vài ngày.'),
    (N'Viêm gan virus B cấp tính', N'Nước tiểu sẫm màu như nước trà đặc', 5, N'Dấu hiệu sớm của tăng bilirubin trực tiếp.'),
    (N'Viêm gan virus B cấp tính', N'Đau bụng âm ỉ vùng hạ sườn phải', 4, N'Gan sưng viêm gây căng tức vùng hạ sườn phải.'),
    (N'Viêm gan virus B cấp tính', N'Chán ăn, buồn nôn, rối loạn tiêu hóa', 4, N'Sợ mỡ, chán ăn, buồn nôn kéo dài.'),

    (N'Bệnh thủy đậu', N'Phát ban mụn nước ngứa toàn thân', 5, N'Mụn nước nhiều lứa tuổi mọc rải rác từ thân mình ra mặt và tay chân.'),
    (N'Bệnh thủy đậu', N'Sốt cao kéo dài liên tục', 3, N'Sốt nhẹ đến sốt cao trong 1-2 ngày đầu phát ban.'),
    (N'Bệnh thủy đậu', N'Đau nhức cơ khớp toàn thân', 3, N'Đau đầu, nhức mỏi người trước khi nổi ban.'),

    (N'Suy giáp', N'Sợ lạnh, da khô, tăng cân bất thường', 5, N'Giảm chuyển hóa cơ bản gây chịu lạnh kém và tăng cân.'),
    (N'Suy giáp', N'Mệt mỏi kéo dài, uể oải', 5, N'Chậm chạp, buồn ngủ, giảm trí nhớ và uể oải.'),

    (N'Cường giáp (Bệnh Basedow)', N'Sụt cân nhanh dù ăn nhiều, sợ nóng', 5, N'Tăng chuyển hóa khiến người bệnh gầy sút nhanh.'),
    (N'Cường giáp (Bệnh Basedow)', N'Hồi hộp, đánh trống ngực', 5, N'Nhịp tim nhanh thường xuyên kể cả lúc nghỉ ngơi.'),
    (N'Cường giáp (Bệnh Basedow)', N'Run tay nhẹ, dễ cáu gắt', 4, N'Run đầu ngón tay kèm lo âu, mất ngủ.');

    INSERT INTO dbo.DiseaseSymptoms (DiseaseID, SymptomID, MoTa, MucDoLienQuan, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, s.SymptomID, m.MoTa, m.MucDoLienQuan, d.Nguon, '2026-12-08'
    FROM @DiseaseSymptomMap m
    INNER JOIN dbo.Diseases d ON d.TenBenh = m.TenBenh
    INNER JOIN dbo.Symptoms s ON s.TenTrieuChung = m.TenTrieuChung
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseSymptoms existing
        WHERE existing.DiseaseID = d.DiseaseID AND existing.SymptomID = s.SymptomID
    );

    -- =========================================================================
    -- 5. THUỐC THAM KHẢO (Medicines) & LIÊN KẾT BỆNH - THUỐC (DiseaseMedicines)
    -- =========================================================================
    DECLARE @MedicinesData TABLE (
        TenThuoc     NVARCHAR(200),
        HoatChat     NVARCHAR(500),
        DangBaoChe   NVARCHAR(200),
        ChiDinh      NVARCHAR(MAX),
        ChongChiDinh NVARCHAR(MAX),
        TacDungPhu   NVARCHAR(MAX),
        CanhBao      NVARCHAR(MAX),
        CanKeDon     BIT,
        Nguon        NVARCHAR(1000)
    );

    INSERT INTO @MedicinesData (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon) VALUES
    (N'Furosemide 40mg', N'Furosemide', N'Viên nén',
     N'Thuốc lợi tiểu quai hỗ trợ giảm ứ dịch, giảm phù chân và khó thở trong suy tim sung huyết.',
     N'Chống chỉ định khi vô niệu, hạ kali máu nặng, hạ natri máu nặng hoặc mất nước nghiêm trọng.',
     N'Rối loạn điện giải (hạ kali, hạ natri), tụt huyết áp tư thế, chóng mặt, tăng axit uric máu.',
     N'Thuốc kê đơn: cần theo dõi điện giải đồ và chức năng thận định kỳ theo chỉ định bác sĩ.',
     1, N'Dược thư Quốc gia Việt Nam / MedlinePlus'),

    (N'Bisoprolol 5mg', N'Bisoprolol fumarate', N'Viên nén bao phim',
     N'Thuốc chẹn beta chọn lọc tim mạch dùng trong điều trị suy tim mạn tính ổn định, tăng huyết áp và bệnh mạch vành.',
     N'Không dùng khi nhịp tim chậm nặng, block nhĩ thất độ II-III, sốc tim hoặc suy tim cấp mất bù.',
     N'Mệt mỏi, chóng mặt, lạnh đầu chi, nhịp tim chậm hoặc hạ huyết áp.',
     N'Tuyệt đối không ngưng thuốc đột ngột vì có thể làm nặng thêm cơn đau thắt ngực hoặc rối loạn nhịp tim.',
     1, N'Dược thư Quốc gia Việt Nam / WHO'),

    (N'Nitroglycerin 0.5mg', N'Nitroglycerin (Glyceryl trinitrate)', N'Viên ngậm dưới lưỡi',
     N'Giãn mạch vành nhanh để cắt cơn đau thắt ngực cấp trong bệnh lý thiếu máu cơ tim.',
     N'Chống chỉ định khi hạ huyết áp nặng, thiếu máu nặng hoặc đang dùng thuốc nhóm ức chế PDE5.',
     N'Đau đầu do giãn mạch, đỏ bừng mặt, chóng mặt, hạ huyết áp tư thế.',
     N'Ngồi hoặc nằm khi ngậm thuốc; nếu sau 3 viên cách nhau mỗi 5 phút vẫn còn đau ngực phải gọi cấp cứu 115 ngay.',
     1, N'Dược thư Quốc gia Việt Nam / Cleveland Clinic'),

    (N'Artemether / Lumefantrine 20mg/120mg', N'Artemether, Lumefantrine', N'Viên nén',
     N'Phác đồ phối hợp điều trị sốt rét cấp tính không biến chứng do Plasmodium falciparum.',
     N'Quá mẫn với thành phần thuốc hoặc người có tiền sử kéo dài khoảng QT trên điện tâm đồ.',
     N'Đau đầu, chóng mặt, chán ăn, buồn nôn, đau cơ khớp nhẹ.',
     N'Thuốc kê đơn chuyên khoa: uống cùng thức ăn hoặc sữa để tăng hấp thu và hoàn thành đủ liệu trình.',
     1, N'WHO / Hướng dẫn điều trị Sốt rét Bộ Y tế'),

    (N'Tenofovir disoproxil fumarate 300mg', N'Tenofovir disoproxil fumarate', N'Viên nén bao phim',
     N'Thuốc kháng virus ức chế sao chép ngược dùng trong điều trị viêm gan virus B theo chỉ định chuyên khoa.',
     N'Quá mẫn với Tenofovir; thận trọng và cần chỉnh liều ở người suy giảm chức năng thận.',
     N'Buồn nôn, đầy bụng, mệt mỏi, giảm mật độ xương hoặc ảnh hưởng chức năng thận khi dùng kéo dài.',
     N'Thuốc kê đơn bắt buộc: không tự ý ngưng thuốc vì có thể gây bùng phát viêm gan cấp nặng.',
     1, N'Bộ Y tế / WHO / Dược thư Quốc gia'),

    (N'Acyclovir 800mg', N'Acyclovir', N'Viên nén',
     N'Thuốc kháng virus hỗ trợ rút ngắn thời gian nổi mụn nước và giảm mức độ nặng của bệnh thủy đậu khi dùng sớm.',
     N'Quá mẫn với Acyclovir hoặc Valacyclovir; thận trọng ở người suy thận.',
     N'Buồn nôn, tiêu chảy, đau đầu, chóng mặt.',
     N'Thuốc kê đơn: cần uống nhiều nước trong suốt quá trình dùng thuốc để bảo vệ chức năng thận.',
     1, N'CDC / Dược thư Quốc gia Việt Nam'),

    (N'Levothyroxine 50mcg', N'Levothyroxine sodium', N'Viên nén',
     N'Bổ sung hormone tuyến giáp tổng hợp cho người bệnh suy giáp nhằm phục hồi chuyển hóa bình thường.',
     N'Cường giáp chưa điều trị, nhồi máu cơ tim cấp hoặc suy thượng thận chưa được kiểm soát.',
     N'Nếu dùng quá liều có thể gây hồi hộp, nhịp tim nhanh, run tay, sụt cân và mất ngủ.',
     N'Uống vào buổi sáng lúc bụng đói, cách bữa ăn sáng và các thuốc chứa sắt/canxi ít nhất 30-60 phút.',
     1, N'MSD Manual / Dược thư Quốc gia Việt Nam'),

    (N'Methimazole 5mg', N'Methimazole (Thiamazole)', N'Viên nén',
     N'Thuốc kháng giáp tổng hợp ức chế sản xuất hormone tuyến giáp trong điều trị cường giáp (Basedow).',
     N'Quá mẫn với Methimazole, tiền sử giảm bạch cầu hạt nặng do thuốc hoặc suy gan nặng.',
     N'Phát ban ngứa, đau khớp, rối loạn tiêu hóa; hiếm gặp giảm bạch cầu hạt hoặc tổn thương gan.',
     N'Nếu xuất hiện sốt cao, đau họng hoặc vàng da khi đang uống thuốc cần ngưng ngay và đi khám xét nghiệm máu.',
     1, N'WHO / Dược thư Quốc gia Việt Nam');

    INSERT INTO dbo.Medicines (TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, TacDungPhu, CanhBao, CanKeDon, Nguon, NgayTruyCap, IsActive)
    SELECT m.TenThuoc, m.HoatChat, m.DangBaoChe, m.ChiDinh, m.ChongChiDinh, m.TacDungPhu, m.CanhBao, m.CanKeDon, m.Nguon, '2026-12-08', 1
    FROM @MedicinesData m
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Medicines existing WHERE existing.TenThuoc = m.TenThuoc
    );

    DECLARE @DiseaseMedicineMap TABLE (
        TenBenh  NVARCHAR(200),
        TenThuoc NVARCHAR(200),
        GhiChu   NVARCHAR(2000)
    );

    INSERT INTO @DiseaseMedicineMap (TenBenh, TenThuoc, GhiChu) VALUES
    (N'Suy tim mạn tính', N'Furosemide 40mg', N'Thuốc lợi tiểu giảm ứ dịch, cần dùng theo đơn và theo dõi điện giải.'),
    (N'Suy tim mạn tính', N'Bisoprolol 5mg', N'Thuốc chẹn beta kiểm soát nhịp tim và cải thiện chức năng tim lâu dài.'),
    (N'Nhồi máu cơ tim cấp', N'Nitroglycerin 0.5mg', N'Hỗ trợ giảm đau thắt ngực tạm thời trong khi chờ cấp cứu y tế.'),
    (N'Sốt rét', N'Artemether / Lumefantrine 20mg/120mg', N'Thuốc điều trị đặc hiệu sốt rét theo phác đồ Bộ Y tế.'),
    (N'Viêm gan virus B cấp tính', N'Tenofovir disoproxil fumarate 300mg', N'Chỉ định bởi bác sĩ chuyên khoa Gan mật / Truyền nhiễm khi cần thiết.'),
    (N'Bệnh thủy đậu', N'Acyclovir 800mg', N'Hiệu quả tốt nhất khi bắt đầu trong vòng 24 giờ đầu kể từ khi nổi phát ban.'),
    (N'Suy giáp', N'Levothyroxine 50mcg', N'Điều trị thay thế hormone tuyến giáp theo liều cá nhân hóa của bác sĩ.'),
    (N'Cường giáp (Bệnh Basedow)', N'Methimazole 5mg', N'Thuốc kháng giáp tổng hợp kiểm soát nồng độ hormone tuyến giáp.');

    INSERT INTO dbo.DiseaseMedicines (DiseaseID, MedicineID, GhiChu, Nguon, NgayTruyCap)
    SELECT d.DiseaseID, med.MedicineID, dm.GhiChu, med.Nguon, '2026-12-08'
    FROM @DiseaseMedicineMap dm
    INNER JOIN dbo.Diseases d ON d.TenBenh = dm.TenBenh
    INNER JOIN dbo.Medicines med ON med.TenThuoc = dm.TenThuoc
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DiseaseMedicines existing
        WHERE existing.DiseaseID = d.DiseaseID AND existing.MedicineID = med.MedicineID
    );

    COMMIT TRANSACTION;
    PRINT N'Nạp dữ liệu mẫu Toàn thân, Tim mạch & Truyền nhiễm thành công!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
