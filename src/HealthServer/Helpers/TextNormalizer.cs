using System.Globalization;
using System.Text;

namespace HealthServer.Helpers
{
    public static class TextNormalizer
    {
        /// <summary>
        /// Chuẩn hóa chuỗi về Unicode NFC, trim khoảng trắng thừa và viết thường.
        /// </summary>
        public static string NormalizeNfc(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return input.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        /// <summary>
        /// Chuyển chuỗi tiếng Việt có dấu sang không dấu (hỗ trợ chuẩn cả đ/Đ).
        /// </summary>
        public static string RemoveDiacritics(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string nfc = NormalizeNfc(input);
            string decomposed = nfc.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);

            foreach (char c in decomposed)
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (category != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c switch
                    {
                        'đ' => 'd',
                        'Đ' => 'D',
                        _ => c
                    });
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// Tách danh sách triệu chứng/từ khóa, chuẩn hóa NFC và loại bỏ trùng lặp.
        /// </summary>
        public static List<(string Nfc, string Unaccented)> PrepareKeywords(IEnumerable<string> rawKeywords)
        {
            var result = new List<(string Nfc, string Unaccented)>();
            var seen = new HashSet<string>();

            foreach (var raw in rawKeywords)
            {
                string nfc = NormalizeNfc(raw);
                if (string.IsNullOrEmpty(nfc)) continue;

                string unaccented = RemoveDiacritics(nfc);
                if (seen.Add(unaccented))
                {
                    result.Add((nfc, unaccented));
                }
            }

            return result;
        }
    }
}