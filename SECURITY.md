# Security Policy

## Báo cáo sự cố

Không mở Issue công khai nếu phát hiện lỗi bảo mật hoặc lộ thông tin cấu hình. Hãy gửi riêng cho nhóm bảo trì repository và nêu rõ:

- Khu vực bị ảnh hưởng (ứng dụng người dùng, máy chủ, tài khoản hoặc dữ liệu sức khỏe)
- Các bước tái hiện lại lỗi
- Ảnh hưởng có thể xảy ra

Không đính kèm mật khẩu thật, mã xác minh hay dữ liệu cá nhân của người dùng khác trong báo cáo.

## Phạm vi bảo vệ của hệ thống

Hệ thống tập trung bảo vệ dữ liệu và kết nối ở các điểm sau:

- Mã hóa đường truyền dữ liệu giữa ứng dụng máy tính và máy chủ khi đăng nhập, tra cứu hay gửi thông tin
- Bảo vệ mật khẩu tài khoản khi lưu trữ và thông tin ghi nhớ đăng nhập trên máy người dùng
- Phân tách rõ quyền hạn sử dụng giữa Người dùng, Bác sĩ và Quản trị viên
- Giới hạn tần suất gửi mã xác minh qua email khi người dùng quên mật khẩu
- Bảo vệ hồ sơ sức khỏe, thông tin liên hệ khẩn cấp và lịch sử tra cứu không bị truy cập trái phép
- Kiểm soát kích thước dữ liệu gửi lên để tránh làm nghẽn hoặc treo máy chủ
