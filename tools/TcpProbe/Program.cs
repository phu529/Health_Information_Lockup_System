using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using HealthShared;

// =====================================================================
// TCP PROBE - công cụ thử lõi TCP/TLS của Server (LAN & Internet)
//
// Cách chạy (Server phải đang chạy):
//   dotnet run --project tools\TcpProbe
//   dotnet run --project tools\TcpProbe -- 192.168.1.10 5000
//   dotnet run --project tools\TcpProbe -- 0.tcp.ap.ngrok.io:14321
//   dotnet run --project tools\TcpProbe -- 127.0.0.1 5000 --pin <SHA256>
//   dotnet run --project tools\TcpProbe -- --giu 2
// =====================================================================

Console.OutputEncoding = Encoding.UTF8;

string host = "127.0.0.1";
int port = ProtocolConstants.DefaultTcpPort;
bool useTls = !args.Any(a => string.Equals(a, "--raw", StringComparison.OrdinalIgnoreCase));
string? expectedPin = null;
int? giuSo = null;
bool hostAssigned = false;

for (int i = 0; i < args.Length; i++)
{
    string a = args[i];
    if (string.Equals(a, "--raw", StringComparison.OrdinalIgnoreCase))
        continue;

    if (string.Equals(a, "--pin", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        expectedPin = args[++i].Replace(":", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal).Trim();
        continue;
    }

    if (string.Equals(a, "--giu", StringComparison.OrdinalIgnoreCase))
    {
        giuSo = (i + 1 < args.Length && int.TryParse(args[i + 1], out int n)) ? (i++, n).Item2 : 2;
        continue;
    }

    if (a.StartsWith("--", StringComparison.Ordinal))
        continue;

    if (int.TryParse(a, out int standalonePort) && standalonePort is >= 1 and <= 65535 && hostAssigned)
    {
        port = standalonePort;
        continue;
    }

    string trimmed = a.Trim();
    if (trimmed.StartsWith("tcp://", StringComparison.OrdinalIgnoreCase))
        trimmed = trimmed["tcp://".Length..].Trim();

    int colonIdx = trimmed.LastIndexOf(':');
    if (colonIdx > 0 && trimmed.IndexOf(':') == colonIdx &&
        int.TryParse(trimmed[(colonIdx + 1)..], out int embeddedPort) && embeddedPort is >= 1 and <= 65535)
    {
        host = trimmed[..colonIdx];
        port = embeddedPort;
        hostAssigned = true;
    }
    else
    {
        host = trimmed;
        hostAssigned = true;
    }
}

if (giuSo is { } count)
{
    await GiuKetNoiAsync(host, port, count);
    return 0;
}

Console.WriteLine($"=== TCP PROBE -> {host}:{port} ({(useTls ? "TLS 1.2/1.3" : "RAW TCP")}) ===\n");
var ketQua = new List<(string Ten, bool Dat, string GhiChu)>();

await Chay("T1  PING cơ bản + xác nhận bắt tay TLS (nhận PONG, đúng RequestId)", T1_Ping);
await Chay("T2  #9 Dính gói: 3 yêu cầu trong MỘT lần ghi -> đủ 3 phản hồi, đúng thứ tự", T2_DinhGoi);
await Chay("T3  #8 Phân mảnh: 1 yêu cầu gửi từng 3 byte (cắt giữa chữ có dấu) -> ghép đúng", T3_PhanManh);
await Chay("T4  Dòng trống + kết thúc CRLF được chấp nhận", T4_DongTrongVaCrlf);
await Chay("T5  #2/#22 Hai client gửi đồng thời -> mỗi client nhận đúng phản hồi của mình", T5_HaiClient);
await Chay("T6  #21 20 client cùng lúc, mỗi client 20 yêu cầu -> không rớt, không lẫn", T6_HaiMuoiClient);
await Chay("T7  Lệnh lạ -> 404; JSON hỏng -> 400; kết nối VẪN dùng tiếp được", T7_LoiNhe);
await Chay("T8  Dòng > 64 KiB -> Server báo 413 rồi đóng kết nối", T8_QuaDai);
await Chay("T9  #14 Rớt đột ngột (RST) rồi nối lại -> Server vẫn nhận client mới", T9_RotDotNgot);

Console.WriteLine("\n--------------------------------------------------");
foreach (var (ten, dat, ghiChu) in ketQua)
    Console.WriteLine($"{(dat ? "PASS" : "FAIL")}  {ten}{(ghiChu.Length > 0 ? "  -> " + ghiChu : "")}");
int loi = ketQua.Count(k => !k.Dat);
Console.WriteLine($"\nTổng: {ketQua.Count - loi}/{ketQua.Count} đạt.");
Console.WriteLine("Với T9: mở cửa sổ Server, dòng '- ... rời đi: mất kết nối' phải xuất hiện (Server tự dọn phiên).");
return loi == 0 ? 0 : 1;

// ----------------------------------------------------------------------------
async Task Chay(string ten, Func<Task<string>> kichBan)
{
    try
    {
        string ghiChu = await kichBan();
        ketQua.Add((ten, true, ghiChu));
    }
    catch (Exception ex)
    {
        ketQua.Add((ten, false, ex.Message));
    }
}

async Task<(TcpClient C, Stream S, LfFrameReader R, string? TlsProto, string? CertSha256)> Noi()
{
    var c = new TcpClient { NoDelay = true };
    try
    {
        using var hanNoi = new CancellationTokenSource(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));
        await c.ConnectAsync(host, port, hanNoi.Token);

        if (!useTls)
        {
            NetworkStream net = c.GetStream();
            return (c, net, new LfFrameReader(net), "NONE", null);
        }

        string? actualHash = null;
        var ssl = new SslStream(
            c.GetStream(),
            leaveInnerStreamOpen: false,
            userCertificateValidationCallback: (_, cert, _, _) =>
            {
                actualHash = cert?.GetCertHashString(HashAlgorithmName.SHA256);
                if (!string.IsNullOrEmpty(expectedPin))
                    return !string.IsNullOrEmpty(actualHash) &&
                           string.Equals(actualHash, expectedPin, StringComparison.OrdinalIgnoreCase);
                return true;
            });

        using var hanTls = new CancellationTokenSource(TimeSpan.FromSeconds(ProtocolConstants.ClientConnectTimeoutSeconds));
        await ssl.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions
            {
                TargetHost = "localhost",
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
            },
            hanTls.Token);

        return (c, ssl, new LfFrameReader(ssl), ssl.SslProtocol.ToString(), actualHash);
    }
    catch
    {
        c.Dispose();
        throw;
    }
}

