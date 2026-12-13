# Thư mục kiểm tra tự động (GitHub Actions)

Thư mục này **không chứa mã nguồn tính năng của ứng dụng** và **không thay đổi bất kỳ tệp code nào của các thành viên**.

## Thư mục này làm gì?

Khi có thành viên đẩy code lên nhánh `main` hoặc mở Pull Request, GitHub tự mượn một máy Windows sạch để kiểm tra nhanh xem toàn bộ bài của nhóm có còn chạy ổn định hay không, rồi hiện dấu tích xanh hoặc đỏ ở mục **Deployments** bên phải trang GitHub:

1. **`.NET 10 Build`**: Khôi phục gói và biên dịch toàn bộ phần người dùng và máy chủ, bảo đảm không bị lỗi biên dịch khi gộp bài.
2. **`xUnit Server Tests`**: Chạy bộ kiểm tra tự động các chức năng nền của máy chủ.
3. **`TCP/TLS Probe`**: Biên dịch công cụ kiểm tra truyền tải mạng để bảo đảm luôn sẵn sàng đo kiểm kết nối.
4. **`SQL Schema Check`**: Kiểm tra các tệp `.sql` trong `database/` không bị rỗng, không lỗi chữ tiếng Việt và vẫn đủ bảng chính của `HealthInfoDB`.

Thành viên không cần chỉnh sửa các tệp trong thư mục này khi code phần việc của mình.
