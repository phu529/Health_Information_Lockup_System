# Hướng dẫn đọc tài liệu & các tệp mới trong kho mã nguồn

Tài liệu này giải thích ngắn gọn bằng tiếng Việt công dụng của từng tệp vừa bổ sung để các thành viên nắm rõ và yên tâm rằng mã nguồn đang làm việc không bị thay đổi.

## 1. Các tệp mới bổ sung ở thư mục gốc

- **`LICENSE`**: Quy định bản quyền mã nguồn mở chuẩn MIT, cho phép dùng và chia sẻ trong phạm vi đồ án một cách hợp lệ.
- **`CODE_OF_CONDUCT.md`**: Bộ quy tắc ứng xử chung giúp GitHub hiển thị mục `Code of conduct` và giữ môi trường làm việc nhóm lịch sự, rõ ràng.
- **`SECURITY.md`**: Nêu rõ các lớp bảo vệ của đồ án và cách báo riêng khi gặp sự cố lộ thông tin thay vì đăng công khai.
- **`CONTRIBUTING.md`**: Hướng dẫn ngắn cách tạo nhánh, chạy thử trên máy và giữ nề nếp trước khi gộp bài vào nhánh chính.
- **`.editorconfig` và `.gitattributes`**: Giúp Visual Studio trên máy của các thành viên thống nhất dấu xuống dòng và bảng mã tiếng Việt khi kéo hoặc đẩy code.
- **`.github/workflows/dotnet-ci.yml` và `.github/workflows/README.md`**: Tự động kiểm tra biên dịch, unit test, công cụ mạng và tệp SQL mỗi khi có người đẩy code lên GitHub, đồng thời hiển thị trạng thái xanh/đỏ ở mục Deployments bên phải trang repo (xem giải thích riêng ở `.github/workflows/README.md`).

## 2. Tài liệu trong thư mục `docs/`

- **`protocol.md`**: Mô tả cách ứng dụng người dùng và máy chủ nói chuyện với nhau và danh sách các yêu cầu đã thống nhất.
- **`schema/diagram.sql`**: Tệp sơ đồ bảng cơ sở dữ liệu (được dọn từ thư mục cũ ở gốc vào đây cho gọn).
- **`evidence/`**: Chứa log và ghi chú minh chứng kết quả kiểm thử kết nối của nhóm.
- **`Chủ đề về Hệ thống tra cứu triệu chứng.txt`** & **`Ghi-chu-bo-sung-mat-khau-Step-1.2.md`**: Tài liệu mô tả đề tài và ghi chú bảo mật mật khẩu từ các bước đầu.
