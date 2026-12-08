/*
===============================================================================
DỮ LIỆU DANH MỤC Y KHOA THAM KHẢO PHỤC VỤ GIAO DIỆN (UI REFERENCE SEED)
-------------------------------------------------------------------------------
Mục đích:
  - Cung cấp bộ danh mục tham khảo công khai cho giao diện tra cứu:
    nhóm cơ quan (Categories), triệu chứng (Symptoms), từ đồng nghĩa
    (SymptomSynonyms), thuốc tham khảo (Medicines), bệnh lý (Diseases),
    liên kết bệnh-triệu chứng / bệnh-thuốc, nguồn y khoa (ReferenceLinks)
    và danh sách bác sĩ công khai (Doctors).
  - KHÔNG chứa dữ liệu tài khoản người dùng (Users), mật khẩu, email cá nhân,
    phiên đăng nhập hay lệnh DELETE xóa dữ liệu hiện có.

Lưu ý tích hợp CSDL:
  - Chạy trên CSDL HealthInfoDB sau khi nhóm đã bổ sung các cột/bảng mở rộng
    giai đoạn 2 (MaDanhMuc, CategoryID, MucNguyHiem, HuongDanSoCuu, ChuyenKhoa,
    DiemPhoBien, TuKhoaDiUng, SymptomSynonyms, ReferenceLinks, Doctors).
===============================================================================
*/
USE HealthInfoDB;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'HealthInfoDB'
    THROW 51000, N'Vui lòng chọn đúng CSDL HealthInfoDB trước khi nạp dữ liệu danh mục tham khảo.', 1;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Symptoms', N'U') IS NULL
   OR OBJECT_ID(N'dbo.SymptomSynonyms', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Medicines', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Diseases', N'U') IS NULL
   OR OBJECT_ID(N'dbo.DiseaseSymptoms', N'U') IS NULL
   OR OBJECT_ID(N'dbo.DiseaseMedicines', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ReferenceLinks', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Categories', N'MaDanhMuc') IS NULL
   OR COL_LENGTH(N'dbo.Symptoms', N'CategoryID') IS NULL
   OR COL_LENGTH(N'dbo.Diseases', N'ChuyenKhoa') IS NULL
   OR COL_LENGTH(N'dbo.Medicines', N'TuKhoaDiUng') IS NULL
