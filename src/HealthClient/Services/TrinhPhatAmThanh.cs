using System.Media;
using System.Text;

namespace HealthClient.Services
{
    /// <summary>
    /// Trinh phat am thanh thong bao (3 tuy chon: Mac dinh Windows, Chuong he thong tich hop, Tep .wav tuy chinh)
    /// va coi xe cap cuu 115 tong hop PCM WAV trong RAM.
    /// </summary>
    public static class TrinhPhatAmThanh
    {
        public const string KieuMacDinhWindows = "MacDinhWindows";
        public const string KieuChuongHeThong = "ChuongHeThong";
        public const string KieuTepTuyChinh = "TepTuyChinh";

        // Coi xe cap cuu 115 kieu Hi-Lo (932 Hz <-> 698 Hz) luan phien 3 chu ky voi chuyen cao do muot va hoa am coi
        private static readonly Lazy<byte[]> WavCoiXeCapCuu115 = new(TaoCoiXeCapCuu115);
        private static readonly Lazy<byte[]> WavChuongThongBaoNhe = new(TaoChuongThongBaoNhe);

        private static readonly object KhoaPhat = new();
        private static readonly object KhoaDebounce = new();
        private static DateTime _lanPhatThongBaoCuoiUtc = DateTime.MinValue;

        public static void PhatThongBao(bool boQuaCapture = false)
        {
            if (boQuaCapture || !CauHinhCucBo.BatAmThanhThongBao)
                return;

            lock (KhoaDebounce)
            {
                DateTime now = DateTime.UtcNow;
                if ((now - _lanPhatThongBaoCuoiUtc).TotalMilliseconds < 850)
                    return;
                _lanPhatThongBaoCuoiUtc = now;
            }

            PhatThu(CauHinhCucBo.KieuAmThanhThongBao, CauHinhCucBo.DuongDanAmThanhTuyChinh);
        }

        public static void PhatCanhBao115(bool boQuaCapture = false)
        {
            if (boQuaCapture) return;
            if (!CauHinhCucBo.BatAmThanhThongBao && !CauHinhCucBo.LuonPhatAm115)
                return;

            PhatBufferAsync(WavCoiXeCapCuu115.Value);
        }

        public static void PhatThuCanhBao115() => PhatBufferAsync(WavCoiXeCapCuu115.Value);

        public static void PhatThu(string kieu, string? customPath = null)
        {
            if (string.Equals(kieu, KieuTepTuyChinh, StringComparison.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(customPath) && KiemTraTepWavHopLe(customPath, out _))
                {
                    string pathCopy = customPath;
                    _ = Task.Run(() =>
                    {
                        lock (KhoaPhat)
                        {
                            try
                            {
                                using var sp = new SoundPlayer(pathCopy);
                                sp.PlaySync();
                                return;
                            }
                            catch
                            {
                            }
                        }
                        PhatMacDinhWindows();
                    });
                    return;
                }
            }

            if (string.Equals(kieu, KieuChuongHeThong, StringComparison.Ordinal))
            {
                PhatBufferAsync(WavChuongThongBaoNhe.Value);
                return;
            }

            _ = Task.Run(PhatMacDinhWindows);
        }

        private static void PhatMacDinhWindows()
        {
            lock (KhoaPhat)
            {
                try
                {
                    SystemSounds.Asterisk.Play();
                }
                catch
                {
                }
            }
        }

        public static bool KiemTraTepWavHopLe(string? path, out string loi)
        {
            loi = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                loi = "Vui lòng chọn một tệp âm thanh .wav.";
                return false;
            }
            if (!File.Exists(path))
            {
                loi = "Không tìm thấy tệp âm thanh đã chọn.";
                return false;
            }
            if (!string.Equals(Path.GetExtension(path), ".wav", StringComparison.OrdinalIgnoreCase))
            {
                loi = "Chỉ hỗ trợ định dạng âm thanh .wav.";
                return false;
            }
            var fi = new FileInfo(path);
            if (fi.Length < 44 || fi.Length > 5 * 1024 * 1024)
            {
                loi = "Tệp .wav phải có dung lượng từ 44 byte đến tối đa 5 MB.";
                return false;
            }
            try
            {
                Span<byte> hdr = stackalloc byte[12];
                using var fs = File.OpenRead(path);
                if (fs.Read(hdr) < 12)
                {
                    loi = "Tệp .wav không đúng cấu trúc RIFF/WAVE.";
                    return false;
                }
                string riff = Encoding.ASCII.GetString(hdr[..4]);
                string wave = Encoding.ASCII.GetString(hdr.Slice(8, 4));
                if (riff != "RIFF" || wave != "WAVE")
                {
                    loi = "Tệp .wav không đúng phần đầu chuẩn RIFF/WAVE.";
                    return false;
                }
                return true;
            }
            catch
            {
                loi = "Không đọc được tệp âm thanh đã chọn.";
                return false;
            }
        }

