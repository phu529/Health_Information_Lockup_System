# Hướng dẫn chạy SQL (`HealthInfoDB`)

## Thứ tự chạy trên máy sạch (SSMS hoặc `sqlcmd`)
1. `database/HealthInfoDB.sql` — Tạo CSDL `HealthInfoDB`, 12 bảng nền (`Users`, `Categories`, `Symptoms`, `Diseases`, `DiseaseSymptoms`, `Medicines`, `DiseaseMedicines`, `HealthProfiles`, `SearchHistory`, `AuditLogs`, `Sessions`, `PasswordResetRequests`) và các thủ tục hệ thống.
2. `database/04_Migrate_HealthInfoDB.sql` — Nâng cấp cấu trúc an toàn (**không xóa bảng hay dữ liệu cũ**): bổ sung các cột mở rộng cho `Categories`, `Symptoms`, `Diseases`, `Medicines`, `HealthProfiles` và tạo 7 bảng mới (`SymptomSynonyms`, `ReferenceLinks`, `Doctors`, `QuickSurveys`, `ThongBao`, `TinNhan`, `EmergencyAlerts`).
3. Nạp dữ liệu danh mục tham khảo:
   - Chạy `database/Seed_DanhMuc_ThamKhao_UI.sql` — Nạp danh mục chuẩn hóa (7 nhóm cơ quan, 40 triệu chứng, từ đồng nghĩa, 29 bệnh, 18 thuốc, bác sĩ công khai và liên kết tham khảo).
   - Có thể chạy bổ sung `database/02_Seed_HoHap.sql` (nhóm Hô hấp) hoặc `database/05_Seed_ToanThan_TimMach.sql` (nhóm Toàn thân, Tim mạch & Truyền nhiễm); cả hai tệp đều kiểm tra chống trùng theo tên nên không gây lỗi trùng khóa.
