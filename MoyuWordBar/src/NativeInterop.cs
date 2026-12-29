using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;

namespace MoyuWordBar
{
    public static class NativeInterop
    {
        public const int WM_HOTKEY = 0x0312;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int BOSS_HOTKEY_ID = 9001;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        public static void ApplyToolWindowStyle(Window window, bool hideFromAltTab)
        {
            WindowInteropHelper helper = new WindowInteropHelper(window);
            IntPtr hwnd = helper.Handle;
            if (hwnd == IntPtr.Zero) return;

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (hideFromAltTab)
            {
                exStyle |= WS_EX_TOOLWINDOW;
            }
            else
            {
                exStyle &= ~WS_EX_TOOLWINDOW;
            }
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);
        }

        public static bool ParseHotKey(string hotkeyText, out uint modifiers, out uint vk)
        {
            modifiers = 0;
            vk = 0;
            if (string.IsNullOrWhiteSpace(hotkeyText)) return false;

            string[] parts = hotkeyText.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim().ToUpperInvariant();
                if (part == "CTRL" || part == "CONTROL")
                {
                    modifiers |= MOD_CONTROL;
                }
                else if (part == "ALT")
                {
                    modifiers |= MOD_ALT;
                }
                else if (part == "SHIFT")
                {
                    modifiers |= MOD_SHIFT;
                }
                else if (part == "WIN")
                {
                    modifiers |= MOD_WIN;
                }
                else if (part.Length == 1 && part[0] >= 'A' && part[0] <= 'Z')
                {
                    vk = (uint)part[0];
                }
                else if (part.Length == 1 && part[0] >= '0' && part[0] <= '9')
                {
                    vk = (uint)part[0];
                }
                else if (part == "~" || part == "`")
                {
                    vk = 0xC0; // VK_OEM_3
                }
                else if (part == "SPACE")
                {
                    vk = 0x20;
                }
                else if (part.StartsWith("F"))
                {
                    int fn;
                    if (int.TryParse(part.Substring(1), out fn) && fn >= 1 && fn <= 12)
                    {
                        vk = (uint)(0x70 + fn - 1);
                    }
                }
            }

            if (vk == 0) return false;
            modifiers |= MOD_NOREPEAT;
            return true;
        }

        public static Rect GetWorkingAreaInDips(Window window)
        {
            double dpiX = 1.0;
            double dpiY = 1.0;
            PresentationSource source = PresentationSource.FromVisual(window);
            if (source != null && source.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformToDevice.M11;
                dpiY = source.CompositionTarget.TransformToDevice.M22;
            }

            Screen screen = Screen.PrimaryScreen;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    screen = Screen.FromHandle(hwnd);
                }
            }
            catch
            {
                screen = Screen.PrimaryScreen;
            }

            System.Drawing.Rectangle wa = screen.WorkingArea;
            return new Rect(wa.Left / dpiX, wa.Top / dpiY, wa.Width / dpiX, wa.Height / dpiY);
        }
    }

    public static class SpeechHelper
    {
        private static SpeechSynthesizer _synth;
        private static bool _initTried = false;
        private static bool _available = false;

        private static void EnsureInit()
        {
            if (_initTried) return;
            _initTried = true;
            try
            {
                _synth = new SpeechSynthesizer();
                _synth.Rate = -1; // slightly calmer pace for zero-foundation learners
                _synth.Volume = 95;

                string chosenVoice = null;
                foreach (InstalledVoice v in _synth.GetInstalledVoices())
                {
                    if (!v.Enabled) continue;
                    string culture = v.VoiceInfo.Culture != null ? v.VoiceInfo.Culture.Name : "";
                    if (string.Equals(culture, "en-US", StringComparison.OrdinalIgnoreCase))
                    {
                        chosenVoice = v.VoiceInfo.Name;
                        break;
                    }
                    if (culture.StartsWith("en-", StringComparison.OrdinalIgnoreCase) && chosenVoice == null)
                    {
                        chosenVoice = v.VoiceInfo.Name;
                    }
                }

                if (!string.IsNullOrEmpty(chosenVoice))
                {
                    _synth.SelectVoice(chosenVoice);
                }
                _synth.SetOutputToDefaultAudioDevice();
                _available = true;
            }
            catch (Exception ex)
            {
                _available = false;
                Storage.LogError("SpeechHelper.EnsureInit", ex);
            }
        }

        public static bool Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            EnsureInit();
            if (!_available || _synth == null) return false;
            try
            {
                _synth.SpeakAsyncCancelAll();
                _synth.SpeakAsync(text);
                return true;
            }
            catch (Exception ex)
            {
                Storage.LogError("SpeechHelper.Speak", ex);
                return false;
            }
        }

        public static void Dispose()
        {
            try
            {
                if (_synth != null)
                {
                    _synth.SpeakAsyncCancelAll();
                    _synth.Dispose();
                    _synth = null;
                }
            }
            catch
            {
            }
        }
    }
}
