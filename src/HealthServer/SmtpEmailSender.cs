using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace HealthServer;

internal sealed class SmtpEmailSender : IEmailSender
{
    private readonly string? _host;
    private readonly int _port;
    private readonly bool _enableSsl;
    private readonly string? _username;
    private readonly string? _password;
    private readonly string? _fromEmail;
    private readonly string _fromName;

    public SmtpEmailSender()
    {
        using var configuration = new ConfigurationManager();
        configuration.SetBasePath(AppContext.BaseDirectory);
        configuration.AddJsonFile("appsettings.json", optional: false);

        var section = configuration.GetSection("Smtp");
        _host = section["Host"];
        _port = int.TryParse(section["Port"], out int p) ? p : 587;
        _enableSsl = !bool.TryParse(section["EnableSsl"], out bool ssl) || ssl;
        _username = section["Username"];
        _password = section["Password"];
        _fromEmail = section["FromEmail"] ?? _username;
        _fromName = section["FromName"] ?? "Hệ thống tra cứu sức khỏe";
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_host) &&
        !string.IsNullOrWhiteSpace(_username) &&
        !string.IsNullOrWhiteSpace(_password) &&
        !string.IsNullOrWhiteSpace(_fromEmail);

    private sealed record OtpEmailTemplate(
        string NormalizedRole,
        string Subject,
        string HeaderTitle,
        string PrimaryColor,
        string AccentColor,
        string BannerBgColor,
        string BannerBorderColor,
        string OtpBgColor,
        string OtpBorderColor,
        string OtpLabel,
        string PillText,
        string PillBgColor,
        string PillBorderColor,
        string PillTextColor,
        string Headline,
        string GreetingHtml,
        string IntroHtml,
        string RoleDisplayName,
        string SecurityNoteHtml,
        string Signature,
        string BannerFileName,
        string BannerAlt);

    private static OtpEmailTemplate ResolveTemplate(string? role, string safeName)
    {
        if (string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase))
        {
            return new OtpEmailTemplate(
                NormalizedRole: "SystemAdmin",
                Subject: "Mã xác thực 2 lớp — Cổng Quản trị",
                HeaderTitle: "Cổng Quản trị Hệ thống",
                PrimaryColor: "#0F2647",
                AccentColor: "#0F2647",
                BannerBgColor: "#F1F5F9",
                BannerBorderColor: "#CBD5E1",
                OtpBgColor: "#F1F5F9",
                OtpBorderColor: "#94A3B8",
                OtpLabel: "MÃ XÁC THỰC ĐĂNG NHẬP (OTP)",
                PillText: "Xác thực 2 lớp",
                PillBgColor: "#E2E8F0",
                PillBorderColor: "#94A3B8",
                PillTextColor: "#0F2647",
                Headline: "Mã xác thực 2 lớp — Cổng Quản trị",
                GreetingHtml: "Gửi Quản trị viên,",
                IntroHtml: "Nhập mã 6 chữ số bên dưới để hoàn tất xác thực 2 lớp trước khi truy cập Cổng Quản trị Hệ thống. Mã này dùng cho phiên đăng nhập hiện tại, không dùng để đặt lại mật khẩu.",
                RoleDisplayName: "Quản trị viên hệ thống",
                SecurityNoteHtml: "<strong style=\"color:#0F172A;\">Bảo mật:</strong> Không chia sẻ mã này cho bất kỳ ai. Nếu bạn không thực hiện đăng nhập, hãy bỏ qua email này và đổi mật khẩu tài khoản.",
                Signature: "Cổng Quản trị Hệ thống",
                BannerFileName: "email_banner_admin.png",
                BannerAlt: "Minh họa Cổng Quản trị Hệ thống");
        }

