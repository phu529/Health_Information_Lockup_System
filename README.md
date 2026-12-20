# Hệ thống Tra cứu Thông tin Sức khỏe (NT106 – Nhóm 5)

Ứng dụng máy tính Windows hỗ trợ người dùng tra cứu triệu chứng, bệnh lý, thuốc tham khảo và lưu hồ sơ sức khỏe theo mô hình **Client–Server (.NET 10, WinForms, SQL Server)**.

> **Lưu ý:** Thông tin y khoa trong ứng dụng chỉ mang tính tham khảo, không thay thế chẩn đoán hoặc chỉ định của bác sĩ.

## Cách hệ thống hoạt động

Ứng dụng gồm hai phần chạy tách biệt và trao đổi trực tiếp qua mạng (LAN, VPN hoặc Internet):

- **Ứng dụng người dùng (`HealthClient`):** Cho phép đăng ký, đăng nhập, tra cứu theo triệu chứng/tên bệnh/thuốc, xem hồ sơ sức khỏe, lịch sử tra cứu và thao tác theo từng vai trò (Người dùng, Bác sĩ, Quản trị viên).
- **Máy chủ trung tâm (`HealthServer`):** Tiếp nhận đồng thời nhiều kết nối từ người dùng, mã hóa toàn bộ dữ liệu đi qua mạng, kiểm tra quyền hạn, xử lý truy vấn tới cơ sở dữ liệu và gửi mã xác minh qua email khi người dùng quên mật khẩu.

```text
+--------------------+     Kết nối mạng có mã hóa     +--------------------+
| Ứng dụng máy tính  | <============================> |  Máy chủ trung tâm |
|   (HealthClient)   |    Tra cứu · Đăng nhập · Hồ sơ |   (HealthServer)   |
+--------------------+                                +---------+----------+
                                                                |
                         +--------------------------------------+-------------------------+
                         v                                      v                         v
               +-------------------+                  +-------------------+     +-------------------+
               |   Cơ sở dữ liệu   |                  |  Tìm máy chủ LAN  |     |   Gửi email OTP   |
               |   (SQL Server)    |                  |    (Tự động)      |     |  (Quên mật khẩu)  |
               +-------------------+                  +-------------------+     +-------------------+
```

## Công nghệ sử dụng

| Thành phần | Công nghệ / Giải pháp | Vai trò trong đồ án |
| --- | --- | --- |
| **Giao diện máy tính** | C#, .NET 10, WinForms | Giao diện người dùng, bác sĩ và quản trị viên |
| **Truyền tải mạng** | Socket TCP (cổng `5000`) kết hợp mã hóa kết nối | Truyền nhận dữ liệu nhiều máy đồng thời qua LAN / Internet |
| **Tìm máy chủ tự động** | UDP Broadcast (cổng `8888`) | Tự nhận diện địa chỉ máy chủ khi cùng mạng nội bộ |
| **Cơ sở dữ liệu** | SQL Server (`HealthInfoDB`) | Lưu tài khoản, danh mục y tế, hồ sơ và lịch sử tra cứu |
| **Xác minh & Bảo mật** | Mã hóa mật khẩu nhiều vòng, Windows bảo vệ phiên cục bộ, SMTP | Khôi phục mật khẩu bằng OTP qua email và giữ an toàn tài khoản |
| **Kiểm tra tự động** | GitHub Actions, xUnit, `TcpProbe` | Tự động kiểm tra biên dịch và đường truyền mỗi khi cập nhật code |

## Cấu trúc thư mục

```text
Health_Information_Lockup_System/
├── .github/workflows/
│   ├── dotnet-ci.yml             # Tự động build, test và kiểm tra SQL
│   └── README.md                 # Giải thích công dụng luồng kiểm tra CI
├── src/
│   ├── HealthClient/             # Ứng dụng máy tính (WinForms)
│   │   ├── Program.cs            # Điểm chạy ứng dụng, --ui và --server
│   │   ├── Network/              # Giữ kết nối mạng, mã hóa & kiểm tra IP
│   │   ├── Services/             # Gọi đăng nhập, tra cứu, hồ sơ & cấu hình
│   │   └── UIToiGian/            # Màn hình tra cứu, hồ sơ, quản trị & kết nối
│   ├── HealthServer/             # Máy chủ xử lý tập trung
│   │   ├── Program.cs            # Khởi động máy chủ, lắng nghe & dò LAN
│   │   ├── Network/              # Nhận nhiều kết nối, giữ phiên & điều phối
│   │   ├── Security/             # Băm và đối chiếu mật khẩu an toàn
│   │   ├── AuthRequestHandler.cs # Đăng ký, đăng nhập & OTP quên mật khẩu
│   │   ├── AdminContentRoutes.cs # Điều phối quản trị danh mục & phân quyền
│   │   └── UserRepository.cs     # Truy vấn tài khoản, hồ sơ với SQL Server
│   ├── HealthShared/             # Phần dùng chung Client và Server
│   │   ├── LfFraming.cs          # Đọc/ghi gói JSON chuẩn dòng, chống dính gói
│   │   ├── ProtocolConstants.cs  # Cổng mặc định, kích thước gói & thời gian chờ
│   │   └── Validation/           # Kiểm tra dữ liệu đầu vào hợp lệ
│   └── HealthServer.Tests/       # Kiểm thử tự động cho phía máy chủ
├── database/                     # Script tạo SQL HealthInfoDB & dữ liệu mẫu
├── docs/                         # Tài liệu hệ thống (xem docs/README.md)
├── tools/TcpProbe/               # Công cụ kiểm tra truyền tải mạng mã hóa
├── setup-cert.ps1                # Script tạo chứng chỉ nội bộ cho máy chủ
├── CODE_OF_CONDUCT.md            # Quy tắc ứng xử làm việc nhóm
├── CONTRIBUTING.md               # Quy trình làm nhánh, build và kiểm tra
├── SECURITY.md                   # Chính sách bảo mật của hệ thống
└── LICENSE                       # Giấy phép mã nguồn mở MIT
```

