// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Shapes;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;
using Path = System.IO.Path;

namespace MuseDesk
{
    partial class Desk
    {
        Caption[] captions = new Caption[0];
        readonly List<Caption> activeCaptions = new List<Caption>();
        readonly DispatcherTimer captionWatch = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(480)
        };
        readonly string captionPreference = Path.Combine(Browser.Home, "title-style.txt");
        bool customCaptions = true;
        Button styleButton;
        void CaptionButton(Panel parent)
        {
            try
            {
                customCaptions = !File.Exists(captionPreference) || File.ReadAllText(captionPreference).Trim() != "original";
            }
            catch
            {
            }

            styleButton = Add(parent, Btn("", SwitchStyle, null, clear, ink, 32));
            styleButton.Width = 124;
            styleButton.Margin = M(0, 0, 8);
            captionWatch.Tick += (s, e) =>
            {
                foreach (var caption in activeCaptions)
                    caption.Tick();
            };
            ShowStyle();
        }

        void ShowStyle()
        {
            var content = Row();
            styleButton.Content = content;
            var fg = customCaptions ? violet : muted;
            Add(content, IconOf("M4,4H20Q22,4 22,6V18Q22,20 20,20H4Q2,20 2,18V6Q2,4 4,4Z M3,9H21 M6,6.5H7", fg, 17, 1.6));
            Add(content, Txt(customCaptions ? "Profile titles" : "Chrome titles", 13, fg, true)).Margin = M(7);
            styleButton.Background = B(customCaptions ? "CAFFFFFF" : "5AFFFFFF");
            Hint(styleButton, customCaptions ? "Restore Chrome’s original title bars" : "Show account avatars and names in Muse title bars");
        }

        void SwitchStyle()
        {
            customCaptions = !customCaptions;
            ShowStyle();
            SyncCaptions();
            try
            {
                Directory.CreateDirectory(Browser.Home);
                File.WriteAllText(captionPreference, customCaptions ? "account" : "original");
                Notify(customCaptions ? "Muse windows now show profile titles" : "Chrome title bars restored");
            }
            catch
            {
                Notify("Couldn’t save this setting. It applies to this session only.");
            }
        }

        void InvalidateCaption(int n)
        {
            if (captions[n] != null)
                captions[n].Redraw();
        }

        void SyncCaptions()
        {
            activeCaptions.Clear();
            for (int n = 1; n < captions.Length; n++)
            {
                var target = n < wins.Length ? wins[n] : null;
                var c = captions[n];
                bool use = customCaptions && !fault && !finished && target != null && target.appMode;
                if (c != null && (!use || !c.Matches(target)))
                {
                    c.Dispose();
                    captions[n] = null;
                }

                if (!use)
                    continue;
                if (captions[n] == null)
                {
                    captions[n] = new Caption(this, target);
                    captions[n].Tick();
                }

                activeCaptions.Add(captions[n]);
            }

            if (activeCaptions.Count > 0 && !captionWatch.IsEnabled)
                captionWatch.Start();
            else if (activeCaptions.Count == 0)
                captionWatch.Stop();
        }

        void StopCaptions()
        {
            captionWatch.Stop();
            activeCaptions.Clear();
            for (int n = 1; n < captions.Length; n++)
                if (captions[n] != null)
                {
                    captions[n].Dispose();
                    captions[n] = null;
                }
        }