        if (string.Equals(role, "ContentAdmin", StringComparison.OrdinalIgnoreCase))
        {
            return new OtpEmailTemplate(
                NormalizedRole: "ContentAdmin",
                Subject: "Mã xác thực 2 lớp — Cổng Bác sĩ",
                HeaderTitle: "Cổng Chuyên môn Y khoa",
                PrimaryColor: "#0F524C",
                AccentColor: "#0F524C",
                BannerBgColor: "#F0FDFA",
                BannerBorderColor: "#99F6E4",
                OtpBgColor: "#F0FDFA",
                OtpBorderColor: "#99F6E4",
                OtpLabel: "MÃ XÁC THỰC ĐĂNG NHẬP (OTP)",
                PillText: "Xác thực 2 lớp",
                PillBgColor: "#CCFBF1",
                PillBorderColor: "#5EEAD4",
                PillTextColor: "#0F524C",
                Headline: "Mã xác thực 2 lớp — Cổng Bác sĩ",
                GreetingHtml: "Gửi Bác sĩ,",
                IntroHtml: "Nhập mã 6 chữ số bên dưới để hoàn tất xác thực 2 lớp trước khi truy cập Cổng Bác sĩ. Mã này dùng cho phiên đăng nhập hiện tại, không dùng để đặt lại mật khẩu.",
                RoleDisplayName: "Bác sĩ biên tập y khoa",
                SecurityNoteHtml: "<strong style=\"color:#0F172A;\">Bảo mật:</strong> Không chia sẻ mã này cho bất kỳ ai. Nếu bạn không thực hiện đăng nhập, hãy bỏ qua email này và đổi mật khẩu tài khoản.",
                Signature: "Cổng Chuyên môn Y khoa",
                BannerFileName: "email_banner_doctor.png",
                BannerAlt: "Minh họa Cổng Chuyên môn Y khoa");
        }

