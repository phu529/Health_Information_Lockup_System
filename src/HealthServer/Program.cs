using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HealthServer.Network;
using HealthShared;
using Microsoft.Extensions.Configuration;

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

            if (!KiemTraCauHinhKhoiDong(out string? loiCauHinh))
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(loiCauHinh);
                Console.ResetColor();
                Environment.ExitCode = 1;
                return;
            }

            using var shutdown = new CancellationTokenSource();

            // ---- Bước 1.3: lõi TCP đa kết nối (xem Network/ và docs/protocol.md) ----
            // 1) Bộ định tuyến lệnh: PING có sẵn; LOGIN/REGISTER nối vào bên dưới.
            //    Thành viên khác thêm lệnh mới bằng router.Register("TÊN_LỆNH", hàm).
            DatabaseHelper dbHelper;
            try
            {
                dbHelper = new DatabaseHelper();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CẤU HÌNH] Không nạp được kết nối SQL Server: {ex.Message}");
                Environment.ExitCode = 1;
                return;
            }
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
            Console.WriteLine(emailSender.IsConfigured
                ? "[Mail] Dịch vụ gửi email xác thực đã sẵn sàng."
                : "[Mail] Dịch vụ gửi email chưa được cấu hình — đang chạy chế độ thử nghiệm.");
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
            TcpServer tcpServer;
            try
            {
                tcpServer = new TcpServer(router);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TLS] Không khởi tạo được chứng chỉ máy chủ: {ex.Message}");
                Console.WriteLine("      Hãy chạy .\\setup-cert.ps1 ở thư mục gốc repo rồi build lại.");
                Environment.ExitCode = 1;
                return;
            }
            var surveyChatRepo = new SurveyChatRepository(dbHelper);
            try
            {
                await surveyChatRepo.ResetAllDoctorsBusyAsync(shutdown.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DB] Không đặt lại trạng thái mặc định Bận cho bác sĩ: {ex.Message}");
            }

            tcpServer.OnUserSessionEnded = async (uid, role, ct) =>
            {
                if (!string.Equals(role, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase))
                    return;
                if (tcpServer.CoPhienOnlineTheoUser(uid))
                    return;

                var otherDoctorUids = tcpServer.LayTatCaPhienTheoVaiTro(UserRoles.ContentAdmin)
                    .Where(p => p.UserId is int otherUid && otherUid != uid)
                    .Select(p => p.UserId!.Value)
                    .Distinct()
                    .ToList();

                bool hasOtherGeneral = false;
                foreach (int otherUid in otherDoctorUids)
                {
                    var (_, _, isTong) = await surveyChatRepo.GetDoctorSpecialtyProfileAsync(otherUid, ct).ConfigureAwait(false);
                    if (isTong)
                    {
                        hasOtherGeneral = true;
                        break;
                    }
                }

                var changedIds = await surveyChatRepo.SetDoctorBusyOnOfflineAsync(uid, hasOtherGeneral, ct).ConfigureAwait(false);
                foreach (int docId in changedIds)
                    await SurveyChatRoutes.BroadcastDoctorStatusAsync(tcpServer, docId, false, ct).ConfigureAwait(false);
            };

            var realtimePushRepo = new RealtimePushRepository(dbHelper);
            AuthRoutes.Register(
                router,
                new AuthRequestHandler(
                    serverRepository,
                    tcpServer.ThuHoiPhienTheoUser,
                    passwordResetService,
                    tcpServer.LayPhienTheoUser,
                    tcpServer.GuiThongBaoDayAsync,
                    emailSender,
                    mailQueue,
                    rateLimiter),
                async (session, ct) =>
                {
                    if (session.UserId is int uid &&
                        string.Equals(session.Role, UserRoles.ContentAdmin, StringComparison.OrdinalIgnoreCase))
                    {
                        int? generalDocId = await surveyChatRepo.SetGeneralDoctorAvailableOnLoginAsync(uid, ct).ConfigureAwait(false);
                        if (generalDocId is int gid)
                            await SurveyChatRoutes.BroadcastDoctorStatusAsync(tcpServer, gid, true, ct).ConfigureAwait(false);
                    }
                    await SurveyChatRoutes.DeliverPendingMessagesAsync(session, surveyChatRepo, ct).ConfigureAwait(false);
                    await RealtimePushRoutes.DeliverUnreadBroadcastsAsync(session, realtimePushRepo, ct).ConfigureAwait(false);
                });
            UserProfileHistoryRoutes.Register(router, serverRepository);
            SurveyChatRoutes.Register(router, surveyChatRepo, tcpServer);
            RealtimePushRoutes.Register(router, realtimePushRepo, tcpServer, dbHelper);

            var baiVietRepo = new HealthServer.Data.BaiVietRepository(dbHelper.ConnectionString);
            BaiVietRoutes.Register(router, baiVietRepo, dbHelper, tcpServer);
            var baiVietSchedulerTask = BaiVietRoutes.RunScheduledPublisherLoopAsync(baiVietRepo, tcpServer, shutdown.Token);
            AdminUserRoutes.Register(router, serverRepository, dbHelper, tcpServer, emailSender);

            var adminContentRepo = new AdminContentRepository(dbHelper);
            AdminContentRoutes.Register(router, adminContentRepo, tcpServer, realtimePushRepo);
            ReminderRoutes.Register(router, dbHelper, tcpServer);

            SessionRoutes.Register(router, tcpServer);

            // 2) Server TCP cổng 5000: mỗi client một tác vụ riêng, giữ kết nối mở.
            var tcpTask = tcpServer.StartAsync(shutdown.Token);

            _ = Task.Run(StartUdpDiscoveryListener);

            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                shutdown.Cancel();
            };
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                try { shutdown.Cancel(); } catch (ObjectDisposedException) { }
            };

            Console.WriteLine($"Server listening for UDP Broadcast on port {UDP_PORT}");
            if (Console.IsInputRedirected)
            {
                Console.WriteLine("Running in background mode (no interactive console). Press Ctrl+C or stop process to exit.");
                try
                {
                    await Task.Delay(Timeout.Infinite, shutdown.Token);
                }
                catch (OperationCanceledException) { }
            }
            else
            {
                Console.WriteLine("Press Enter or Ctrl+C to stop server...");
                _ = Task.Run(() =>
                {
                    try
                    {
                        Console.ReadLine();
                        shutdown.Cancel();
                    }
                    catch { }
                });
                try
                {
                    await Task.Delay(Timeout.Infinite, shutdown.Token);
                }
                catch (OperationCanceledException) { }
            }

            shutdown.Cancel();
            await Task.WhenAll(tcpTask, mailTask, baiVietSchedulerTask);
        }

        private static bool KiemTraCauHinhKhoiDong(out string? thongBaoLoi)
        {
            string appSettingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(appSettingsPath))
            {
                thongBaoLoi =
                    "[CHƯA CẤU HÌNH] Không tìm thấy appsettings.json tại thư mục chạy Server:\n" +
                    $"  {appSettingsPath}\n" +
                    "Cách khắc phục (chỉ làm 1 lần trên mỗi máy mới clone):\n" +
                    "  1. Sao chép src\\HealthServer\\appsettings.example.json -> src\\HealthServer\\appsettings.json\n" +
                    "  2. Mở appsettings.json kiểm tra chuỗi kết nối ConnectionStrings:HealthInfoDb phù hợp SQL Server trên máy\n" +
                    "  3. Nếu chưa có chứng chỉ TLS, chạy lệnh PowerShell: .\\setup-cert.ps1\n" +
                    "  4. Chạy lại dotnet build (hoặc Build trong Visual Studio) rồi mở HealthServer.";
                return false;
            }

            string certRelOrAbs = Path.Combine("Certs", "healthserver.pfx");
            try
            {
                using var config = new ConfigurationManager();
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: true);
                if (!string.IsNullOrWhiteSpace(config["Tls:CertPath"]))
                    certRelOrAbs = config["Tls:CertPath"]!;
            }
            catch
            {
            }

            string certPath = Path.IsPathRooted(certRelOrAbs)
                ? certRelOrAbs
                : Path.Combine(AppContext.BaseDirectory, certRelOrAbs);
            if (!File.Exists(certPath))
            {
                thongBaoLoi =
                    "[CHƯA CÓ CHỨNG CHỈ TLS] Không tìm thấy tệp chứng chỉ .pfx:\n" +
                    $"  {certPath}\n" +
                    "Cách khắc phục (chỉ làm 1 lần trên mỗi máy mới clone):\n" +
                    "  1. Mở PowerShell tại thư mục gốc repo và chạy: .\\setup-cert.ps1\n" +
                    "  2. Chạy lại dotnet build (hoặc Build trong Visual Studio) rồi mở HealthServer.";
                return false;
            }

            thongBaoLoi = null;
            return true;
        }

        private static void StartUdpDiscoveryListener()
        {
            UdpClient udpServer;
            try
            {
                udpServer = new UdpClient(UDP_PORT);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UDP] Không mở được cổng dò LAN {UDP_PORT} ({ex.Message}) — tiếp tục chạy TCP bình thường.");
                return;
            }

            using (udpServer)
            {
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
}
