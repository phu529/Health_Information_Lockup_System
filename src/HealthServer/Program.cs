using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HealthServer.Network;

namespace HealthServer
{
    internal class Program
    {
        private const int UDP_PORT = 8888;
        private const string DISCOVERY_REQUEST = "DISCOVER_HEALTH_SERVER";
        private const string DISCOVERY_RESPONSE = "HEALTH_SERVER_RESPONSE";

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("=== HEALTH SERVER IS STARTING ===");

            if (Array.Exists(args, arg => arg == "--test-db"))
            {
                var database = new DatabaseHelper();

                await using var connection = database.CreateConnection();
                await connection.OpenAsync();

                using var command = connection.CreateCommand();
                command.CommandText = "SELECT 1;";

                var result = await command.ExecuteScalarAsync();
                Console.WriteLine($"[DB] SELECT 1 = {result}");
                return;
            }

            if (args.Length == 2 && args[0] == "--test-user")
            {
                var repository = new UserRepository(new DatabaseHelper());
                var user = await repository.FindForLoginAsync(args[1]);

                Console.WriteLine(user is null
                    ? "[DB] Không tìm thấy tài khoản."
                    : $"[DB] Tìm thấy tài khoản. UserID = {user.UserId}");
                return;
            }

            if (args.Length == 1 && args[0] == "--test-register")
            {
                Console.Write("Nhập mật khẩu thử: ");
                var password = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(password))
                {
                    Console.WriteLine("Mật khẩu thử không được để trống.");
                    return;
                }

                var (saltBase64, hashBase64) = MatKhau.Tao(password);

                var repository = new UserRepository(new DatabaseHelper());
                var userId = await repository.CreateUserAsync(
                    "test_repo",
                    hashBase64,
                    saltBase64,
                    "Tài khoản thử",
                    email: "test_repo@temp.invalid");

                Console.WriteLine($"[DB] Đã tạo test_repo. UserID = {userId}");
                return;
            }

            if (args.Length == 1 && args[0] == "--test-password")
            {
                var repository = new UserRepository(new DatabaseHelper());
                var user = await repository.FindForLoginAsync("test_repo");

                if (user is null)
                {
                    Console.WriteLine("[DB] Không tìm thấy test_repo.");
                    return;
                }

                Console.Write("Nhập mật khẩu thử: ");
                var password = Console.ReadLine() ?? string.Empty;

                bool matches = MatKhau.KiemTra(password, user.Salt, user.PasswordHash, user.Iterations);
                bool loginSucceeded = await repository.RecordLoginResultAsync(user.UserId, matches);

                Console.WriteLine(loginSucceeded
                    ? "[DB] Đăng nhập thành công."
                    : "[DB] Đăng nhập bị từ chối.");
                return;
            }

            if (args.Length == 1 && args[0] == "--test-profile")
            {
                var repository = new UserRepository(new DatabaseHelper());
                var profile = await repository.GetProfileAsync(1);

                if (profile is null)
                {
                    Console.WriteLine("[DB] Không tìm thấy hồ sơ.");
                    return;
                }

                Console.WriteLine($"[DB] UserID: {profile.UserId}");
                Console.WriteLine($"Tên đăng nhập: {profile.Username}");
                Console.WriteLine($"Họ tên: {profile.FullName}");
                Console.WriteLine($"Email: {profile.Email ?? "(chưa có)"}");
                return;
            }

            if (args.Length == 1 && args[0] == "--test-update-profile")
            {
                var repository = new UserRepository(new DatabaseHelper());
                bool updated = await repository.UpdateProfileAsync(
                    userId: 1,
                    fullName: "Tài khoản thử đã cập nhật",
                    email: "test_repo@example.test");

                Console.WriteLine(updated
                    ? "[DB] Đã cập nhật hồ sơ."
                    : "[DB] Không tìm thấy hồ sơ để cập nhật.");
                return;
            }

            using var shutdown = new CancellationTokenSource();

            // ---- Bước 1.3: lõi TCP đa kết nối (xem Network/ và docs/protocol.md) ----
            // 1) Bộ định tuyến lệnh: PING có sẵn; LOGIN/REGISTER nối vào bên dưới.
            //    Thành viên khác thêm lệnh mới bằng router.Register("TÊN_LỆNH", hàm).
            var dbHelper = new DatabaseHelper();
            var serverRepository = new UserRepository(dbHelper);
            var resetRepository = new PasswordResetRepository(dbHelper);
            try
            {
                int daDon = await resetRepository.CleanupOldRequestsAsync();
                if (daDon > 0) Console.WriteLine($"[DB] Đã dọn {daDon} yêu cầu OTP cũ hơn 7 ngày.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DB] Bỏ qua dọn OTP cũ khi khởi động: {ex.Message}");
            }

            var emailSender = new SmtpEmailSender();
            var mailQueue = new MailQueue();
            var rateLimiter = new ResetRateLimiter();
            var mailWorker = new MailWorker(mailQueue, emailSender);
            var mailTask = mailWorker.RunAsync(shutdown.Token);

            var passwordResetService = new PasswordResetService(
                serverRepository,
                resetRepository,
                emailSender,
                mailQueue,
                rateLimiter);
            var router = new RequestRouter();
            var tcpServer = new TcpServer(router);
            AuthRoutes.Register(router, new AuthRequestHandler(
                serverRepository,
                tcpServer.ThuHoiPhienTheoUser,
                passwordResetService));
            UserProfileHistoryRoutes.Register(router, serverRepository);

            var adminContentRepo = new AdminContentRepository(dbHelper);
            AdminContentRoutes.Register(router, adminContentRepo);
            // 2) Server TCP cổng 5000: mỗi client một tác vụ riêng, giữ kết nối mở.
            var tcpTask = tcpServer.StartAsync(shutdown.Token);

            _ = Task.Run(StartUdpDiscoveryListener);

            Console.WriteLine($"Server listening for UDP Broadcast on port {UDP_PORT}");
            Console.WriteLine("Press Enter to stop server...");
            Console.ReadLine();

            shutdown.Cancel();
            await Task.WhenAll(tcpTask, mailTask);
        }

        private static void StartUdpDiscoveryListener()
        {
            using var udpServer = new UdpClient(UDP_PORT);
            var remoteEndpoint = new IPEndPoint(IPAddress.Any, 0);

            while (true)
            {
                try
                {
                    byte[] data = udpServer.Receive(ref remoteEndpoint);
                    string message = Encoding.UTF8.GetString(data);

                    if (message == DISCOVERY_REQUEST)
                    {
                        Console.WriteLine($"[UDP] Received discovery from: {remoteEndpoint.Address}");

                        byte[] response = Encoding.UTF8.GetBytes(DISCOVERY_RESPONSE);
                        udpServer.Send(response, response.Length, remoteEndpoint);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[UDP Error] " + ex.Message);
                }
            }
        }
    }
}