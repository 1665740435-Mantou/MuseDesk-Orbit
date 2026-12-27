// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Threading;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.Reflection;

[assembly: AssemblyTitle("MuseDesk")]
[assembly: AssemblyDescription("A desktop window manager for Muse accounts")]
[assembly: AssemblyCopyright("Copyright 2026 1665740435-Mantou. GPL-3.0-only.")]
[assembly: AssemblyVersion("2.5.0.0")]

namespace MuseDesk
{
    public class Profile
    {
        public string Name = "", Note = "", Image = "", Email = "";
        public int Tone;
        public bool Plain;
    }

    partial class Desk : Window
    {
        const int MaxVisible = 9;
        const int InitialAccounts = 9;
        int Total { get { return profiles.Length - 1; } }
        Profile[] profiles = new Profile[InitialAccounts + 1];
        Browser.Target[] wins;
        DateTime[] deadline;
        bool busy = true, fault = false, checking = false, finished = false;
        string message = "";
        DispatcherTimer poll = new DispatcherTimer();
        static readonly string file = Path.Combine(Browser.Home, "names.xml");
        void Save(Profile[] data = null)
        {
            Directory.CreateDirectory(Browser.Home);
            using (var f = File.Create(file + ".tmp"))
                new XmlSerializer(typeof(Profile[])).Serialize(f, data ?? profiles);
            if (File.Exists(file))
                File.Replace(file + ".tmp", file, null);
            else
                File.Move(file + ".tmp", file);
        }

        void Read()
        {
            if (File.Exists(file))
            {
                using (var f = File.OpenRead(file))
                    profiles = (Profile[])new XmlSerializer(typeof(Profile[])).Deserialize(f);
                if (profiles == null || profiles.Length < 2)
                    throw new InvalidDataException("Invalid local account data.");
            }

            for (int i = 1; i <= Total; i++)
                if (profiles[i] == null)
                    profiles[i] = new Profile();
            ResizeSlots();
        }

        // Slot zero stays reserved for compatibility with earlier names.xml files.
        // Appending never renumbers an account or changes its Chrome directory.
        void ResizeSlots()
        {
            int capacity = profiles.Length;
            Array.Resize(ref wins, capacity);
            Array.Resize(ref deadline, capacity);
            Array.Resize(ref tiles, capacity);
            Array.Resize(ref picks, capacity);
            Array.Resize(ref captions, capacity);
            Array.Resize(ref avatarCache, capacity);
        }

        void Paint()
        {
            int count = 0, waiting = 0;
            for (int n = 1; n <= Total; n++)
            {
                bool live = wins[n] != null;
                if (live)
                {
                    count++;
                    deadline[n] = DateTime.MinValue;
                }

                if (deadline[n] != DateTime.MinValue && deadline[n] < DateTime.UtcNow)
                {
                    deadline[n] = DateTime.MinValue;
                    message = "Some windows took too long to open. Try opening those accounts again.";
                }

                bool pending = deadline[n] != DateTime.MinValue;
                if (pending)
                    waiting++;
                if (tiles[n] != null)
                    PaintTile(n, live, pending);
            }

            UpdateControls(count, waiting);
            int ms = waiting > 0 ? 145 : WindowState == WindowState.Minimized ? 6000 : 2150;
            if (poll.Interval.TotalMilliseconds != ms)
                poll.Interval = TimeSpan.FromMilliseconds(ms);
        }

        Task current;
        Task Scan()
        {
            if (!checking)
                current = ScanNow();
            return current;
        }

        async Task ScanNow()
        {
            checking = true;
            try
            {
                var before = wins;
                var found = await Task.Run(() => Browser.Find(before));
                // A new account may have been saved during the WMI query.
                Array.Resize(ref found, profiles.Length);
                wins = found;
                fault = false;
            }
            catch (Exception)
            {
                fault = true;
            }
            finally
            {
                checking = false;
                Paint();
                SyncCaptions();
            }
        }

        Desk()
        {
            Read();
            InitUI();
            Closed += (s, e) =>
            {
                finished = true;
                poll.Stop();
                StopCaptions();
            };
            poll.Tick += async (s, e) =>
            {
                if (!busy)
                    await Scan();
            };
            Loaded += async (s, e) =>
            {
                Paint();
                await Scan();
                busy = false;
                Paint();
                poll.Start();
#if PREVIEW
                await Preview();
#else
                await RestorePack();
#endif
            };
            Activated += async (s, e) =>
            {
                if (!busy && !finished)
                    await Scan();
            };
        }

        [STAThread]
        public static void Main()
        {
            bool first;
            using (var active = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MuseDesk_" + Path.GetFileName(Browser.Home), out first))
            {
                if (!first)
                {
                    active.Set();
                    return;
                }

                try
                {
                    var app = new Application();
                    var desk = new Desk();
                    var reg = ThreadPool.RegisterWaitForSingleObject(active, delegate (object state, bool timeout)
                    {
                        desk.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (desk.WindowState == WindowState.Minimized)
                                desk.WindowState = WindowState.Normal;
                            desk.Activate();
                            desk.Topmost = true;
                            desk.Topmost = false;
                        }));
                    }, null, Timeout.Infinite, false);
                    app.Run(desk);
                    reg.Unregister(null);
                }
                catch (Exception e)
                {
#if PREVIEW
                    File.WriteAllText("error.txt", e.ToString());
#else
                    MessageBox.Show("Could not start MuseDesk.\n" + e.GetBaseException().Message, "MuseDesk");
#endif
                }
            }
        }
    }
}