        return new OtpEmailTemplate(
            NormalizedRole: "User",
            Subject: "Mã xác nhận đặt lại mật khẩu — Hệ thống tra cứu sức khỏe",
            HeaderTitle: "Hệ thống tra cứu sức khỏe",
            PrimaryColor: "#1F4B82",
            AccentColor: "#1F4B82",
            BannerBgColor: "#F8FAFC",
            BannerBorderColor: "#DBEAFE",
            OtpBgColor: "#F8FAFC",
            OtpBorderColor: "#CBD5E1",
            OtpLabel: "MÃ XÁC NHẬN (OTP)",
            PillText: "Đặt lại mật khẩu",
            PillBgColor: "#DBEAFE",
            PillBorderColor: "#93C5FD",
            PillTextColor: "#1F4B82",
            Headline: "Mã xác nhận đặt lại mật khẩu",
            GreetingHtml: $"Kính gửi {safeName},",
            IntroHtml: "Nhập mã 6 chữ số bên dưới vào cửa sổ Quên mật khẩu trên ứng dụng để tiếp tục đặt lại mật khẩu cho tài khoản của bạn.",
            RoleDisplayName: "Người dùng",
            SecurityNoteHtml: "<strong style=\"color:#0F172A;\">Bảo mật:</strong> Không chia sẻ mã này cho bất kỳ ai. Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này — tài khoản của bạn vẫn hoàn toàn an toàn.",
            Signature: "Hệ thống tra cứu sức khỏe",
            BannerFileName: "email_banner.png",
            BannerAlt: "Cộng đồng chăm sóc sức khỏe");
    }

    public async Task SendPasswordResetOtpAsync(string toEmail, string fullName, string otpCode, string role = "User", string username = "")
    {
        if (!IsConfigured)
        {
            // TODO: gỡ dòng fallback trước khi nộp chính thức
            Console.WriteLine($"[OTP DEV FALLBACK] To: {toEmail} | Role: {role} | OTP: {otpCode}");
            return;
        }

        string safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? "Quý người dùng" : fullName.Trim());
        string safeAccount = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(username) ? safeName : username.Trim());
        string safeOtp = WebUtility.HtmlEncode(otpCode.Trim());
        OtpEmailTemplate tpl = ResolveTemplate(role, safeName);

        string highlightBoxHtml = $$"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:{{tpl.OtpBgColor}};border:1px solid {{tpl.OtpBorderColor}};border-radius:8px;margin:0 0 18px 0;">
              <tr>
                <td align="center" style="padding:16px 16px 6px 16px;font-family:Arial,'Segoe UI',sans-serif;font-size:11px;font-weight:700;letter-spacing:0.8px;color:#475569;text-transform:uppercase;">
                  {{tpl.OtpLabel}}
                </td>
              </tr>
              <tr>
                <td align="center" style="padding:4px 16px 6px 16px;">
                  <span style="display:inline-block;font-family:Arial,Helvetica,'Segoe UI',sans-serif;font-size:32px;font-weight:700;letter-spacing:8px;color:{{tpl.PrimaryColor}};line-height:1.2;font-variant-numeric:tabular-nums;user-select:all;-webkit-user-select:all;">{{safeOtp}}</span>
                </td>
              </tr>
              <tr>
                <td align="center" style="padding:0 16px 14px 16px;font-family:Arial,'Segoe UI',sans-serif;font-size:12px;color:#64748B;">
                  Nhấp đúp (máy tính) hoặc nhấn giữ (điện thoại) để sao chép nhanh
                </td>
              </tr>
            </table>
            """;

        string detailsTableHtml = $$"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border:1px solid #E2E8F0;border-radius:8px;border-collapse:separate;border-spacing:0;overflow:hidden;margin:0 0 18px 0;">
              <tr>
                <td style="width:130px;padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Tài khoản</td>
                <td style="padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">{{safeAccount}}</td>
              </tr>
              <tr>
                <td style="width:130px;padding:10px 14px;border-bottom:1px solid #E2E8F0;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Vai trò</td>
                <td style="padding:10px 14px;border-bottom:1px solid #E2E8F0;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">{{tpl.RoleDisplayName}}</td>
              </tr>
              <tr>
                <td style="width:130px;padding:10px 14px;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Hiệu lực</td>
                <td style="padding:10px 14px;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#0F172A;">15 phút (dùng 1 lần) · tối đa 5 lần nhập sai</td>
              </tr>
            </table>
            """;

        bool includeBanner = await SendTemplatedEmailAsync(
            toEmail,
            tpl.Subject,
            tpl,
            highlightBoxHtml,
            detailsTableHtml).ConfigureAwait(false);

        Console.WriteLine($"[SMTP] Đã gửi email OTP ({tpl.NormalizedRole}) tới {toEmail} (banner={includeBanner})");
    }

    public async Task SendStaffAccountCreatedAsync(
        string toEmail,
        string fullName,
        string username,
        string initialPassword,
        string role,
        string createdBy)
    {
        if (!IsConfigured)
        {
            Console.WriteLine($"[STAFF WELCOME DEV FALLBACK] To: {toEmail} | Role: {role} | User: {username}");
            return;
        }

        bool isSysAdmin = string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase);
        string safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? username.Trim() : fullName.Trim());
        string safeUser = WebUtility.HtmlEncode(username.Trim());
        string safePass = WebUtility.HtmlEncode(initialPassword);
        string safeEmail = WebUtility.HtmlEncode(toEmail.Trim());
        string safeCreator = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(createdBy) ? "SystemAdmin" : createdBy.Trim());

        var baseTpl = ResolveTemplate(isSysAdmin ? "SystemAdmin" : "ContentAdmin", safeName);
        var tpl = baseTpl with
        {
            Subject = isSysAdmin
                ? "Cấp tài khoản mới — Cổng Quản trị Hệ thống"
                : "Cấp tài khoản mới — Cổng Chuyên môn Y khoa",
            PillText = "Cấp tài khoản mới",
            Headline = isSysAdmin
                ? "Chào mừng đến với Cổng Quản trị"
                : "Chào mừng đến với Cổng Bác sĩ",
            GreetingHtml = $"Kính gửi {safeName},",
            IntroHtml = isSysAdmin
                ? $"Tài khoản quản trị hệ thống của bạn trên <strong>Hệ thống Tra cứu Sức khỏe</strong> đã được cấp bởi <strong>{safeCreator}</strong>. Sử dụng thông tin bên dưới để đăng nhập qua màn hình chính và xác thực 2 lớp (OTP)."
                : $"Tài khoản nhân sự y khoa của bạn trên <strong>Hệ thống Tra cứu Sức khỏe</strong> đã được cấp bởi <strong>{safeCreator}</strong>. Sử dụng thông tin bên dưới để đăng nhập qua màn hình chính và xác thực 2 lớp (OTP).",
            RoleDisplayName = isSysAdmin ? "Quản trị viên hệ thống" : "Bác sĩ / Biên tập y khoa",
            SecurityNoteHtml = "<strong style=\"color:#0F172A;\">Bảo mật:</strong> Không chia sẻ tên đăng nhập và mật khẩu ban đầu này cho bất kỳ ai. Sau khi đăng nhập, bạn nên đổi mật khẩu cá nhân mới và giữ email này làm địa chỉ xác thực 2 lớp (OTP)."
        };

        string highlightBoxHtml = $$"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:{{tpl.OtpBgColor}};border:1px solid {{tpl.OtpBorderColor}};border-radius:8px;margin:0 0 18px 0;">
              <tr>
                <td style="padding:14px 18px 8px 18px;border-bottom:1px solid {{tpl.OtpBorderColor}};">
                  <div style="font-family:Arial,'Segoe UI',sans-serif;font-size:11px;font-weight:700;letter-spacing:0.6px;color:#475569;text-transform:uppercase;margin-bottom:4px;">TÊN ĐĂNG NHẬP</div>
                  <div style="font-family:'Consolas','Courier New',monospace;font-size:18px;font-weight:700;color:{{tpl.PrimaryColor}};user-select:all;-webkit-user-select:all;">{{safeUser}}</div>
                </td>
              </tr>
              <tr>
                <td style="padding:12px 18px 14px 18px;">
                  <div style="font-family:Arial,'Segoe UI',sans-serif;font-size:11px;font-weight:700;letter-spacing:0.6px;color:#475569;text-transform:uppercase;margin-bottom:4px;">MẬT KHẨU BAN ĐẦU</div>
                  <div style="font-family:'Consolas','Courier New',monospace;font-size:18px;font-weight:700;color:{{tpl.PrimaryColor}};user-select:all;-webkit-user-select:all;">{{safePass}}</div>
                  <div style="font-family:Arial,'Segoe UI',sans-serif;font-size:11.5px;color:#64748B;margin-top:6px;">Nhấp đúp (máy tính) hoặc nhấn giữ (điện thoại) vào từng ô giá trị để sao chép nhanh</div>
                </td>
              </tr>
            </table>
            """;

        string detailsTableHtml = $$"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border:1px solid #E2E8F0;border-radius:8px;border-collapse:separate;border-spacing:0;overflow:hidden;margin:0 0 18px 0;">
              <tr>
                <td style="width:130px;padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Họ và tên</td>
                <td style="padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">{{safeName}}</td>
              </tr>
              <tr>
                <td style="width:130px;padding:10px 14px;border-bottom:1px solid #E2E8F0;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Email liên kết</td>
                <td style="padding:10px 14px;border-bottom:1px solid #E2E8F0;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">{{safeEmail}}</td>
              </tr>
              <tr>
                <td style="width:130px;padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Vai trò</td>
                <td style="padding:10px 14px;border-bottom:1px solid #E2E8F0;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">{{tpl.RoleDisplayName}}</td>
              </tr>
              <tr>
                <td style="width:130px;padding:10px 14px;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;color:#64748B;">Khuyến nghị</td>
                <td style="padding:10px 14px;background-color:#F8FAFC;font-family:Arial,'Segoe UI',sans-serif;font-size:13px;font-weight:700;color:#0F172A;">Đổi mật khẩu ngay sau lần đăng nhập đầu tiên</td>
              </tr>
            </table>
            """;

        bool includeBanner = await SendTemplatedEmailAsync(
            toEmail,
            tpl.Subject,
            tpl,
            highlightBoxHtml,
            detailsTableHtml).ConfigureAwait(false);

        Console.WriteLine($"[SMTP] Đã gửi email cấp tài khoản ({tpl.NormalizedRole}) tới {toEmail} (banner={includeBanner})");
    }

    private async Task<bool> SendTemplatedEmailAsync(
        string toEmail,
        string subject,
        OtpEmailTemplate tpl,
        string highlightBoxHtml,
        string detailsTableHtml)
    {
        string bannerPath = Path.Combine(AppContext.BaseDirectory, "Assets", tpl.BannerFileName);
        bool includeBanner = File.Exists(bannerPath);

        string illustrationHtml = includeBanner
            ? $$"""
              <tr>
                <td align="center" style="padding:18px 28px 6px 28px;background-color:#FFFFFF;">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:{{tpl.BannerBgColor}};border:1px solid {{tpl.BannerBorderColor}};border-radius:10px;overflow:hidden;">
                    <tr>
                      <td align="center" style="padding:10px 16px;">
                        <img src="cid:health_banner" alt="{{WebUtility.HtmlEncode(tpl.BannerAlt)}}" width="490" style="display:block;width:100%;max-width:490px;height:auto;border:0;" />
                      </td>
                    </tr>
                  </table>
                </td>
              </tr>
              """
            : string.Empty;

        string htmlBody = $$"""
            <!DOCTYPE html>
            <html lang="vi">
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            </head>
            <body style="margin:0;padding:0;background-color:#F1F5F9;font-family:Arial,'Segoe UI',Roboto,Helvetica,sans-serif;color:#111827;-webkit-font-smoothing:antialiased;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F1F5F9;padding:28px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:580px;background-color:#FFFFFF;border:1px solid #E2E8F0;border-top:3px solid {{tpl.AccentColor}};border-radius:4px;">
                      <!-- Header -->
                      <tr>
                        <td style="padding:16px 28px;border-bottom:1px solid #E2E8F0;">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td valign="middle">
                                <table role="presentation" cellspacing="0" cellpadding="0">
                                  <tr>
                                    <td style="width:24px;height:24px;background-color:{{tpl.PrimaryColor}};border-radius:5px;text-align:center;vertical-align:middle;font-family:Arial,sans-serif;font-size:16px;font-weight:700;color:#FFFFFF;line-height:24px;">+</td>
                                    <td style="padding-left:10px;font-family:Arial,'Segoe UI',sans-serif;font-size:14px;font-weight:700;color:#0F172A;">{{tpl.HeaderTitle}}</td>
                                  </tr>
                                </table>
                              </td>
                              <td align="right" valign="middle">
                                <span style="display:inline-block;padding:4px 12px;background-color:{{tpl.PillBgColor}};border:1px solid {{tpl.PillBorderColor}};color:{{tpl.PillTextColor}};border-radius:999px;font-family:Arial,'Segoe UI',sans-serif;font-size:11.5px;font-weight:700;white-space:nowrap;">{{tpl.PillText}}</span>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      {{illustrationHtml}}

                      <!-- Body -->
                      <tr>
                        <td style="padding:20px 28px 24px 28px;">
                          <h1 style="margin:0 0 12px 0;font-family:Arial,'Segoe UI',sans-serif;font-size:20px;line-height:1.35;font-weight:700;color:#0F172A;">{{tpl.Headline}}</h1>

                          <p style="margin:0 0 8px 0;font-family:Arial,'Segoe UI',sans-serif;font-size:14px;line-height:1.65;font-weight:700;color:#0F172A;">
                            {{tpl.GreetingHtml}}
                          </p>
                          <p style="margin:0 0 18px 0;font-family:Arial,'Segoe UI',sans-serif;font-size:13.5px;line-height:1.65;color:#374151;">
                            {{tpl.IntroHtml}}
                          </p>

                          {{highlightBoxHtml}}

                          {{detailsTableHtml}}

                          <!-- Security Note -->
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;border-left:3px solid {{tpl.PrimaryColor}};margin:0 0 18px 0;">
                            <tr>
                              <td style="padding:10px 14px;font-family:Arial,'Segoe UI',sans-serif;font-size:12.5px;line-height:1.6;color:#475569;">
                                {{tpl.SecurityNoteHtml}}
                              </td>
                            </tr>
                          </table>

                          <!-- Closing -->
                          <p style="margin:0;font-family:Arial,'Segoe UI',sans-serif;font-size:14px;font-weight:700;line-height:1.5;color:{{tpl.PrimaryColor}};">
                            {{tpl.Signature}}
                          </p>
                        </td>
                      </tr>

                      <!-- Footer -->
                      <tr>
                        <td style="padding:12px 28px;border-top:1px solid #E2E8F0;background-color:#F8FAFC;text-align:center;">
                          <div style="font-family:Arial,'Segoe UI',sans-serif;font-size:11.5px;color:#64748B;">Email bảo mật tự động · Vui lòng không trả lời thư này.</div>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        using var message = new MailMessage
        {
            From = new MailAddress(_fromEmail!, _fromName, Encoding.UTF8),
            Subject = subject,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        var htmlView = AlternateView.CreateAlternateViewFromString(htmlBody, Encoding.UTF8, MediaTypeNames.Text.Html);
        if (includeBanner)
        {
            var inlineBanner = new LinkedResource(bannerPath, MediaTypeNames.Image.Png)
            {
                ContentId = "health_banner",
                TransferEncoding = TransferEncoding.Base64
            };
            htmlView.LinkedResources.Add(inlineBanner);
        }
        message.AlternateViews.Add(htmlView);

        using var client = new SmtpClient(_host, _port)
        {
            EnableSsl = _enableSsl,
            Credentials = new NetworkCredential(_username, _password)
        };

        await client.SendMailAsync(message).ConfigureAwait(false);
        return includeBanner;
    }
}
