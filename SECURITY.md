# Security Policy

## Kiến trúc bảo mật hiện tại

- **Truyền tải (Transport Security):** Kết nối TCP (cổng `5000`) giữa `HealthClient` và `HealthServer` được bọc **TLS 1.2 / 1.3** (`SslStream`), chứng chỉ phát triển nội bộ đặt tại `src/HealthServer/Certs/healthserver.pfx` (tạo bằng `setup-cert.ps1`, không lưu lên Git). Client hỗ trợ ghim dấu vân tay chứng chỉ SHA-256 qua biến môi trường `HEALTH_SERVER_CERT_THUMBPRINT` (hoặc `--pin <SHA256>` trong `tools/TcpProbe`).
- **Mật khẩu & Xác thực:** Mật khẩu người dùng được băm trên Server bằng **PBKDF2-HMAC-SHA256** (`600,000` vòng lặp, salt ngẫu nhiên 16 byte) và đối chiếu hằng thời gian qua `CryptographicOperations.FixedTimeEquals`. Trên Windows Client, tùy chọn ghi nhớ đăng nhập được mã hóa bằng **Windows DPAPI** (`CryptProtectData`).
- **Khôi phục tài khoản & Tỷ lệ gửi:** Yêu cầu OTP đặt lại mật khẩu có giới hạn tần suất (`ResetRateLimiter`) và gửi bất đồng bộ qua `MailWorker`.
- **Chống tràn khung & Dữ liệu nhạy cảm:** Mọi thông điệp JSON kết thúc bằng `\n` đều bị giới hạn trần **64 KiB** (`413 PayloadTooLarge` nếu vượt ngưỡng), đồng thời giới hạn phiên im lặng sau **90 giây**.
- **Quản lý bí mật (Secret Hygiene):** Các tệp `appsettings*.json` (trừ `appsettings.example.json`), `.env*`, `*.pfx`, `*.key`, `*.secrets.json` và bản sao lưu CSDL đã được loại trừ trong `.gitignore`. Không đưa chuỗi kết nối SQL Server, mật khẩu SMTP hoặc khóa chứng chỉ lên repository.

## Báo cáo lỗ hổng / sự cố bảo mật

Khi phát hiện sự cố bảo mật hoặc rò rỉ thông tin cấu hình:

1. Không tạo Issue công khai chứa chi tiết khai thác, token, mật khẩu hay log có dữ liệu nhạy cảm.
2. Thu hồi/đổi ngay khóa hoặc mật khẩu bị ảnh hưởng (SQL Server, SMTP, `.pfx`) và thông báo trực tiếp cho nhóm bảo trì repository.