static string TaoPing(string id, string payload) =>
    ProtocolHelper.SerializeData(new BaseRequest { Command = CoreCommands.Ping, RequestId = id, Payload = payload });

async Task<BaseResponse> DocPhanHoi(LfFrameReader r)
{
    using var han = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    string? dong = await r.ReadLineAsync(han.Token);
    if (dong is null) throw new Exception("Server đóng kết nối khi đang chờ phản hồi");
    return ProtocolHelper.DeserializeData<BaseResponse>(dong)!;
}

static void Kiem(bool dung, string loi) { if (!dung) throw new Exception(loi); }

// ---- Các kịch bản ----
async Task<string> T1_Ping()
{
    var (c, s, r, proto, hash) = await Noi();
    using (c)
    using (s)
    {
        await LfFraming.WriteAsync(s, TaoPing("abc", "xin chao"));
        var kq = await DocPhanHoi(r);
        Kiem(kq.Status == ErrorCode.Success && kq.Message == "PONG", $"Status={kq.Status} Message={kq.Message}");
        Kiem(kq.RequestId == "abc" && kq.Payload == "xin chao", "RequestId/Payload không khớp");
        string shortHash = string.IsNullOrEmpty(hash) ? "none" : hash[..Math.Min(16, hash.Length)] + "...";
        return $"PONG ({proto}, CertSHA256={shortHash})";
    }
}

