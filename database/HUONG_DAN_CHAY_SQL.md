# Hướng dẫn chạy SQL cho nhánh `feature/database` (`HealthInfoDB`)

## 1. Thứ tự chạy trên máy sạch (SSMS bấm F5 hoặc `sqlcmd`)
1. `database/HealthInfoDB.sql` — Tạo CSDL `HealthInfoDB` và các bảng nền (`Users`, `AuditLogs`, `PasswordResetRequests`, danh mục cơ bản).
2. `database/04_Migrate_HealthInfoDB.sql` — Nâng cấp cấu trúc an toàn (`IF OBJECT_ID IS NULL` / `IF COL_LENGTH IS NULL`), bổ sung 7 bảng mới, cột mới và `dbo.usp_RecordLoginResult` mà **không xóa dữ liệu cũ**.
3. `database/05_Seed_Catalog_HealthInfoDB.sql` — Nạp đầy đủ danh mục chuẩn hóa (7 nhóm cơ quan, 40 triệu chứng, 111 dòng từ đồng nghĩa, 29 bệnh lý, 18 thuốc, 49 bác sĩ tại 8 bệnh viện, 145 link tham khảo HTTPS).

> **Lưu ý:** Không cần chạy chồng `database/02_Seed_HoHap.sql` nếu đã chạy `05_Seed_Catalog_HealthInfoDB.sql`, vì tệp `05` đã bao gồm đầy đủ dữ liệu nhóm Hô hấp. Tệp `02_Seed_HoHap.sql` vẫn được giữ lại cho tương thích riêng lẻ và đã được thêm sẵn `USE HealthInfoDB; GO` ở đầu file.
