# Contributing Guide

Hướng dẫn quy trình đóng góp và kiểm thử cho nhóm phát triển **Health Information Lockup System (NT106)**.

## Quy trình nhánh & Pull Request

1. Giữ `main` luôn biên dịch sạch (`0 Error(s)`). Mọi phát triển tính năng hoặc vá lỗi thực hiện trên nhánh `feature/*` hoặc `fix/*`.
2. Mở Pull Request nhắm về `main` với mô tả ngắn gọn: tệp thay đổi, chức năng phụ trách và luồng xử lý.
3. Không sửa đè tệp thuộc phạm vi PR đang mở của thành viên khác nếu chưa thống nhất; chỉ gộp sau khi CI xanh và được thành viên liên quan kiểm tra.

## Kiểm tra cục bộ trước khi đẩy code

```powershell
# 1. Tạo chứng chỉ TLS nội bộ (chỉ cần chạy 1 lần sau khi clone)
.\setup-cert.ps1

# 2. Biên dịch toàn bộ solution & công cụ kiểm thử mạng
dotnet build Health_Information_Lockup_System.sln --nologo
dotnet build tools/TcpProbe/TcpProbe.csproj --nologo

# 3. Chạy unit test máy chủ
dotnet test src/HealthServer.Tests/HealthServer.Tests.csproj --no-build --nologo
```

Với kiểm thử giao thức tầng mạng trực tiếp (khi `HealthServer` đang chạy):

```powershell
dotnet run --project tools/TcpProbe -- 127.0.0.1 5000
```

## Quy ước cấu hình & bảo mật

- Sao chép `src/HealthServer/appsettings.example.json` thành `src/HealthServer/appsettings.json` (tệp thật nằm trong `.gitignore`).
- Mọi bản tin TCP đi qua `LfFraming` / `ClientSession.GuiAsync` (không ghi trực tiếp vào `Stream` bên ngoài khóa đồng bộ) và cập nhật đặc tả trong `docs/protocol.md` khi thêm lệnh mới.