## Khởi chạy & Kiểm thử nhanh

Máy chủ trung tâm (`HealthServer` + SQL Server) được triển khai sẵn trên Microsoft Azure tại `healthvault-uit.eastasia.cloudapp.azure.com:5000` (TLS). Tùy nhu cầu sử dụng, chọn một trong ba cách sau:

### Cách 1 — Chạy ngay bản đóng gói 1 tệp `HealthClient.exe` (không cần cài .NET / SQL Server / bật Server)

1. Vào mục **Releases** bên phải repository và tải tệp **`HealthClient.exe`**.
2. Bấm mở trực tiếp `HealthClient.exe` để sử dụng qua Wi-Fi, 4G hoặc mạng bất kỳ *(không cần tự bật `HealthServer`)*.
   - Nếu Windows hiện cảnh báo SmartScreen ở lần mở đầu tiên, chọn **More info** → **Run anyway**.
3. Phân quyền tài khoản khi dùng chung máy chủ Azure:
   - **Người dùng (`User`):** tự bấm **Đăng ký** ngay trên ứng dụng bằng email của mình.
   - **Bác sĩ (`ContentAdmin`) / Quản trị viên (`SystemAdmin`):** đăng nhập bằng tài khoản được `SystemAdmin` cấp qua email (mật khẩu tạm + mã OTP 2FA gửi thẳng về hộp thư đã đăng ký).

### Cách 2 — Clone mã nguồn và chạy `HealthClient` kết nối máy chủ Azure (yêu cầu .NET 10 SDK)

Không cần cài SQL Server hay chạy `HealthServer` trên máy cá nhân:

```powershell
git clone https://github.com/phu529/Health_Information_Lockup_System.git
cd Health_Information_Lockup_System
dotnet run --project src/HealthClient
```

*(Hoặc mở `Health_Information_Lockup_System.sln` bằng Visual Studio, đặt `HealthClient` làm Startup Project và nhấn `F5`; tệp `src/HealthClient/server.txt` sẽ tự trỏ sẵn về Azure.)*

- **Xem trước giao diện không cần kết nối Server:** `dotnet run --project src/HealthClient -- --ui`

### Cách 3 — Chạy máy chủ cục bộ (dành cho phát triển offline)

1. Mở SQL Server Management Studio (SSMS) và chạy đúng thứ tự các script trong thư mục `database/`:
   - **Bước 1 — Tạo CSDL & bảng lõi:** `database/HealthInfoDB.sql`
   - **Bước 2 — Mở rộng schema (chạy nhiều lần không lỗi):** `database/HealthInfoDB_Migration_MoRong.sql`
   - **Bước 3 — Nạp dữ liệu chuyên khoa (tùy chọn, chạy sau Bước 2):**
     - `database/02_Seed_HoHap.sql`
     - `database/03_Seed_TieuHoa_GanMat.sql`
     - `database/04_Seed_DaLieu_Thuoc.sql`
     - `database/05_Seed_ToanThan_TimMach.sql`
2. Sao chép `src/HealthServer/appsettings.example.json` thành `src/HealthServer/appsettings.json` và điền thông tin kết nối SQL Server / email gửi OTP.
3. Tạo chứng chỉ bảo mật nội bộ cho máy chủ:

```powershell
.\setup-cert.ps1
```

4. Biên dịch và chạy máy chủ + ứng dụng cục bộ:

```powershell
dotnet build Health_Information_Lockup_System.sln --nologo

# Chạy máy chủ (mở sẵn trên cổng 5000 và hỗ trợ dò LAN ở cổng 8888)
dotnet run --project src/HealthServer

# Chạy ứng dụng trỏ về máy chủ cục bộ (hoặc sửa src/HealthClient/server.txt về 127.0.0.1:5000)
dotnet run --project src/HealthClient -- --server 127.0.0.1:5000
```

### Kiểm thử nhanh

```powershell
# Chạy unit test
dotnet test src/HealthServer.Tests/HealthServer.Tests.csproj --nologo

# Kiểm tra truyền tải mạng mã hóa (thay IP/DNS Azure hoặc 127.0.0.1 khi test cục bộ)
dotnet run --project tools/TcpProbe -- 127.0.0.1 5000
```

## Tài liệu chi tiết

- [Tổng hợp tài liệu & giải thích các tệp trong repo](docs/README.md)
- [Đặc tả trao đổi giữa Client và Server](docs/protocol.md)
- [Chính sách bảo mật](SECURITY.md) · [Hướng dẫn đóng góp](CONTRIBUTING.md) · [Quy tắc ứng xử](CODE_OF_CONDUCT.md)
