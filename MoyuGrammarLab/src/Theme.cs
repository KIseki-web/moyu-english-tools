using System;
using System.Windows;
using System.Windows.Media;

namespace MoyuGrammarLab
{
    public class StudioPalette
    {
        public bool IsDark { get; set; }

        // Solid/base surfaces
        public Brush AppBg { get; set; }
        public Brush ShellBg { get; set; }
        public Brush ShellBorder { get; set; }
        public Brush SidebarBg { get; set; }
        public Brush SidebarBorder { get; set; }
        public Brush CardBg { get; set; }
        public Brush CardAltBg { get; set; }
        public Brush CardBorder { get; set; }
        public Brush CardBorderSpecular { get; set; }
        public Brush CardBorderHover { get; set; }
        public Brush TextPrimary { get; set; }
        public Brush TextSecondary { get; set; }
        public Brush TextMuted { get; set; }
        public Brush Accent { get; set; }
        public Brush AccentGrad { get; set; }
        public Brush AccentSoft { get; set; }
        public Brush AccentHover { get; set; }
        public Color AccentShadowColor { get; set; }
        public Brush Ok { get; set; }
        public Brush OkSoft { get; set; }
        public Brush Warn { get; set; }
        public Brush WarnSoft { get; set; }
        public Brush Danger { get; set; }
        public Brush DangerSoft { get; set; }
        public Brush HoverBg { get; set; }
        public Brush InputBg { get; set; }
        public Brush ChipBg { get; set; }
        public Brush ChipBorder { get; set; }
        public Brush NavActiveBg { get; set; }
        public Brush Divider { get; set; }
        public Brush ScrollThumb { get; set; }
        public Brush ScrollThumbHover { get; set; }
        public Color ShadowColor { get; set; }
        public double ShadowOpacity { get; set; }

        // Ambient glow orbs behind frosted glass for 3D atmospheric depth
        public Brush Orb1 { get; set; }
        public Brush Orb2 { get; set; }
        public Brush Orb3 { get; set; }
        public Brush TopSheen { get; set; }
        public Brush TitleBarBg { get; set; }
        public Brush CloseHoverBg { get; set; }

        public static bool ResolveIsDark(string theme)
        {
            if (theme == "dark") return true;
            if (theme == "light") return false;
            return !Storage.IsWindowsLightTheme();
        }