BEGIN
    THROW 51002, N'CSDL chưa có đầy đủ bảng/cột danh mục giai đoạn 2 (Categories/Symptoms/Diseases/Medicines mở rộng, SymptomSynonyms, ReferenceLinks, Doctors). Hãy chạy script migration schema của nhóm trước khi nạp file tham khảo này.', 1;
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
    BEGIN

        SET IDENTITY_INSERT dbo.Categories ON;
        INSERT INTO dbo.Categories (CategoryID, TenDanhMuc, MaDanhMuc, MoTaNgan, MoTa, ThuTuHienThi, IsActive) VALUES
        (1, N'Hô hấp', 'hohap', N'Ho, sốt, đau họng, khó thở', N'Ho, Sốt cao, Khó thở', 1, 1),
        (2, N'Tiêu hóa', 'tieuhoa', N'Đau bụng, buồn nôn, tiêu chảy', N'Đau bụng, Buồn nôn / Ói, Tiêu chảy', 2, 1),
        (3, N'Da liễu', 'dalieu', N'Phát ban, mề đay, zona, ngứa', N'Phát ban đỏ, Ngứa da, Mề đay', 3, 1),
        (4, N'Toàn thân', 'toanthan', N'Sốt xuất huyết, tiểu đường', N'Mệt mỏi, Sốt cao, Khát nước nhiều', 4, 1),
        (5, N'Tim mạch', 'timmach', N'Huyết áp, đau ngực, nhịp tim', N'Đau thắt ngực, Hồi hộp, Tăng huyết áp', 5, 1),
        (6, N'Thần kinh – Đột quỵ', 'thankinh', N'Đột quỵ, đau nửa đầu, tiền đình', N'Méo miệng, Tê yếu nửa người, Chóng mặt', 6, 1),
        (7, N'Cơ xương khớp', 'coxuongkhop', N'Thoái hóa khớp, gout, đĩa đệm', N'Đau khớp, Sưng ngón chân, Đau thắt lưng', 7, 1);
        SET IDENTITY_INSERT dbo.Categories OFF;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Symptoms)
    BEGIN

        SET IDENTITY_INSERT dbo.Symptoms ON;
        INSERT INTO dbo.Symptoms (SymptomID, TenTrieuChung, MoTa, CategoryID, MucNguyHiem, HuongDanSoCuu, Nguon, IsActive) VALUES
        (1, N'Ho khan, ho có đờm', N'Ho kéo dài kèm đờm trắng hoặc vàng xanh.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (2, N'Sốt cao', N'Nhiệt độ cơ thể trên 38.5°C, có thể kèm ớn lạnh.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (3, N'Đau rát họng', N'Đau rát cổ họng rõ rệt khi nuốt nước bọt hoặc ăn.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (4, N'Sổ mũi, nghẹt mũi', N'Chảy nước mũi trong hoặc đặc, nghẹt mũi.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (5, N'Khó thở, thở khò khè', N'Hụt hơi, thở gấp hoặc phát ra tiếng rít khi thở.', 1, 1, N'1. Ngồi thẳng người hoặc hơi nghiêng ra trước, nới lỏng cổ áo và hít thở chậm đều (tránh nơi khói bụi).
    • Nếu ở một mình: Mở thông thoáng cửa phòng/cửa chính, giữ điện thoại bật sẵn 115 loa ngoài và đến ngay cơ sở y tế (tránh tự lái xe nếu đang chóng mặt).
    • Nếu có người bên cạnh: Nhờ người thân hỗ trợ mở cửa thoáng khí, chuẩn bị sẵn thuốc xịt cắt cơn (nếu có tiền sử hen) và đưa đi cấp cứu / gọi 115 ngay nếu tím tái, khó nói thành câu.', N'Bộ Y tế / MSD Manual', 1),
        (6, N'Đau tức ngực', N'Cảm giác nặng hoặc đau nhói vùng ngực khi hít sâu.', 1, 1, N'1. Ngừng mọi vận động ngay lập tức, ngồi hoặc nằm nửa ngồi nghỉ ngơi yên tĩnh.
    • Nếu ở một mình: Không tự lái xe; mở sẵn chốt cửa chính và gọi ngay 115 / người thân nếu đau tăng dần hoặc lan lên vai, cổ, hàm.
    • Nếu có người bên cạnh: Nhờ người bên cạnh nới lỏng quần áo chật, theo dõi nhịp thở, gọi ngay 115 và xuất trình Thẻ QR y tế khi đội cấp cứu tới.', N'Bộ Y tế / MSD Manual', 1),
        (7, N'Hắt hơi liên tục', N'Cơn hắt hơi đột ngột khi tiếp xúc bụi hoặc phấn hoa.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (8, N'Khàn tiếng, mất tiếng', N'Thay đổi âm sắc giọng hoặc khàn giọng.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (9, N'Khạc đờm vàng xanh', N'Đờm đặc đổi màu do bội nhiễm đường thở.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (10, N'Đau bụng', N'Đau âm ỉ hoặc quặn vùng thượng vị hay quanh rốn.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (11, N'Buồn nôn / Ói', N'Cảm giác nôn nao hoặc nôn ói thức ăn, dịch vị.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (12, N'Tiêu chảy', N'Đi ngoài phân lỏng nhiều lần trong ngày.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (13, N'Ợ chua, nóng rát', N'Cảm giác nóng rát sau xương ức, ợ hơi, ợ chua.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (14, N'Đầy hơi, khó tiêu', N'Căng tức bụng sau ăn, ăn nhanh no.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (15, N'Nôn ra máu', N'Dấu hiệu xuất huyết tiêu hóa trên (màu đỏ tươi hoặc nâu sẫm).', 2, 2, N'1. Tuyệt đối KHÔNG ăn uống thêm bất cứ thứ gì (kể cả nước lọc hay thuốc) và nằm nghỉ yên tĩnh, kê đầu cao nhẹ hoặc nằm nghiêng an toàn.
    • Nếu ở một mình: Bấm gọi ngay 115 bật loa ngoài, cố gắng mở sẵn chốt cửa nhà (nếu còn sức) và nằm nghiêng tránh sặc, mở sẵn Thẻ QR bên dưới.
    • Nếu có người bên cạnh: Nhờ người thân gọi ngay 115, đỡ người bệnh nằm nghiêng đầu sang một bên, giữ ấm cơ thể, giữ lại mẫu chất nôn nếu cần cho bác sĩ và đưa ngay đi cấp cứu.', N'Bộ Y tế / MSD Manual', 1),
        (16, N'Phát ban đỏ', N'Nổi nốt hoặc mảng đỏ lan trên vùng da.', 3, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (17, N'Ngứa da kéo dài', N'Cảm giác ngứa ngáy khó chịu dễ gây trầy xước khi gãi.', 3, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (18, N'Nổi mề đay sần phù', N'Các mảng sẩn gồ trên mặt da thay đổi kích thước nhanh.', 3, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (19, N'Khô tróc vảy da', N'Vùng da khô căng, bong tróc vảy mịn.', 3, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (20, N'Mệt mỏi, uể oải', N'Giảm sức lực, mệt mỏi toàn thân.', 4, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (21, N'Đau đầu, nhức hốc mắt', N'Đau đầu âm ỉ hoặc nhức hai bên hốc mắt, thái dương.', 6, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (22, N'Chóng mặt, quay cuồng', N'Cảm giác mất thăng bằng hoặc đồ vật xoay tròn.', 6, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (23, N'Hồi hộp, tim đập nhanh', N'Cảm nhận tim đập dồn hoặc huyết áp dao động.', 5, 1, N'1. Ngừng hoạt động, ngồi hoặc nằm nghỉ yên tĩnh và hít thở sâu chậm đều.
    • Nếu ở một mình: Uống ngụm nước lọc nhỏ, đo huyết áp (nếu có máy), chuẩn bị sẵn Thẻ QR và gọi ngay 115 nếu kèm chóng mặt muốn ngất hoặc đau ngực.
    • Nếu có người bên cạnh: Nhờ người thân kiểm tra mạch/huyết áp, nới lỏng cổ áo, báo 115 nếu tình trạng không giảm sau 10 phút hoặc có dấu hiệu lơ mơ.', N'Bộ Y tế / MSD Manual', 1),
        (24, N'Đau nhức cơ khớp', N'Đau mỏi các bó cơ, khớp tay chân khi sốt.', 4, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (25, N'Khó thở khi gắng sức', N'Hụt hơi tăng rõ khi đi bộ nhanh, leo cầu thang hoặc lao động nhẹ.', 1, 1, N'1. Ngưng gắng sức ngay, ngồi nghỉ hơi cúi người ra trước đặt tay lên đùi để dễ thở.
    • Nếu ở một mình: Mở cửa thông gió, tuyệt đối không cố leo cầu thang hay tự lái xe; gọi 115 hoặc người thân nếu hụt hơi kéo dài.
    • Nếu có người bên cạnh: Nhờ người thân nới lỏng trang phục chật, hỗ trợ đưa tới cơ sở y tế khám chuyên khoa Hô hấp/Tim mạch sớm.', N'Bộ Y tế / MSD Manual', 1),
        (26, N'Nhức vùng trán, chảy dịch mũi đặc', N'Cảm giác căng tức vùng xoang mặt, gò má kèm dịch mũi đặc.', 1, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (27, N'Táo bón hoặc đi ngoài thất thường', N'Số lần đại tiện thay đổi thất thường, lúc táo bón lúc phân lỏng.', 2, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (28, N'Mụn nước đau rát một bên thân mình', N'Chùm mụn nước mọc dọc dải dây thần kinh một bên da kèm rát bỏng.', 3, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (29, N'Khát nước nhiều, tiểu nhiều bất thường', N'Cảm giác khát liên tục, đi tiểu nhiều lần kể cả ban đêm.', 4, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (30, N'Da xanh xao, hoa mắt khi đứng dậy', N'Niêm mạc nhợt nhạt kèm choáng nhẹ khi thay đổi tư thế.', 4, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (31, N'Đau thắt ngực lan vai trái hoặc hàm', N'Cơn đau bóp nghẹt sau xương ức có xu hướng lan lên vai trái, cánh tay hoặc hàm.', 5, 2, N'1. Ngừng mọi hoạt động ngay, ngồi tựa lưng 45 độ yên tĩnh, nới lỏng cổ áo/thắt lưng.
    • Nếu ở một mình: Gọi ngay 115 bật loa ngoài, mở khóa cửa chính nếu còn sức và TUYỆT ĐỐI không tự lái xe đến bệnh viện.
    • Nếu có người bên cạnh: Nhờ người thân gọi ngay 115 hoặc đưa khẩn cấp tới khoa cấp cứu gần nhất, chuẩn bị sẵn Thẻ QR thông tin thuốc đang dùng.', N'Bộ Y tế / MSD Manual', 1),
        (32, N'Phù nhẹ cổ chân, khó thở khi nằm', N'Phù hai mắt cá chân về chiều hoặc khó thở tăng khi nằm đầu bằng.', 5, 1, N'1. Kê cao đầu bằng 2 gối hoặc ngồi thẳng nghỉ ngơi (tránh nằm đầu thấp).
    • Nếu ở một mình: Chuẩn bị sẵn hồ sơ thuốc đang dùng trên Thẻ QR, hạn chế đi lại và gọi người thân/y tế nếu khó thở tăng đột ngột về đêm.
    • Nếu có người bên cạnh: Nhờ người thân kê cao chân nhẹ, theo dõi nhịp thở và đưa đi khám chuyên khoa Tim mạch sớm tại bệnh viện.', N'Bộ Y tế / MSD Manual', 1),
        (33, N'Huyết áp tăng cao kèm đau đầu vùng chẩm', N'Chỉ số huyết áp tăng vọt kèm nặng gáy hoặc ù tai.', 5, 1, N'1. Ngồi nghỉ yên tĩnh nơi thoáng mát, nhắm mắt thư giãn và không tự ý uống gấp đôi liều thuốc hạ áp.
    • Nếu ở một mình: Đo lại huyết áp sau 5–10 phút; nếu vẫn rất cao hoặc kèm mờ mắt/đau ngực thì gọi ngay 115 và mở sẵn cửa chính.
    • Nếu có người bên cạnh: Nhờ người thân theo dõi huyết áp, giữ không gian yên tĩnh, nới lỏng quần áo và đưa đi khám cấp cứu kịp thời.', N'Bộ Y tế / MSD Manual', 1),
        (34, N'Méo miệng, nói ngọng đột ngột', N'Lệch nhân trung, xệ một bên mặt hoặc nói khó, không rõ chữ đột ngột.', 6, 2, N'1. Ghi nhận chính xác giờ khởi phát; TUYỆT ĐỐI không tự ý cho uống nước, ăn uống hay chích lể đầu ngón tay.
    • Nếu ở một mình: Gọi ngay 115 (dù khó nói vẫn giữ kết nối), mở chốt cửa nếu còn cử động được và nằm nghiêng đầu nâng cao nhẹ 30 độ để tránh sặc.
    • Nếu có người bên cạnh: Gọi ngay 115, đặt người bệnh nằm nghiêng an toàn, nới lỏng cổ áo và chuyển khẩn cấp tới bệnh viện có đơn vị Đột quỵ gần nhất.', N'Bộ Y tế / MSD Manual', 1),
        (35, N'Yếu hoặc tê liệt đột ngột nửa người', N'Mất sức cơ hoặc tê bì đột ngột một bên tay, chân hay nửa mặt.', 6, 2, N'1. Ghi nhớ mốc giờ khởi phát (giờ vàng cấp cứu đột quỵ) và giữ người bệnh nằm yên, không đi lại tránh té ngã.
    • Nếu ở một mình: Dùng tay còn cử động được bấm gọi 115 bật loa ngoài, giữ tư thế nằm nghiêng an toàn tại chỗ, không cố đứng dậy.
    • Nếu có người bên cạnh: Gọi ngay 115, giữ người bệnh nằm nghiêng nâng đầu nhẹ 30 độ, không tự ý cho uống thuốc và chuyển ngay tới bệnh viện gần nhất.', N'Bộ Y tế / MSD Manual', 1),
        (36, N'Đau giật nhói nửa đầu, sợ ánh sáng', N'Cơn đau đầu theo nhịp mạch một bên, nhạy cảm với ánh sáng và tiếng ồn.', 6, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (37, N'Đau cứng khớp buổi sáng, lạo xạo khớp', N'Khớp gối/khớp bàn tay cứng vào sáng sớm và đau tăng khi vận động.', 7, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (38, N'Sưng nóng đỏ đau khớp ngón chân cái', N'Khớp ngón chân cái sưng phồng, nóng đỏ và đau nhức dữ dội về đêm.', 7, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (39, N'Đau thắt lưng lan xuống mông và chân', N'Đau vùng thắt lưng lan theo mặt sau đùi, bắp chân hoặc bàn chân.', 7, 0, N'', N'Bộ Y tế / MSD Manual', 1),
        (40, N'Tê yếu chân kèm đau cột sống', N'Cảm giác tê bì, châm chích hoặc yếu sức hai chân khi đi lại.', 7, 1, N'1. Nằm nghỉ yên trên mặt phẳng vừa phải, không xoay vặn mạnh cột sống hay tự ý đắp/nắn bóp mạnh.
    • Nếu ở một mình: Không cố gắng khuân vác hay đi cầu thang; giữ điện thoại bên cạnh và gọi người thân/115 nếu xuất hiện tê liệt hoặc bí tiểu đột ngột.
    • Nếu có người bên cạnh: Nhờ người thân dìu nằm nghỉ thẳng lưng, hỗ trợ đưa tới bệnh viện khám chuyên khoa Cơ xương khớp / Thần kinh sớm.', N'Bộ Y tế / MSD Manual', 1);
        SET IDENTITY_INSERT dbo.Symptoms OFF;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.SymptomSynonyms)
    BEGIN

        INSERT INTO dbo.SymptomSynonyms (SymptomID, TuDongNghia) VALUES
        (1, N'ho'),
        (1, N'ho khan'),
        (1, N'ho đờm'),
        (1, N'ho co dom'),
        (2, N'sốt'),
        (2, N'sot'),
        (2, N'sốt nhẹ'),
        (2, N'sot cao'),
        (3, N'đau họng'),
        (3, N'dau hong'),
        (3, N'rát họng'),
        (4, N'sổ mũi'),
        (4, N'nghẹt mũi'),
        (4, N'ngạt mũi'),
        (5, N'khó thở'),
        (5, N'thở khò khè'),
        (5, N'hụt hơi'),
        (6, N'đau ngực'),
        (6, N'tức ngực'),
        (7, N'hắt hơi'),
        (7, N'nhảy mũi'),
        (8, N'khàn tiếng'),
        (8, N'mất giọng'),
        (9, N'đờm xanh'),
        (9, N'khạc đờm'),
        (10, N'đau bụng'),
        (10, N'dau bung'),
        (10, N'đau thượng vị'),
        (11, N'ói'),
        (11, N'nôn'),
        (11, N'mửa'),
        (11, N'buồn nôn'),
        (11, N'oi'),
        (11, N'non'),
        (11, N'mua'),
        (12, N'tiêu chảy'),
        (12, N'tieu chay'),
        (12, N'đi ngoài lỏng'),
        (13, N'ợ chua'),
        (13, N'trào ngược'),
        (13, N'nóng rát thượng vị'),
        (14, N'đầy hơi'),
        (14, N'chướng bụng'),
        (14, N'khó tiêu'),
        (15, N'nôn ra máu'),
        (15, N'ói máu'),
        (16, N'phát ban'),
        (16, N'nổi ban'),
        (16, N'mẩn đỏ'),
        (17, N'ngứa'),
        (17, N'ngứa da'),
        (18, N'mề đay'),
        (18, N'nổi mẩn'),
        (19, N'bong tróc da'),
        (19, N'khô da'),
        (20, N'mệt mỏi'),
        (20, N'suy nhược'),
        (21, N'đau đầu'),
        (21, N'nhức đầu'),
        (21, N'thần kinh'),
        (22, N'chóng mặt'),
        (22, N'tiền đình'),
        (22, N'hoa mắt'),
        (23, N'tim mạch'),
        (23, N'đánh trống ngực'),
        (23, N'hồi hộp'),
        (24, N'đau cơ'),
        (24, N'đau nhức mỏi'),
        (25, N'khó thở gắng sức'),
        (25, N'hụt hơi khi đi'),
        (26, N'viêm xoang'),
        (26, N'nhức xoang'),
        (26, N'mũi đặc'),
        (27, N'táo bón'),
        (27, N'rối loạn đại tiện'),
        (27, N'ibs'),
        (28, N'zona'),
        (28, N'giời leo'),
        (28, N'mụn nước rát'),
        (29, N'tiểu đường'),
        (29, N'khát nước'),
        (29, N'tiểu nhiều'),
        (30, N'thiếu máu'),
        (30, N'da nhợt'),
        (30, N'choáng váng'),
        (31, N'đau thắt ngực'),
        (31, N'mạch vành'),
        (31, N'nhồi máu'),
        (32, N'phù chân'),
        (32, N'khó thở khi nằm'),
        (33, N'tăng huyết áp'),
        (33, N'cao huyết áp'),
        (34, N'đột quỵ'),
        (34, N'méo miệng'),
        (34, N'nói ngọng'),
        (35, N'yếu nửa người'),
        (35, N'liệt nửa người'),
        (35, N'tai biến'),
        (36, N'đau nửa đầu'),
        (36, N'migraine'),
        (37, N'thoái hóa khớp'),
        (37, N'đau khớp gối'),
        (37, N'cứng khớp'),
        (38, N'gout'),
        (38, N'gút'),
        (38, N'sưng ngón chân'),
        (39, N'thoát vị đĩa đệm'),
        (39, N'đau thần kinh tọa'),
        (39, N'đau lưng'),
        (40, N'tê yếu chân'),
        (40, N'chèn ép rễ');
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Medicines)
    BEGIN

        SET IDENTITY_INSERT dbo.Medicines ON;
        INSERT INTO dbo.Medicines (MedicineID, TenThuoc, HoatChat, DangBaoChe, ChiDinh, ChongChiDinh, CanhBao, CanKeDon, TuKhoaDiUng, PhanUngDiUng, CanhBaoBenhNen, TuKhoaBenhNenCanhBao, Nguon, NgayTruyCap, IsActive) VALUES
        (1, N'Paracetamol 500mg', N'Paracetamol (Acetaminophen)', N'Viên nén', N'Giảm đau mức độ nhẹ đến vừa (đau đầu, đau cơ, đau họng) và hỗ trợ hạ sốt.', N'Chống chỉ định hoặc thận trọng cao ở người suy gan nặng, thiếu G6PD, uống rượu nhiều hoặc quá mẫn với Paracetamol.', N'Tránh dùng đồng thời nhiều chế phẩm khác nhau có cùng hoạt chất Acetaminophen (như thuốc cảm cúm phối hợp) vì dễ quá liều gây tổn thương gan.', 0, N'paracetamol|acetaminophen', N'Phát ban đỏ da, nổi mề đay, ngứa, nặng hơn có thể phù mạch hoặc phản ứng quá mẫn hiếm gặp; dùng quá liều gây độc tính nặng lên tế bào gan.', N'Người có bệnh lý gan mạn tính, suy dinh dưỡng hoặc sử dụng rượu bia thường xuyên dễ tăng nguy cơ tổn thương gan.', N'gan|suy gan|viêm gan', N'FPT Long Châu · An Khang · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (2, N'Decolgen Forte', N'Paracetamol, Phenylephrine HCl, Chlorpheniramine maleate', N'Viên nén dài', N'Hỗ trợ giảm các biểu hiện cảm lạnh, nghẹt mũi, sổ mũi, sốt và đau đầu.', N'Không dùng cho người quá mẫn thành phần, tăng huyết áp nặng, bệnh mạch vành, cường giáp hoặc suy gan nặng.', N'Có thành phần kháng histamin thế hệ 1 gây buồn ngủ nhẹ; không lái xe hoặc vận hành máy móc sau khi uống.', 0, N'paracetamol|phenylephrine|chlorpheniramine|decolgen', N'Buồn ngủ, khô miệng, hồi hộp đánh trống ngực, tăng nhịp tim, phát ban dị ứng hoặc phản vệ do quá mẫn thành phần phối hợp.', N'Người tăng huyết áp, bệnh tim mạch hoặc phì đại tuyến tiền liệt có thể tăng huyết áp kịch phát, nhịp tim nhanh hoặc bí tiểu do Phenylephrine.', N'huyết áp|tim mạch|gan', N'An Khang · FPT Long Châu · DHG Pharma · MedlinePlus', '2026-11-28', 1),
        (3, N'Acetylcystein 200mg', N'Acetylcysteine', N'Thuốc bột pha uống / viên nang', N'Làm loãng chất nhầy đường hô hấp trong các tình trạng viêm phế quản có đờm đặc quánh.', N'Thận trọng ở người có tiền sử loét dạ dày – tá tràng hoặc người hen suyễn dễ kích phát co thắt phế quản.', N'Không dùng cho trẻ em dưới 2 tuổi khi chưa có chỉ định của bác sĩ; uống đủ nước ấm để tăng hiệu quả tiêu nhầy.', 0, N'acetylcystein|acetylcysteine', N'Co thắt phế quản cấp, khó thở, khò khè, buồn nôn, đau thượng vị hoặc nổi mề đay phát ban.', N'Người có bệnh lý dạ dày – tá tràng hoặc hen suyễn có thể bị kích ứng niêm mạc dạ dày, ợ nóng hoặc khởi phát cơn co thắt phế quản.', N'dạ dày|tá tràng|loét|hen suyễn|phổi', N'FPT Long Châu · An Khang · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (4, N'Ventolin Inhaler 100mcg', N'Salbutamol sulfate', N'Bình xịt hít định liều', N'Hỗ trợ giãn cơ trơn phế quản cắt cơn co thắt đường thở ở người hen suyễn hoặc COPD.', N'Chống chỉ định nếu quá mẫn với Salbutamol hoặc đang có rối loạn nhịp tim nhanh nặng chưa kiểm soát.', N'Thuốc kê đơn: luôn sử dụng đúng kỹ thuật hít và theo đơn trực tiếp của bác sĩ chuyên khoa Hô hấp.', 1, N'salbutamol|albuterol|ventolin', N'Run đầu chi, tim đập nhanh, hồi hộp đánh trống ngực, co thắt phế quản nghịch thường hiếm gặp hoặc phản ứng quá mẫn đường thở.', N'Người có bệnh nền tim mạch, tăng huyết áp, rối loạn nhịp tim cần được bác sĩ theo dõi chặt chẽ khi dùng thuốc chủ vận beta-2.', N'tim mạch|huyết áp|nhịp tim', N'FPT Long Châu · An Khang · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (5, N'Augmentin 1g', N'Amoxicillin / Clavulanic acid', N'Viên nén bao phim', N'Kháng sinh phổ rộng nhóm Beta-lactam phối hợp điều trị nhiễm khuẩn đường hô hấp do vi khuẩn nhạy cảm.', N'CHỐNG CHỈ ĐỊNH tuyệt đối ở người dị ứng kháng sinh nhóm Penicillin hoặc từng dị ứng chéo với Cephalosporin.', N'Thuốc kê đơn bắt buộc: không tự ý mua dùng khi chưa được bác sĩ chẩn đoán xác định nhiễm khuẩn.', 1, N'penicillin|amoxicillin|augmentin|cephalosporin|beta-lactam|clavulanic', N'Nổi mề đay toàn thân, phát ban nặng, phù thanh quản/phù Quincke, khó thở cấp hoặc sốc phản vệ đe dọa tính mạng ở người mẫn cảm nhóm Penicillin; có thể gây rối loạn tiêu hóa, vàng da ứ mật ở người suy gan.', N'Người từng dị ứng Penicillin, có tiền sử vàng da/rối loạn chức năng gan liên quan Amoxicillin-Clavulanate tuyệt đối không sử dụng.', N'gan|thận', N'FPT Long Châu · An Khang · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (6, N'Clarinase', N'Loratadine, Pseudoephedrine sulfate', N'Viên nén phóng thích chậm', N'Giảm nghẹt mũi, hắt hơi, chảy nước mũi trong viêm mũi dị ứng theo mùa hoặc quanh năm.', N'Không dùng cho trẻ dưới 12 tuổi, người tăng huyết áp nặng, bệnh mạch vành hoặc đang dùng thuốc IMAO.', N'Thuốc kê đơn / cần tư vấn bác sĩ hoặc dược sĩ nếu bạn có bệnh nền tim mạch hay huyết áp.', 1, N'loratadine|pseudoephedrine|clarinase', N'Khô miệng, mất ngủ, tăng nhịp tim, đánh trống ngực, tăng huyết áp thoáng qua hoặc phát ban dị ứng hiếm gặp.', N'Thành phần Pseudoephedrine gây co mạch, dễ làm tăng huyết áp hoặc nhịp tim ở người bệnh tim mạch, tăng huyết áp.', N'huyết áp|tim mạch', N'DHG Pharma · FPT Long Châu · MedlinePlus', '2026-11-28', 1),
        (7, N'Bisolvon 8mg', N'Bromhexine hydrochloride', N'Viên nén', N'Hỗ trợ tiêu nhầy, giảm độ quánh đờm giúp làm thông thoáng đường thở và dễ khạc đờm.', N'Chống chỉ định với người quá mẫn Bromhexine; thận trọng cao ở người loét dạ dày tiến triển.', N'Tham vấn bác sĩ ngay nếu ho có đờm kéo dài hơn 7 ngày, sốt tái phát hoặc đờm lẫn máu.', 0, N'bromhexin|bromhexine|bisolvon', N'Buồn nôn, đau cồn cào thượng vị, phát ban dị ứng hoặc rất hiếm gặp phản ứng da nặng.', N'Người có tiền sử loét dạ dày – tá tràng cần thận trọng vì thuốc tiêu nhầy có thể ảnh hưởng lớp chất nhầy bảo vệ niêm mạc dạ dày.', N'dạ dày|tá tràng|loét', N'FPT Long Châu · Dược thư QG', '2026-11-28', 1),
        (8, N'Oresol (Bù điện giải)', N'Glucose khan, Natri clorid, Kali clorid, Natri citrat', N'Gói bột pha uống', N'Bù nước và chất điện giải theo tỷ lệ chuẩn khi sốt cao, tiêu chảy cấp hoặc nôn ói mất nước.', N'Không dùng đường uống khi đang vô niệu, tắc ruột, liệt ruột hoặc nôn liên tục không giữ được dịch.', N'Bắt buộc pha đúng lượng nước đun sôi để nguội ghi trên bao bì; không chia nhỏ gói bột khi pha để tránh rối loạn điện giải.', 0, N'oresol|điện giải', N'Hiếm gặp quá mẫn; pha đặc quá mức hoặc uống sai chỉ dẫn có thể gây tăng natri máu, phù hoặc rối loạn điện giải.', N'Người suy thận nặng, suy tim sung huyết hoặc tăng huyết áp cần hỏi bác sĩ về tổng lượng dịch và muối nạp hằng ngày.', N'thận|suy tim', N'FPT Long Châu · An Khang · WHO', '2026-11-28', 1),
        (9, N'Omeprazol DHG 20mg', N'Omeprazole', N'Viên nang kháng dịch vị', N'Ức chế bơm proton giúp giảm tiết acid dạ dày trong viêm dạ dày cấp và trào ngược dạ dày – thực quản.', N'Chống chỉ định nếu quá mẫn với Omeprazole hoặc các thuốc ức chế bơm proton (PPI) khác.', N'Không tự ý dùng kéo dài để tránh che lấp triệu chứng cảnh báo nặng như nôn ra máu hoặc sụt cân bất thường.', 1, N'omeprazol|omeprazole|ppi', N'Đau đầu, buồn nôn, tiêu chảy, táo bón, nổi ban dị ứng hoặc rất hiếm gặp viêm thận kẽ cấp do quá mẫn PPI.', N'Người có bệnh lý gan nặng cần được bác sĩ điều chỉnh theo dõi vì Omeprazole chuyển hóa chủ yếu qua gan.', N'gan|suy gan', N'DHG Pharma · FPT Long Châu · An Khang · MedlinePlus', '2026-11-28', 1),
        (10, N'Loratadin 10mg', N'Loratadine', N'Viên nén', N'Kháng histamin H1 thế hệ 2 hỗ trợ giảm ngứa, nổi mề đay cấp, phát ban dị ứng và viêm mũi dị ứng.', N'Không dùng cho người mẫn cảm với Loratadine; thận trọng và cần điều chỉnh liều ở người suy gan hoặc suy thận nặng.', N'Ít gây buồn ngủ hơn thế hệ cũ nhưng vẫn nên theo dõi đáp ứng cơ thể khi lái xe.', 0, N'loratadin|loratadine', N'Đau đầu, khô miệng, mệt mỏi nhẹ, rất hiếm gặp phát ban quá mẫn hoặc rối loạn nhịp tim khi dùng quá liều.', N'Người suy gan nặng giảm khả năng thải trừ Loratadine nên cần tham vấn bác sĩ về giãn cách liều.', N'gan|suy gan', N'DHG Pharma · FPT Long Châu · MedlinePlus', '2026-11-28', 1),
        (11, N'Amlodipin 5mg', N'Amlodipine besylate', N'Viên nén / viên nang', N'Thuốc chẹn kênh canxi nhóm dihydropyridin hỗ trợ điều trị tăng huyết áp và dự phòng đau thắt ngực ổn định.', N'Chống chỉ định nếu quá mẫn với Amlodipin hoặc nhóm dihydropyridin, tụt huyết áp nặng hoặc sốc tim.', N'Thuốc kê đơn: không tự ý ngừng thuốc đột ngột hay thay đổi liều lượng khi chưa hỏi ý kiến bác sĩ tim mạch.', 1, N'amlodipin|amlodipine', N'Phù cổ chân, đỏ bừng mặt, đau đầu, chóng mặt nhẹ hoặc hồi hộp.', N'Người suy gan, hẹp van động mạch chủ nặng hoặc suy tim cần được bác sĩ theo dõi chặt chẽ.', N'gan|tim mạch|huyết áp', N'DHG Pharma · FPT Long Châu · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (12, N'Atorvastatin 20mg', N'Atorvastatin calcium', N'Viên nén bao phim', N'Nhóm Statin giúp giảm LDL-cholesterol, triglycerid và làm chậm tiến triển xơ vữa động mạch trong bệnh tim mạch.', N'Chống chỉ định ở người bệnh gan tiến triển, tăng men gan không rõ nguyên nhân, phụ nữ có thai hoặc đang cho con bú.', N'Thuốc kê đơn: thông báo ngay cho bác sĩ nếu thấy đau nhức cơ bất thường hoặc nước tiểu sẫm màu.', 1, N'atorvastatin|statin', N'Đau mỏi cơ, tăng men gan thoáng qua, rối loạn tiêu hóa nhẹ hoặc phát ban quá mẫn hiếm gặp.', N'Người có bệnh lý gan mạn tính, uống nhiều rượu bia hoặc suy giáp cần theo dõi men gan và cơ định kỳ.', N'gan|suy gan', N'DHG Pharma · An Khang · FPT Long Châu · MedlinePlus', '2026-11-28', 1),
        (13, N'Aspirin 81mg (Liều thấp)', N'Acetylsalicylic acid', N'Viên nén bao phim tan trong ruột', N'Chống kết tập tiểu cầu liều thấp dùng theo đơn bác sĩ để dự phòng thứ phát huyết khối, bệnh mạch vành hoặc đột quỵ thiếu máu não.', N'CHỐNG CHỈ ĐỊNH ở người dị ứng Aspirin/NSAID, loét dạ dày tiến triển, xuất huyết tiêu hóa hoặc nguy cơ chảy máu cao.', N'Thuốc kê đơn: không tự ý dùng để phòng ngừa nếu chưa xác định rõ nguy cơ xuất huyết não hay dạ dày.', 1, N'aspirin|salicylate|nsaid', N'Kích ứng dạ dày, ợ nóng, dễ bầm tím, chảy máu chân răng hoặc co thắt phế quản ở người hen nhạy cảm Aspirin.', N'Người có tiền sử loét dạ dày – tá tràng, hen suyễn, rối loạn đông máu hoặc suy gan/thận nặng dễ gặp biến chứng xuất huyết.', N'dạ dày|tá tràng|loét|hen suyễn|gan|thận', N'FPT Long Châu · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (14, N'Metformin 500mg', N'Metformin hydrochloride', N'Viên nén bao phim / phóng thích kéo dài', N'Thuốc điều trị đái tháo đường týp 2 nhóm Biguanid giúp cải thiện độ nhạy insulin và ổn định đường huyết.', N'Chống chỉ định ở người suy thận nặng, nhiễm toan chuyển hóa cấp, suy tim mất bù hoặc suy hô hấp thiếu oxy.', N'Thuốc kê đơn: uống trong hoặc ngay sau bữa ăn để giảm khó chịu tiêu hóa và tuân thủ lịch xét nghiệm định kỳ.', 1, N'metformin|glucophage', N'Buồn nôn nhẹ, đầy bụng, tiêu chảy thoáng qua thời gian đầu; rất hiếm gặp nhiễm toan lactic nếu suy thận.', N'Người có bệnh lý thận, gan hoặc chuẩn bị chụp cản quang cần báo trước với bác sĩ để điều chỉnh.', N'thận|gan|suy tim', N'DHG Pharma · An Khang · FPT Long Châu · MedlinePlus', '2026-11-28', 1),
        (15, N'Allopurinol 300mg', N'Allopurinol', N'Viên nén', N'Ức chế tổng hợp acid uric giúp kiểm soát bệnh gout mạn tính và phòng ngừa sỏi thận do urat.', N'Chống chỉ định nếu quá mẫn với Allopurinol; không khởi trị ngay trong cơn gout cấp khi chưa phối hợp bác sĩ.', N'Thuốc kê đơn: cần uống nhiều nước hằng ngày và ngừng thuốc khám ngay nếu xuất hiện phát ban da bất thường.', 1, N'allopurinol|zyloprim', N'Phát ban da (cần đặc biệt cảnh giác phản ứng quá mẫn nặng), rối loạn tiêu hóa nhẹ hoặc tăng men gan.', N'Người suy thận hoặc suy gan cần được bác sĩ điều chỉnh liều khởi đầu thấp để hạn chế quá mẫn.', N'thận|gan', N'DHG Pharma · An Khang · FPT Long Châu · MedlinePlus', '2026-11-28', 1),
        (16, N'Celecoxib 200mg', N'Celecoxib', N'Viên nang cứng', N'Thuốc chống viêm không steroid ức chế chọn lọc COX-2 giúp giảm đau và viêm trong thoái hóa khớp, gout cấp hoặc đau cột sống.', N'Chống chỉ định nếu dị ứng sulfonamid, dị ứng Aspirin/NSAID, loét dạ dày tiến triển hoặc suy tim sung huyết nặng.', N'Thuốc kê đơn: không dùng kéo dài ở liều cao khi có bệnh tim mạch hoặc tăng huyết áp chưa kiểm soát.', 1, N'celecoxib|celebrex|sulfonamid|nsaid', N'Đau thượng vị, khó tiêu, giữ nước nhẹ, tăng huyết áp hoặc phát ban dị ứng sulfonamid.', N'Người có bệnh tim mạch, tăng huyết áp, loét dạ dày – tá tràng hoặc suy thận cần tham vấn bác sĩ trước khi dùng.', N'tim mạch|huyết áp|dạ dày|loét|thận', N'An Khang · FPT Long Châu · Dược thư QG · MedlinePlus', '2026-11-28', 1),
        (17, N'Smecta 3g', N'Diosmectite', N'Gói bột pha hỗn dịch uống', N'Bao phủ niêm mạc đường tiêu hóa giúp giảm triệu chứng tiêu chảy cấp và rối loạn chức năng ruột (IBS).', N'Không dùng cho người quá mẫn với Diosmectite hoặc người không dung nạp fructose (với dạng chứa sorbitol).', N'Pha uống cách các thuốc khác ít nhất 2 giờ để tránh làm giảm hấp thu thuốc dùng kèm; luôn bù nước khi tiêu chảy.', 0, N'smecta|diosmectite', N'Táo bón nhẹ, hiếm gặp đầy hơi hoặc quá mẫn phát ban.', N'Người tiêu chảy kèm sốt cao hoặc đi ngoài ra máu cần đi khám ngay thay vì chỉ dùng thuốc cầm tiêu chảy.', N'dạ dày|tiêu hóa', N'Dược thư QG · WHO', '2026-11-28', 1),
        (18, N'Acyclovir 800mg', N'Acyclovir', N'Viên nén', N'Thuốc kháng virus hỗ trợ điều trị sớm Zona thần kinh (Herpes zoster) giúp rút ngắn thời gian nổi mụn nước và giảm đau dây thần kinh.', N'Chống chỉ định với người quá mẫn với Acyclovir hoặc Valacyclovir.', N'Thuốc kê đơn: hiệu quả tốt nhất khi dùng sớm trong 72 giờ đầu khởi phát phát ban; uống đủ nước để bảo vệ thận.', 1, N'acyclovir|valacyclovir', N'Buồn nôn, nhức đầu nhẹ, mệt mỏi hoặc ảnh hưởng chức năng thận nếu mất nước.', N'Người có bệnh lý thận mạn tính hoặc người cao tuổi cần bác sĩ hiệu chỉnh liều theo độ thanh thải.', N'thận', N'DHG Pharma · An Khang · FPT Long Châu · MedlinePlus', '2026-11-28', 1);
        SET IDENTITY_INSERT dbo.Medicines OFF;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Diseases)
    BEGIN

        SET IDENTITY_INSERT dbo.Diseases ON;
        INSERT INTO dbo.Diseases (DiseaseID, CategoryID, TenBenh, MaICD, TongQuan, NguyenNhan, PhongNgua, CanhBao, MucDoPhoBien, SoTrieuChungDu, ChuyenKhoa, DiemPhoBien, Nguon, NgayTruyCap, IsPublished, NguoiCapNhat, NgayCapNhat) VALUES
        (1, 1, N'Cảm cúm', 'J11', N'Nhiễm virus đường hô hấp cấp tính, lây qua giọt bắn khi ho hoặc hắt hơi. Phần lớn trường hợp nhẹ hồi phục sau nghỉ ngơi và bù nước.', N'Do các chủng virus cúm A, B hoặc C xâm nhập niêm mạc mũi họng.', N'Tiêm vaccine cúm hằng năm, đeo khẩu trang nơi đông người, rửa tay thường xuyên.', N'Sốt cao liên tục trên 3 ngày, khó thở, đau tức ngực, lơ mơ hoặc người có bệnh nền nặng.', N'Rất thường gặp', 3, N'Hô hấp', 95, N'WHO / CDC / Bộ Y tế / MSD Manual', '2026-11-27', 1, NULL, '2026-11-27'),
        (2, 1, N'Viêm họng cấp', 'J02', N'Tình trạng viêm niêm mạc và tổ chức bạch huyết vùng hầu họng, thường khởi phát khi thay đổi thời tiết hoặc nhiễm virus.', N'Virus đường hô hấp (Adenovirus, Rhinovirus) hoặc vi khuẩn liên cầu nhóm A.', N'Giữ ấm vùng cổ họng, súc miệng nước muối sinh lý, uống đủ nước ấm.', N'Nuốt đau dữ dội không uống được nước, sốt cao kéo dài, nổi hạch cổ sưng to hoặc khó thở.', N'Rất thường gặp', 3, N'Hô hấp', 90, N'Bộ Y tế / Cleveland Clinic / MSD Manual', '2026-11-28', 1, NULL, '2026-11-25'),
        (3, 1, N'Viêm phổi', 'J18', N'Nhiễm trùng gây tổn thương các phế nang ở một hoặc hai bên phổi, làm túi khí chứa dịch hoặc mủ gây ho đờm, sốt và khó thở.', N'Vi khuẩn (phế cầu), virus hô hấp hoặc nấm tấn công đường hô hấp dưới.', N'Giữ ấm cơ thể, bỏ thuốc lá, tiêm vaccine phế cầu và cúm định kỳ.', N'Khó thở, thở nhanh nông, đau tức ngực khi hít sâu, môi tím tái hoặc sốt rét run không hạ.', N'Thường gặp', 4, N'Hô hấp', 77, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy', '2026-11-28', 1, NULL, '2026-11-26'),
        (4, 1, N'Hen suyễn', 'J45', N'Bệnh lý viêm mạn tính đường thở làm tăng nhạy cảm phế quản, gây các cơn khò khè, tức ngực và khó thở tái diễn.', N'Cơ địa dị ứng kết hợp phấn hoa, khói bụi, lông thú, không khí lạnh.', N'Tránh dị nguyên kích phát cơn hen, tuân thủ thuốc dự phòng theo bác sĩ chuyên khoa.', N'Cơn khó thở tăng nhanh không đáp ứng thuốc cắt cơn, nói không thành câu hoặc tím môi.', N'Thường gặp', 3, N'Hô hấp', 72, N'WHO / Bộ Y tế / MSD Manual', '2026-11-28', 1, NULL, '2026-11-24'),
        (5, 1, N'Viêm phế quản cấp', 'J20', N'Viêm niêm mạc ống phế quản dẫn khí vào phổi gây ho nhiều, kèm khạc đờm trắng đục hoặc vàng xanh.', N'Thường nối tiếp sau nhiễm virus cảm lạnh, cúm hoặc tiếp xúc khói bụi kích ứng.', N'Tránh khói thuốc lá, đeo khẩu trang lọc bụi mịn, giữ ấm đường thở.', N'Ho kéo dài trên 3 tuần, sốt tái phát, khạc đờm lẫn máu hoặc khó thở tăng dần.', N'Rất thường gặp', 3, N'Hô hấp', 82, N'Bệnh viện Chợ Rẫy / MSD Manual', '2026-11-22', 1, NULL, '2026-11-22'),
        (6, 1, N'Viêm mũi dị ứng', 'J30', N'Phản ứng quá mẫn của niêm mạc mũi trước các dị nguyên không khí gây hắt hơi liên tục, ngứa và chảy mũi nước trong.', N'Bụi nhà, mạt bụi, phấn hoa, lông động vật hoặc thay đổi nhiệt độ đột ngột.', N'Vệ sinh không gian sống thoáng sạch, rửa mũi nước muối sinh lý sau khi ra ngoài.', N'Nghẹt mũi kéo dài hai bên kèm đau nhức xoang trán, chảy dịch mũi vàng xanh.', N'Rất thường gặp', 2, N'Hô hấp', 85, N'WHO / Cleveland Clinic / MSD Manual', '2026-11-28', 1, NULL, '2026-11-21'),
        (7, 1, N'Viêm thanh quản cấp', 'J04', N'Viêm niêm mạc dây thanh quản làm khàn giọng hoặc mất giọng tạm thời kèm cảm giác khô rát họng.', N'Lạm dụng giọng nói hoặc nhiễm virus đường hô hấp trên.', N'Hạn chế nói to, uống nước ấm, tránh khói thuốc và đồ uống quá lạnh.', N'Khàn tiếng kéo dài quá 2 tuần hoặc kèm thở rít, khó thở ở trẻ nhỏ.', N'Thường gặp', 2, N'Hô hấp', 68, N'Bộ Y tế / Cleveland Clinic', '2026-11-28', 1, NULL, '2026-11-18'),
        (8, 2, N'Ngộ độc thực phẩm', 'A05', N'Rối loạn tiêu hóa cấp xảy ra sau khi ăn uống thực phẩm nhiễm khuẩn hoặc độc tố, thường kèm buồn nôn, ói, đau bụng và tiêu chảy.', N'Vi khuẩn, virus hoặc độc tố sinh học trong thực phẩm bảo quản chưa đảm bảo.', N'Ăn chín uống sôi, bảo quản thực phẩm lạnh đúng cách, rửa tay trước khi ăn.', N'Nôn liên tục không bù được nước, đi ngoài phân có máu, sốt cao hoặc dấu hiệu mất nước nặng.', N'Thường gặp', 3, N'Tiêu hóa – Gan mật', 80, N'Bộ Y tế / WHO / MSD Manual', '2026-11-26', 1, NULL, '2026-11-26'),
        (9, 2, N'Viêm dạ dày cấp', 'K29', N'Tình trạng viêm cấp tính niêm mạc dạ dày gây đau tức thượng vị, buồn nôn, ợ chua và đầy bụng sau ăn.', N'Nhiễm HP, dùng thuốc giảm đau chống viêm kéo dài, ăn uống thất thường hoặc căng thẳng.', N'Ăn đúng bữa, hạn chế đồ chua cay và rượu bia, không tự ý lạm dụng thuốc giảm đau.', N'Nôn ra máu, đi ngoài phân đen như bã cà phê, đau bụng dữ dội hoặc sụt cân nhanh.', N'Rất thường gặp', 5, N'Tiêu hóa – Gan mật', 88, N'MSD Manual / BV Tâm Anh', '2026-11-28', 1, NULL, '2026-11-27'),
        (10, 2, N'Rối loạn tiêu hóa', 'K30', N'Nhóm triệu chứng đường tiêu hóa như đầy hơi, chướng bụng, buồn nôn nhẹ hoặc thay đổi thói quen đại tiện.', N'Chế độ ăn thay đổi đột ngột, căng thẳng tâm lý hoặc mất cân bằng hệ vi sinh đường ruột.', N'Ăn chậm nhai kỹ, tăng chất xơ hòa tan và uống đủ nước hằng ngày.', N'Đau bụng kéo dài trên 3 ngày, sốt kèm tiêu chảy mất nước hoặc sụt cân.', N'Rất thường gặp', 3, N'Tiêu hóa – Gan mật', 86, N'Bộ Y tế / BV Tâm Anh / MSD Manual', '2026-11-20', 1, NULL, '2026-11-20'),
        (11, 2, N'Trào ngược dạ dày – thực quản', 'K21', N'Acid dịch vị trào ngược lên thực quản gây ợ chua, nóng rát sau xương ức và đầy hơi sau bữa ăn.', N'Suy yếu cơ thắt thực quản dưới, thói quen nằm ngay sau ăn no hoặc thừa cân.', N'Chia nhỏ bữa ăn, không nằm trong 2–3 giờ sau ăn, kê cao đầu giường khi ngủ.', N'Nuốt nghẹn tiến triển, nôn ra máu hoặc đau tức ngực cần loại trừ nguyên nhân tim mạch.', N'Thường gặp', 3, N'Tiêu hóa – Gan mật', 78, N'MSD Manual / BV Tâm Anh', '2026-11-28', 1, NULL, '2026-11-23'),
        (12, 3, N'Viêm da dị ứng', 'L20', N'Bệnh da viêm mạn tính hoặc tái phát từng đợt gây mẩn đỏ, khô tróc vảy và ngứa kéo dài.', N'Cơ địa nhạy cảm kết hợp dị nguyên môi trường, hóa chất tẩy rửa hoặc thời tiết hanh khô.', N'Dưỡng ẩm da đều đặn, tránh xà phòng kiềm mạnh và hạn chế gãi gây trầy xước bội nhiễm.', N'Vùng da sưng nóng chảy dịch mủ, sốt hoặc lan rộng nhanh toàn thân.', N'Thường gặp', 3, N'Da liễu', 74, N'Bệnh viện Da Liễu TP.HCM / MSD Manual', '2026-11-19', 1, NULL, '2026-11-19'),
        (13, 3, N'Mề đay cấp', 'L50', N'Phản ứng nổi sẩn phù gồ trên bề mặt da rất ngứa, các mảng sẩn có thể di chuyển và thay đổi trong 24 giờ.', N'Dị ứng thức ăn, thuốc, côn trùng cắn hoặc thay đổi thời tiết.', N'Ghi nhận tác nhân nghi ngờ gây dị ứng vào Hồ sơ sức khỏe để tránh tiếp xúc lặp lại.', N'Sưng phù môi, mi mắt, khàn tiếng hoặc khó thở — cần đến ngay bệnh viện gần nhất.', N'Thường gặp', 3, N'Da liễu', 70, N'BV Da Liễu TP.HCM / MSD Manual', '2026-11-25', 1, NULL, '2026-11-25'),
        (14, 4, N'Sốt xuất huyết Dengue', 'A97', N'Bệnh truyền nhiễm cấp tính lây qua muỗi vằn, đặc trưng bởi sốt cao đột ngột, đau đầu, nhức hốc mắt, đau nhức cơ khớp và phát ban.', N'Do virus Dengue truyền qua muỗi vằn Aedes aegypti.', N'Diệt lăng quăng, ngủ màn và dọn vệ sinh nơi chứa nước đọng.', N'Vật vã lừ đừ, đau bụng vùng gan, nôn nhiều, chảy máu cam hoặc chân răng — cần nhập viện ngay.', N'Thường gặp', 4, N'Nội tổng hợp – Truyền nhiễm', 81, N'WHO / CDC / Bộ Y tế', '2026-11-28', 1, NULL, '2026-11-28'),
        (15, 5, N'Tăng huyết áp', 'I10', N'Áp lực máu lên thành động mạch tăng cao kéo dài, làm tăng gánh nặng tim mạch; có thể kèm nhức đầu vùng chẩm, chóng mặt hoặc hồi hộp.', N'Yếu tố tim mạch, di truyền, ăn mặn, ít vận động hoặc căng thẳng kéo dài.', N'Đo huyết áp định kỳ, giảm muối trong khẩu phần, vận động vừa sức và kiểm soát cân nặng.', N'Huyết áp tăng cao kèm đau tức ngực, khó thở, tê yếu nửa người hoặc nhìn mờ — đến ngay bệnh viện gần nhất.', N'Rất thường gặp', 3, N'Tim mạch', 89, N'WHO / BV Tâm Anh', '2026-11-28', 1, NULL, '2026-11-27'),
        (16, 6, N'Rối loạn tiền đình & Đau đầu', 'H81', N'Rối loạn thăng bằng vùng tiền đình hoặc đau đầu căng thẳng thần kinh, gây chóng mặt xoay tròn, buồn nôn và mệt mỏi.', N'Thiếu ngủ, căng thẳng thần kinh, rối loạn tuần hoàn hoặc bệnh lý tai trong.', N'Ngủ đủ giấc, tránh đổi tư thế đứng dậy quá đột ngột, hạn chế nhìn màn hình quá lâu.', N'Chóng mặt kèm yếu liệt tay chân, nói ngọng, méo miệng hoặc đau đầu dữ dội đột ngột — đến ngay bệnh viện gần nhất.', N'Thường gặp', 3, N'Thần kinh – Đột quỵ', 75, N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh', '2026-11-24', 1, NULL, '2026-11-24'),
        (17, 1, N'Viêm xoang mạn tính', 'J32', N'Tình trạng sưng viêm niêm mạc các hốc xoang quanh mũi kéo dài trên 12 tuần gây nghẹt mũi, đau nhức mặt và chảy dịch mũi.', N'Viêm mũi dị ứng kéo dài, nhiễm khuẩn đường hô hấp trên hoặc lệch vách ngăn mũi.', N'Rửa mũi nước muối sinh lý, giữ ẩm không khí phòng và tránh khói bụi kích ứng.', N'Đau nhức vùng trán dữ dội, sưng quanh mắt hoặc sốt cao kéo dài.', N'Thường gặp', 3, N'Hô hấp', 76, N'Cleveland Clinic / Bộ Y tế', '2026-11-28', 1, NULL, '2026-11-27'),
        (18, 1, N'Bệnh phổi tắc nghẽn mạn tính (COPD)', 'J44', N'Bệnh phổi mạn tính gây cản trở luồng khí thở ra tăng dần theo thời gian, thường biểu hiện ho khạc đờm kéo dài và khó thở khi gắng sức.', N'Phơi nhiễm lâu dài khói thuốc lá, bụi nghề nghiệp hoặc khói bếp than.', N'Ngưng hút thuốc lá hoàn toàn, tiêm vaccine cúm và phế cầu hằng năm.', N'Đợt cấp khó thở tăng nhanh, đờm đổi màu mủ hoặc tím tái đầu chi — đến ngay bệnh viện gần nhất.', N'Thường gặp', 3, N'Hô hấp', 73, N'WHO / Cleveland Clinic / BV Chợ Rẫy', '2026-11-28', 1, NULL, '2026-11-27'),
        (19, 2, N'Hội chứng ruột kích thích (IBS)', 'K58', N'Rối loạn tương tác trục não – ruột gây đau quặn bụng tái diễn kèm đầy hơi và thay đổi thói quen đại tiện (tiêu chảy, táo bón hoặc xen kẽ).', N'Nhạy cảm nội tạng đường tiêu hóa, căng thẳng tâm lý hoặc rối loạn nhu động ruột.', N'Điều chỉnh chế độ ăn giàu chất xơ phù hợp, hạn chế đồ kích thích và kiểm soát căng thẳng.', N'Sụt cân nhanh, đi ngoài phân có máu, thiếu máu hoặc đau bụng đánh thức ban đêm.', N'Rất thường gặp', 3, N'Tiêu hóa – Gan mật', 83, N'Cleveland Clinic / BV Tâm Anh', '2026-11-28', 1, NULL, '2026-11-26'),
        (20, 3, N'Zona thần kinh (Herpes Zoster)', 'B02', N'Tái hoạt động của virus Varicella-Zoster (thủy đậu) gây chùm mụn nước đau rát bỏng mọc dọc theo một bên đường dây thần kinh.', N'Tái hoạt virus Varicella-Zoster khi suy giảm miễn dịch hoặc tuổi cao.', N'Không tự ý đắp lá lên vết mụn nước, giữ sạch khô vùng da tổn thương và tham khảo tiêm vaccine phòng Zona.', N'Tổn thương lan lên vùng mắt, trán, sốt cao hoặc đau rát dữ dội — đi khám sớm trong 72 giờ đầu.', N'Thường gặp', 3, N'Da liễu', 75, N'Cleveland Clinic / BV Da Liễu TP.HCM', '2026-11-28', 1, NULL, '2026-11-27'),
        (21, 4, N'Đái tháo đường týp 2', 'E11', N'Rối loạn chuyển hóa glucose kéo dài do kháng insulin, biểu hiện khát nước nhiều, tiểu nhiều và mệt mỏi.', N'Kháng insulin kết hợp yếu tố di truyền, thừa cân, ít vận động.', N'Kiểm soát cân nặng, dinh dưỡng cân bằng đường bột, vận động đều đặn và khám tầm soát đường huyết định kỳ.', N'Đường huyết tăng quá cao gây lơ mơ, nôn ói, thở nhanh sâu hoặc vết loét bàn chân lâu lành.', N'Rất thường gặp', 3, N'Nội tiết – Đái tháo đường', 87, N'WHO / Cleveland Clinic / Bộ Y tế', '2026-11-28', 1, NULL, '2026-11-28'),
        (22, 4, N'Thiếu máu thiếu sắt', 'D50', N'Tình trạng thiếu hụt sắt làm giảm tạo hemoglobin và hồng cầu, khiến người bệnh mệt mỏi, da xanh xao và hoa mắt khi đứng lên.', N'Thiếu sắt trong khẩu phần, mất máu rỉ rả đường tiêu hóa hoặc nhu cầu tăng cao.', N'Bổ sung thực phẩm giàu sắt kết hợp vitamin C và tìm nguyên nhân mất máu nền.', N'Khó thở nhiều khi gắng sức, ngất xỉu, đau tức ngực hoặc đi ngoài phân đen.', N'Thường gặp', 3, N'Huyết học – Nội tổng hợp', 73, N'Cleveland Clinic / Bộ Y tế', '2026-11-28', 1, NULL, '2026-11-26'),
        (23, 5, N'Bệnh mạch vành (Đau thắt ngực)', 'I25', N'Xơ vữa gây hẹp lòng động mạch vành nuôi tim, dẫn đến cơn đau thắt ngực khi gắng sức có thể lan lên vai trái, cổ hoặc hàm.', N'Mảng xơ vữa động mạch liên quan rối loạn mỡ máu, tăng huyết áp, đái tháo đường và hút thuốc lá.', N'Kiểm soát tốt huyết áp, mỡ máu, đường huyết và bỏ thuốc lá.', N'Đau thắt ngực dữ dội kéo dài trên 15 phút, vã mồ hôi lạnh hoặc khó thở — đến ngay khoa cấp cứu bệnh viện gần nhất.', N'Thường gặp', 3, N'Tim mạch', 76, N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175', '2026-11-28', 1, NULL, '2026-11-28'),
        (24, 5, N'Rối loạn nhịp tim', 'I49', N'Tình trạng xung điện điều hòa nhịp tim hoạt động bất thường khiến tim đập quá nhanh, quá chậm hoặc bỏ nhịp kèm hồi hộp.', N'Bệnh mạch vành, tăng huyết áp, rối loạn điện giải, cường giáp hoặc lạm dụng chất kích thích.', N'Hạn chế caffeine, rượu bia, ngủ đủ giấc và khám kiểm tra điện tâm đồ định kỳ.', N'Hồi hộp kèm chóng mặt dữ dội, ngất xỉu, đau tức ngực hoặc khó thở — đến ngay cơ sở y tế gần nhất.', N'Thường gặp', 3, N'Tim mạch', 71, N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh', '2026-11-28', 1, NULL, '2026-11-27'),
        (25, 6, N'Đột quỵ (Tai biến mạch máu não)', 'I64', N'Gián đoạn đột ngột nguồn cung cấp máu lên não (nhồi máu não hoặc xuất huyết não), nhận biết sớm theo dấu hiệu méo miệng, yếu tay chân và nói ngọng.', N'Tắc mạch não do cục máu đông/xơ vữa hoặc vỡ mạch máu não liên quan tăng huyết áp.', N'Kiểm soát chặt huyết áp, mỡ máu, đường huyết và khám định kỳ mạch máu não nếu có yếu tố nguy cơ.', N'Khởi phát đột ngột méo miệng, nói ngọng hoặc yếu tê nửa người — đưa ngay tới bệnh viện có đơn vị Đột quỵ gần nhất.', N'Thường gặp', 3, N'Thần kinh – Đột quỵ', 78, N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy', '2026-11-28', 1, NULL, '2026-11-28'),
        (26, 6, N'Đau nửa đầu (Migraine)', 'G43', N'Chứng đau đầu nguyên phát thường gây đau nhói theo nhịp mạch một bên đầu, có thể kèm buồn nôn và nhạy cảm ánh sáng, tiếng ồn.', N'Yếu tố thần kinh – mạch máu kết hợp stress, thiếu ngủ, thay đổi nội tiết hoặc ánh sáng chói.', N'Duy trì giờ ngủ ổn định, tránh bỏ bữa và ghi nhật ký yếu tố kích phát cơn đau.', N'Đau đầu sét đánh đột ngột dữ dội nhất từ trước tới nay, kèm sốt, cứng gáy hoặc yếu liệt chi.', N'Rất thường gặp', 3, N'Thần kinh – Đột quỵ', 84, N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM', '2026-11-28', 1, NULL, '2026-11-26'),
        (27, 7, N'Thoái hóa khớp gối', 'M17', N'Tổn thương bào mòn sụn khớp theo tuổi hoặc quá tải cơ học, gây đau khớp khi đi lại, tiếng lạo xạo và cứng khớp nhẹ buổi sáng.', N'Lão hóa sụn khớp, thừa cân, chấn thương khớp cũ hoặc lao động mang vác nặng.', N'Kiểm soát cân nặng, tập cơ tứ đầu đùi nhẹ nhàng và tránh ngồi xổm lâu.', N'Khớp sưng nóng đỏ tấy kèm sốt hoặc mất khả năng chịu lực hoàn toàn.', N'Rất thường gặp', 3, N'Cơ xương khớp', 83, N'Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM', '2026-11-28', 1, NULL, '2026-11-27'),
        (28, 7, N'Bệnh Gout (Thống phong)', 'M10', N'Viêm khớp do lắng đọng tinh thể urat khi acid uric máu tăng cao, điển hình là cơn sưng nóng đỏ đau dữ dội khớp ngón chân cái.', N'Tăng acid uric máu liên quan chuyển hóa, chế độ ăn giàu purin và sử dụng rượu bia.', N'Hạn chế nội tạng động vật, hải sản giàu purin, kiêng rượu bia và uống đủ nước.', N'Sốt cao kèm sưng nóng đỏ nhiều khớp hoặc xuất hiện hạt tophi vỡ chảy dịch.', N'Thường gặp', 2, N'Cơ xương khớp', 74, N'Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy', '2026-11-28', 1, NULL, '2026-11-27'),
        (29, 7, N'Thoát vị đĩa đệm / Đau thần kinh tọa', 'M51', N'Nhân nhầy đĩa đệm cột sống thoát ra chèn ép rễ thần kinh, gây đau vùng thắt lưng lan xuống mông, đùi và cẳng chân kèm tê bì.', N'Thoái hóa đĩa đệm, sai tư thế khi bê vác vật nặng hoặc chấn thương cột sống.', N'Giữ tư thế lưng thẳng khi nâng vật nặng, tập vật lý trị liệu cột sống theo hướng dẫn.', N'Tê yếu chân tiến triển nhanh hoặc rối loạn tiêu tiểu — cần đến ngay bệnh viện kiểm tra cấp cứu cột sống.', N'Thường gặp', 3, N'Cơ xương khớp', 76, N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM', '2026-11-28', 1, NULL, '2026-11-28');
        SET IDENTITY_INSERT dbo.Diseases OFF;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.DiseaseSymptoms)
    BEGIN

        INSERT INTO dbo.DiseaseSymptoms (DiseaseID, SymptomID, MucDoLienQuan, Nguon) VALUES
        (1, 1, 4, N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (1, 2, 4, N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (1, 3, 4, N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (1, 4, 4, N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (1, 20, 4, N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (2, 1, 4, N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (2, 2, 4, N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (2, 3, 4, N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (2, 20, 4, N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (3, 1, 4, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 2, 4, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 5, 4, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 6, 4, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 9, 4, N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (4, 1, 4, N'WHO / Bộ Y tế / MSD Manual'),
        (4, 5, 4, N'WHO / Bộ Y tế / MSD Manual'),
        (4, 6, 4, N'WHO / Bộ Y tế / MSD Manual'),
        (5, 1, 4, N'Bệnh viện Chợ Rẫy / MSD Manual'),
        (5, 9, 4, N'Bệnh viện Chợ Rẫy / MSD Manual'),
        (5, 20, 4, N'Bệnh viện Chợ Rẫy / MSD Manual'),
        (6, 4, 4, N'WHO / Cleveland Clinic / MSD Manual'),
        (6, 7, 4, N'WHO / Cleveland Clinic / MSD Manual'),
        (7, 3, 4, N'Bộ Y tế / Cleveland Clinic'),
        (7, 8, 4, N'Bộ Y tế / Cleveland Clinic'),
        (8, 10, 4, N'Bộ Y tế / WHO / MSD Manual'),
        (8, 11, 4, N'Bộ Y tế / WHO / MSD Manual'),
        (8, 12, 4, N'Bộ Y tế / WHO / MSD Manual'),
        (8, 2, 4, N'Bộ Y tế / WHO / MSD Manual'),
        (9, 10, 4, N'MSD Manual / BV Tâm Anh'),
        (9, 11, 4, N'MSD Manual / BV Tâm Anh'),
        (9, 13, 4, N'MSD Manual / BV Tâm Anh'),
        (9, 14, 4, N'MSD Manual / BV Tâm Anh'),
        (9, 15, 4, N'MSD Manual / BV Tâm Anh'),
        (10, 10, 4, N'Bộ Y tế / BV Tâm Anh / MSD Manual'),
        (10, 11, 4, N'Bộ Y tế / BV Tâm Anh / MSD Manual'),
        (10, 12, 4, N'Bộ Y tế / BV Tâm Anh / MSD Manual'),
        (10, 14, 4, N'Bộ Y tế / BV Tâm Anh / MSD Manual'),
        (11, 13, 4, N'MSD Manual / BV Tâm Anh'),
        (11, 14, 4, N'MSD Manual / BV Tâm Anh'),
        (11, 10, 4, N'MSD Manual / BV Tâm Anh'),
        (12, 16, 4, N'Bệnh viện Da Liễu TP.HCM / MSD Manual'),
        (12, 17, 4, N'Bệnh viện Da Liễu TP.HCM / MSD Manual'),
        (12, 19, 4, N'Bệnh viện Da Liễu TP.HCM / MSD Manual'),
        (13, 16, 4, N'BV Da Liễu TP.HCM / MSD Manual'),
        (13, 17, 4, N'BV Da Liễu TP.HCM / MSD Manual'),
        (13, 18, 4, N'BV Da Liễu TP.HCM / MSD Manual'),
        (14, 2, 4, N'WHO / CDC / Bộ Y tế'),
        (14, 21, 4, N'WHO / CDC / Bộ Y tế'),
        (14, 24, 4, N'WHO / CDC / Bộ Y tế'),
        (14, 16, 4, N'WHO / CDC / Bộ Y tế'),
        (14, 11, 4, N'WHO / CDC / Bộ Y tế'),
        (15, 33, 4, N'WHO / BV Tâm Anh'),
        (15, 21, 4, N'WHO / BV Tâm Anh'),
        (15, 22, 4, N'WHO / BV Tâm Anh'),
        (15, 23, 4, N'WHO / BV Tâm Anh'),
        (15, 6, 4, N'WHO / BV Tâm Anh'),
        (16, 21, 4, N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh'),
        (16, 22, 4, N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh'),
        (16, 20, 4, N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh'),
        (16, 11, 4, N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh'),
        (17, 4, 4, N'Cleveland Clinic / Bộ Y tế'),
        (17, 26, 4, N'Cleveland Clinic / Bộ Y tế'),
        (17, 21, 4, N'Cleveland Clinic / Bộ Y tế'),
        (17, 7, 4, N'Cleveland Clinic / Bộ Y tế'),
        (18, 1, 4, N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (18, 5, 4, N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (18, 9, 4, N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (18, 25, 4, N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (19, 10, 4, N'Cleveland Clinic / BV Tâm Anh'),
        (19, 14, 4, N'Cleveland Clinic / BV Tâm Anh'),
        (19, 12, 4, N'Cleveland Clinic / BV Tâm Anh'),
        (19, 27, 4, N'Cleveland Clinic / BV Tâm Anh'),
        (20, 28, 4, N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (20, 16, 4, N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (20, 17, 4, N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (20, 20, 4, N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (21, 29, 4, N'WHO / Cleveland Clinic / Bộ Y tế'),
        (21, 20, 4, N'WHO / Cleveland Clinic / Bộ Y tế'),
        (21, 22, 4, N'WHO / Cleveland Clinic / Bộ Y tế'),
        (22, 30, 4, N'Cleveland Clinic / Bộ Y tế'),
        (22, 20, 4, N'Cleveland Clinic / Bộ Y tế'),
        (22, 22, 4, N'Cleveland Clinic / Bộ Y tế'),
        (22, 23, 4, N'Cleveland Clinic / Bộ Y tế'),
        (23, 31, 4, N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (23, 6, 4, N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (23, 25, 4, N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (23, 23, 4, N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (24, 23, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh'),
        (24, 22, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh'),
        (24, 32, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh'),
        (24, 6, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh'),
        (25, 34, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (25, 35, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (25, 22, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (25, 21, 4, N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (26, 36, 4, N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM'),
        (26, 21, 4, N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM'),
        (26, 11, 4, N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM'),
        (26, 22, 4, N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM'),
        (27, 37, 4, N'Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM'),
        (27, 24, 4, N'Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM'),
        (28, 38, 4, N'Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy'),
        (28, 24, 4, N'Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy'),
        (29, 39, 4, N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM'),
        (29, 40, 4, N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM'),
        (29, 24, 4, N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM');
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.DiseaseMedicines)
    BEGIN

        INSERT INTO dbo.DiseaseMedicines (DiseaseID, MedicineID, GhiChu, Nguon) VALUES
        (1, 1, N'Tham khảo thông tin thuốc liên quan', N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (1, 2, N'Tham khảo thông tin thuốc liên quan', N'WHO / CDC / Bộ Y tế / MSD Manual'),
        (2, 1, N'Tham khảo thông tin thuốc liên quan', N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (2, 5, N'Tham khảo thông tin thuốc liên quan', N'Bộ Y tế / Cleveland Clinic / MSD Manual'),
        (3, 1, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 3, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (3, 5, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / Bệnh viện Chợ Rẫy'),
        (4, 4, N'Tham khảo thông tin thuốc liên quan', N'WHO / Bộ Y tế / MSD Manual'),
        (4, 5, N'Tham khảo thông tin thuốc liên quan', N'WHO / Bộ Y tế / MSD Manual'),
        (5, 3, N'Tham khảo thông tin thuốc liên quan', N'Bệnh viện Chợ Rẫy / MSD Manual'),
        (5, 7, N'Tham khảo thông tin thuốc liên quan', N'Bệnh viện Chợ Rẫy / MSD Manual'),
        (6, 6, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / MSD Manual'),
        (6, 10, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / MSD Manual'),
        (7, 1, N'Tham khảo thông tin thuốc liên quan', N'Bộ Y tế / Cleveland Clinic'),
        (8, 8, N'Tham khảo thông tin thuốc liên quan', N'Bộ Y tế / WHO / MSD Manual'),
        (9, 9, N'Tham khảo thông tin thuốc liên quan', N'MSD Manual / BV Tâm Anh'),
        (10, 8, N'Tham khảo thông tin thuốc liên quan', N'Bộ Y tế / BV Tâm Anh / MSD Manual'),
        (11, 9, N'Tham khảo thông tin thuốc liên quan', N'MSD Manual / BV Tâm Anh'),
        (12, 10, N'Tham khảo thông tin thuốc liên quan', N'Bệnh viện Da Liễu TP.HCM / MSD Manual'),
        (13, 10, N'Tham khảo thông tin thuốc liên quan', N'BV Da Liễu TP.HCM / MSD Manual'),
        (14, 1, N'Tham khảo thông tin thuốc liên quan', N'WHO / CDC / Bộ Y tế'),
        (14, 8, N'Tham khảo thông tin thuốc liên quan', N'WHO / CDC / Bộ Y tế'),
        (15, 11, N'Tham khảo thông tin thuốc liên quan', N'WHO / BV Tâm Anh'),
        (16, 1, N'Tham khảo thông tin thuốc liên quan', N'MSD Manual / BV Chợ Rẫy / BV Tâm Anh'),
        (17, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / Bộ Y tế'),
        (17, 6, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / Bộ Y tế'),
        (18, 3, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (18, 4, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (18, 7, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / BV Chợ Rẫy'),
        (19, 17, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Tâm Anh'),
        (19, 8, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Tâm Anh'),
        (20, 18, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (20, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Da Liễu TP.HCM'),
        (21, 14, N'Tham khảo thông tin thuốc liên quan', N'WHO / Cleveland Clinic / Bộ Y tế'),
        (22, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / Bộ Y tế'),
        (23, 12, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (23, 13, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (23, 11, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / WHO / BV Chợ Rẫy / BV Quân y 175'),
        (24, 11, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Nhân dân 115 / BV Tâm Anh'),
        (25, 13, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (25, 12, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Nhân dân 115 / BV Chợ Rẫy'),
        (26, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / Viện Y Dược học Dân tộc TP.HCM'),
        (27, 16, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM'),
        (27, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Chợ Rẫy / Viện Y Dược học Dân tộc TP.HCM'),
        (28, 15, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy'),
        (28, 16, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Quân y 175 / BV Chợ Rẫy'),
        (29, 16, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM'),
        (29, 1, N'Tham khảo thông tin thuốc liên quan', N'Cleveland Clinic / BV Quân y 175 / Viện Y Dược học Dân tộc TP.HCM');
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.ReferenceLinks)
    BEGIN

        INSERT INTO dbo.ReferenceLinks (EntityType, EntityID, TenHienThi, Url, PhanLoai) VALUES
        ('Disease', 1, N'WHO – Seasonal Influenza Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/influenza-(seasonal)', N'Quốc tế'),
        ('Disease', 1, N'CDC – Respiratory Illnesses', N'https://www.cdc.gov/respiratory-viruses/index.html', N'Quốc tế'),
        ('Disease', 1, N'Cổng thông tin Bộ Y tế Việt Nam', N'https://moh.gov.vn/', N'Bộ Y tế'),
        ('Disease', 1, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 2, N'Cleveland Clinic – Sore Throat (Pharyngitis)', N'https://my.clevelandclinic.org/health/diseases/8274-sore-throat-pharyngitis', N'Quốc tế'),
        ('Disease', 2, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 2, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 3, N'WHO – Pneumonia Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/pneumonia', N'Quốc tế'),
        ('Disease', 3, N'Cleveland Clinic – Pneumonia', N'https://my.clevelandclinic.org/health/diseases/4471-pneumonia', N'Quốc tế'),
        ('Disease', 3, N'Bệnh viện Chợ Rẫy', N'https://bvchoray.vn/', N'Bệnh viện'),
        ('Disease', 4, N'WHO – Asthma Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/asthma', N'Quốc tế'),
        ('Disease', 4, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 4, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 5, N'Bệnh viện Chợ Rẫy', N'https://bvchoray.vn/', N'Bệnh viện'),
        ('Disease', 5, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 5, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 6, N'Cleveland Clinic – Allergic Rhinitis (Hay Fever)', N'https://my.clevelandclinic.org/health/diseases/8622-allergic-rhinitis-hay-fever', N'Quốc tế'),
        ('Disease', 6, N'WHO Health Topics', N'https://www.who.int/health-topics', N'Quốc tế'),
        ('Disease', 6, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 7, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 7, N'Cleveland Clinic – Laryngitis', N'https://my.clevelandclinic.org/health/diseases/22268-laryngitis', N'Quốc tế'),
        ('Disease', 8, N'WHO – Diarrhoeal Disease & Rehydration', N'https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease', N'Quốc tế'),
        ('Disease', 8, N'Cẩm nang MSD Manual – Rối loạn Tiêu hóa', N'https://www.msdmanuals.com/vi/home/digestive-disorders', N'Quốc tế'),
        ('Disease', 8, N'Cổng thông tin Bộ Y tế Việt Nam', N'https://moh.gov.vn/', N'Bộ Y tế'),
        ('Disease', 9, N'Cẩm nang MSD Manual – Rối loạn Tiêu hóa', N'https://www.msdmanuals.com/vi/home/digestive-disorders', N'Quốc tế'),
        ('Disease', 9, N'Chuyên khoa Tiêu hóa – BV Tâm Anh', N'https://tamanhhospital.vn/benh-tieu-hoa/', N'Bệnh viện'),
        ('Disease', 10, N'Chuyên khoa Tiêu hóa – BV Tâm Anh', N'https://tamanhhospital.vn/benh-tieu-hoa/', N'Bệnh viện'),
        ('Disease', 10, N'Cẩm nang MSD Manual – Rối loạn Tiêu hóa', N'https://www.msdmanuals.com/vi/home/digestive-disorders', N'Quốc tế'),
        ('Disease', 10, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 11, N'Cẩm nang MSD Manual – Rối loạn Tiêu hóa', N'https://www.msdmanuals.com/vi/home/digestive-disorders', N'Quốc tế'),
        ('Disease', 11, N'Chuyên khoa Tiêu hóa – BV Tâm Anh', N'https://tamanhhospital.vn/benh-tieu-hoa/', N'Bệnh viện'),
        ('Disease', 12, N'Bệnh viện Da Liễu TP.HCM', N'https://bvdl.org.vn/', N'Bệnh viện'),
        ('Disease', 12, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 13, N'Bệnh viện Da Liễu TP.HCM', N'https://bvdl.org.vn/', N'Bệnh viện'),
        ('Disease', 13, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 14, N'WHO – Dengue Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/dengue', N'Quốc tế'),
        ('Disease', 14, N'CDC – Diseases & Conditions', N'https://www.cdc.gov/diseasesconditions/', N'Quốc tế'),
        ('Disease', 14, N'Cổng thông tin Bộ Y tế Việt Nam', N'https://moh.gov.vn/', N'Bộ Y tế'),
        ('Disease', 15, N'WHO – Hypertension Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/hypertension', N'Quốc tế'),
        ('Disease', 15, N'Chuyên khoa Tim mạch – BV Đa khoa Tâm Anh', N'https://tamanhhospital.vn/benh-tim-mach/', N'Bệnh viện'),
        ('Disease', 16, N'Cẩm nang MSD Manual Tiếng Việt', N'https://www.msdmanuals.com/vi/', N'Quốc tế'),
        ('Disease', 16, N'Bệnh viện Chợ Rẫy', N'https://bvchoray.vn/', N'Bệnh viện'),
        ('Disease', 16, N'Bệnh viện Đa khoa Tâm Anh', N'https://tamanhhospital.vn/', N'Bệnh viện'),
        ('Disease', 17, N'Cleveland Clinic – Sinusitis', N'https://my.clevelandclinic.org/health/diseases/17701-sinusitis', N'Quốc tế'),
        ('Disease', 17, N'Cục Quản lý Khám, chữa bệnh – Bộ Y tế', N'https://kcb.vn', N'Bộ Y tế'),
        ('Disease', 18, N'WHO – COPD Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/chronic-obstructive-pulmonary-disease-(copd)', N'Quốc tế'),
        ('Disease', 18, N'Cleveland Clinic – COPD', N'https://my.clevelandclinic.org/health/diseases/8709-chronic-obstructive-pulmonary-disease-copd', N'Quốc tế'),
        ('Disease', 18, N'Bệnh viện Chợ Rẫy TP.HCM', N'https://bvchoray.vn/', N'Bệnh viện'),
        ('Disease', 19, N'Cleveland Clinic – Irritable Bowel Syndrome (IBS)', N'https://my.clevelandclinic.org/health/diseases/4342-irritable-bowel-syndrome-ibs', N'Quốc tế'),
        ('Disease', 19, N'Cleveland Clinic – Gut-Brain Interaction', N'https://my.clevelandclinic.org/health/diseases/disorders-of-gut-brain-interaction-dgbi', N'Quốc tế'),
        ('Disease', 19, N'Chuyên khoa Tiêu hóa – BV Tâm Anh', N'https://tamanhhospital.vn/benh-tieu-hoa/', N'Bệnh viện'),
        ('Disease', 20, N'Cleveland Clinic – Shingles (Herpes Zoster)', N'https://my.clevelandclinic.org/health/diseases/11036-shingles', N'Quốc tế'),
        ('Disease', 20, N'Bệnh viện Da Liễu TP.HCM', N'https://bvdl.org.vn/', N'Bệnh viện'),
        ('Disease', 21, N'WHO – Diabetes Fact Sheet', N'https://www.who.int/news-room/fact-sheets/detail/diabetes', N'Quốc tế'),
        ('Disease', 21, N'Cleveland Clinic – Type 2 Diabetes', N'https://my.clevelandclinic.org/health/diseases/21501-type-2-diabetes', N'Quốc tế'),
        ('Disease', 21, N'Cổng thông tin Bộ Y tế Việt Nam', N'https://moh.gov.vn/', N'Bộ Y tế'),
        ('Disease', 22, N'Cleveland Clinic – Iron-Deficiency Anemia', N'https://my.clevelandclinic.org/health/diseases/22824-iron-deficiency-anemia', N'Quốc tế'),
        ('Disease', 22, N'Cổng thông tin Bộ Y tế Việt Nam', N'https://moh.gov.vn/', N'Bộ Y tế'),
        ('Disease', 23, N'Cleveland Clinic – Coronary Artery Disease', N'https://my.clevelandclinic.org/health/diseases/16898-coronary-artery-disease', N'Quốc tế'),
        ('Disease', 23, N'WHO – Cardiovascular Diseases (CVDs)', N'https://www.who.int/news-room/fact-sheets/detail/cardiovascular-diseases-(cvds)', N'Quốc tế'),
        ('Disease', 23, N'Bệnh viện Chợ Rẫy TP.HCM', N'https://bvchoray.vn/', N'Bệnh viện'),
        ('Disease', 23, N'Bệnh viện Quân y 175 TP.HCM', N'https://benhvien175.vn/', N'Bệnh viện'),
        ('Disease', 24, N'Cleveland Clinic – Arrhythmia', N'https://my.clevelandclinic.org/health/diseases/16749-arrhythmia', N'Quốc tế'),
        ('Disease', 24, N'Bệnh viện Nhân dân 115 TP.HCM', N'https://benhviennhandan115.com/', N'Bệnh viện'),
        ('Disease', 24, N'Chuyên khoa Tim mạch – BV Đa khoa Tâm Anh', N'https://tamanhhospital.vn/benh-tim-mach/', N'Bệnh viện'),
        ('Disease', 25, N'Cleveland Clinic – Stroke', N'https://my.clevelandclinic.org/health/diseases/5601-stroke', N'Quốc tế'),
        ('Disease', 25, N'Bệnh viện Nhân dân 115 TP.HCM', N'https://benhviennhandan115.com/', N'Bệnh viện'),
        ('Disease', 25, N'Bệnh viện Chợ Rẫy TP.HCM', N'https://bvchoray.vn/', N'Bệnh viện'),
        -- Removed YHCT link on Stroke (Disease 25)
        ('Disease', 26, N'Cleveland Clinic – Migraine Headaches', N'https://my.clevelandclinic.org/health/diseases/5005-migraine-headaches', N'Quốc tế'),
        ('Disease', 26, N'Bệnh viện Quân y 175 TP.HCM', N'https://benhvien175.vn/', N'Bệnh viện'),
        ('Disease', 27, N'Cleveland Clinic – Osteoarthritis', N'https://my.clevelandclinic.org/health/diseases/5599-osteoarthritis', N'Quốc tế'),
        ('Disease', 27, N'Bệnh viện Chợ Rẫy TP.HCM', N'https://bvchoray.vn/', N'Bệnh viện'),
        -- Removed non-HTTPS YHCT link on Disease 27
        ('Disease', 28, N'Cleveland Clinic – Gout', N'https://my.clevelandclinic.org/health/diseases/4755-gout', N'Quốc tế'),
        ('Disease', 28, N'Bệnh viện Quân y 175 TP.HCM', N'https://benhvien175.vn/', N'Bệnh viện'),
        ('Disease', 29, N'Cleveland Clinic – Herniated Disk', N'https://my.clevelandclinic.org/health/diseases/12768-herniated-disk', N'Quốc tế'),
        ('Disease', 29, N'Bệnh viện Quân y 175 TP.HCM', N'https://benhvien175.vn/', N'Bệnh viện'),
        -- Removed non-HTTPS YHCT link on Disease 29
        ('Medicine', 1, N'Nhà thuốc FPT Long Châu – Paracetamol Stada 500mg', N'https://nhathuoclongchau.com.vn/thuoc/paracetamol-stada-500mg-10x10-32980.html', N'Nhà thuốc'),
        ('Medicine', 1, N'Nhà thuốc An Khang – Hoạt chất Paracetamol', N'https://www.nhathuocankhang.com/hoat-chat/paracetamol', N'Nhà thuốc'),
        ('Medicine', 1, N'Dược thư Quốc gia – Paracetamol (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/paracetamol', N'Dược thư VN'),
        ('Medicine', 1, N'NIH MedlinePlus – Acetaminophen (tên quốc tế của Paracetamol)', N'https://medlineplus.gov/druginfo/meds/a681004.html', N'Quốc tế'),
        ('Medicine', 2, N'DHG Pharma – Hapacol Cảm cúm (cùng nhóm hoạt chất)', N'https://dhgpharma.com.vn/vi/san-pham/giam-dau-ha-sot/hapacol-cam-cum-0', N'Hãng dược VN'),
        ('Medicine', 2, N'Nhà thuốc An Khang – Decolgen Forte UIP', N'https://www.nhathuocankhang.com/thuoc-tri-cam-cum/decolgen-forte', N'Nhà thuốc'),
        ('Medicine', 2, N'Nhà thuốc FPT Long Châu – Decolgen Forte United', N'https://nhathuoclongchau.com.vn/thuoc/decolgen-forte-united-30-x4.html', N'Nhà thuốc'),
        ('Medicine', 2, N'NIH MedlinePlus – Thành phần Paracetamol (Acetaminophen) trong Decolgen Forte', N'https://medlineplus.gov/druginfo/meds/a681004.html', N'Quốc tế'),
        ('Medicine', 2, N'NIH MedlinePlus – Thành phần Chlorpheniramine trong Decolgen Forte', N'https://medlineplus.gov/druginfo/meds/a682543.html', N'Quốc tế'),
        ('Medicine', 3, N'Dược thư Quốc gia – Acetylcystein (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/acetylcystein', N'Dược thư VN'),
        ('Medicine', 3, N'Nhà thuốc FPT Long Châu – Acetylcystein 200mg', N'https://nhathuoclongchau.com.vn/thuoc/acetylcystein-200mg-khapharco-10x10-30627.html', N'Nhà thuốc'),
        ('Medicine', 3, N'Nhà thuốc An Khang – Acetylcystein: Công dụng & lưu ý', N'https://www.nhathuocankhang.com/ban-tin-suc-khoe/acetylcystein-cong-dung-lieu-dung-va-luu-y-1588094', N'Nhà thuốc'),
        ('Medicine', 3, N'NIH MedlinePlus – Hoạt chất Acetylcysteine', N'https://medlineplus.gov/druginfo/meds/a615021.html', N'Quốc tế'),
        ('Medicine', 4, N'Dược thư Quốc gia – Salbutamol (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/salbutamol', N'Dược thư VN'),
        ('Medicine', 4, N'Nhà thuốc FPT Long Châu – Ventolin Inhaler 100mcg/liều', N'https://nhathuoclongchau.com.vn/thuoc/hon-dich-xit-ventolin-gsk-ho-tro-gian-co-tron-phe-quan-100mcglieu-1814.html', N'Nhà thuốc'),
        ('Medicine', 4, N'Nhà thuốc An Khang – Hoạt chất Salbutamol', N'https://www.nhathuocankhang.com/hoat-chat/salbutamol', N'Nhà thuốc'),
        ('Medicine', 4, N'NIH MedlinePlus – Albuterol (tên quốc tế của Salbutamol)', N'https://medlineplus.gov/druginfo/meds/a682145.html', N'Quốc tế'),
        ('Medicine', 5, N'Dược thư Quốc gia – Amoxicillin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/amoxicillin', N'Dược thư VN'),
        ('Medicine', 5, N'Nhà thuốc FPT Long Châu – Augmentin 1g', N'https://nhathuoclongchau.com.vn/thuoc/augmentin-1g-4635.html', N'Nhà thuốc'),
        ('Medicine', 5, N'Nhà thuốc An Khang – Hoạt chất Amoxicillin', N'https://www.nhathuocankhang.com/hoat-chat/amoxicillin', N'Nhà thuốc'),
        ('Medicine', 5, N'NIH MedlinePlus – Amoxicillin and Clavulanic Acid', N'https://medlineplus.gov/druginfo/meds/a685024.html', N'Quốc tế'),
        ('Medicine', 6, N'DHG Pharma – Clanoz (chứa hoạt chất Loratadine)', N'https://dhgpharma.com.vn/vi/san-pham/ho-hap/clanoz', N'Hãng dược VN'),
        ('Medicine', 6, N'Nhà thuốc FPT Long Châu – Hoạt chất Loratadine', N'https://nhathuoclongchau.com.vn/thanh-phan/loratadine', N'Nhà thuốc'),
        ('Medicine', 6, N'NIH MedlinePlus – Thành phần Loratadine trong Clarinase', N'https://medlineplus.gov/druginfo/meds/a697038.html', N'Quốc tế'),
        ('Medicine', 6, N'NIH MedlinePlus – Thành phần Pseudoephedrine trong Clarinase', N'https://medlineplus.gov/druginfo/meds/a682619.html', N'Quốc tế'),
        ('Medicine', 7, N'Dược thư Quốc gia – Bromhexin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/bromhexin', N'Dược thư VN'),
        ('Medicine', 7, N'Nhà thuốc FPT Long Châu – Bisolvon 8mg', N'https://nhathuoclongchau.com.vn/thuoc/bisolvon-8mg-4477.html', N'Nhà thuốc'),
        ('Medicine', 8, N'Nhà thuốc FPT Long Châu – Oresol 245 Domesco', N'https://nhathuoclongchau.com.vn/thuoc/oresol-245-domesco-20-goi-33612.html', N'Nhà thuốc'),
        ('Medicine', 8, N'Nhà thuốc An Khang – Hướng dẫn pha Oresol đúng cách', N'https://www.nhathuocankhang.com/ban-tin-suc-khoe/huong-dan-cach-pha-thuoc-oresol-cho-tre-em-dung-cach-1518546', N'Nhà thuốc'),
        ('Medicine', 8, N'WHO – Tài liệu bù dịch Oresol (Diarrhoeal disease)', N'https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease', N'Quốc tế'),
        ('Medicine', 9, N'DHG Pharma – Omeprazol DHG (Trang chính hãng)', N'https://dhgpharma.com.vn/vi/san-pham/tieu-hoa-gan-mat/omeprazol-dhg', N'Hãng dược VN'),
        ('Medicine', 9, N'Nhà thuốc FPT Long Châu – Omeprazol DHG 20mg (3x10)', N'https://nhathuoclongchau.com.vn/thuoc/omeprazol-20mg-dhg-3x10-19324.html', N'Nhà thuốc'),
        ('Medicine', 9, N'Nhà thuốc An Khang – Hoạt chất Omeprazole', N'https://www.nhathuocankhang.com/hoat-chat/omeprazole', N'Nhà thuốc'),
        ('Medicine', 9, N'NIH MedlinePlus – Hoạt chất Omeprazole', N'https://medlineplus.gov/druginfo/meds/a693050.html', N'Quốc tế'),
        ('Medicine', 10, N'DHG Pharma – Clanoz (Loratadin 10mg)', N'https://dhgpharma.com.vn/vi/san-pham/ho-hap/clanoz', N'Hãng dược VN'),
        ('Medicine', 10, N'Nhà thuốc FPT Long Châu – Loratadin 10mg An Thiên', N'https://nhathuoclongchau.com.vn/thuoc/a-t-loratadin-10-mg-an-thien-10-x10.html', N'Nhà thuốc'),
        ('Medicine', 10, N'NIH MedlinePlus – Hoạt chất Loratadine', N'https://medlineplus.gov/druginfo/meds/a697038.html', N'Quốc tế'),
        ('Medicine', 11, N'DHG Pharma – Apitim 5 (Amlodipin 5mg)', N'https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/apitim-5', N'Hãng dược VN'),
        ('Medicine', 11, N'Dược thư Quốc gia – Amlodipin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/amlodipin', N'Dược thư VN'),
        ('Medicine', 11, N'Nhà thuốc FPT Long Châu – Hoạt chất Amlodipine', N'https://nhathuoclongchau.com.vn/thanh-phan/amlodipine', N'Nhà thuốc'),
        ('Medicine', 11, N'NIH MedlinePlus – Hoạt chất Amlodipine', N'https://medlineplus.gov/druginfo/meds/a692044.html', N'Quốc tế'),
        ('Medicine', 12, N'DHG Pharma – Lipvar 20 (Atorvastatin 20mg)', N'https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/lipvar-20', N'Hãng dược VN'),
        ('Medicine', 12, N'Dược thư Quốc gia – Atorvastatin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/atorvastatin', N'Dược thư VN'),
        ('Medicine', 12, N'Nhà thuốc An Khang – Hoạt chất Atorvastatin', N'https://www.nhathuocankhang.com/hoat-chat/atorvastatin', N'Nhà thuốc'),
        ('Medicine', 12, N'Nhà thuốc FPT Long Châu – Hoạt chất Atorvastatin', N'https://nhathuoclongchau.com.vn/thanh-phan/atorvastatin', N'Nhà thuốc'),
        ('Medicine', 12, N'NIH MedlinePlus – Hoạt chất Atorvastatin', N'https://medlineplus.gov/druginfo/meds/a600045.html', N'Quốc tế'),
        ('Medicine', 13, N'Dược thư Quốc gia – Aspirin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/aspirin', N'Dược thư VN'),
        ('Medicine', 13, N'Nhà thuốc FPT Long Châu – Hoạt chất Acetylsalicylic acid (Aspirin)', N'https://nhathuoclongchau.com.vn/thanh-phan/acetylsalicylic-acid', N'Nhà thuốc'),
        ('Medicine', 13, N'NIH MedlinePlus – Aspirin (Acetylsalicylic acid)', N'https://medlineplus.gov/druginfo/meds/a682878.html', N'Quốc tế'),
        ('Medicine', 14, N'DHG Pharma – Glumeform 500 (Metformin 500mg)', N'https://dhgpharma.com.vn/vi/san-pham/tim-mach-dai-thao-duong/glumeform-500', N'Hãng dược VN'),
        ('Medicine', 14, N'Dược thư Quốc gia – Metformin (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/metformin', N'Dược thư VN'),
        ('Medicine', 14, N'Nhà thuốc An Khang – Hoạt chất Metformin', N'https://www.nhathuocankhang.com/hoat-chat/metformin', N'Nhà thuốc'),
        ('Medicine', 14, N'Nhà thuốc FPT Long Châu – Hoạt chất Metformin', N'https://nhathuoclongchau.com.vn/thanh-phan/metformin', N'Nhà thuốc'),
        ('Medicine', 14, N'NIH MedlinePlus – Hoạt chất Metformin', N'https://medlineplus.gov/druginfo/meds/a696005.html', N'Quốc tế'),
        ('Medicine', 15, N'DHG Pharma – Angut (Allopurinol 300mg)', N'https://dhgpharma.com.vn/vi/san-pham/co-xuong-khop/angut', N'Hãng dược VN'),
        ('Medicine', 15, N'Dược thư Quốc gia – Allopurinol (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/allopurinol', N'Dược thư VN'),
        ('Medicine', 15, N'Nhà thuốc An Khang – Hoạt chất Allopurinol', N'https://www.nhathuocankhang.com/hoat-chat/allopurinol', N'Nhà thuốc'),
        ('Medicine', 15, N'Nhà thuốc FPT Long Châu – Hoạt chất Allopurinol', N'https://nhathuoclongchau.com.vn/thanh-phan/allopurinol', N'Nhà thuốc'),
        ('Medicine', 15, N'NIH MedlinePlus – Hoạt chất Allopurinol', N'https://medlineplus.gov/druginfo/meds/a682673.html', N'Quốc tế'),
        ('Medicine', 16, N'Dược thư Quốc gia – Celecoxib (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/celecoxib', N'Dược thư VN'),
        ('Medicine', 16, N'Nhà thuốc An Khang – Hoạt chất Celecoxib', N'https://www.nhathuocankhang.com/hoat-chat/celecoxib', N'Nhà thuốc'),
        ('Medicine', 16, N'Nhà thuốc FPT Long Châu – Hoạt chất Celecoxib', N'https://nhathuoclongchau.com.vn/thanh-phan/celecoxib', N'Nhà thuốc'),
        ('Medicine', 16, N'NIH MedlinePlus – Hoạt chất Celecoxib', N'https://medlineplus.gov/druginfo/meds/a699022.html', N'Quốc tế'),
        ('Medicine', 17, N'Dược thư Quốc gia – Diosmectit / Smecta (Trung tâm Thuốc)', N'https://trungtamthuoc.com/hoat-chat/diosmectite', N'Dược thư VN'),
        ('Medicine', 17, N'WHO – Hướng dẫn xử trí tiêu chảy (Diarrhoeal disease)', N'https://www.who.int/news-room/fact-sheets/detail/diarrhoeal-disease', N'Quốc tế'),
        ('Medicine', 18, N'DHG Pharma – Medskin Clovir (Acyclovir)', N'https://dhgpharma.com.vn/vi/san-pham/da-lieu-cham-soc-sac-dep/medskin-clovir', N'Hãng dược VN'),
        ('Medicine', 18, N'Nhà thuốc An Khang – Hoạt chất Acyclovir', N'https://www.nhathuocankhang.com/hoat-chat/acyclovir', N'Nhà thuốc'),
        ('Medicine', 18, N'Nhà thuốc FPT Long Châu – Hoạt chất Acyclovir', N'https://nhathuoclongchau.com.vn/thanh-phan/acyclovir', N'Nhà thuốc'),
        ('Medicine', 18, N'NIH MedlinePlus – Hoạt chất Acyclovir', N'https://medlineplus.gov/druginfo/meds/a681045.html', N'Quốc tế');
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Doctors)
    BEGIN

        SET IDENTITY_INSERT dbo.Doctors ON;
        INSERT INTO dbo.Doctors (DoctorID, HoTen, ChuyenKhoa, ChucVu, NoiCongTac, SDTCongKhai, SoCchn, CoSoCchnCongKhai, DangRanh, IsPublished, LaBacSiAoHeThong, Nguon, LinkDatKham, LinkTraCuuCchn, NgayDoiChieu, BenhPhuHopIdsCsv) VALUES





        (1, N'TS.BS Đặng Thị Mai Khuê', N'Hô hấp', N'Bác sĩ Nội Hô hấp · Khoa Nội tổng hợp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/dang-thi-mai-khue/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '1,3,4,5,18'),
        (2, N'BS.CKII Mã Thanh Phong', N'Hô hấp', N'Trưởng Đơn vị Hô hấp · Khoa Nội tổng hợp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/ma-thanh-phong/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '1,3,4,5,18'),
        (27, N'PGS.TS.BS Trần Phan Chung Thủy', N'Hô hấp', N'Giám đốc Trung tâm Tai Mũi Họng', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/tran-phan-chung-thuy/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '2,6,7,17'),
        (28, N'ThS.BS.CKII Trương Tấn Phát', N'Hô hấp', N'Trưởng chuyên khoa Tai Mũi Họng', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/truong-tan-phat/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '2,6,7,17'),
        (5, N'ThS.BS.CKII Lê Thanh Quỳnh Ngân', N'Tiêu hóa – Gan mật', N'Trưởng khoa Nội tiêu hóa · TT Nội soi & Phẫu thuật Nội soi Tiêu hóa', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/le-thanh-quynh-ngan/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '8,9,10,11,19'),
        (30, N'TS.BS Trần Thanh Bình', N'Tiêu hóa – Gan mật', N'Bác sĩ Nội tiêu hóa · TT Nội soi & Phẫu thuật Nội soi Tiêu hóa', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/tran-thanh-binh/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '8,9,10,11,19'),
        (29, N'BS.CKII Phạm Hữu Tùng', N'Tiêu hóa – Gan mật', N'Phó Giám đốc TT Nội soi & PTNS Tiêu hóa · Trưởng khoa Nội soi tiêu hóa', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/pham-huu-tung/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '9,10,11,19'),
        (6, N'TS.BS Đỗ Minh Hùng', N'Tiêu hóa – Gan mật', N'Giám đốc TT Nội soi & Phẫu thuật Nội soi Tiêu hóa', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 0, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/do-minh-hung/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '11'),
        (7, N'TS.BS.CKII Đặng Thị Ngọc Bích', N'Da liễu', N'Trưởng chuyên khoa Da liễu – Thẩm mỹ Da', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/dang-thi-ngoc-bich/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '12,13,20'),
        (8, N'BS.CKI Võ Thị Tường Duy', N'Da liễu', N'Bác sĩ Chuyên khoa Da liễu – Thẩm mỹ Da', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 0, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/vo-thi-tuong-duy/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '12,13,20'),
        (13, N'BSNT.CKI Lê Thảo Phúc', N'Da liễu', N'Bác sĩ Chuyên khoa Da liễu – Thẩm mỹ Da', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/le-thao-phuc/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '12,13,20'),
        (9, N'BS.CKII Bùi Trọng Hợp', N'Nội tổng hợp – Truyền nhiễm', N'Chuyên gia Bệnh Truyền nhiễm · Khoa Nội tổng hợp (~40 năm kinh nghiệm)', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/bui-trong-hop/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '14'),
        (34, N'TTƯT.PGS.TS.BS Trần Quang Bính', N'Nội tổng hợp – Truyền nhiễm', N'Giám đốc Chuyên môn · Chuyên sâu Bệnh Truyền nhiễm & Bệnh Nhiệt đới', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/tran-quang-binh/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '14'),
        (10, N'BS.CKII Phạm Thị Thanh Tâm', N'Nội tổng hợp', N'Trưởng chuyên khoa Nội Tổng hợp (Cơ sở Tân Hưng) · Phó Trưởng khoa Nội Tổng hợp · Nội thận, Tim mạch – Chuyển hóa', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/pham-thi-thanh-tam/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '15,21'),
        (31, N'TS.BS Lâm Văn Hoàng', N'Nội tiết – Đái tháo đường', N'Trưởng khoa Nội tiết – Đái tháo đường', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/lam-van-hoang/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '21'),
        (24, N'BS.CKII Trương Thị Vành Khuyên', N'Nội tiết – Đái tháo đường', N'Bác sĩ Chuyên khoa Nội tiết – Đái tháo đường (>26 năm kinh nghiệm)', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/truong-thi-vanh-khuyen/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '21'),
        (32, N'BS.CKII Nguyễn Quốc Thành', N'Huyết học – Nội tổng hợp', N'Trưởng đơn vị Huyết học lâm sàng · Khoa Nội tổng hợp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/nguyen-quoc-thanh/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '22'),
        (33, N'BS.CKI Lê Thị Phương Thảo', N'Huyết học – Nội tổng hợp', N'Bác sĩ Đơn vị Huyết học lâm sàng · Khoa Nội tổng hợp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/le-thi-phuong-thao-2/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '22'),
        (11, N'PGS.TS.BS Phạm Nguyễn Vinh', N'Tim mạch', N'Giám đốc Trung tâm Tim mạch', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/pham-nguyen-vinh/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '15,23,24'),
        (12, N'TTND.GS.TS.BS Võ Thành Nhân', N'Tim mạch', N'Giám đốc TT Tim mạch Can thiệp (nguyên Trưởng khoa BV Chợ Rẫy)', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/vo-thanh-nhan/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '23'),
        (14, N'BS.CKII Huỳnh Ngọc Long', N'Tim mạch', N'Phó Giám đốc Trung tâm Tim mạch · Thông tim can thiệp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/huynh-ngoc-long/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '23'),
        (15, N'ThS.BS.CKII Huỳnh Thanh Kiều', N'Tim mạch', N'Trưởng khoa Nội Tim mạch 1 · Trung tâm Tim mạch', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/huynh-thanh-kieu/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '15,23,24'),
        -- Removed YHCT doctor ID 16
        (17, N'TS.BS Lê Văn Tuấn', N'Thần kinh – Đột quỵ', N'Chuyên gia Nội Thần kinh (từng công tác BV Chợ Rẫy, ĐH Y Dược)', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/le-van-tuan/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '16,25,26'),
        (18, N'TTƯT.TS.BS Nguyễn Thị Minh Đức', N'Thần kinh – Đột quỵ', N'Trưởng khoa Nội Thần kinh', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/nguyen-thi-minh-duc/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '16,25,26'),
        (19, N'BS.CKII Thân Thị Minh Trung', N'Thần kinh – Đột quỵ', N'Bác sĩ Khoa Nội Thần kinh', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/than-thi-minh-trung/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '16,25,26'),
        -- Removed YHCT doctor ID 20
        -- Removed YHCT doctor ID 26
        (21, N'ThS.BS Phạm Thị Xuân Thư', N'Cơ xương khớp', N'Bác sĩ Nội Cơ Xương Khớp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/pham-thi-xuan-thu/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '27,28,29'),
        (22, N'ThS.BS Nguyễn Văn Tú', N'Cơ xương khớp', N'Bác sĩ Nội Cơ Xương Khớp', N'Bệnh viện Đa khoa Tâm Anh TP.HCM', N'028 7102 6789 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'tamanhhospital.vn', N'https://tamanhhospital.vn/chuyen-gia/nguyen-van-tu/', N'https://tracuu.medinet.org.vn', N'28/11/2026', '27,28,29'),
        -- Removed YHCT doctor ID 23
        -- Removed YHCT doctor ID 3
        (35, N'PGS.TS.BS Phan Thu Phương', N'Hô hấp', N'Viện trưởng Viện Hô hấp · Chuyên sâu Hen suyễn, COPD, Viêm phổi', N'Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/75e71fce-dffb-44e6-8e08-f8bd7fc6b25f', N'https://tracuu.medinet.org.vn', N'01/12/2026', '3,4,5,18'),
        (36, N'ThS.BS Hoàng Minh', N'Hô hấp', N'Bác sĩ Khoa Hô hấp · Bệnh lý phổi & đường thở', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/hoang-minh-id-2085', N'https://tracuu.medinet.org.vn', N'01/12/2026', '1,3,4,5,18'),
        (37, N'PGS.TS.BS.CKII Lê Trần Quang Minh', N'Hô hấp', N'Giám đốc Bệnh viện · Chuyên gia đầu ngành Tai Mũi Họng', N'Bệnh viện Tai Mũi Họng TP.HCM', N'(028) 3931 7068 · (028) 3931 7381 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'taimuihongtphcm.vn', N'https://taimuihongtphcm.vn/ban-giam-doc/ts-bs-ckii-le-tran-quang-minh/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '2,6,7,17'),
        -- Removed doctor ID 38 (no individual profile URL)
        (39, N'PGS.TS.BS Võ Duy Thông', N'Tiêu hóa – Gan mật', N'Trưởng Khoa Tiêu hóa · Chuyên sâu Dạ dày, GERD, IBS & Nội soi', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/vo-duy-thong-id-1856', N'https://tracuu.medinet.org.vn', N'01/12/2026', '8,9,10,11,19'),
        -- Removed doctor ID 40 (no individual profile URL)
        (41, N'PGS.TS.BS Nguyễn Công Long', N'Tiêu hóa – Gan mật', N'Viện trưởng Viện Tiêu hóa · Chuyên gia đầu ngành Nội Tiêu hóa & Nội soi', N'Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/321a2062-6549-caaf-eeb5-4d9bb43d5ea8', N'https://tracuu.medinet.org.vn', N'01/12/2026', '9,10,11,19'),
        (42, N'BS.CKII Võ Thị Đoan Phượng', N'Da liễu', N'Trưởng khoa Lâm sàng 3 · Chuyên sâu Viêm da cơ địa, Mề đay & Zona', N'Bệnh viện Da Liễu TP.HCM', N'028 3930 8131 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdl.org.vn', N'https://benhvaynen.bvdl.org.vn/doctor/bsckii-vo-thi-doan-phuong/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '12,13,20'),
        (43, N'BS.CKII Vũ Thị Phương Thảo', N'Da liễu', N'Trưởng khoa Lâm sàng 1 · Chuyên gia bệnh da viêm mạn tính & dị ứng', N'Bệnh viện Da Liễu TP.HCM', N'028 3930 8131 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdl.org.vn', N'https://benhvaynen.bvdl.org.vn/doctor/bsckii-vu-thi-phuong-thao/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '12,13'),
        (44, N'BS.CKII Phan Vĩnh Thọ', N'Nội tổng hợp – Truyền nhiễm', N'Trưởng khoa Nhiễm D · Chuyên sâu điều trị Sốt xuất huyết Dengue', N'Bệnh viện Bệnh Nhiệt đới TP.HCM', N'1900 2115 · (028) 3923 8704 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvbnd.vn', N'https://bvbnd.vn/khoa-nhiem-d/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '14'),
        (45, N'PGS.TS.BS Nguyễn Thị Cẩm Hường', N'Nội tổng hợp – Truyền nhiễm', N'Trưởng khoa Nhiễm C · Chuyên sâu Sốt xuất huyết Dengue người lớn & truyền nhiễm', N'Bệnh viện Bệnh Nhiệt đới TP.HCM', N'1900 2115 · (028) 3923 8704 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvbnd.vn', N'https://bvbnd.vn/khoa-nhiem-c/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '14'),
        -- Removed doctor ID 46 (no individual profile URL)
        -- Removed doctor ID 47 (no individual profile URL)
        (48, N'BS.CKII Phan Quang Hòa', N'Huyết học – Nội tổng hợp', N'Trưởng khoa Bệnh máu lành tính 1 · Chuyên sâu Thiếu máu thiếu sắt', N'Viện Huyết học – Truyền máu Trung ương', N'1900 96 96 70 · (024) 3782 1895 (Tổng đài Viện)', N'Không có dữ liệu', 0, 1, 1, 0, N'vienhuyethoc.vn', N'https://vienhuyethoc.vn/chuyen_gia/bsckii-phan-quang-hoa/', N'https://tracuu.medinet.org.vn', N'01/12/2026', '22'),
        (49, N'TS.BS Nguyễn Quốc Thái', N'Tim mạch', N'Phó Viện trưởng · Trưởng khoa Tim mạch can thiệp (chuyên sâu Bệnh mạch vành)', N'Viện Tim mạch Quốc gia – Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/b5c1b3f4-8a1d-4802-9799-7c69809487ae', N'https://tracuu.medinet.org.vn', N'01/12/2026', '15,23'),
        (50, N'TS.BS Phạm Trần Linh', N'Tim mạch', N'Trưởng khoa Rối loạn nhịp & Điện sinh lý · Viện Tim mạch Quốc gia', N'Viện Tim mạch Quốc gia – Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/4f2a04ea-76d4-4925-aaf8-2129dd79acbf', N'https://tracuu.medinet.org.vn', N'01/12/2026', '24'),
        -- Removed doctor ID 51 (no individual profile URL)
        -- Removed doctor ID 52 (no individual profile URL)
        -- Removed doctor ID 53 (no individual profile URL)
        (54, N'PGS.TS.BS Cao Thanh Ngọc', N'Cơ xương khớp', N'Trưởng Khoa Nội Cơ xương khớp · Chuyên sâu Thoái hóa khớp & Bệnh Gout', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/cao-thanh-ngoc-id-1685', N'https://tracuu.medinet.org.vn', N'01/12/2026', '27,28'),
        (55, N'TS.BS Lê Hoàng Bảo', N'Nội tiết – Đái tháo đường', N'Bác sĩ Khoa Nội tiết · Quản lý & Điều trị Đái tháo đường típ 2', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/le-hoang-bao-id-137', N'https://tracuu.medinet.org.vn', N'01/12/2026', '21'),
        (56, N'ThS.BS Nguyễn Đinh Tuấn', N'Nội tiết – Đái tháo đường', N'Bác sĩ Khoa Nội tiết · Quản lý & Điều trị Đái tháo đường típ 2', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/nguyen-dinh-tuan-id-161', N'https://tracuu.medinet.org.vn', N'01/12/2026', '21'),
        (57, N'TS.BS Nguyễn Bá Thắng', N'Thần kinh – Đột quỵ', N'Trưởng TT Khoa học Thần kinh · Trưởng khoa Thần kinh (Chuyên sâu Đột quỵ)', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/nguyen-ba-thang-id-1824', N'https://tracuu.medinet.org.vn', N'01/12/2026', '25'),
        (58, N'ThS.BS Lê Thị Ngọc Sương', N'Thần kinh – Đột quỵ', N'Bác sĩ Khoa Thần kinh · Chuyên sâu Đột quỵ, Chóng mặt & Tiền đình', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/le-thi-ngoc-suong-id-1821', N'https://tracuu.medinet.org.vn', N'01/12/2026', '16,25'),
        (59, N'PGS.TS.BS Võ Hồng Khôi', N'Thần kinh – Đột quỵ', N'Viện trưởng Viện Thần kinh · Chuyên sâu Đột quỵ não, Đau đầu & Đau thần kinh tọa', N'Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/51f8d8a2-492e-e2fa-81a1-34dc6dbe1b94', N'https://tracuu.medinet.org.vn', N'01/12/2026', '16,25,26,29'),
        (60, N'TS.BS Trịnh Tiến Lực', N'Thần kinh – Đột quỵ', N'Bác sĩ Viện Thần kinh · Chuyên sâu Đột quỵ não, Đau đầu – Chóng mặt & Đau thần kinh tọa', N'Bệnh viện Bạch Mai', N'1900 888 866 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bachmai.gov.vn', N'https://bachmai.gov.vn/doi-ngu-bac-si/9c347d04-6786-177e-8482-1e17b109b64a', N'https://tracuu.medinet.org.vn', N'01/12/2026', '16,25,26,29'),
        (61, N'TS.BS Lý Xuân Quang', N'Hô hấp', N'Bác sĩ Khoa Tai Mũi Họng · Chuyên sâu Viêm xoang, Dây thanh & Amidan', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/ly-xuan-quang-id-1791', N'https://tracuu.medinet.org.vn', N'01/12/2026', '2,6,7,17'),
        (62, N'TS.BS Lê Minh Tâm', N'Hô hấp', N'Bác sĩ Khoa Tai Mũi Họng · Chuyên sâu Bệnh lý Mũi Xoang', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/le-minh-tam-id-1783', N'https://tracuu.medinet.org.vn', N'01/12/2026', '6,17'),
        (63, N'PGS.TS.BS Lê Thái Vân Thanh', N'Da liễu', N'Trưởng khoa Da liễu – Thẩm mỹ Da · Chuyên sâu Viêm da dị ứng & Mề đay', N'Bệnh viện Đại học Y Dược TP.HCM', N'1900 2827 · (028) 3855 4269 (Tổng đài BV)', N'Không có dữ liệu', 0, 1, 1, 0, N'bvdaihoc.com.vn', N'https://bvdaihoc.com.vn/bac-si/le-thai-van-thanh-id-1', N'https://tracuu.medinet.org.vn', N'01/12/2026', '12,13');
        SET IDENTITY_INSERT dbo.Doctors OFF;
    END;

    COMMIT;
    PRINT N'Đã kiểm tra và nạp xong danh mục y khoa tham khảo cho giao diện.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
GO
