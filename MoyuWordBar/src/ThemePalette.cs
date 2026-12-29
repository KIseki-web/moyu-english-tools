using System;
using System.Windows.Media;

namespace MoyuWordBar
{
    public class ThemePalette
    {
        public bool IsDark { get; set; }

        public Brush BarBg { get; set; }
        public Brush BarBorder { get; set; }
        public Brush PopupBg { get; set; }
        public Brush PopupBorder { get; set; }
        public Brush WindowBg { get; set; }
        public Brush CardBg { get; set; }
        public Brush CardBorder { get; set; }
        public Brush TextPrimary { get; set; }
        public Brush TextSecondary { get; set; }
        public Brush TextMuted { get; set; }
        public Brush Divider { get; set; }
        public Brush HoverBg { get; set; }
        public Brush AccentBlue { get; set; }
        public Brush OkColor { get; set; }
        public Brush OkHoverBg { get; set; }
        public Brush WarnColor { get; set; }
        public Brush WarnHoverBg { get; set; }
        public Brush KillColor { get; set; }
        public Brush KillHoverBg { get; set; }
        public Brush BadgeBg { get; set; }
        public Brush InputBg { get; set; }
        public Brush RowAltBg { get; set; }
        public Brush SelectedBg { get; set; }

        public static bool ResolveIsDark(string themeSetting)
        {
            if (themeSetting == "dark") return true;
            if (themeSetting == "light") return false;
            return !Storage.IsWindowsLightTaskbar();
        }

        public static ThemePalette Create(string themeSetting)
        {
            bool dark = ResolveIsDark(themeSetting);
            ThemePalette p = new ThemePalette();
            p.IsDark = dark;

            if (dark)
            {
                p.BarBg = BrushFrom("#FF1E2228");
                p.BarBorder = BrushFrom("#38FFFFFF");
                p.PopupBg = BrushFrom("#FA22262C");
                p.PopupBorder = BrushFrom("#36FFFFFF");
                p.WindowBg = BrushFrom("#1A1D21");
                p.CardBg = BrushFrom("#23272E");
                p.CardBorder = BrushFrom("#343A45");
                p.TextPrimary = BrushFrom("#F1F5F9");
                p.TextSecondary = BrushFrom("#CBD5E1");
                p.TextMuted = BrushFrom("#9AA4B4");
                p.Divider = BrushFrom("#2BFFFFFF");
                p.HoverBg = BrushFrom("#1EFFFFFF");
                p.AccentBlue = BrushFrom("#60A5FA");
                p.OkColor = BrushFrom("#4ADE80");
                p.OkHoverBg = BrushFrom("#2B22C55E");
                p.WarnColor = BrushFrom("#FBBF24");
                p.WarnHoverBg = BrushFrom("#2BF59E0B");
                p.KillColor = BrushFrom("#FB7185");
                p.KillHoverBg = BrushFrom("#2BF43F5E");
                p.BadgeBg = BrushFrom("#2260A5FA");
                p.InputBg = BrushFrom("#15181C");
                p.RowAltBg = BrushFrom("#1F2329");
                p.SelectedBg = BrushFrom("#2D3B55");
            }
            else
            {
                p.BarBg = BrushFrom("#FFF2F4F7");
                p.BarBorder = BrushFrom("#2E0F172A");
                p.PopupBg = BrushFrom("#FCFFFFFF");
                p.PopupBorder = BrushFrom("#280F172A");
                p.WindowBg = BrushFrom("#F4F6F9");
                p.CardBg = BrushFrom("#FFFFFF");
                p.CardBorder = BrushFrom("#E2E8F0");
                p.TextPrimary = BrushFrom("#111827");
                p.TextSecondary = BrushFrom("#374151");
                p.TextMuted = BrushFrom("#6B7280");
                p.Divider = BrushFrom("#200F172A");
                p.HoverBg = BrushFrom("#120F172A");
                p.AccentBlue = BrushFrom("#2563EB");
                p.OkColor = BrushFrom("#15803D");
                p.OkHoverBg = BrushFrom("#2022C55E");
                p.WarnColor = BrushFrom("#B45309");
                p.WarnHoverBg = BrushFrom("#22F59E0B");
                p.KillColor = BrushFrom("#BE123C");
                p.KillHoverBg = BrushFrom("#1EF43F5E");
                p.BadgeBg = BrushFrom("#1A2563EB");
                p.InputBg = BrushFrom("#FFFFFF");
                p.RowAltBg = BrushFrom("#F8FAFC");
                p.SelectedBg = BrushFrom("#DBEAFE");
            }
            return p;
        }

        public static SolidColorBrush BrushFrom(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }
}
