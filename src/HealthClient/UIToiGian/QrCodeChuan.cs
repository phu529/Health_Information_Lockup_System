using System.Text;

namespace HealthClient.UIToiGian
{
    /// <summary>
    /// Bo tao ma QR chuan ISO/IEC 18004 (Byte mode UTF-8, muc sua loi M - 15%, phien ban 1..12)
    /// khong phu thuoc thu vien ngoai, quet duoc tren ca dien thoai (iOS/Android/Zalo) va may tinh.
    /// </summary>
    internal static class QrCodeChuan
    {
        private readonly record struct ThongSoPhienBan(
            int Version,
            int TotalCodewords,
            int EcPerBlock,
            int Group1Blocks,
            int Group1DataCw,
            int Group2Blocks,
            int Group2DataCw,
            int RemainderBits);

        private static readonly ThongSoPhienBan[] BangLevelM =
        {
            new(1,  26,  10, 1, 16, 0, 0, 0),
            new(2,  44,  16, 1, 28, 0, 0, 7),
            new(3,  70,  26, 1, 44, 0, 0, 7),
            new(4,  100, 18, 2, 32, 0, 0, 7),
            new(5,  134, 24, 2, 43, 0, 0, 7),
            new(6,  172, 16, 4, 27, 0, 0, 7),
            new(7,  196, 18, 4, 31, 0, 0, 0),
            new(8,  242, 22, 2, 38, 2, 39, 0),
            new(9,  292, 22, 3, 36, 2, 37, 0),
            new(10, 346, 26, 4, 43, 1, 44, 0),
            new(11, 404, 30, 1, 50, 4, 51, 0),
            new(12, 466, 22, 6, 36, 2, 37, 0)
        };

        private static readonly int[][] BangCanLe =
        {
            Array.Empty<int>(),
            new[] { 6, 18 },
            new[] { 6, 22 },
            new[] { 6, 26 },
            new[] { 6, 30 },
            new[] { 6, 34 },
            new[] { 6, 22, 38 },
            new[] { 6, 24, 42 },
            new[] { 6, 26, 46 },
            new[] { 6, 28, 50 },
            new[] { 6, 30, 54 },
            new[] { 6, 32, 58 }
        };

        private static readonly byte[] GfExp = new byte[512];
        private static readonly byte[] GfLog = new byte[256];