async Task<string> T2_DinhGoi()
{
    var (c, s, r, _, _) = await Noi();
    using (c)
    using (s)
    {
        byte[] goi = Encoding.UTF8.GetBytes(TaoPing("A", "1") + "\n" + TaoPing("B", "2") + "\n" + TaoPing("C", "3") + "\n");
        await s.WriteAsync(goi);
        await s.FlushAsync();
        foreach (var (id, nd) in new[] { ("A", "1"), ("B", "2"), ("C", "3") })
        {
            var kq = await DocPhanHoi(r);
            Kiem(kq.RequestId == id && kq.Payload == nd, $"Mong {id}/{nd}, nhận {kq.RequestId}/{kq.Payload}");
        }
        return "A, B, C đúng thứ tự";
    }
}

async Task<string> T3_PhanManh()
{
    const string noiDung = "Đặng Thị Hạnh bị ho, sốt 38,5°C và đau họng ✓";
    var (c, s, r, _, _) = await Noi();
    using (c)
    using (s)
    {
        string json = "{\"Command\":\"PING\",\"RequestId\":\"frag\",\"Payload\":\"" + noiDung + "\"}";
        byte[] byteJson = Encoding.UTF8.GetBytes(json + "\n");
        for (int i = 0; i < byteJson.Length; i += 3)
        {
            await s.WriteAsync(byteJson.AsMemory(i, Math.Min(3, byteJson.Length - i)));
            await s.FlushAsync();
            await Task.Delay(8);
        }
        var kq = await DocPhanHoi(r);
        Kiem(kq.RequestId == "frag", $"RequestId={kq.RequestId}");
        Kiem(kq.Payload == noiDung, $"Payload sai: '{kq.Payload}'");
        return $"{byteJson.Length} byte chia {byteJson.Length / 3 + 1} mảnh";
    }
}

async Task<string> T4_DongTrongVaCrlf()
{
    var (c, s, r, _, _) = await Noi();
    using (c)
    using (s)
    {
        await s.WriteAsync(Encoding.UTF8.GetBytes("\n\n" + TaoPing("crlf", "ok") + "\r\n"));
        await s.FlushAsync();
        var kq = await DocPhanHoi(r);
        Kiem(kq.RequestId == "crlf" && kq.Payload == "ok", "không nhận đúng phản hồi");
        return "bỏ qua dòng trống, nhận CRLF";
    }
}

async Task<string> T5_HaiClient()
{
    async Task<int> MotClient(string ten)
    {
        var (c, s, r, _, _) = await Noi();
        using (c)
        using (s)
        {
            int dung = 0;
            for (int i = 0; i < 50; i++)
            {
                string id = $"{ten}-{i}";
                await LfFraming.WriteAsync(s, TaoPing(id, "du lieu cua " + ten));
                var kq = await DocPhanHoi(r);
                if (kq.RequestId == id && kq.Payload == "du lieu cua " + ten) dung++;
            }
            return dung;
        }
    }
    var ketQuaHai = await Task.WhenAll(MotClient("X"), MotClient("Y"));
    Kiem(ketQuaHai.All(d => d == 50), $"X đúng {ketQuaHai[0]}/50, Y đúng {ketQuaHai[1]}/50");
    return "X 50/50, Y 50/50";
}

async Task<string> T6_HaiMuoiClient()
{
    async Task<int> MotClient(int so)
    {
        var (c, s, r, _, _) = await Noi();
        using (c)
        using (s)
        {
            int dung = 0;
            for (int i = 0; i < 20; i++)
            {
                string id = $"c{so}-{i}";
                await LfFraming.WriteAsync(s, TaoPing(id, id));
                var kq = await DocPhanHoi(r);
                if (kq.RequestId == id && kq.Payload == id) dung++;
            }
            return dung;
        }
    }
    var tatCa = await Task.WhenAll(Enumerable.Range(0, 20).Select(MotClient));
    Kiem(tatCa.All(d => d == 20), "có client nhận thiếu hoặc sai: " + string.Join(",", tatCa));
    return "20 client x 20 yêu cầu = 400/400";
}

