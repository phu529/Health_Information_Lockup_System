using System;
using System.Collections.Generic;
using System.Text;

namespace HealthShared
{
    public static class UserRoles
    {
        public const string User = "User";
        public const string ContentAdmin = "ContentAdmin";
        public const string SystemAdmin = "SystemAdmin";

        public static bool CanManageContent(string? role) =>
            string.Equals(role, ContentAdmin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, SystemAdmin, StringComparison.OrdinalIgnoreCase);
    }

    public static class AdminCommands
    {
        // Bệnh (Diseases)
        public const string BenhList = "ADMIN_CRUD_BENH_LIST";
        public const string BenhCreate = "ADMIN_CRUD_BENH_CREATE";
        public const string BenhUpdate = "ADMIN_CRUD_BENH_UPDATE";
        public const string BenhDelete = "ADMIN_CRUD_BENH_DELETE";

        // Triệu chứng (Symptoms)
        public const string TrieuChungList = "ADMIN_CRUD_TRIEUCHUNG_LIST";
        public const string TrieuChungCreate = "ADMIN_CRUD_TRIEUCHUNG_CREATE";
        public const string TrieuChungUpdate = "ADMIN_CRUD_TRIEUCHUNG_UPDATE";
        public const string TrieuChungDelete = "ADMIN_CRUD_TRIEUCHUNG_DELETE";

        // Thuốc (Medicines)
        public const string ThuocList = "ADMIN_CRUD_THUOC_LIST";
        public const string ThuocCreate = "ADMIN_CRUD_THUOC_CREATE";
        public const string ThuocUpdate = "ADMIN_CRUD_THUOC_UPDATE";
        public const string ThuocDelete = "ADMIN_CRUD_THUOC_DELETE";

        // Bác sĩ (Doctors)
        public const string BacSiList = "ADMIN_CRUD_BACSI_LIST";
        public const string BacSiCreate = "ADMIN_CRUD_BACSI_CREATE";
        public const string BacSiUpdate = "ADMIN_CRUD_BACSI_UPDATE";
        public const string BacSiDelete = "ADMIN_CRUD_BACSI_DELETE";

        // Câu hỏi thường gặp (FAQs)
        public const string FaqList = "ADMIN_CRUD_FAQ_LIST";
        public const string FaqCreate = "ADMIN_CRUD_FAQ_CREATE";
        public const string FaqUpdate = "ADMIN_CRUD_FAQ_UPDATE";
        public const string FaqDelete = "ADMIN_CRUD_FAQ_DELETE";
    }

    public sealed record AdminCrudPayload(
        int? Id,
        string Ten,
        string? MoTa,
        string? ThongTinBoSung);

    public sealed record AdminEntityDto(
        int Id,
        string Ten,
        string? MoTa,
        string? ThongTinBoSung);
}
