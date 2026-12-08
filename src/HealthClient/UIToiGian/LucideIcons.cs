using System.Drawing;
using System.Drawing.Drawing2D;

namespace HealthClient.UIToiGian
{
    internal enum LucideIconKind
    {
        None,
        BookOpen,
        Pill,
        Shield,
        ShieldCheck,
        Award,
        ListChecks,
        Search,
        Eye,
        EyeOff,
        Info,
        User,
        Lock,
        Mail,
        Close,
        ArrowRight,
        ArrowLeft,
        HeartPulse,
        Database,
        Users,
        FileText,
        Check,
        TriangleAlert,
        Heart,
        CircleCheck,
        Send,
        Clock,
        Sparkles,
        Home,
        ClipboardList,
        Settings,
        HelpCircle,
        Bell,
        Monitor,
        Calendar,
        LogOut,
        ChevronDown,
        ChevronLeft,
        ChevronRight,
        PhoneCall,
        Siren,
        QrCode,
        Plus,
        Trash2,
        Filter,
        MessageSquare,
        Lungs,
        Stomach,
        SkinCare,
        BodyOutline,
        Brain,
        Bone,
        ChevronUp,
        ExternalLink,
        Volume2,
        VolumeX,
        KeyRound,
        UserCog,
        Palette,
        Stethoscope
    }