        BitmapSource MakeBanner(int n, int pixelWidth, int pixelHeight, int dpi, bool maximized)
        {
            double d = dpi / 96.0, w = pixelWidth / d, h = pixelHeight / d;
            var p = profiles[n];
            var host = new Grid
            {
                Width = w,
                Height = h,
                UseLayoutRounding = false,
                ClipToBounds = true
            };
            System.Windows.Documents.TextElement.SetFontFamily(host, FontFamily);
            var fade = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            fade.GradientStops.Add(new GradientStop(C("302A43"), 0));
            fade.GradientStops.Add(new GradientStop(C("262334"), .41));
            fade.GradientStops.Add(new GradientStop(C("202020"), .91));
            fade.GradientStops.Add(new GradientStop(C("00202020"), 1));
            Add(host, new Border { Background = fade, CornerRadius = new CornerRadius(maximized ? 0 : 7, 0, 0, 0) });
            var row = Add(host, Row());
            row.HorizontalAlignment = H.Left;
            row.Margin = M(maximized ? 8 : 10, 0, 0, 0);
            var src = avatarCache[n] ?? Photo(p, n);
            double size = Math.Min(24, h - 5);
            var photo = Add(row, new Grid { Width = size, Height = size, VerticalAlignment = V.Center });
            Add(photo, src == null ? Sphere(n, size) : Round(src, size));
            Add(photo, new Ellipse { Stroke = B("5BFFFFFF"), StrokeThickness = .8, IsHitTestVisible = false });
            bool named = !String.IsNullOrWhiteSpace(p.Name);
            string number = n.ToString("00");
            var label = Add(row, Txt(named ? p.Name : "Account " + number, 13, "FBF9FF", true));
            double badgeWidth = 36 + (number.Length - 2) * 7;
            bool showNumber = named && w > 166 + badgeWidth;
            double reserved = 10 + size + 8 + (showNumber ? badgeWidth : 0) + (w > 185 ? 60 : 0) + 10;
            label.Margin = M(8, 0, 0, 1);
            label.MaxWidth = Math.Max(46, Math.Min(160, w - reserved));
            if (showNumber)
            {
                var digits = Txt(number, 10.8, "DBCFFF", true);
                Add(row, new Border { Child = digits, CornerRadius = new CornerRadius(5), Padding = M(5, 1, 5, 2), Margin = M(7), Background = B("26C8ACFF"), VerticalAlignment = V.Center });
            }

            if (w > 185)
            {
                Add(row, new Border { Width = 1, Height = 11, Background = B("46D7CFEB"), Margin = M(11, 0, 11, 0) });
                Add(row, Txt("Muse", 12.5, "C8C3D9", true)).Margin = M(0, 0, 0, 1);
            }

            host.Measure(new Size(w, h));
            host.Arrange(new Rect(0, 0, w, h));
            host.UpdateLayout();
            var bm = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi, dpi, PixelFormats.Pbgra32);
            bm.Render(host);
            bm.Freeze();
            return bm;
        }

        // A click-through, owned surface. Chrome owns all window controls and every web interaction.
        sealed class Caption : IDisposable
        {
            [StructLayout(LayoutKind.Sequential)]
            struct Pt
            {
                public int X, Y;
                public Pt(int x, int y)
                {
                    X = x;
                    Y = y;
                }
            }

            [StructLayout(LayoutKind.Sequential)]
            struct Blend
            {
                public byte op, flags, alpha, format;
            }

            [StructLayout(LayoutKind.Sequential)]
            struct Dib
            {
                public int size, width, height;
                public short planes, depth;
                public int compression, sizeImage, xppm, yppm, colors, important;
            }

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            static extern IntPtr CreateWindowEx(int ex, string cls, string title, int style, int x, int y, int w, int h, IntPtr owner, IntPtr menu, IntPtr instance, IntPtr param);
            [DllImport("user32.dll")]
            static extern bool DestroyWindow(IntPtr h);
            [DllImport("user32.dll")]
            static extern bool IsWindow(IntPtr h);
            [DllImport("user32.dll")]
            static extern bool IsZoomed(IntPtr h);
            [DllImport("user32.dll")]
            static extern bool ShowWindow(IntPtr h, int cmd);
            [DllImport("user32.dll")]
            static extern uint GetDpiForWindow(IntPtr h);
            [DllImport("user32.dll")]
            static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
            [DllImport("user32.dll")]
            static extern bool ClientToScreen(IntPtr h, ref Pt p);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            static extern int GetWindowText(IntPtr h, StringBuilder value, int n);
            [DllImport("user32.dll")]
            static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr wp, IntPtr lp, uint flags, int timeout, out IntPtr ret);
            [DllImport("dwmapi.dll")]
            static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
            [DllImport("dwmapi.dll")]
            static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
            [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
            static extern int DwmRect(IntPtr h, int attr, out Browser.Box value, int size);
            [DllImport("user32.dll")]
            static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Pt at, ref Pt size, IntPtr source, ref Pt start, int key, ref Blend blend, int flags);
            [DllImport("gdi32.dll")]
            static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")]
            static extern bool DeleteDC(IntPtr dc);
            [DllImport("gdi32.dll")]
            static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
            [DllImport("gdi32.dll")]
            static extern bool DeleteObject(IntPtr obj);
            [DllImport("gdi32.dll")]
            static extern IntPtr CreateDIBSection(IntPtr dc, ref Dib info, uint usage, out IntPtr bits, IntPtr section, uint offset);
            delegate void WinEvent(IntPtr hook, uint evt, IntPtr window, int obj, int child, uint thread, uint time);
            [DllImport("user32.dll")]
            static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr mod, WinEvent callback, uint pid, uint tid, uint flags);
            [DllImport("user32.dll")]
            static extern bool UnhookWinEvent(IntPtr hook);
            readonly Desk desk;
            readonly Browser.Target target;
            readonly IntPtr parent;
            readonly WinEvent callback;
            readonly IntPtr events;
            IntPtr strip;
            bool disposed, scheduled, visible, zoomed, dirty = true, edgeless;
            int originalBorder = -1;
            int x, y, width, height, dpi, windowWidth, windowHeight;
            public Caption(Desk host, Browser.Target owner)
            {
                desk = host;
                target = owner;
                parent = owner.handle;
                callback = Event;
                events = SetWinEventHook(0x800B, 0x800C, IntPtr.Zero, callback, (uint)owner.pid, 0, 2);
            }

            public bool Matches(Browser.Target b)
            {
                return b != null && parent == b.handle && b.pid == target.pid;
            }

            void Event(IntPtr hook, uint evt, IntPtr hwnd, int obj, int child, uint thread, uint time)
            {
                if (disposed || hwnd != parent || obj != 0 || child != 0 || scheduled || desk.Dispatcher.HasShutdownStarted)
                    return;
                scheduled = true;
                desk.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    scheduled = false;
                    Tick();
                }));
            }

            void Hide()
            {
                if (strip != IntPtr.Zero && visible && IsWindow(strip))
                    ShowWindow(strip, 0);
                ResetBorder();
                visible = false;
            }

            void ResetBorder()
            {
                int pid;
                if (edgeless && Browser.GetWindowThreadProcessId(parent, out pid) != 0 && pid == target.pid)
                    DwmSetWindowAttribute(parent, 34, ref originalBorder, 4);
                edgeless = false;
            }

            public void Dispose()
            {
                disposed = true;
                if (events != IntPtr.Zero)
                    UnhookWinEvent(events);
                ResetBorder();
                if (strip != IntPtr.Zero && IsWindow(strip))
                    DestroyWindow(strip);
                strip = IntPtr.Zero;
            }

            public void Redraw()
            {
                dirty = true;
                Tick();
            }

            bool Recognised()
            {
                int cloaked;
                if (!target.Valid() || Browser.IsIconic(parent) || (DwmGetWindowAttribute(parent, 14, out cloaked, 4) == 0 && cloaked != 0))
                    return false;
                var buf = new StringBuilder(192);
                GetWindowText(parent, buf, buf.Capacity);
                string title = buf.ToString().Trim();
#if PREVIEW
                if (title.StartsWith("Test Title "))
                    return true;
#endif
                return title == "Muse — Your Personal AI Agent from Meta" || title == "Muse" || title == "Muse - Your Personal AI Agent from Meta";
            }

            int Hit(int sx, int sy)
            {
                IntPtr val;
                if (SendMessageTimeout(parent, 0x84, IntPtr.Zero, new IntPtr((sy << 16) | (sx & 65535)), 2, 22, out val) == IntPtr.Zero)
                    return -1;
                return val.ToInt32();
            }

            // Only draw over a verified caption. Disable the strip in fullscreen, dialogs and unfamiliar layouts.
            int MeasureEnd(int left, int top, int width, double d)
            {
                int probe = left + Math.Min(width / 2, (int)(145 * d)), low = top + (int)(17 * d), high = top + (int)(46 * d);
                if (Hit(probe, low) != 2 || Hit(probe, high) != 1)
                    return 0;
                while (high - low > 1)
                {
                    int mid = (high + low) / 2;
                    int result = Hit(probe, mid);
                    if (result == 2)
                        low = mid;
                    else if (result == 1)
                        high = mid;
                    else
                        return 0;
                }

                return low;
            }

            public void Tick()
            {
                if (disposed)
                    return;
                try
                {
                    Update();
                }
                catch
                {
                    Hide();
                }
            }

            void Update()
            {
                if (!Recognised())
                {
                    Hide();
                    return;
                }

                Browser.Box b, f;
                if (!Browser.GetWindowRect(parent, out b) || DwmRect(parent, 9, out f, 16) != 0)
                {
                    Hide();
                    return;
                }

                bool max = IsZoomed(parent);
                int ndpi = (int)GetDpiForWindow(parent);
                if (ndpi < 72 || ndpi > 480)
                {
                    Hide();
                    return;
                }

                double d = ndpi / 96.0;
                int ww = b.right - b.left, wh = b.bottom - b.top;
                var origin = new Pt();
                if (!ClientToScreen(parent, ref origin))
                {
                    Hide();
                    return;
                }

                int nx = Math.Max(f.left, origin.X), ny = f.top;
                int nw = Math.Min((int)Math.Round(446 * d), f.right - nx - (int)Math.Ceiling(174 * d));
                if (nw < d * 158)
                {
                    Hide();
                    return;
                }

                bool measure = !visible || zoomed != max || ndpi != dpi || ww != windowWidth || wh != windowHeight;
                int nh = height;
                if (measure)
                {
                    int end = MeasureEnd(b.left, b.top, ww, d);
                    nh = end - ny;
                    if (end == 0 || nh < 22 * d || nh > 40 * d)
                    {
                        Hide();
                        return;
                    }
                }

                if (strip == IntPtr.Zero || !IsWindow(strip))
                {
                    const int layered = 0x80000, transparent = 0x20, tool = 0x80, noActivate = 0x08000000;
                    strip = CreateWindowEx(layered | transparent | tool | noActivate, "STATIC", "", unchecked((int)0x80000000), nx, ny, nw, nh, parent, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                    if (strip == IntPtr.Zero)
                        return;
                    dirty = true;
                }

                if (dirty || width != nw || height != nh || ndpi != dpi || max != zoomed)
                {
                    var img = desk.MakeBanner(target.slot, nw, nh, ndpi, max);
                    if (!Upload(img, nx, ny))
                    {
                        Hide();
                        return;
                    }

                    dirty = false;
                }
                else if (!visible || x != nx || y != ny)
                {
                    SetWindowPos(strip, IntPtr.Zero, nx, ny, 0, 0, 0x0015);
                }

                x = nx;
                y = ny;
                width = nw;
                height = nh;
                dpi = ndpi;
                zoomed = max;
                windowWidth = ww;
                windowHeight = wh;
                if (!visible)
                {
                    int old, none = -2;
                    originalBorder = DwmGetWindowAttribute(parent, 34, out old, 4) == 0 ? old : -1;
                    edgeless = DwmSetWindowAttribute(parent, 34, ref none, 4) == 0;
                }

                if (!visible || !Browser.IsWindowVisible(strip))
                    ShowWindow(strip, 8);
                visible = true;
            }

            bool Upload(BitmapSource img, int left, int top)
            {
                int w = img.PixelWidth, h = img.PixelHeight;
                IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    return false;
                var header = new Dib
                {
                    size = 40,
                    width = w,
                    height = -h,
                    planes = 1,
                    depth = 32
                };
                IntPtr bits, obj = CreateDIBSection(dc, ref header, 0, out bits, IntPtr.Zero, 0);
                if (obj == IntPtr.Zero)
                {
                    DeleteDC(dc);
                    return false;
                }

                IntPtr prev = SelectObject(dc, obj);
                try
                {
                    img.CopyPixels(Int32Rect.Empty, bits, w * h * 4, w * 4);
                    var at = new Pt(left, top);
                    var dims = new Pt(w, h);
                    var start = new Pt();
                    var blend = new Blend
                    {
                        alpha = 255,
                        format = 1
                    };
                    return UpdateLayeredWindow(strip, IntPtr.Zero, ref at, ref dims, dc, ref start, 0, ref blend, 2);
                }
                finally
                {
                    SelectObject(dc, prev);
                    DeleteObject(obj);
                    DeleteDC(dc);
                }
            }

#if PREVIEW
            internal IntPtr TestHandle
            {
                get
                {
                    return strip;
                }
            }
#endif
        }
    }
}