        static QrCodeChuan()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                GfExp[i] = (byte)x;
                GfExp[i + 255] = (byte)x;
                GfLog[x] = (byte)i;
                x <<= 1;
                if ((x & 0x100) != 0)
                    x ^= 0x11D;
            }
        }

        public static bool[,] TaoMaTran(string? text)
        {
            byte[] utf8 = Encoding.UTF8.GetBytes(text ?? string.Empty);

            ThongSoPhienBan? chon = null;
            foreach (var v in BangLevelM)
            {
                int totalDataCw = v.Group1Blocks * v.Group1DataCw + v.Group2Blocks * v.Group2DataCw;
                int headerBits = 4 + (v.Version >= 10 ? 16 : 8);
                int needBits = headerBits + utf8.Length * 8;
                if (needBits <= totalDataCw * 8)
                {
                    chon = v;
                    break;
                }
            }

            // Neu vuot qua suc chua V12 (hiem), cat gon an toan theo V12 Level M
            ThongSoPhienBan spec = chon ?? BangLevelM[^1];
            int maxDataCw = spec.Group1Blocks * spec.Group1DataCw + spec.Group2Blocks * spec.Group2DataCw;
            int ccBits = spec.Version >= 10 ? 16 : 8;
            int maxBytes = (maxDataCw * 8 - 4 - ccBits) / 8;
            if (utf8.Length > maxBytes)
            {
                Array.Resize(ref utf8, maxBytes);
            }

            // 1) Dong goi chuoi bit che do Byte (0100)
            var bits = new List<int>(maxDataCw * 8);
            ThemBit(bits, 0b0100, 4);
            ThemBit(bits, utf8.Length, ccBits);
            foreach (byte b in utf8)
                ThemBit(bits, b, 8);

            int totalDataBits = maxDataCw * 8;
            int term = Math.Min(4, totalDataBits - bits.Count);
            ThemBit(bits, 0, term);
            while (bits.Count % 8 != 0) bits.Add(0);

            byte[] dataCw = new byte[maxDataCw];
            for (int i = 0; i < bits.Count / 8; i++)
            {
                int val = 0;
                for (int b = 0; b < 8; b++)
                    val = (val << 1) | bits[i * 8 + b];
                dataCw[i] = (byte)val;
            }

            byte[] padBytes = { 0xEC, 0x11 };
            int padIdx = 0;
            for (int i = bits.Count / 8; i < maxDataCw; i++)
            {
                dataCw[i] = padBytes[padIdx];
                padIdx ^= 1;
            }

            // 2) Chia block va tinh Reed-Solomon ECC
            int numBlocks = spec.Group1Blocks + spec.Group2Blocks;
            var dataBlocks = new byte[numBlocks][];
            var ecBlocks = new byte[numBlocks][];
            byte[] genPoly = TaoDaThucRs(spec.EcPerBlock);

            int offset = 0;
            for (int b = 0; b < numBlocks; b++)
            {
                int len = b < spec.Group1Blocks ? spec.Group1DataCw : spec.Group2DataCw;
                var blk = new byte[len];
                Array.Copy(dataCw, offset, blk, 0, len);
                offset += len;
                dataBlocks[b] = blk;
                ecBlocks[b] = TinhRs(blk, genPoly, spec.EcPerBlock);
            }

            // Dan xen cac block du lieu + ECC theo chuan ISO 18004
            var finalBits = new List<bool>(spec.TotalCodewords * 8 + spec.RemainderBits);
            int maxBlkLen = Math.Max(spec.Group1DataCw, spec.Group2Blocks > 0 ? spec.Group2DataCw : 0);
            for (int i = 0; i < maxBlkLen; i++)
            {
                for (int b = 0; b < numBlocks; b++)
                {
                    if (i < dataBlocks[b].Length)
                        ThemByteBool(finalBits, dataBlocks[b][i]);
                }
            }
            for (int i = 0; i < spec.EcPerBlock; i++)
            {
                for (int b = 0; b < numBlocks; b++)
                    ThemByteBool(finalBits, ecBlocks[b][i]);
            }
            for (int i = 0; i < spec.RemainderBits; i++)
                finalBits.Add(false);

            // 3) Dựng ma tran chuan + Finder/Timing/Alignment + chon Mask toi uu
            int size = spec.Version * 4 + 17;
            bool[,] isFunction = new bool[size, size];
            bool[,] modules = new bool[size, size];

            DatMauChucNang(spec.Version, size, modules, isFunction);
            DatDuLieuBit(size, modules, isFunction, finalBits);

            int bestMask = 0;
            int bestPenalty = int.MaxValue;
            bool[,]? bestModules = null;

            for (int mask = 0; mask < 8; mask++)
            {
                var cand = (bool[,])modules.Clone();
                ApDungMask(size, cand, isFunction, mask);
                DatThongTinDinhDang(size, cand, 0, mask); // 0 = Level M (00)
                if (spec.Version >= 7)
                    DatThongTinPhienBan(size, cand, spec.Version);

                int pen = TinhDiemPhat(size, cand);
                if (pen < bestPenalty)
                {
                    bestPenalty = pen;
                    bestMask = mask;
                    bestModules = cand;
                }
            }

            return bestModules ?? modules;
        }

        private static void ThemBit(List<int> list, int val, int count)
        {
            for (int i = count - 1; i >= 0; i--)
                list.Add((val >> i) & 1);
        }

        private static void ThemByteBool(List<bool> list, byte val)
        {
            for (int i = 7; i >= 0; i--)
                list.Add(((val >> i) & 1) != 0);
        }

        private static byte GfMul(byte a, byte b)
        {
            if (a == 0 || b == 0) return 0;
            return GfExp[GfLog[a] + GfLog[b]];
        }

        private static byte[] TaoDaThucRs(int ecCount)
        {
            byte[] poly = { 1 };
            for (int i = 0; i < ecCount; i++)
            {
                var next = new byte[poly.Length + 1];
                byte factor = GfExp[i];
                for (int j = 0; j < poly.Length; j++)
                {
                    next[j] ^= poly[j];
                    next[j + 1] ^= GfMul(poly[j], factor);
                }
                poly = next;
            }
            return poly;
        }

        private static byte[] TinhRs(byte[] data, byte[] genPoly, int ecCount)
        {
            byte[] res = new byte[ecCount];
            foreach (byte d in data)
            {
                byte factor = (byte)(d ^ res[0]);
                Buffer.BlockCopy(res, 1, res, 0, ecCount - 1);
                res[ecCount - 1] = 0;
                for (int j = 0; j < ecCount; j++)
                    res[j] ^= GfMul(genPoly[j + 1], factor);
            }
            return res;
        }

        private static void DatChucNang(int size, bool[,] m, bool[,] f, int x, int y, bool dark)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            m[y, x] = dark;
            f[y, x] = true;
        }

        private static void DatFinder(int size, bool[,] m, bool[,] f, int ox, int oy)
        {
            for (int dy = -1; dy <= 7; dy++)
            {
                for (int dx = -1; dx <= 7; dx++)
                {
                    int x = ox + dx, y = oy + dy;
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    bool onBorder = dx == 0 || dx == 6 || dy == 0 || dy == 6;
                    bool inCore = dx >= 2 && dx <= 4 && dy >= 2 && dy <= 4;
                    bool inBox = dx >= 0 && dx <= 6 && dy >= 0 && dy <= 6;
                    DatChucNang(size, m, f, x, y, inBox && (onBorder || inCore));
                }
            }
        }

        private static void DatAlignment(int size, bool[,] m, bool[,] f, int cx, int cy)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    bool dark = Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1;
                    DatChucNang(size, m, f, cx + dx, cy + dy, dark);
                }
            }
        }

        private static void DatMauChucNang(int version, int size, bool[,] m, bool[,] f)
        {
            DatFinder(size, m, f, 0, 0);
            DatFinder(size, m, f, size - 7, 0);
            DatFinder(size, m, f, 0, size - 7);

            // Timing patterns
            for (int i = 8; i < size - 8; i++)
            {
                bool dark = i % 2 == 0;
                DatChucNang(size, m, f, i, 6, dark);
                DatChucNang(size, m, f, 6, i, dark);
            }

            // Alignment patterns
            int[] centers = BangCanLe[version - 1];
            for (int iy = 0; iy < centers.Length; iy++)
            {
                for (int ix = 0; ix < centers.Length; ix++)
                {
                    bool skip = (ix == 0 && iy == 0) ||
                                (ix == centers.Length - 1 && iy == 0) ||
                                (ix == 0 && iy == centers.Length - 1);
                    if (!skip)
                        DatAlignment(size, m, f, centers[ix], centers[iy]);
                }
            }

            // Dark module & reserve format/version areas
            DatChucNang(size, m, f, 8, size - 8, true);
            for (int i = 0; i < 9; i++)
            {
                if (i != 6)
                {
                    f[8, i] = true;
                    f[i, 8] = true;
                }
            }
            for (int i = 0; i < 8; i++)
            {
                f[8, size - 1 - i] = true;
                f[size - 1 - i, 8] = true;
            }
            if (version >= 7)
            {
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < 3; x++)
                    {
                        f[y, size - 11 + x] = true;
                        f[size - 11 + x, y] = true;
                    }
            }
        }

        private static void DatDuLieuBit(int size, bool[,] m, bool[,] f, List<bool> bits)
        {
            int idx = 0;
            bool goUp = true;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int step = 0; step < size; step++)
                {
                    int y = goUp ? (size - 1 - step) : step;
                    for (int lr = 0; lr < 2; lr++)
                    {
                        int x = right - lr;
                        if (!f[y, x] && idx < bits.Count)
                        {
                            m[y, x] = bits[idx++];
                        }
                    }
                }
                goUp = !goUp;
            }
        }

        private static void ApDungMask(int size, bool[,] m, bool[,] f, int mask)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (f[y, x]) continue;
                    bool inv = mask switch
                    {
                        0 => (y + x) % 2 == 0,
                        1 => y % 2 == 0,
                        2 => x % 3 == 0,
                        3 => (y + x) % 3 == 0,
                        4 => (y / 2 + x / 3) % 2 == 0,
                        5 => ((y * x) % 2) + ((y * x) % 3) == 0,
                        6 => ((((y * x) % 2) + ((y * x) % 3)) % 2) == 0,
                        _ => ((((y + x) % 2) + ((y * x) % 3)) % 2) == 0
                    };
                    if (inv) m[y, x] = !m[y, x];
                }
            }
        }

        private static void DatThongTinDinhDang(int size, bool[,] m, int eccBits, int mask)
        {
            static bool B(int v, int idx) => ((v >> idx) & 1) != 0;

            int data = (eccBits << 3) | mask;
            int rem = data;
            for (int i = 0; i < 10; i++)
                rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
            int bits = ((data << 10) | rem) ^ 0x5412;

            // Quanh Finder tren-trai: MSB (bit 14) -> LSB (bit 0)
            for (int i = 0; i <= 5; i++) m[8, i] = B(bits, 14 - i);
            m[8, 7] = B(bits, 8);
            m[8, 8] = B(bits, 7);
            m[7, 8] = B(bits, 6);
            for (int i = 0; i <= 5; i++) m[i, 8] = B(bits, i);

            // Ban sao duoi-trai (bit 14..8) & tren-phai (bit 7..0)
            for (int i = 0; i < 7; i++) m[size - 1 - i, 8] = B(bits, 14 - i);
            for (int i = 0; i < 8; i++) m[8, size - 8 + i] = B(bits, 7 - i);
            m[size - 8, 8] = true;
        }

        private static void DatThongTinPhienBan(int size, bool[,] m, int version)
        {
            int rem = version;
            for (int i = 0; i < 12; i++)
                rem = (rem << 1) ^ (((rem >> 11) & 1) * 0x1F25);
            int bits = (version << 12) | rem;

            for (int i = 0; i < 18; i++)
            {
                bool bit = ((bits >> i) & 1) != 0;
                int a = size - 11 + i % 3;
                int b = i / 3;
                m[b, a] = bit;
                m[a, b] = bit;
            }
        }

        private static int TinhDiemPhat(int size, bool[,] m)
        {
            int penalty = 0;
            // Rule 1: 5+ cung mau lien tiep theo hang / cot
            for (int y = 0; y < size; y++)
            {
                int runX = 1, runY = 1;
                for (int x = 1; x < size; x++)
                {
                    if (m[y, x] == m[y, x - 1]) runX++;
                    else { if (runX >= 5) penalty += 3 + (runX - 5); runX = 1; }

                    if (m[x, y] == m[x - 1, y]) runY++;
                    else { if (runY >= 5) penalty += 3 + (runY - 5); runY = 1; }
                }
                if (runX >= 5) penalty += 3 + (runX - 5);
                if (runY >= 5) penalty += 3 + (runY - 5);
            }

            // Rule 2: Khoi 2x2 cung mau
            for (int y = 0; y < size - 1; y++)
                for (int x = 0; x < size - 1; x++)
                    if (m[y, x] == m[y, x + 1] && m[y, x] == m[y + 1, x] && m[y, x] == m[y + 1, x + 1])
                        penalty += 3;

            // Rule 3: Mau 1:1:3:1:1 kem 4 trang
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x <= size - 11; x++)
                {
                    if (KhopFinderPattern(m, x, y, ngang: true)) penalty += 40;
                    if (KhopFinderPattern(m, y, x, ngang: false)) penalty += 40;
                }
            }

            // Rule 4: Ty le o den quanh 50%
            int dark = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (m[y, x]) dark++;
            int pct = dark * 100 / (size * size);
            int k5 = Math.Abs(pct - 50) / 5;
            penalty += k5 * 10;

            return penalty;
        }

        private static bool KhopFinderPattern(bool[,] m, int x, int y, bool ngang)
        {
            static bool G(bool[,] mat, int px, int py, bool ng) => ng ? mat[py, px] : mat[px, py];
            int idx = ngang ? x : y;
            int fix = ngang ? y : x;
            bool a =
                G(m, idx + 0, fix, ngang) && !G(m, idx + 1, fix, ngang) &&
                G(m, idx + 2, fix, ngang) && G(m, idx + 3, fix, ngang) && G(m, idx + 4, fix, ngang) &&
                !G(m, idx + 5, fix, ngang) && G(m, idx + 6, fix, ngang) &&
                !G(m, idx + 7, fix, ngang) && !G(m, idx + 8, fix, ngang) && !G(m, idx + 9, fix, ngang) && !G(m, idx + 10, fix, ngang);
            if (a) return true;
            return !G(m, idx + 0, fix, ngang) && !G(m, idx + 1, fix, ngang) && !G(m, idx + 2, fix, ngang) && !G(m, idx + 3, fix, ngang) &&
                   G(m, idx + 4, fix, ngang) && !G(m, idx + 5, fix, ngang) &&
                   G(m, idx + 6, fix, ngang) && G(m, idx + 7, fix, ngang) && G(m, idx + 8, fix, ngang) &&
                   !G(m, idx + 9, fix, ngang) && G(m, idx + 10, fix, ngang);
        }
    }
}
