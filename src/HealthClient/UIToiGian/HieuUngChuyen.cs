using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HealthClient.UIToiGian
{
    // Dong bo chuyen man hinh / tab khong giat lag Ban 9:
    //  - Loai bo DrawToBitmap + ColorMatrix gay loe trang, hien thanh cuon tho va nghen CPU o 144 DPI.
    //  - Khoa ve bang WM_SETREDRAW trong luc thay control, PerformLayout & dong bo thanh cuon xong moi ve 1 lan duy nhat.
    internal static class HieuUngChuyen
    {
        public const int ThoiGianMs = 170;
        private const int WmSetRedraw = 0x000B;
        private const uint RdwInvalidate = 0x0001;
        private const uint RdwErase = 0x0004;
        private const uint RdwAllChildren = 0x0080;
        private const uint RdwUpdateNow = 0x0100;
        private const uint RdwFrame = 0x0400;

        [DllImport("user32.dll")]
        private static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(nint hWnd, nint lprcUpdate, nint hrgnUpdate, uint flags);

        public static void Chay(
            Control vung,
            Action doiNoiDung,
            int huong = 1,
            Action? khiXong = null,
            Action? khiTruocVe = null)
        {
            _ = huong;
            if (vung.IsDisposed)
            {
                khiXong?.Invoke();
                return;
            }

            bool daKhoaVe = vung.IsHandleCreated && vung.Visible;
            if (daKhoaVe)
                SendMessage(vung.Handle, WmSetRedraw, 0, 0);

            vung.SuspendLayout();
            try
            {
                doiNoiDung();
            }
            finally
            {
                vung.ResumeLayout(true);
            }

            try
            {
                vung.PerformLayout();
                khiTruocVe?.Invoke();
            }
            finally
            {
                if (daKhoaVe && !vung.IsDisposed && vung.IsHandleCreated)
                {
                    SendMessage(vung.Handle, WmSetRedraw, 1, 0);
                    RedrawWindow(vung.Handle, nint.Zero, nint.Zero,
                        RdwFrame | RdwErase | RdwInvalidate | RdwAllChildren | RdwUpdateNow);
                    vung.Invalidate(true);
                }
            }

            khiXong?.Invoke();
        }

        public static void KhoaVe(Control vung, Action thaoTac)
        {
            if (vung.IsDisposed) return;

            bool daKhoaVe = vung.IsHandleCreated && vung.Visible;
            if (daKhoaVe)
                SendMessage(vung.Handle, WmSetRedraw, 0, 0);

            vung.SuspendLayout();
            try
            {
                thaoTac();
                vung.ResumeLayout(true);
                vung.PerformLayout();
            }
            catch
            {
                if (!vung.IsDisposed)
                    vung.ResumeLayout(false);
                throw;
            }
            finally
            {
                if (daKhoaVe && !vung.IsDisposed && vung.IsHandleCreated)
                {
                    SendMessage(vung.Handle, WmSetRedraw, 1, 0);
                    RedrawWindow(vung.Handle, nint.Zero, nint.Zero,
                        RdwFrame | RdwErase | RdwInvalidate | RdwAllChildren | RdwUpdateNow);
                    vung.Invalidate(true);
                }
            }
        }
    }
}