        public static StudioPalette Create(string theme)
        {
            bool dark = ResolveIsDark(theme);
            StudioPalette p = new StudioPalette();
            p.IsDark = dark;

            if (dark)
            {
                p.AppBg = B("#F211151E");
                p.ShellBg = MakeVerticalGrad("#F4161B26", "#F710141C");
                p.ShellBorder = MakeVerticalGrad("#4AFFFFFF", "#18FFFFFF");
                p.SidebarBg = MakeVerticalGrad("#B819202E", "#CE131823");
                p.SidebarBorder = B("#24FFFFFF");
                p.TitleBarBg = B("#401B2230");

                // Frosted 3D glass card surface (slightly brighter top edge -> deeper base)
                p.CardBg = MakeVerticalGrad("#C2252D3D", "#C81C222F");
                p.CardAltBg = MakeVerticalGrad("#B82C3548", "#BF222937");
                p.CardBorder = MakeVerticalGrad("#34FFFFFF", "#10FFFFFF");
                p.CardBorderSpecular = MakeVerticalGrad("#4CFFFFFF", "#16FFFFFF");
                p.CardBorderHover = B("#8869A8FF");

                p.TextPrimary = B("#F3F6FC");
                p.TextSecondary = B("#D0D8E8");
                p.TextMuted = B("#8F9BB0");

                p.Accent = B("#60A5FA");
                p.AccentGrad = MakeLinearGrad("#70B2FF", "#3B82F6", 0, 0, 1, 1);
                p.AccentSoft = B("#2860A5FA");
                p.AccentHover = MakeLinearGrad("#80BCFF", "#4E90FA", 0, 0, 1, 1);
                p.AccentShadowColor = ColorFrom("#3B82F6");

                p.Ok = B("#4ADE80");
                p.OkSoft = B("#2222C55E");
                p.Warn = B("#FBBF24");
                p.WarnSoft = B("#24F59E0B");
                p.Danger = B("#FB7185");
                p.DangerSoft = B("#26F43F5E");

                p.HoverBg = B("#1EFFFFFF");
                p.InputBg = B("#A80E121A");
                p.ChipBg = MakeVerticalGrad("#30FFFFFF", "#18FFFFFF");
                p.ChipBorder = B("#2AFFFFFF");
                p.NavActiveBg = MakeLinearGrad("#385B9CF5", "#185B9CF5", 0, 0, 1, 0);
                p.Divider = B("#1EFFFFFF");

                p.ScrollThumb = B("#36FFFFFF");
                p.ScrollThumbHover = B("#60FFFFFF");
                p.ShadowColor = ColorFrom("#000000");
                p.ShadowOpacity = 0.40;

                p.Orb1 = MakeRadialOrb("#443B82F6", "#003B82F6");
                p.Orb2 = MakeRadialOrb("#306366F1", "#006366F1");
                p.Orb3 = MakeRadialOrb("#2606B6D4", "#0006B6D4");
                p.TopSheen = MakeVerticalGrad("#18FFFFFF", "#00FFFFFF");
                p.CloseHoverBg = B("#D9E11D48");
            }
            else
            {
                p.AppBg = B("#F4EEF2F8");
                p.ShellBg = MakeVerticalGrad("#F7F3F6FB", "#F9E9EEF6");
                p.ShellBorder = MakeVerticalGrad("#D8FFFFFF", "#4094A3B8");
                p.SidebarBg = MakeVerticalGrad("#C8FFFFFF", "#B8F2F6FC");
                p.SidebarBorder = B("#220F172A");
                p.TitleBarBg = B("#50FFFFFF");

                // Light frosted glass cards
                p.CardBg = MakeVerticalGrad("#E8FFFFFF", "#CCF8FAFD");
                p.CardAltBg = MakeVerticalGrad("#D8F8FAFF", "#C4EEF3FA");
                p.CardBorder = MakeVerticalGrad("#F0FFFFFF", "#2694A3B8");
                p.CardBorderSpecular = MakeVerticalGrad("#FFFFFFFF", "#3694A3B8");
                p.CardBorderHover = B("#AA3B82F6");

                p.TextPrimary = B("#0F172A");
                p.TextSecondary = B("#334155");
                p.TextMuted = B("#64748B");

                p.Accent = B("#2563EB");
                p.AccentGrad = MakeLinearGrad("#3B82F6", "#1D4ED8", 0, 0, 1, 1);
                p.AccentSoft = B("#1E2563EB");
                p.AccentHover = MakeLinearGrad("#4F90F8", "#2563EB", 0, 0, 1, 1);
                p.AccentShadowColor = ColorFrom("#2563EB");

                p.Ok = B("#15803D");
                p.OkSoft = B("#1A16A34A");
                p.Warn = B("#B45309");
                p.WarnSoft = B("#1ED97706");
                p.Danger = B("#BE123C");
                p.DangerSoft = B("#18E11D48");

                p.HoverBg = B("#120F172A");
                p.InputBg = B("#DCFFFFFF");
                p.ChipBg = MakeVerticalGrad("#E0FFFFFF", "#B8EDF2F8");
                p.ChipBorder = B("#260F172A");
                p.NavActiveBg = MakeLinearGrad("#2A2563EB", "#102563EB", 0, 0, 1, 0);
                p.Divider = B("#180F172A");

                p.ScrollThumb = B("#2E0F172A");
                p.ScrollThumbHover = B("#500F172A");
                p.ShadowColor = ColorFrom("#1E293B");
                p.ShadowOpacity = 0.14;

                p.Orb1 = MakeRadialOrb("#3860A5FA", "#0060A5FA");
                p.Orb2 = MakeRadialOrb("#2A818CF8", "#00818CF8");
                p.Orb3 = MakeRadialOrb("#2422D3EE", "#0022D3EE");
                p.TopSheen = MakeVerticalGrad("#70FFFFFF", "#00FFFFFF");
                p.CloseHoverBg = B("#E8E11D48");
            }
            return p;
        }

        public static Color ColorFrom(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static SolidColorBrush B(string hex)
        {
            SolidColorBrush br = new SolidColorBrush(ColorFrom(hex));
            br.Freeze();
            return br;
        }

        public static LinearGradientBrush MakeVerticalGrad(string topHex, string bottomHex)
        {
            return MakeLinearGrad(topHex, bottomHex, 0, 0, 0, 1);
        }

        public static LinearGradientBrush MakeLinearGrad(string hex1, string hex2, double x1, double y1, double x2, double y2)
        {
            LinearGradientBrush lg = new LinearGradientBrush();
            lg.StartPoint = new Point(x1, y1);
            lg.EndPoint = new Point(x2, y2);
            lg.GradientStops.Add(new GradientStop(ColorFrom(hex1), 0.0));
            lg.GradientStops.Add(new GradientStop(ColorFrom(hex2), 1.0));
            lg.Freeze();
            return lg;
        }

        public static RadialGradientBrush MakeRadialOrb(string centerHex, string edgeHex)
        {
            RadialGradientBrush rg = new RadialGradientBrush();
            rg.Center = new Point(0.5, 0.5);
            rg.GradientOrigin = new Point(0.5, 0.5);
            rg.RadiusX = 0.5;
            rg.RadiusY = 0.5;
            rg.GradientStops.Add(new GradientStop(ColorFrom(centerHex), 0.0));
            rg.GradientStops.Add(new GradientStop(ColorFrom(edgeHex), 1.0));
            rg.Freeze();
            return rg;
        }
    }
}