        private static void PhatBufferAsync(byte[] wavBytes)
        {
            _ = Task.Run(() => PhatBufferSync(wavBytes));
        }

        private static void PhatBufferSync(byte[] wavBytes)
        {
            lock (KhoaPhat)
            {
                try
                {
                    using var ms = new MemoryStream(wavBytes, writable: false);
                    using var player = new SoundPlayer(ms);
                    player.PlaySync();
                }
                catch
                {
                }
            }
        }

        private static byte[] TaoCoiXeCapCuu115()
        {
            const int sampleRate = 44100;
            const double halfCycleSec = 0.40;
            const double cycleSec = halfCycleSec * 2.0;
            const double totalSec = cycleSec * 3.0; // 2.40s: 3 chu ky coi Hi-Lo ro rang
            const double highHz = 932.33; // A#5
            const double lowHz = 698.46;  // F5
            const double glideSec = 0.032;

            int totalSamples = (int)Math.Ceiling(totalSec * sampleRate);
            var mix = new double[totalSamples];

            double phase = 0.0;
            int fadeSamples = (int)(0.025 * sampleRate);

            for (int i = 0; i < totalSamples; i++)
            {
                double t = i / (double)sampleRate;
                double posInCycle = t % cycleSec;

                double freq;
                if (posInCycle < halfCycleSec - glideSec)
                {
                    freq = highHz;
                }
                else if (posInCycle < halfCycleSec)
                {
                    double u = (posInCycle - (halfCycleSec - glideSec)) / glideSec;
                    freq = highHz + (lowHz - highHz) * (0.5 - 0.5 * Math.Cos(Math.PI * u));
                }
                else if (posInCycle < cycleSec - glideSec)
                {
                    freq = lowHz;
                }
                else
                {
                    double u = (posInCycle - (cycleSec - glideSec)) / glideSec;
                    freq = lowHz + (highHz - lowHz) * (0.5 - 0.5 * Math.Cos(Math.PI * u));
                }

                phase += 2.0 * Math.PI * freq / sampleRate;
                if (phase > 2.0 * Math.PI) phase -= 2.0 * Math.PI;

                // Hoa am coi hoi xe cuu thuong
                double raw = Math.Sin(phase)
                           + 0.42 * Math.Sin(2.0 * phase)
                           + 0.24 * Math.Sin(3.0 * phase)
                           + 0.12 * Math.Sin(4.0 * phase);
                raw *= 0.56;

                double env = 1.0;
                if (i < fadeSamples)
                    env = i / (double)fadeSamples;
                else if (i > totalSamples - fadeSamples)
                    env = (totalSamples - i) / (double)fadeSamples;

                mix[i] = raw * env * 0.26;
            }

            int dataBytes = totalSamples * 2;
            using var ms = new MemoryStream(44 + dataBytes);
            using var bw = new BinaryWriter(ms, Encoding.ASCII);

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < totalSamples; i++)
            {
                double clamped = Math.Clamp(mix[i], -0.95, 0.95);
                bw.Write((short)(clamped * short.MaxValue));
            }

            bw.Flush();
            return ms.ToArray();
        }

        private static byte[] TaoChuongThongBaoNhe()
        {
            const int sampleRate = 44100;
            const double note1Sec = 0.11;
            const double totalSec = 0.38;
            const double freq1 = 659.25; // E5
            const double freq2 = 987.77; // B5

            int totalSamples = (int)Math.Ceiling(totalSec * sampleRate);
            var mix = new double[totalSamples];

            static void AddNote(double[] buf, int sampleRate, double startSec, double durSec, double freq, double amp)
            {
                int iStart = (int)(startSec * sampleRate);
                int len = (int)(durSec * sampleRate);
                int iEnd = Math.Min(buf.Length, iStart + len);
                int attack = Math.Max(1, (int)(0.008 * sampleRate));

                for (int i = iStart; i < iEnd; i++)
                {
                    int local = i - iStart;
                    double tLocal = local / (double)sampleRate;
                    double env = (local < attack ? local / (double)attack : 1.0) * Math.Exp(-7.5 * tLocal);
                    double wave = Math.Sin(2.0 * Math.PI * freq * tLocal) + 0.22 * Math.Sin(4.0 * Math.PI * freq * tLocal);
                    buf[i] += wave * env * amp;
                }
            }

            AddNote(mix, sampleRate, 0.0, 0.22, freq1, 0.22);
            AddNote(mix, sampleRate, note1Sec, totalSec - note1Sec, freq2, 0.24);

            int dataBytes = totalSamples * 2;
            using var ms = new MemoryStream(44 + dataBytes);
            using var bw = new BinaryWriter(ms, Encoding.ASCII);

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < totalSamples; i++)
            {
                double clamped = Math.Clamp(mix[i], -0.95, 0.95);
                bw.Write((short)(clamped * short.MaxValue));
            }

            bw.Flush();
            return ms.ToArray();
        }
    }
}