    // Ve bieu tuong Lucide chuan 24x24 (net phang, dau tron muot, fill=none).
    internal static class LucideIcons
    {
        public static void Draw(Graphics g, LucideIconKind kind, RectangleF bounds, Color color, float strokeRatio = 2.0f)
        {
            if (kind == LucideIconKind.None || bounds.Width < 4f || bounds.Height < 4f) return;

            float side = Math.Min(bounds.Width, bounds.Height);
            float ox = bounds.X + (bounds.Width - side) / 2f;
            float oy = bounds.Y + (bounds.Height - side) / 2f;
            float u = side / 24f;
            float stroke = Math.Max(1.45f, u * strokeRatio);

            SmoothingMode oldSmooth = g.SmoothingMode;
            PixelOffsetMode oldPixel = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using var pen = new Pen(color, stroke)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            using var dotBrush = new SolidBrush(color);

            PointF P(float x, float y) => new(ox + x * u, oy + y * u);
            RectangleF R(float x, float y, float w, float h) => new(ox + x * u, oy + y * u, w * u, h * u);

            switch (kind)
            {
                case LucideIconKind.BookOpen:
                    g.DrawLine(pen, P(12, 7), P(12, 21));
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(12, 7), P(12, 4.5f), P(10, 3), P(7.5f, 3));
                        p.AddLine(P(7.5f, 3), P(3, 3));
                        p.AddLine(P(3, 3), P(2, 4));
                        p.AddLine(P(2, 4), P(2, 17));
                        p.AddLine(P(2, 17), P(3, 18));
                        p.AddLine(P(3, 18), P(8.5f, 18));
                        p.AddBezier(P(8.5f, 18), P(10.5f, 18), P(12, 19.2f), P(12, 21));
                        g.DrawPath(pen, p);
                    }
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(12, 7), P(12, 4.5f), P(14, 3), P(16.5f, 3));
                        p.AddLine(P(16.5f, 3), P(21, 3));
                        p.AddLine(P(21, 3), P(22, 4));
                        p.AddLine(P(22, 4), P(22, 17));
                        p.AddLine(P(22, 17), P(21, 18));
                        p.AddLine(P(21, 18), P(15.5f, 18));
                        p.AddBezier(P(15.5f, 18), P(13.5f, 18), P(12, 19.2f), P(12, 21));
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, P(5.2f, 8.2f), P(9.0f, 8.2f));
                    g.DrawLine(pen, P(5.2f, 12.2f), P(9.0f, 12.2f));
                    g.DrawLine(pen, P(15.0f, 8.2f), P(18.8f, 8.2f));
                    g.DrawLine(pen, P(15.0f, 12.2f), P(18.8f, 12.2f));
                    break;

                case LucideIconKind.Pill:
                    {
                        GraphicsState st = g.Save();
                        g.TranslateTransform(ox + 12 * u, oy + 12 * u);
                        g.RotateTransform(-45f);
                        var pillRect = new RectangleF(-10.0f * u, -4.8f * u, 20.0f * u, 9.6f * u);
                        using (var p = AppTheme.DuongBoGoc(pillRect, 4.8f * u))
                            g.DrawPath(pen, p);
                        g.DrawLine(pen, 0f, -4.8f * u, 0f, 4.8f * u);
                        g.Restore(st);
                    }
                    break;

                case LucideIconKind.Shield:
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(12, 2.3f), P(20, 5.2f));
                        p.AddBezier(P(20, 5.2f), P(20, 12.2f), P(17.5f, 18.2f), P(12, 21.8f));
                        p.AddBezier(P(12, 21.8f), P(6.5f, 18.2f), P(4, 12.2f), P(4, 5.2f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, P(12, 8.5f), P(12, 15.5f));
                    g.DrawLine(pen, P(8.5f, 12f), P(15.5f, 12f));
                    break;

                case LucideIconKind.ShieldCheck:
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(12, 2.3f), P(20, 5.2f));
                        p.AddBezier(P(20, 5.2f), P(20, 12.2f), P(17.5f, 18.2f), P(12, 21.8f));
                        p.AddBezier(P(12, 21.8f), P(6.5f, 18.2f), P(4, 12.2f), P(4, 5.2f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLines(pen, new[] { P(8.8f, 12.2f), P(11.1f, 14.5f), P(15.6f, 9.6f) });
                    break;

                case LucideIconKind.Award:
                    // Huy hieu uy tin (phu hop "Tin cay")
                    g.DrawEllipse(pen, R(6, 2.5f, 12, 12));
                    g.DrawLines(pen, new[] { P(9.4f, 8.6f), P(11.2f, 10.4f), P(14.8f, 6.8f) });
                    g.DrawLines(pen, new[] { P(8.4f, 13.6f), P(7.2f, 21.5f), P(12f, 18.8f), P(16.8f, 21.5f), P(15.6f, 13.6f) });
                    break;

                case LucideIconKind.ListChecks:
                    g.DrawLines(pen, new[] { P(3, 6.5f), P(5, 8.5f), P(8.5f, 4.8f) });
                    g.DrawLine(pen, P(12, 7), P(21, 7));
                    g.DrawLines(pen, new[] { P(3, 12.5f), P(5, 14.5f), P(8.5f, 10.8f) });
                    g.DrawLine(pen, P(12, 13), P(21, 13));
                    g.DrawLines(pen, new[] { P(3, 18.5f), P(5, 20.5f), P(8.5f, 16.8f) });
                    g.DrawLine(pen, P(12, 19), P(21, 19));
                    break;

                case LucideIconKind.Search:
                    g.DrawEllipse(pen, R(3, 3, 15.5f, 15.5f));
                    g.DrawLine(pen, P(16.4f, 16.4f), P(21, 21));
                    break;

                case LucideIconKind.Eye:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(2, 12), P(5, 6), P(9, 5), P(12, 5));
                        p.AddBezier(P(12, 5), P(15, 5), P(19, 6), P(22, 12));
                        p.AddBezier(P(22, 12), P(19, 18), P(15, 19), P(12, 19));
                        p.AddBezier(P(12, 19), P(9, 19), P(5, 18), P(2, 12));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawEllipse(pen, R(9, 9, 6, 6));
                    break;

                case LucideIconKind.EyeOff:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(10.7f, 5.1f), P(14.6f, 4.7f), P(18.8f, 6.6f), P(22, 12));
                        p.AddBezier(P(22, 12), P(21.1f, 13.5f), P(20.1f, 14.8f), P(18.9f, 15.8f));
                        g.DrawPath(pen, p);
                    }
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(6.6f, 6.7f), P(4.7f, 8f), P(3.2f, 9.7f), P(2, 12));
                        p.AddBezier(P(2, 12), P(5.2f, 17.5f), P(9.4f, 19.2f), P(13.8f, 18.8f));
                        p.AddBezier(P(13.8f, 18.8f), P(14.9f, 18.6f), P(15.9f, 18.2f), P(16.9f, 17.6f));
                        g.DrawPath(pen, p);
                    }
                    g.DrawArc(pen, R(9, 9, 6, 6), 135f, 175f);
                    g.DrawLine(pen, P(3, 3), P(21, 21));
                    break;

                case LucideIconKind.Info:
                    g.DrawEllipse(pen, R(2, 2, 20, 20));
                    g.DrawLine(pen, P(12, 16), P(12, 11.5f));
                    {
                        float rDot = Math.Max(1.2f, stroke * 0.65f);
                        g.FillEllipse(dotBrush, ox + 12 * u - rDot, oy + 7.8f * u - rDot, rDot * 2f, rDot * 2f);
                    }
                    break;

                case LucideIconKind.User:
                    g.DrawEllipse(pen, R(8, 3.5f, 8, 8));
                    g.DrawArc(pen, R(4.5f, 14f, 15f, 12f), 185f, 170f);
                    break;

                case LucideIconKind.Lock:
                    using (var p = AppTheme.DuongBoGoc(R(3.5f, 11, 17, 10.5f), 2.2f * u))
                        g.DrawPath(pen, p);
                    g.DrawArc(pen, R(7.5f, 3f, 9, 9), 180f, 180f);
                    g.DrawLine(pen, P(7.5f, 7.5f), P(7.5f, 11));
                    g.DrawLine(pen, P(16.5f, 7.5f), P(16.5f, 11));
                    break;

                case LucideIconKind.Mail:
                    using (var p = AppTheme.DuongBoGoc(R(2.5f, 4.5f, 19, 15), 2.2f * u))
                        g.DrawPath(pen, p);
                    g.DrawLines(pen, new[] { P(3.2f, 7.2f), P(12, 13f), P(20.8f, 7.2f) });
                    break;

                case LucideIconKind.Close:
                    g.DrawLine(pen, P(17, 7), P(7, 17));
                    g.DrawLine(pen, P(7, 7), P(17, 17));
                    break;

                case LucideIconKind.ArrowRight:
                    g.DrawLine(pen, P(5, 12), P(19, 12));
                    g.DrawLines(pen, new[] { P(12.5f, 5.5f), P(19, 12), P(12.5f, 18.5f) });
                    break;

                case LucideIconKind.ArrowLeft:
                    g.DrawLine(pen, P(19, 12), P(5, 12));
                    g.DrawLines(pen, new[] { P(11.5f, 5.5f), P(5, 12), P(11.5f, 18.5f) });
                    break;

                case LucideIconKind.HeartPulse:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(12, 20.5f), P(4.5f, 15.5f), P(2.2f, 10.5f), P(3.2f, 7.2f));
                        p.AddBezier(P(3.2f, 7.2f), P(4.5f, 3.8f), P(9.2f, 3.5f), P(12, 6.8f));
                        p.AddBezier(P(12, 6.8f), P(14.8f, 3.5f), P(19.5f, 3.8f), P(20.8f, 7.2f));
                        p.AddBezier(P(20.8f, 7.2f), P(21.8f, 10.5f), P(19.5f, 15.5f), P(12, 20.5f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLines(pen, new[]
                    {
                        P(5.5f, 12), P(8.5f, 12), P(10.5f, 8.8f),
                        P(13f, 15.2f), P(15f, 11), P(16.5f, 12), P(18.5f, 12)
                    });
                    break;

                case LucideIconKind.Heart:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(12, 20.5f), P(4.5f, 15.5f), P(2.2f, 10.5f), P(3.2f, 7.2f));
                        p.AddBezier(P(3.2f, 7.2f), P(4.5f, 3.8f), P(9.2f, 3.5f), P(12, 6.8f));
                        p.AddBezier(P(12, 6.8f), P(14.8f, 3.5f), P(19.5f, 3.8f), P(20.8f, 7.2f));
                        p.AddBezier(P(20.8f, 7.2f), P(21.8f, 10.5f), P(19.5f, 15.5f), P(12, 20.5f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    break;

                case LucideIconKind.Database:
                    g.DrawEllipse(pen, R(3.5f, 3f, 17, 6));
                    g.DrawLine(pen, P(3.5f, 6), P(3.5f, 18));
                    g.DrawLine(pen, P(20.5f, 6), P(20.5f, 18));
                    g.DrawArc(pen, R(3.5f, 9f, 17, 6), 0f, 180f);
                    g.DrawArc(pen, R(3.5f, 15f, 17, 6), 0f, 180f);
                    break;

                case LucideIconKind.Users:
                    g.DrawEllipse(pen, R(5.5f, 4, 7, 7));
                    g.DrawArc(pen, R(2.5f, 14f, 13f, 11f), 185f, 170f);
                    g.DrawArc(pen, R(13.5f, 4.5f, 6, 6), -80f, 160f);
                    g.DrawArc(pen, R(14.5f, 14.2f, 7.5f, 10f), 270f, 85f);
                    break;

                case LucideIconKind.FileText:
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(14, 2.5f), P(6, 2.5f));
                        p.AddLine(P(6, 2.5f), P(4.5f, 4));
                        p.AddLine(P(4.5f, 4), P(4.5f, 20));
                        p.AddLine(P(4.5f, 20), P(6, 21.5f));
                        p.AddLine(P(6, 21.5f), P(18, 21.5f));
                        p.AddLine(P(18, 21.5f), P(19.5f, 20));
                        p.AddLine(P(19.5f, 20), P(19.5f, 8));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLines(pen, new[] { P(14, 2.5f), P(14, 8), P(19.5f, 8) });
                    g.DrawLine(pen, P(8.5f, 12.5f), P(15.5f, 12.5f));
                    g.DrawLine(pen, P(8.5f, 16.5f), P(15.5f, 16.5f));
                    break;

                case LucideIconKind.Check:
                    g.DrawLines(pen, new[] { P(4.5f, 12.5f), P(9.5f, 17.5f), P(19.5f, 7f) });
                    break;

                case LucideIconKind.CircleCheck:
                    g.DrawEllipse(pen, R(2.5f, 2.5f, 19, 19));
                    g.DrawLines(pen, new[] { P(8.5f, 12.3f), P(11.2f, 15f), P(16.2f, 9.5f) });
                    break;

                case LucideIconKind.TriangleAlert:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(10.3f, 4.0f), P(11.1f, 2.6f), P(12.9f, 2.6f), P(13.7f, 4.0f));
                        p.AddLine(P(13.7f, 4.0f), P(21.2f, 17.6f));
                        p.AddBezier(P(21.2f, 17.6f), P(22.0f, 19.0f), P(21.0f, 20.6f), P(19.4f, 20.6f));
                        p.AddLine(P(19.4f, 20.6f), P(4.6f, 20.6f));
                        p.AddBezier(P(4.6f, 20.6f), P(3.0f, 20.6f), P(2.0f, 19.0f), P(2.8f, 17.6f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, P(12, 9.2f), P(12, 13.8f));
                    {
                        float rDot = Math.Max(1.25f, stroke * 0.68f);
                        g.FillEllipse(dotBrush, ox + 12 * u - rDot, oy + 17.2f * u - rDot, rDot * 2f, rDot * 2f);
                    }
                    break;

                case LucideIconKind.Send:
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(21.5f, 2.5f), P(2.5f, 10.5f));
                        p.AddLine(P(2.5f, 10.5f), P(10.2f, 13.8f));
                        p.AddLine(P(10.2f, 13.8f), P(13.5f, 21.5f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, P(21.5f, 2.5f), P(10.2f, 13.8f));
                    break;

                case LucideIconKind.Clock:
                    g.DrawEllipse(pen, R(2.5f, 2.5f, 19, 19));
                    g.DrawLines(pen, new[] { P(12, 7), P(12, 12), P(15.6f, 14) });
                    break;

                case LucideIconKind.Sparkles:
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(11, 2.5f), P(11.4f, 7.6f), P(14.4f, 10.6f), P(19.5f, 11));
                        p.AddBezier(P(19.5f, 11), P(14.4f, 11.4f), P(11.4f, 14.4f), P(11, 19.5f));
                        p.AddBezier(P(11, 19.5f), P(10.6f, 14.4f), P(7.6f, 11.4f), P(2.5f, 11));
                        p.AddBezier(P(2.5f, 11), P(7.6f, 10.6f), P(10.6f, 7.6f), P(11, 2.5f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, P(19, 16), P(19, 21));
                    g.DrawLine(pen, P(16.5f, 18.5f), P(21.5f, 18.5f));
                    break;

                case LucideIconKind.Home:
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(3, 10), P(12, 3));
                        p.AddLine(P(12, 3), P(21, 10));
                        p.AddLine(P(21, 10), P(21, 20));
                        p.AddLine(P(21, 20), P(19.5f, 21));
                        p.AddLine(P(19.5f, 21), P(4.5f, 21));
                        p.AddLine(P(4.5f, 21), P(3, 20));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLines(pen, new[] { P(9, 21), P(9, 12.5f), P(15, 12.5f), P(15, 21) });
                    break;

                case LucideIconKind.ClipboardList:
                    using (var p = AppTheme.DuongBoGoc(R(8, 2.5f, 8, 3.5f), 1.2f * u))
                        g.DrawPath(pen, p);
                    using (var p = AppTheme.DuongBoGoc(R(4.5f, 4.5f, 15, 17), 2f * u))
                        g.DrawPath(pen, p);
                    g.DrawLine(pen, P(8.5f, 11.5f), P(15.5f, 11.5f));
                    g.DrawLine(pen, P(8.5f, 15.8f), P(14, 15.8f));
                    break;

                case LucideIconKind.Settings:
                    {
                        // Banh rang 8 rang chuan Cai dat (kieu Zalo / Messenger / Facebook)
                        float cx = ox + 12f * u;
                        float cy = oy + 12f * u;
                        float rOut = 9.8f * u;
                        float rIn = 6.9f * u;
                        const int teeth = 8;
                        var pts = new List<PointF>(teeth * 4);
                        for (int i = 0; i < teeth; i++)
                        {
                            double baseAng = i * (2.0 * Math.PI / teeth) - Math.PI / 2.0;
                            double step = 2.0 * Math.PI / teeth;
                            double a0 = baseAng - step * 0.22;
                            double a1 = baseAng - step * 0.14;
                            double a2 = baseAng + step * 0.14;
                            double a3 = baseAng + step * 0.22;
                            pts.Add(new PointF(cx + (float)(rIn * Math.Cos(a0)), cy + (float)(rIn * Math.Sin(a0))));
                            pts.Add(new PointF(cx + (float)(rOut * Math.Cos(a1)), cy + (float)(rOut * Math.Sin(a1))));
                            pts.Add(new PointF(cx + (float)(rOut * Math.Cos(a2)), cy + (float)(rOut * Math.Sin(a2))));
                            pts.Add(new PointF(cx + (float)(rIn * Math.Cos(a3)), cy + (float)(rIn * Math.Sin(a3))));
                        }
                        using var gearPath = new GraphicsPath();
                        gearPath.AddPolygon(pts.ToArray());
                        g.DrawPath(pen, gearPath);
                        g.DrawEllipse(pen, R(8.7f, 8.7f, 6.6f, 6.6f));
                    }
                    break;

                case LucideIconKind.HelpCircle:
                    g.DrawEllipse(pen, R(2.5f, 2.5f, 19, 19));
                    g.DrawArc(pen, R(9.2f, 6.8f, 5.6f, 5.2f), 185f, 235f);
                    g.DrawLine(pen, P(12, 12.2f), P(12, 14));
                    {
                        float rDot = Math.Max(1.2f, stroke * 0.65f);
                        g.FillEllipse(dotBrush, ox + 12 * u - rDot, oy + 17.1f * u - rDot, rDot * 2f, rDot * 2f);
                    }
                    break;

                case LucideIconKind.Bell:
                    g.DrawArc(pen, R(5.8f, 3.2f, 12.4f, 12.4f), 180f, 180f);
                    g.DrawLine(pen, P(5.8f, 9.4f), P(4.2f, 17));
                    g.DrawLine(pen, P(18.2f, 9.4f), P(19.8f, 17));
                    g.DrawLine(pen, P(3.2f, 17), P(20.8f, 17));
                    g.DrawArc(pen, R(10, 18.2f, 4, 3), 0f, 180f);
                    break;

                case LucideIconKind.Monitor:
                    using (var p = AppTheme.DuongBoGoc(R(2.5f, 3.5f, 19, 13.5f), 1.8f * u))
                        g.DrawPath(pen, p);
                    g.DrawLine(pen, P(8, 20.5f), P(16, 20.5f));
                    g.DrawLine(pen, P(12, 17), P(12, 20.5f));
                    break;

                case LucideIconKind.Calendar:
                    using (var p = AppTheme.DuongBoGoc(R(3, 4.5f, 18, 17), 1.8f * u))
                        g.DrawPath(pen, p);
                    g.DrawLine(pen, P(8, 2.5f), P(8, 6.5f));
                    g.DrawLine(pen, P(16, 2.5f), P(16, 6.5f));
                    g.DrawLine(pen, P(3, 10), P(21, 10));
                    break;

                case LucideIconKind.LogOut:
                    g.DrawLines(pen, new[] { P(9, 20.5f), P(4.5f, 20.5f), P(3.5f, 19.5f), P(3.5f, 4.5f), P(4.5f, 3.5f), P(9, 3.5f) });
                    g.DrawLine(pen, P(9, 12), P(20.5f, 12));
                    g.DrawLines(pen, new[] { P(16, 7.5f), P(20.5f, 12), P(16, 16.5f) });
                    break;

                case LucideIconKind.ChevronDown:
                    g.DrawLines(pen, new[] { P(6, 9), P(12, 15), P(18, 9) });
                    break;

                case LucideIconKind.ChevronLeft:
                    g.DrawLines(pen, new[] { P(15, 6), P(9, 12), P(15, 18) });
                    break;

                case LucideIconKind.ChevronRight:
                    g.DrawLines(pen, new[] { P(9, 6), P(15, 12), P(9, 18) });
                    break;

                case LucideIconKind.PhoneCall:
                    // Ong nghe dien thoai chuan + 2 vong song
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(P(14.5f, 16.5f), P(12f, 15.2f), P(8.8f, 12f), P(7.5f, 9.5f));
                        p.AddLine(P(7.5f, 9.5f), P(9.4f, 7.6f));
                        p.AddBezier(P(9.4f, 7.6f), P(9.8f, 7.0f), P(9.6f, 6.2f), P(9.2f, 5.5f));
                        p.AddLine(P(9.2f, 5.5f), P(7.5f, 3.5f));
                        p.AddBezier(P(7.5f, 3.5f), P(6.5f, 2.7f), P(5.2f, 3.0f), P(4.3f, 3.8f));
                        p.AddBezier(P(4.3f, 3.8f), P(2.8f, 5.3f), P(3.0f, 9.0f), P(6.5f, 13.5f));
                        p.AddBezier(P(6.5f, 13.5f), P(10.0f, 17.8f), P(14.7f, 21.0f), P(18.2f, 20.8f));
                        p.AddBezier(P(18.2f, 20.8f), P(19.6f, 20.4f), P(20.6f, 19.3f), P(20.8f, 17.8f));
                        p.AddLine(P(20.8f, 17.8f), P(18.5f, 15.2f));
                        p.AddBezier(P(18.5f, 15.2f), P(17.8f, 14.5f), P(16.8f, 14.6f), P(16.2f, 15.1f));
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawArc(pen, R(13f, 4f, 7f, 7f), 270f, 90f);
                    g.DrawArc(pen, R(13f, 7.2f, 3.8f, 3.8f), 270f, 90f);
                    break;

                case LucideIconKind.Siren:
                    // Den coi cap cuu 115 chuan Lucide 24x24: vom den + de + 5 tia sang
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(P(7, 18), P(7, 12));
                        p.AddArc(R(7, 7, 10, 10), 180f, 180f);
                        p.AddLine(P(17, 12), P(17, 18));
                        g.DrawPath(pen, p);
                    }
                    using (var pBase = AppTheme.DuongBoGoc(R(4.5f, 18f, 15f, 3.6f), 1.2f * u))
                        g.DrawPath(pen, pBase);
                    g.DrawArc(pen, R(9.8f, 9.8f, 4.4f, 4.4f), 190f, 80f);
                    g.DrawLine(pen, P(12f, 2.2f), P(12f, 4.2f));
                    g.DrawLine(pen, P(5.3f, 5.3f), P(6.8f, 6.8f));
                    g.DrawLine(pen, P(18.7f, 5.3f), P(17.2f, 6.8f));
                    g.DrawLine(pen, P(2.5f, 12f), P(4.5f, 12f));
                    g.DrawLine(pen, P(19.5f, 12f), P(21.5f, 12f));
                    break;

                case LucideIconKind.QrCode:
                    g.DrawRectangle(pen, ox + 3.5f * u, oy + 3.5f * u, 6.5f * u, 6.5f * u);
                    g.DrawRectangle(pen, ox + 14f * u, oy + 3.5f * u, 6.5f * u, 6.5f * u);
                    g.DrawRectangle(pen, ox + 3.5f * u, oy + 14f * u, 6.5f * u, 6.5f * u);
                    g.DrawLine(pen, P(14.5f, 14.5f), P(20, 14.5f));
                    g.DrawLine(pen, P(14.5f, 14.5f), P(14.5f, 20));
                    g.DrawLine(pen, P(18f, 18f), P(20.5f, 20.5f));
                    break;

                case LucideIconKind.Plus:
                    g.DrawLine(pen, P(12, 5), P(12, 19));
                    g.DrawLine(pen, P(5, 12), P(19, 12));
                    break;

                case LucideIconKind.Trash2:
                    g.DrawLine(pen, P(3.5f, 6), P(20.5f, 6));
                    g.DrawLine(pen, P(9, 3.5f), P(15, 3.5f));
                    g.DrawLines(pen, new[] { P(5.5f, 6), P(6.5f, 20.5f), P(17.5f, 20.5f), P(18.5f, 6) });
                    g.DrawLine(pen, P(10, 10.5f), P(10, 16.5f));
                    g.DrawLine(pen, P(14, 10.5f), P(14, 16.5f));
                    break;

                case LucideIconKind.Filter:
                    g.DrawLines(pen, new[] { P(3, 4.5f), P(21, 4.5f), P(14, 12.5f), P(14, 19), P(10, 20.8f), P(10, 12.5f), P(3, 4.5f) });
                    break;

                case LucideIconKind.MessageSquare:
                    using (var p = AppTheme.DuongBoGoc(R(3.5f, 3.5f, 17, 13.5f), 2f * u))
                        g.DrawPath(pen, p);
                    g.DrawLines(pen, new[] { P(7, 17), P(5, 20.5f), P(10.5f, 17) });
                    break;

                case LucideIconKind.ChevronUp:
                    g.DrawLines(pen, new[] { P(6, 15), P(12, 9), P(18, 15) });
                    break;

                case LucideIconKind.Lungs:
                    // Khi quan + hai nhanh phe quan + hai la phoi ro net (Ho hap)
                    g.DrawLine(pen, P(12, 2.8f), P(12, 9.8f));
                    g.DrawLine(pen, P(12, 9.8f), P(8.6f, 12.6f));
                    g.DrawLine(pen, P(12, 9.8f), P(15.4f, 12.6f));
                    using (var pL = new GraphicsPath())
                    {
                        pL.AddBezier(P(10.2f, 7.6f), P(6.5f, 7.2f), P(3.0f, 11.2f), P(2.8f, 17.5f));
                        pL.AddBezier(P(2.8f, 17.5f), P(2.8f, 20.4f), P(5.8f, 21.0f), P(8.8f, 20.0f));
                        pL.AddBezier(P(8.8f, 20.0f), P(10.2f, 19.4f), P(10.4f, 16.5f), P(10.2f, 7.6f));
                        pL.CloseFigure();
                        g.DrawPath(pen, pL);
                    }
                    using (var pR = new GraphicsPath())
                    {
                        pR.AddBezier(P(13.8f, 7.6f), P(17.5f, 7.2f), P(21.0f, 11.2f), P(21.2f, 17.5f));
                        pR.AddBezier(P(21.2f, 17.5f), P(21.2f, 20.4f), P(18.2f, 21.0f), P(15.2f, 20.0f));
                        pR.AddBezier(P(15.2f, 20.0f), P(13.8f, 19.4f), P(13.6f, 16.5f), P(13.8f, 7.6f));
                        pR.CloseFigure();
                        g.DrawPath(pen, pR);
                    }
                    break;

                case LucideIconKind.Stomach:
                    // Da day hinh chu J (thuc quan tren -> bau vi -> hang vi) (Tieu hoa)
                    using (var pS = new GraphicsPath())
                    {
                        pS.AddLine(P(10.0f, 2.8f), P(10.0f, 6.8f));
                        pS.AddBezier(P(10.0f, 6.8f), P(13.5f, 5.8f), P(18.8f, 7.5f), P(19.2f, 12.6f));
                        pS.AddBezier(P(19.2f, 12.6f), P(19.6f, 18.0f), P(14.5f, 21.0f), P(9.2f, 20.2f));
                        pS.AddBezier(P(9.2f, 20.2f), P(6.5f, 19.6f), P(5.2f, 17.6f), P(4.2f, 19.8f));
                        g.DrawPath(pen, pS);
                    }
                    using (var pIn = new GraphicsPath())
                    {
                        pIn.AddLine(P(7.5f, 3.0f), P(7.5f, 7.2f));
                        pIn.AddBezier(P(7.5f, 7.2f), P(5.8f, 9.2f), P(5.6f, 13.0f), P(8.6f, 14.5f));
                        pIn.AddBezier(P(8.6f, 14.5f), P(11.4f, 15.8f), P(14.2f, 14.4f), P(14.2f, 12.2f));
                        g.DrawPath(pen, pIn);
                    }
                    break;

                case LucideIconKind.SkinCare:
                    // Health Icons / Specialties: dermatology.svg (lop bieu bi, duong luon song ha bi, 3 te bao, lop day)
                    using (var pFrame = AppTheme.DuongBoGoc(R(3.5f, 3.5f, 17.0f, 17.0f), 1.8f * u))
                        g.DrawPath(pen, pFrame);
                    g.DrawLine(pen, P(5.8f, 6.6f), P(18.2f, 6.6f));
                    using (var pWave = new GraphicsPath())
                    {
                        pWave.AddCurve(new[]
                        {
                            P(5.6f, 11.7f),
                            P(7.5f, 10.4f),
                            P(9.75f, 12.2f),
                            P(12.0f, 10.4f),
                            P(14.25f, 12.2f),
                            P(16.5f, 10.4f),
                            P(18.4f, 11.7f)
                        }, 0.45f);
                        g.DrawPath(pen, pWave);
                    }
                    {
                        float rCell = Math.Max(1.35f, 1.05f * u);
                        g.FillEllipse(dotBrush, ox + 6.8f * u - rCell, oy + 14.9f * u - rCell, rCell * 2f, rCell * 2f);
                        g.FillEllipse(dotBrush, ox + 12.0f * u - rCell, oy + 14.0f * u - rCell, rCell * 2f, rCell * 2f);
                        g.FillEllipse(dotBrush, ox + 17.2f * u - rCell, oy + 14.9f * u - rCell, rCell * 2f, rCell * 2f);
                    }
                    g.DrawLine(pen, P(5.8f, 17.4f), P(18.2f, 17.4f));
                    break;

                case LucideIconKind.BodyOutline:
                    // Health Icons / Body: body.svg (dang co the giai phau dang hai tay can doi)
                    using (var pBodyPen = new Pen(color, Math.Max(1.35f, stroke * 0.90f))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    })
                    {
                        g.DrawEllipse(pBodyPen, R(10.0f, 2.4f, 4.0f, 4.0f));
                        using var pBody = new GraphicsPath();
                        pBody.AddBezier(P(12.0f, 7.9f), P(9.8f, 7.9f), P(7.6f, 7.5f), P(5.4f, 6.9f));
                        pBody.AddBezier(P(5.4f, 6.9f), P(4.3f, 7.2f), P(4.3f, 8.7f), P(5.4f, 9.0f));
                        pBody.AddBezier(P(5.4f, 9.0f), P(7.0f, 9.4f), P(8.3f, 9.7f), P(9.1f, 9.9f));
                        pBody.AddLine(P(9.1f, 9.9f), P(9.1f, 20.6f));
                        pBody.AddBezier(P(9.1f, 20.6f), P(9.1f, 21.4f), P(10.4f, 21.4f), P(10.5f, 20.6f));
                        pBody.AddLine(P(10.5f, 20.6f), P(11.1f, 15.2f));
                        pBody.AddBezier(P(11.1f, 15.2f), P(11.4f, 14.4f), P(12.6f, 14.4f), P(12.9f, 15.2f));
                        pBody.AddLine(P(12.9f, 15.2f), P(13.5f, 20.6f));
                        pBody.AddBezier(P(13.5f, 20.6f), P(13.6f, 21.4f), P(14.9f, 21.4f), P(14.9f, 20.6f));
                        pBody.AddLine(P(14.9f, 20.6f), P(14.9f, 9.9f));
                        pBody.AddBezier(P(14.9f, 9.9f), P(15.7f, 9.7f), P(17.0f, 9.4f), P(18.6f, 9.0f));
                        pBody.AddBezier(P(18.6f, 9.0f), P(19.7f, 8.7f), P(19.7f, 7.2f), P(18.6f, 6.9f));
                        pBody.AddBezier(P(18.6f, 6.9f), P(16.4f, 7.5f), P(14.2f, 7.9f), P(12.0f, 7.9f));
                        pBody.CloseFigure();
                        g.DrawPath(pBodyPen, pBody);
                    }
                    break;

                case LucideIconKind.Brain:
                    // Hai ban cau nao + ranh giua + nep cuon vo nao (Than kinh - Dot quy)
                    using (var pLeft = new GraphicsPath())
                    {
                        pLeft.AddBezier(P(12.0f, 4.2f), P(9.2f, 2.4f), P(5.2f, 4.0f), P(5.0f, 7.6f));
                        pLeft.AddBezier(P(5.0f, 7.6f), P(3.0f, 9.2f), P(3.2f, 13.4f), P(5.4f, 14.8f));
                        pLeft.AddBezier(P(5.4f, 14.8f), P(5.2f, 18.4f), P(8.8f, 20.6f), P(12.0f, 18.8f));
                        pLeft.CloseFigure();
                        g.DrawPath(pen, pLeft);
                    }
                    using (var pRight = new GraphicsPath())
                    {
                        pRight.AddBezier(P(12.0f, 4.2f), P(14.8f, 2.4f), P(18.8f, 4.0f), P(19.0f, 7.6f));
                        pRight.AddBezier(P(19.0f, 7.6f), P(21.0f, 9.2f), P(20.8f, 13.4f), P(18.6f, 14.8f));
                        pRight.AddBezier(P(18.6f, 14.8f), P(18.8f, 18.4f), P(15.2f, 20.6f), P(12.0f, 18.8f));
                        pRight.CloseFigure();
                        g.DrawPath(pen, pRight);
                    }
                    g.DrawBezier(pen, P(7.2f, 8.6f), P(8.6f, 7.6f), P(9.8f, 8.4f), P(9.6f, 9.8f));
                    g.DrawBezier(pen, P(16.8f, 8.6f), P(15.4f, 7.6f), P(14.2f, 8.4f), P(14.4f, 9.8f));
                    g.DrawBezier(pen, P(6.6f, 13.0f), P(8.4f, 12.6f), P(9.6f, 13.8f), P(9.2f, 15.2f));
                    g.DrawBezier(pen, P(17.4f, 13.0f), P(15.6f, 12.6f), P(14.4f, 13.8f), P(14.8f, 15.2f));
                    g.DrawLine(pen, P(12.0f, 18.8f), P(12.0f, 21.2f));
                    break;

                case LucideIconKind.Bone:
                    // Khuc xuong chinh hinh sac net (Co xuong khop)
                    using (var pBone = new GraphicsPath())
                    {
                        pBone.AddBezier(P(17.2f, 9.6f), P(19.4f, 10.6f), P(21.6f, 8.8f), P(20.4f, 6.6f));
                        pBone.AddBezier(P(20.4f, 6.6f), P(21.2f, 4.4f), P(18.8f, 2.4f), P(16.8f, 3.8f));
                        pBone.AddBezier(P(16.8f, 3.8f), P(14.8f, 2.8f), P(13.2f, 5.2f), P(14.4f, 7.0f));
                        pBone.AddLine(P(14.4f, 7.0f), P(7.0f, 14.4f));
                        pBone.AddBezier(P(7.0f, 14.4f), P(5.2f, 13.2f), P(2.8f, 14.8f), P(3.8f, 16.8f));
                        pBone.AddBezier(P(3.8f, 16.8f), P(2.4f, 18.8f), P(4.4f, 21.2f), P(6.6f, 20.4f));
                        pBone.AddBezier(P(6.6f, 20.4f), P(8.8f, 21.6f), P(10.6f, 19.4f), P(9.6f, 17.2f));
                        pBone.AddLine(P(9.6f, 17.2f), P(17.2f, 9.6f));
                        pBone.CloseFigure();
                        g.DrawPath(pen, pBone);
                    }
                    break;

                case LucideIconKind.ExternalLink:
                    g.DrawLines(pen, new[] { P(15, 3.5f), P(20.5f, 3.5f), P(20.5f, 9) });
                    g.DrawLine(pen, P(10.5f, 13.5f), P(20.5f, 3.5f));
                    g.DrawLines(pen, new[] { P(18, 13), P(18, 19.5f), P(4.5f, 19.5f), P(4.5f, 6), P(11, 6) });
                    break;

                case LucideIconKind.Volume2:
                    g.DrawPolygon(pen, new[] { P(11, 5), P(6, 9), P(2, 9), P(2, 15), P(6, 15), P(11, 19) });
                    g.DrawArc(pen, R(12.2f, 8.2f, 5.2f, 7.6f), -48f, 96f);
                    g.DrawArc(pen, R(14.5f, 4.8f, 7.2f, 14.4f), -52f, 104f);
                    break;

                case LucideIconKind.VolumeX:
                    g.DrawPolygon(pen, new[] { P(11, 5), P(6, 9), P(2, 9), P(2, 15), P(6, 15), P(11, 19) });
                    g.DrawLine(pen, P(22, 9), P(16, 15));
                    g.DrawLine(pen, P(16, 9), P(22, 15));
                    break;

                case LucideIconKind.KeyRound:
                    g.DrawEllipse(pen, R(3.0f, 9.5f, 9.0f, 9.0f));
                    g.DrawLine(pen, P(11.0f, 12.0f), P(20.5f, 4.5f));
                    g.DrawLine(pen, P(17.5f, 7.0f), P(20.0f, 9.5f));
                    g.DrawLine(pen, P(14.8f, 9.2f), P(16.8f, 11.2f));
                    break;

                case LucideIconKind.UserCog:
                    {
                        // Hinh nguoi (trai) + banh rang quan tri nho (goc duoi phai)
                        g.DrawEllipse(pen, R(5.4f, 3.0f, 7.2f, 7.2f));
                        g.DrawArc(pen, R(2.4f, 13.0f, 13.2f, 10.6f), 192f, 118f);

                        float cx = ox + 17.6f * u;
                        float cy = oy + 16.6f * u;
                        float rCore = 2.6f * u;
                        float rTooth = 4.3f * u;
                        g.DrawEllipse(pen, cx - rCore, cy - rCore, rCore * 2f, rCore * 2f);
                        for (int i = 0; i < 6; i++)
                        {
                            double ang = i * Math.PI / 3.0;
                            float x1 = cx + (float)((rCore + 0.3f * u) * Math.Cos(ang));
                            float y1 = cy + (float)((rCore + 0.3f * u) * Math.Sin(ang));
                            float x2 = cx + (float)(rTooth * Math.Cos(ang));
                            float y2 = cy + (float)(rTooth * Math.Sin(ang));
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                    }
                    break;

                case LucideIconKind.Palette:
                    using (var pPal = new GraphicsPath())
                    {
                        pPal.AddBezier(P(12f, 21.8f), P(6.4f, 21.8f), P(2.2f, 17.5f), P(2.2f, 12.0f));
                        pPal.AddBezier(P(2.2f, 12.0f), P(2.2f, 6.4f), P(6.5f, 2.2f), P(12.2f, 2.2f));
                        pPal.AddBezier(P(12.2f, 2.2f), P(17.8f, 2.2f), P(21.8f, 6.0f), P(21.8f, 10.6f));
                        pPal.AddBezier(P(21.8f, 10.6f), P(21.8f, 13.6f), P(19.6f, 15.6f), P(16.6f, 15.6f));
                        pPal.AddLine(P(16.6f, 15.6f), P(14.5f, 15.6f));
                        pPal.AddBezier(P(14.5f, 15.6f), P(12.9f, 15.6f), P(12.4f, 17.1f), P(13.4f, 18.4f));
                        pPal.AddBezier(P(13.4f, 18.4f), P(14.6f, 19.9f), P(13.8f, 21.8f), P(12f, 21.8f));
                        pPal.CloseFigure();
                        g.DrawPath(pen, pPal);
                    }
                    g.FillEllipse(dotBrush, R(12.3f, 5.3f, 2.4f, 2.4f));
                    g.FillEllipse(dotBrush, R(16.3f, 9.3f, 2.4f, 2.4f));
                    g.FillEllipse(dotBrush, R(7.3f, 6.3f, 2.4f, 2.4f));
                    g.FillEllipse(dotBrush, R(5.3f, 11.3f, 2.4f, 2.4f));
                    break;

                case LucideIconKind.Stethoscope:
                    g.DrawLine(pen, P(5.2f, 2.3f), P(5.2f, 4.3f));
                    g.DrawLine(pen, P(10.8f, 2.3f), P(10.8f, 4.3f));
                    using (var pU = new GraphicsPath())
                    {
                        pU.AddLine(P(5.2f, 3.3f), P(4.2f, 3.3f));
                        pU.AddBezier(P(4.2f, 3.3f), P(2.8f, 3.3f), P(2.4f, 4.1f), P(2.4f, 5.4f));
                        pU.AddLine(P(2.4f, 5.4f), P(2.4f, 8.8f));
                        pU.AddBezier(P(2.4f, 8.8f), P(2.4f, 12.4f), P(5.0f, 14.4f), P(8.0f, 14.4f));
                        pU.AddBezier(P(8.0f, 14.4f), P(11.0f, 14.4f), P(13.6f, 12.4f), P(13.6f, 8.8f));
                        pU.AddLine(P(13.6f, 8.8f), P(13.6f, 5.4f));
                        pU.AddBezier(P(13.6f, 5.4f), P(13.6f, 4.1f), P(13.2f, 3.3f), P(11.8f, 3.3f));
                        pU.AddLine(P(11.8f, 3.3f), P(10.8f, 3.3f));
                        g.DrawPath(pen, pU);
                    }
                    using (var pTube = new GraphicsPath())
                    {
                        pTube.AddBezier(P(8.0f, 14.4f), P(8.0f, 19.6f), P(11.0f, 21.4f), P(13.8f, 21.4f));
                        pTube.AddBezier(P(13.8f, 21.4f), P(17.2f, 21.4f), P(19.0f, 19.2f), P(19.0f, 14.2f));
                        g.DrawPath(pen, pTube);
                    }
                    g.DrawEllipse(pen, R(16.7f, 9.5f, 4.6f, 4.6f));
                    break;
            }

            g.PixelOffsetMode = oldPixel;
            g.SmoothingMode = oldSmooth;
        }
    }
}
