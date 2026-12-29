using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace MoyuGrammarLab
{
    public static class UiHelpers
    {
        public static System.Windows.Media.FontFamily MainFont = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
        public static System.Windows.Media.FontFamily MonoFont = new System.Windows.Media.FontFamily("Consolas, Cascadia Mono, Segoe UI");

        public static Border MakeCard(StudioPalette p, Thickness padding, Thickness margin)
        {
            Border b = new Border();
            b.Background = p.CardBg;
            b.BorderBrush = p.CardBorderSpecular;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(12);
            b.Padding = padding;
            b.Margin = margin;
            b.Effect = MakeSoftShadow(p, 16, 4, p.ShadowOpacity * 0.65);
            return b;
        }

        public static DropShadowEffect MakeSoftShadow(StudioPalette p, double blur, double depth, double opacity)
        {
            DropShadowEffect fx = new DropShadowEffect();
            fx.Color = p.ShadowColor;
            fx.BlurRadius = blur;
            fx.ShadowDepth = depth;
            fx.Direction = 270;
            fx.Opacity = opacity;
            fx.RenderingBias = RenderingBias.Performance;
            fx.Freeze();
            return fx;
        }

        public static DropShadowEffect MakeAccentGlow(StudioPalette p, double blur, double opacity)
        {
            DropShadowEffect fx = new DropShadowEffect();
            fx.Color = p.AccentShadowColor;
            fx.BlurRadius = blur;
            fx.ShadowDepth = 2;
            fx.Direction = 270;
            fx.Opacity = opacity;
            fx.RenderingBias = RenderingBias.Performance;
            fx.Freeze();
            return fx;
        }

        public static Border MakeBadge(string text, System.Windows.Media.Brush bg, System.Windows.Media.Brush fg, double fontSize)
        {
            Border b = new Border();
            b.Background = bg;
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(8, 3, 8, 3);
            b.VerticalAlignment = VerticalAlignment.Center;
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.Foreground = fg;
            tb.FontSize = fontSize;
            tb.FontWeight = FontWeights.SemiBold;
            b.Child = tb;
            return b;
        }

        public static Button MakeFlatButton(string text, StudioPalette p, bool primary, double padX, double padY, double fontSize)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.FontFamily = MainFont;
            btn.FontSize = fontSize;
            btn.FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal;
            btn.Cursor = Cursors.Hand;
            btn.Padding = new Thickness(padX, padY, padX, padY);
            btn.BorderThickness = new Thickness(1);
            btn.Focusable = true;

            System.Windows.Media.Brush normalBg = primary ? p.AccentGrad : p.ChipBg;
            System.Windows.Media.Brush hoverBg = primary ? p.AccentHover : p.CardAltBg;
            System.Windows.Media.Brush normalFg = primary ? System.Windows.Media.Brushes.White : p.TextPrimary;
            System.Windows.Media.Brush border = primary ? StudioPalette.B("#40FFFFFF") : p.CardBorderSpecular;

            btn.Background = normalBg;
            btn.Foreground = normalFg;
            btn.BorderBrush = border;
            if (primary)
            {
                btn.Effect = MakeAccentGlow(p, 12, p.IsDark ? 0.42 : 0.28);
            }

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            // Smooth subtle opacity hover feel
            btn.MouseEnter += delegate
            {
                if (!btn.IsEnabled) return;
                btn.Background = hoverBg;
                if (!primary) btn.BorderBrush = p.CardBorderHover;
                DoubleAnimation da = new DoubleAnimation(0.90, 1.0, TimeSpan.FromMilliseconds(130));
                btn.BeginAnimation(UIElement.OpacityProperty, da);
            };
            btn.MouseLeave += delegate
            {
                if (!btn.IsEnabled) return;
                btn.Background = normalBg;
                btn.BorderBrush = border;
            };
            btn.IsEnabledChanged += delegate
            {
                btn.Opacity = btn.IsEnabled ? 1.0 : 0.48;
            };
            return btn;
        }

        public static void AnimateIn(UIElement el, double offsetY, int durationMs)
        {
            if (el == null) return;
            TranslateTransform tt = el.RenderTransform as TranslateTransform;
            if (tt == null)
            {
                tt = new TranslateTransform();
                el.RenderTransform = tt;
            }

            el.Opacity = 0.0;
            tt.Y = offsetY;

            CubicEase fadeEase = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(durationMs));
            fade.EasingFunction = fadeEase;

            QuarticEase slideEase = new QuarticEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation slide = new DoubleAnimation(offsetY, 0.0, TimeSpan.FromMilliseconds(durationMs + 40));
            slide.EasingFunction = slideEase;

            el.BeginAnimation(UIElement.OpacityProperty, fade);
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        public static void ApplyModernScrollBarResources(ResourceDictionary resources, StudioPalette p)
        {
            // Minimal floating rounded pill scrollbar replacing harsh classic Windows scrollbar
            string thumbNormal = p.IsDark ? "#38FFFFFF" : "#300F172A";
            string thumbHover = p.IsDark ? "#66FFFFFF" : "#550F172A";
            string xaml = string.Format(
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
                "<Setter Property='Background' Value='Transparent'/>" +
                "<Setter Property='Width' Value='8'/>" +
                "<Setter Property='MinWidth' Value='8'/>" +
                "<Setter Property='Margin' Value='0,6,2,6'/>" +
                "<Setter Property='Template'><Setter.Value>" +
                "<ControlTemplate TargetType='ScrollBar'>" +
                "<Track x:Name='PART_Track' IsDirectionReversed='True'>" +
                "<Track.Thumb><Thumb>" +
                "<Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Border x:Name='bd' CornerRadius='3.5' Margin='1,2,1,2' Background='{0}'/>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='IsMouseOver' Value='True'>" +
                "<Setter TargetName='bd' Property='Background' Value='{1}'/>" +
                "</Trigger></ControlTemplate.Triggers>" +
                "</ControlTemplate></Thumb.Template>" +
                "</Thumb></Track.Thumb></Track>" +
                "</ControlTemplate></Setter.Value></Setter>" +
                "<Style.Triggers>" +
                "<Trigger Property='Orientation' Value='Horizontal'>" +
                "<Setter Property='Width' Value='Auto'/>" +
                "<Setter Property='MinWidth' Value='0'/>" +
                "<Setter Property='Height' Value='8'/>" +
                "<Setter Property='Margin' Value='6,0,6,2'/>" +
                "<Setter Property='Template'><Setter.Value>" +
                "<ControlTemplate TargetType='ScrollBar'>" +
                "<Track x:Name='PART_Track' IsDirectionReversed='False'>" +
                "<Track.Thumb><Thumb>" +
                "<Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Border x:Name='bd' CornerRadius='3.5' Margin='2,1,2,1' Background='{0}'/>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='IsMouseOver' Value='True'>" +
                "<Setter TargetName='bd' Property='Background' Value='{1}'/>" +
                "</Trigger></ControlTemplate.Triggers>" +
                "</ControlTemplate></Thumb.Template>" +
                "</Thumb></Track.Thumb></Track>" +
                "</ControlTemplate></Setter.Value></Setter>" +
                "</Trigger></Style.Triggers></Style>",
                thumbNormal, thumbHover);

            try
            {
                Style sbStyle = (Style)System.Windows.Markup.XamlReader.Parse(xaml);
                resources[typeof(ScrollBar)] = sbStyle;
            }
            catch (Exception ex)
            {
                Storage.LogError("ApplyModernScrollBarResources", ex);
            }
        }

        public static ImageSource CreateAppIcon()
        {
            try
            {
                using (Bitmap bmp = new Bitmap(64, 64))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.Clear(System.Drawing.Color.Transparent);

                        Rectangle rect = new Rectangle(4, 4, 56, 56);
                        using (GraphicsPath path = RoundedRect(rect, 15))
                        using (System.Drawing.Drawing2D.LinearGradientBrush lg = new System.Drawing.Drawing2D.LinearGradientBrush(
                            rect,
                            System.Drawing.Color.FromArgb(255, 108, 174, 255),
                            System.Drawing.Color.FromArgb(255, 43, 108, 240),
                            LinearGradientMode.ForwardDiagonal))
                        {
                            g.FillPath(lg, path);
                        }
                        using (GraphicsPath path = RoundedRect(new Rectangle(5, 5, 54, 54), 14))
                        using (System.Drawing.Pen pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(140, 255, 255, 255), 2f))
                        {
                            g.DrawPath(pen, path);
                        }
                        using (Font f = new Font("Segoe UI", 34, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel))
                        using (SolidBrush fg = new SolidBrush(System.Drawing.Color.White))
                        {
                            StringFormat sf = new StringFormat();
                            sf.Alignment = StringAlignment.Center;
                            sf.LineAlignment = StringAlignment.Center;
                            g.DrawString("G", f, fg, new RectangleF(0, 1, 64, 62), sf);
                        }
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        ms.Position = 0;
                        PngBitmapDecoder dec = new PngBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        return dec.Frames[0];
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static string ScopeLabel(string scope)
        {
            if (scope == "L1") return "L1 零基础生活词";
            if (scope == "L2") return "L2 日常实用词";
            if (scope == "L3") return "L3 高频短语";
            if (scope == "MISTAKE") return "错词/不认识专练";
            if (scope == "LEARNING") return "学习中/待复习";
            if (scope == "CUSTOM") return "自定义词库";
            return "全部词库混刷";
        }

        public static string ModeLabel(string mode)
        {
            if (mode == "copy") return "跟打巩固";
            if (mode == "listen") return "听音拼写";
            return "看中默写";
        }
    }
}
