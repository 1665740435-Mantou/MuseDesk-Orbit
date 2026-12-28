// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace MuseDesk
{
    internal static class Browser
    {
#if TEST
        const string DataDirectory = "MuseDeskPreview261";
        internal static string Site = "about:blank";
#else
        const string DataDirectory = "MuseDesk";
        internal const string Site = "https://muse.ai/";
#endif
        internal static readonly string Home = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DataDirectory);

        internal static string Folder(int n)
        {
            return Path.Combine(Home, "Profiles", n.ToString("00", CultureInfo.InvariantCulture));
        }

        internal static string Chrome()
        {
            foreach (string dir in new[] { "ProgramW6432", "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" })
            {
                string name = Path.Combine(Environment.GetEnvironmentVariable(dir) ?? "", @"Google\Chrome\Application\chrome.exe");
                if (File.Exists(name) && Path.IsPathRooted(name))
                    return name;
            }

            throw new FileNotFoundException("MuseDesk couldn’t find Google Chrome. Check that Chrome is installed in its default location.");
        }

        internal static void Open(int n, bool background = false)
        {
            string folder = Folder(n);
            Directory.CreateDirectory(folder);
            string args = "--user-data-dir=\"" + folder + "\" --no-first-run --no-default-browser-check --app=\"" + Site + "\"";
            var spec = new ProcessStartInfo(Chrome(), args)
            {
                UseShellExecute = background
            };
            if (background)
                spec.WindowStyle = ProcessWindowStyle.Minimized;
            using (Process p = Process.Start(spec))
            {
            }
        }

        internal delegate bool Callback(IntPtr hwnd, IntPtr param);
        [DllImport("user32.dll")]
        internal static extern bool EnumWindows(Callback fn, IntPtr data);
        [DllImport("user32.dll")]
        internal static extern bool IsWindowVisible(IntPtr w);
        [DllImport("user32.dll")]
        internal static extern bool IsIconic(IntPtr w);
        [DllImport("user32.dll")]
        static extern bool IsZoomed(IntPtr w);
        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr w, int arg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int GetClassName(IntPtr w, StringBuilder s, int len);
#if TEST
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr w, StringBuilder s, int len);
#endif
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool PostMessage(IntPtr w, uint msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr w, out int id);
        [DllImport("user32.dll")]
        static extern bool ShowWindowAsync(IntPtr w, int how);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr w);
        [DllImport("user32.dll")]
        static extern bool FlashWindow(IntPtr w, bool invert);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")]
        internal static extern bool GetWindowRect(IntPtr w, out Box r);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CommandLineToArgvW(string s, out int count);
        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr ptr);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
        [StructLayout(LayoutKind.Sequential)]
        internal struct Box
        {
            public int left, top, right, bottom;
        }

        internal static void Dark(Window w)
        {
            int yes = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref yes, 4);
        }

        internal static void Focus(IntPtr h)
        {
            if (IsIconic(h))
                ShowWindowAsync(h, 9);
            if (!SetForegroundWindow(h))
                FlashWindow(h, true);
        }

        static int Identify(string cmd, int slotLimit, out bool appMode)
        {
            appMode = false;
            if (String.IsNullOrEmpty(cmd))
                return 0;
            int count, slot = 0;
            IntPtr a = CommandLineToArgvW(cmd, out count);
            if (a == IntPtr.Zero)
                return 0;
            try
            {
                const string key = "--user-data-dir=";
                bool seenApp = false;
                for (int i = 1; i < count; i++)
                {
                    string arg = Marshal.PtrToStringUni(Marshal.ReadIntPtr(a, i * IntPtr.Size));
                    if (arg.StartsWith("--type=", StringComparison.Ordinal))
                        return 0;
                    if (arg.StartsWith("--app=", StringComparison.Ordinal))
                    {
                        appMode = !seenApp && String.Equals(arg, "--app=" + Site, StringComparison.Ordinal);
                        seenApp = true;
                    }
                    if (arg.StartsWith(key, StringComparison.Ordinal))
                    {
                        // Parse one candidate per process. Only accept our exact, canonical slot path.
                        string path = arg.Substring(key.Length);
                        int start = path.LastIndexOf(Path.DirectorySeparatorChar) + 1;
                        if (slot != 0 || start == 0 ||
                            !Int32.TryParse(path.Substring(start), NumberStyles.None, CultureInfo.InvariantCulture, out slot) ||
                            slot < 1 || slot >= slotLimit ||
                            !String.Equals(path, Folder(slot), StringComparison.OrdinalIgnoreCase))
                            return 0;
                    }
                }

                return slot;
            }
            finally
            {
                LocalFree(a);
            }
        }

        internal class Target
        {
            public int pid, slot;
            public bool appMode, singleWindow;
            public IntPtr handle;
            public bool Valid()
            {
                int id;
                return IsWindowVisible(handle) && GetWindowThreadProcessId(handle, out id) != 0 && id == pid;
            }
        }

        static bool ChromeWindow(IntPtr h)
        {
            if (!IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero) // GW_OWNER
                return false;
            var name = new StringBuilder(100);
            GetClassName(h, name, name.Capacity);
            return name.ToString() == "Chrome_WidgetWin_1";
        }

        internal static Target[] Find(Target[] previous)
        {
            Target[] windows = new Target[previous.Length];
            Dictionary<int, int> map = new Dictionary<int, int>();
            HashSet<int> appProcesses = new HashSet<int>();
            using (var search = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='chrome.exe' AND CommandLine LIKE '%MuseDesk%' AND NOT CommandLine LIKE '%--type=%'"))
            using (var results = search.Get())
            {
                foreach (ManagementObject row in results)
                    using (row)
                    {
                        bool appMode;
                        int slot = Identify(row["CommandLine"] as string, windows.Length, out appMode);
                        if (slot > 0)
                        {
                            int id = Convert.ToInt32(row["ProcessId"]);
                            map[id] = slot;
                            if (appMode)
                                appProcesses.Add(id);
                        }
                    }
            }

            if (map.Count == 0)
                return windows;
            EnumWindows(delegate (IntPtr h, IntPtr arg)
            {
                int id, slot;
                GetWindowThreadProcessId(h, out id);
                if (!map.TryGetValue(id, out slot) || !ChromeWindow(h))
                    return true;
                // A second top-level window makes the account ambiguous for closing,
                // even if we can keep tracking the original window for tiling.
                bool single = windows[slot] == null;
                if (!single)
                    windows[slot].singleWindow = false;
                if (windows[slot] == null || (previous[slot] != null && previous[slot].handle == h))
                    windows[slot] = new Target
                    {
                        pid = id,
                        slot = slot,
                        handle = h,
                        appMode = appProcesses.Contains(id),
                        singleWindow = single
                    };
                return true;
            }, IntPtr.Zero);
            return windows;
        }

        // A Chrome app window retains its Windows AppUserModelID while its document
        // title changes. A normal Chrome window for the same profile has a different ID.
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetAt(uint index, out PropertyKey key);
            [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct PropertyKey { public Guid format; public uint id; }
        [StructLayout(LayoutKind.Explicit, Size = 24)]
        struct PropVariant
        {
            [FieldOffset(0)] public ushort type;
            [FieldOffset(8)] public IntPtr data;
        }
        [DllImport("shell32.dll")]
        static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropertyStore store);
        [DllImport("ole32.dll")]
        static extern int PropVariantClear(ref PropVariant value);

        static string WindowAppId(IntPtr h)
        {
            Guid iid = typeof(IPropertyStore).GUID;
            IPropertyStore store = null;
            try
            {
                if (SHGetPropertyStoreForWindow(h, ref iid, out store) < 0 || store == null)
                    return null;
                var key = new PropertyKey { format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), id = 5 };
                PropVariant value;
                if (store.GetValue(ref key, out value) < 0) return null;
                try
                {
                    return value.type == 31 ? Marshal.PtrToStringUni(value.data) : null; // VT_LPWSTR
                }
                finally { PropVariantClear(ref value); }
            }
            catch (COMException) { return null; }
            finally { if (store != null) Marshal.ReleaseComObject(store); }
        }

        internal static bool CanClose(Target t)
        {
            if (t == null || t.slot < 1 || !t.appMode || !t.singleWindow || !t.Valid() || !ChromeWindow(t.handle))
                return false;
#if TEST
            // Offline fixture windows use file:// instead of the production URL.
            if (Site.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                var text = new StringBuilder(192);
                if (GetWindowText(t.handle, text, text.Capacity) <= 0) return false;
                string title = text.ToString().Trim();
                return title.StartsWith("Test ", StringComparison.Ordinal) && title.EndsWith(" window", StringComparison.Ordinal);
            }
#endif
            // A missing or mismatched ID cannot be overridden by a page title.
            return WindowAppId(t.handle) == "Chrome.muse.ai_/." +
                t.slot.ToString("00", CultureInfo.InvariantCulture) + ".Default";
        }

        // Ask Chrome to close only this window. Chrome may prompt or decline.
        internal static bool RequestClose(Target t)
        {
            const uint WM_CLOSE = 0x0010;
            return CanClose(t) && t.Valid() && PostMessage(t.handle, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        }

        internal static void Park(Target t)
        {
            if (t != null && t.Valid() && !IsIconic(t.handle))
                ShowWindowAsync(t.handle, 7);
        }

        internal static bool Restore(List<Target> list)
        {
            bool changed = false;
            foreach (var t in list)
                if (t.Valid() && (IsIconic(t.handle) || IsZoomed(t.handle)))
                {
                    ShowWindowAsync(t.handle, 9);
                    changed = true;
                }

            return changed;
        }

        internal static bool InPlace(List<Target> list, IntPtr manager)
        {
            var cells = TileLayout.Plan(System.Windows.Forms.Screen.FromHandle(manager).WorkingArea, list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                Box b;
                if (!t.Valid() || IsIconic(t.handle) || IsZoomed(t.handle) || !GetWindowRect(t.handle, out b))
                    return false;
                var r = cells[i];
                if (Math.Abs(b.left - r.Left) > 2 || Math.Abs(b.top - r.Top) > 2 || Math.Abs(b.right - r.Right) > 2 || Math.Abs(b.bottom - r.Bottom) > 2)
                    return false;
            }

            return true;
        }

        internal static int Arrange(List<Target> list, IntPtr manager)
        {
            var area = System.Windows.Forms.Screen.FromHandle(manager).WorkingArea;
            if (list.Count == 0)
                return 0;
            var cells = TileLayout.Plan(area, list.Count);
            int done = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var rect = cells[i];
                var t = list[i];
                if (t.Valid() && SetWindowPos(t.handle, IntPtr.Zero, rect.Left, rect.Top, rect.Width, rect.Height, 0x0010 | 0x4000))
                    done++;
            }

            return done;
        }
    }
}
