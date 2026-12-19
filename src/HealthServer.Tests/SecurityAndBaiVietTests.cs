using HealthServer;
using HealthShared.Validation;

namespace HealthServer.Tests;

public class SecurityAndBaiVietTests
{
    private static readonly byte[] ValidJpgHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    private static readonly byte[] ValidPngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void ValidateArticleContent_HopLe_Tra200()
    {
        bool ok = BaiVietValidator.ValidateArticleContent(
            title: "Phòng ngừa viêm loét dạ dày đúng cách",
            summary: "Tổng hợp hướng dẫn chăm sóc tiêu hóa và nhận biết dấu hiệu cần đi khám sớm.",
            content: "Ăn uống điều độ, tránh lạm dụng thuốc giảm đau nhóm NSAID và đi khám ngay khi có dấu hiệu cảnh báo.",
            sourceUrl: "https://www.msdmanuals.com",
            out int statusCode,
            out _);

        Assert.True(ok);
        Assert.Equal(BaiVietValidator.StatusCodeOk, statusCode);
    }

    [Theory]
    [InlineData("Ngắn", "Tóm tắt hợp lệ.", "Nội dung đủ dài trên hai mươi ký tự nhé.", "https://www.who.int")]
    [InlineData("Tiêu đề <b>HTML</b> không hợp lệ", "Tóm tắt hợp lệ.", "Nội dung đủ dài trên hai mươi ký tự nhé.", "https://www.who.int")]
    [InlineData("Tiêu đề đủ độ dài hợp lệ", "Tóm tắt hợp lệ.", "<script>alert(1)</script> nội dung đủ dài", "https://www.who.int")]
    [InlineData("Tiêu đề đủ độ dài hợp lệ", "Tóm tắt hợp lệ.", "Nội dung đủ dài trên hai mươi ký tự nhé.", "http://example.com")]
    public void ValidateArticleContent_KhongHopLe_Tra400(
        string title, string summary, string content, string sourceUrl)
    {
        bool ok = BaiVietValidator.ValidateArticleContent(
            title, summary, content, sourceUrl, out int statusCode, out _);

        Assert.False(ok);
        Assert.Equal(BaiVietValidator.StatusCodeBadRequest, statusCode);
    }

    [Fact]
    public void ValidateImage_ChanExeGiaMaoVaVuot2MB()
    {
        byte[] exeBytes = [0x4D, 0x5A, 0x90, 0x00, 0x03];
        bool okExe = BaiVietValidator.ValidateImage("malicious.jpg", exeBytes, out int exeCode, out _);
        Assert.False(okExe);
        Assert.Equal(BaiVietValidator.StatusCodeBadRequest, exeCode);

        byte[] oversized = new byte[BaiVietValidator.MaxImageBytes + 1];
        ValidJpgHeader.CopyTo(oversized, 0);
        bool okSize = BaiVietValidator.ValidateImage("large.jpg", oversized, out int sizeCode, out _);
        Assert.False(okSize);
        Assert.Equal(BaiVietValidator.StatusCodePayloadTooLarge, sizeCode);

        Assert.True(BaiVietValidator.ValidateImage("ok.jpg", ValidJpgHeader, out int jpgCode, out _));
        Assert.Equal(BaiVietValidator.StatusCodeOk, jpgCode);

        Assert.True(BaiVietValidator.ValidateImage("ok.png", ValidPngHeader, out int pngCode, out _));
        Assert.Equal(BaiVietValidator.StatusCodeOk, pngCode);
    }

    [Fact]
    public void TryConsumeSaveQuota_Vuot10BaiTrongMotPhut_Tra429()
    {
        const int testUserId = 999_001;
        BaiVietValidator.ResetRateLimit(testUserId);
        try
        {
            for (int i = 0; i < BaiVietValidator.MaxArticlesPerMinute; i++)
            {
                bool ok = BaiVietValidator.TryConsumeSaveQuota(testUserId, out int code, out _);
                Assert.True(ok);
                Assert.Equal(BaiVietValidator.StatusCodeOk, code);
            }

            bool blocked = BaiVietValidator.TryConsumeSaveQuota(testUserId, out int blockedCode, out _);
            Assert.False(blocked);
            Assert.Equal(BaiVietValidator.StatusCodeTooManyRequests, blockedCode);
        }
        finally
        {
            BaiVietValidator.ResetRateLimit(testUserId);
        }
    }

    [Fact]
    public void BaiVietGuard_PhanQuyenVaGhiAuditKhiUserThuong()
    {
        bool logged = false;

        bool unauth = BaiVietGuard.CanMutateArticle(0, "User", "CREATE_ARTICLE", null, out int c401, out _);
        Assert.False(unauth);
        Assert.Equal(BaiVietGuard.StatusCodeUnauthorized, c401);

        bool userDenied = BaiVietGuard.CanMutateArticle(
            15, "User", "CREATE_ARTICLE",
            (_, _, _) => logged = true,
            out int c403, out _);
        Assert.False(userDenied);
        Assert.Equal(BaiVietGuard.StatusCodeForbidden, c403);
        Assert.True(logged);

        Assert.True(BaiVietGuard.CanMutateArticle(2, "ContentAdmin", "CREATE_ARTICLE", null, out int cDoc, out _));
        Assert.Equal(BaiVietGuard.StatusCodeOk, cDoc);

        Assert.True(BaiVietGuard.CanMutateArticle(1, "SystemAdmin", "DELETE_ARTICLE", null, out int cAdmin, out _));
        Assert.Equal(BaiVietGuard.StatusCodeOk, cAdmin);
    }

    [Fact]
    public void SecurityGuard_QuyenXemThongTinCuuHo115()
    {
        bool audited = false;

        Assert.True(SecurityGuard.CanViewEmergencyContact(5, "User", 5, false, null, out int selfCode, out _));
        Assert.Equal(SecurityGuard.StatusCodeOk, selfCode);

        Assert.False(SecurityGuard.CanViewEmergencyContact(2, "ContentAdmin", 5, true, (_, _, _) => audited = true, out int docCode, out _));
        Assert.Equal(SecurityGuard.StatusCodeForbidden, docCode);
        Assert.False(audited);

        Assert.False(SecurityGuard.CanViewEmergencyContact(1, "SystemAdmin", 5, false, (_, _, _) => audited = true, out int noCaseCode, out _));
        Assert.Equal(SecurityGuard.StatusCodeForbidden, noCaseCode);

        Assert.True(SecurityGuard.CanViewEmergencyContact(1, "SystemAdmin", 5, true, (_, _, _) => audited = true, out int emergencyCode, out _));
        Assert.Equal(SecurityGuard.StatusCodeOk, emergencyCode);
        Assert.True(audited);
    }
}