async Task<string> T7_LoiNhe()
{
    var (c, s, r, _, _) = await Noi();
    using (c)
    using (s)
    {
        await LfFraming.WriteAsync(s, ProtocolHelper.SerializeData(new BaseRequest { Command = "KHONG_CO_LENH_NAY", RequestId = "x1", Payload = "" }));
        var a = await DocPhanHoi(r);
        Kiem(a.Status == ErrorCode.NotFound && a.RequestId == "x1", $"Lệnh lạ: Status={a.Status}");

        await s.WriteAsync(Encoding.UTF8.GetBytes("day khong phai json\n"));
        await s.FlushAsync();
        var b = await DocPhanHoi(r);
        Kiem(b.Status == ErrorCode.BadRequest, $"JSON hỏng: Status={b.Status}");

        await LfFraming.WriteAsync(s, TaoPing("sau-loi", "con song"));
        var d = await DocPhanHoi(r);
        Kiem(d.RequestId == "sau-loi" && d.Message == "PONG", "kết nối không dùng tiếp được sau lỗi");
        return "404, 400, rồi PING vẫn chạy";
    }
}

async Task<string> T8_QuaDai()
{
    var (c, s, r, _, _) = await Noi();
    using (c)
    using (s)
    {
        try
        {
            await s.WriteAsync(Encoding.UTF8.GetBytes(new string('a', 70_000)));
            await s.FlushAsync();
        }
        catch (IOException) { }

        var kq = await DocPhanHoi(r);
        Kiem(kq.Status == ErrorCode.PayloadTooLarge, $"Mong 413, nhận {kq.Status}");
        string? tiep = null;
        try
        {
            using var han = new CancellationTokenSource(2000);
            tiep = await r.ReadLineAsync(han.Token);
        }
        catch (IOException) { }
        Kiem(tiep is null, "Server chưa đóng kết nối sau 413");
        return "413 rồi đóng";
    }
}

async Task<string> T9_RotDotNgot()
{
    var (c1, s1, r1, _, _) = await Noi();
    await LfFraming.WriteAsync(s1, TaoPing("truoc", "x"));
    await DocPhanHoi(r1);
    c1.LingerState = new LingerOption(true, 0);   // đóng kiểu RST trước khi TLS kịp gửi close_notify
    c1.Dispose();
    try { s1.Dispose(); } catch { }
    await Task.Delay(300);

    var (c2, s2, r2, _, _) = await Noi();
    using (c2)
    using (s2)
    {
        await LfFraming.WriteAsync(s2, TaoPing("sau", "y"));
        var kq = await DocPhanHoi(r2);
        Kiem(kq.RequestId == "sau", "client mới không được phục vụ");
        return "client mới vẫn được phục vụ";
    }
}

async Task GiuKetNoiAsync(string h, int p, int so)
{
    var dsKetNoi = new List<(TcpClient C, Stream S)>();
    for (int i = 0; i < so; i++)
    {
        var (c, s, r, proto, _) = await Noi();
        await LfFraming.WriteAsync(s, TaoPing($"giu-{i + 1}", "hold"));
        await DocPhanHoi(r);
        dsKetNoi.Add((c, s));
        Console.WriteLine($"Đã mở kết nối #{i + 1} ({proto}) từ {c.Client.LocalEndPoint}");
    }
    Console.WriteLine($"\nĐang giữ {so} kết nối tới {h}:{p}. Chụp ảnh log Server (phải ghi 'đang nối: {so}').");
    Console.WriteLine("Nhấn Enter để đóng các kết nối...");
    Console.ReadLine();
    foreach (var (c, s) in dsKetNoi)
    {
        try { s.Dispose(); } catch { }
        c.Dispose();
    }
}
