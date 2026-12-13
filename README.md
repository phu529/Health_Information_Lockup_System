# Health Information Lockup System

Hệ thống tra cứu triệu chứng, bệnh lý và thông tin sức khỏe theo mô hình **Client–Server (.NET 10)** sử dụng giao thức **TCP/TLS tự thiết kế**, phục vụ đồ án môn *Lập trình mạng căn bản (NT106)*.

> Thông tin y khoa trong hệ thống chỉ mang tính tham khảo, không thay thế chẩn đoán hoặc chỉ định của bác sĩ.

## Công nghệ & Kỹ thuật cốt lõi

| Thành phần | Công nghệ / Cơ chế áp dụng |
| --- | --- |
| **Desktop Client** | .NET 10, C#, WinForms (`UIToiGian`), lưu phiên đăng nhập cục bộ bằng **Windows DPAPI** |
| **Giao thức truyền tải** | **TCP cổng `5000`** bọc **TLS 1.2 / 1.3 (`SslStream`)**, hỗ trợ ghim chứng chỉ SHA-256 (`HEALTH_SERVER_CERT_THUMBPRINT`) |
| **Đóng khung & Ghép kênh** | **LF framing** (`\n`, trần `64 KiB`), chống dính gói/phân mảnh, ghép phản hồi bất đồng bộ qua `RequestId` |
| **Duy trì & Dò tìm** | **UDP Broadcast Discovery (cổng `8888`)**, TCP Keep-Alive, Heartbeat `PING` (`30s`), Server idle timeout (`90s`) |
| **Bảo mật & Xác thực** | **PBKDF2-HMAC-SHA256** (`600,000` vòng, salt `16` byte, `FixedTimeEquals`), phân quyền RBAC (`User`, `ContentAdmin`, `SystemAdmin`), Audit Log |
| **Dịch vụ nền** | Hàng đợi `MailQueue` + `MailWorker` gửi OTP khôi phục mật khẩu qua **SMTP STARTTLS** |
| **Cơ sở dữ liệu** | **SQL Server** (`HealthInfoDB`) qua `Microsoft.Data.SqlClient` |
| **Kiểm thử & CI** | `xUnit` (`HealthServer.Tests`), công cụ kiểm thử TCP/TLS `TcpProbe`, GitHub Actions (`dotnet-ci.yml`) |

## Kiến trúc hệ thống

```text
+------------------------------+
|  WinForms Client (.NET 10)   |
|  UIToiGian · DPAPI · KeepAlive|
+--------------+---------------+
               |
               | TCP 5000 · TLS 1.2/1.3 · LF JSON (<= 64 KiB)
               v
+--------------+---------------+      UDP 8888 (LAN Discovery)
|  HealthServer (.NET 10)      +----------------------------------> Broadcast / Subnet
|  TcpServer · Router · RBAC   |
+-------+--------------+-------+      SMTP STARTTLS (Async)
        |              +------------------------------------------> OTP Email Delivery
        | SqlClient
        v
+-------+----------------------+
|  SQL Server (HealthInfoDB)   |
+------------------------------+
```

## Cấu trúc thư mục

```text
Health_Information_Lockup_System/
├── .github/workflows/       # GitHub Actions CI (build solution, TcpProbe & xUnit tests)
├── src/
│   ├── HealthClient/        # Ứng dụng WinForms (UI, mạng TCP/TLS, dịch vụ cục bộ)
│   ├── HealthServer/        # Server TCP/TLS, định tuyến lệnh, RBAC, MailWorker & SQL repositories
│   ├── HealthShared/        # Hợp đồng giao thức dùng chung, LfFraming, ErrorCode, InputValidator
│   └── HealthServer.Tests/  # Kiểm thử đơn vị (xUnit)
├── database/                # Script tạo CSDL HealthInfoDB và dữ liệu mẫu theo chuyên khoa
├── docs/                    # Đặc tả giao thức (protocol.md), lược đồ CSDL và minh chứng kiểm thử
├── tools/TcpProbe/          # Công cụ CLI kiểm thử 9 kịch bản TCP/TLS (có hỗ trợ --pin SHA256)
├── setup-cert.ps1           # Script tạo chứng chỉ TLS phát triển (.pfx) cho HealthServer
├── SECURITY.md              # Chính sách bảo mật và quản lý bí mật cấu hình
└── CONTRIBUTING.md          # Quy trình nhánh, build và kiểm thử cho thành viên
```

## Khởi chạy nhanh

### 1. Chuẩn bị môi trường (chạy 1 lần sau khi clone)

1. Thực thi `database/HealthInfoDB.sql` (và các script seed cần thiết trong `database/`) trên SQL Server.
2. Sao chép `src/HealthServer/appsettings.example.json` thành `src/HealthServer/appsettings.json` (tệp này bị `.gitignore` bỏ qua) và điền chuỗi kết nối `HealthInfoDb` / cấu hình SMTP.
3. Tạo chứng chỉ TLS nội bộ cho máy chủ:

```powershell
.\setup-cert.ps1
```

### 2. Biên dịch & Chạy

```powershell
dotnet build Health_Information_Lockup_System.sln --nologo

# Khởi động Server (TCP 5000 TLS + UDP 8888)
dotnet run --project src/HealthServer

# Khởi động Client
dotnet run --project src/HealthClient
```

* Xem trước giao diện không cần Server/SQL: `dotnet run --project src/HealthClient -- --ui`
* Trỏ thẳng tới máy chủ từ xa (LAN / Tailscale / Radmin / `ngrok` / VPS): truyền `--server <host>:<port>`, đặt biến môi trường `HEALTH_SERVER_HOST` / `HEALTH_SERVER_PORT`, hoặc bấm **`Máy chủ: ... · Đổi / Kiểm tra`** ngay trên màn hình Đăng nhập.

### 3. Kiểm thử

```powershell
# Unit tests
dotnet test src/HealthServer.Tests/HealthServer.Tests.csproj --nologo

# Kiểm thử 9 kịch bản lõi TCP/TLS vào HealthServer đang chạy
dotnet run --project tools/TcpProbe -- 127.0.0.1 5000
```

## Tài liệu liên quan

- Đặc tả giao thức & danh sách lệnh: [`docs/protocol.md`](docs/protocol.md)
- Chính sách bảo mật: [`SECURITY.md`](SECURITY.md)
- Hướng dẫn đóng góp: [`CONTRIBUTING.md`](CONTRIBUTING.md)
- Giấy phép mã nguồn: [`LICENSE`](LICENSE)
