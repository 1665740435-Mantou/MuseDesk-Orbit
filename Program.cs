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
[assembly: AssemblyVersion("2.4.0.0")]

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
        Profile[] profiles = new Profile[10];
        Browser.Target[] wins = new Browser.Target[10];
        DateTime[] deadline = new DateTime[10];
        bool busy = true, fault = false, checking = false, finished = false;
        string message = "";
        DispatcherTimer poll = new DispatcherTimer();
        static readonly string file = Path.Combine(Browser.Home, "names.xml");
        void Save()
        {
            Directory.CreateDirectory(Browser.Home);
            using (var f = File.Create(file + ".tmp"))
                new XmlSerializer(typeof(Profile[])).Serialize(f, profiles);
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
                if (profiles == null || profiles.Length != 10)
                    throw new InvalidDataException("Invalid local account data.");
            }

            for (int i = 1; i < 10; i++)
                if (profiles[i] == null)
                    profiles[i] = new Profile();
        }

        void Paint()
        {
            int count = 0, waiting = 0;
            for (int n = 1; n <= 9; n++)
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
                wins = await Task.Run(() => Browser.Find(before));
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

        void Launch(int n)
        {
            if (busy || fault || deadline[n] != DateTime.MinValue)
                return;
            message = "";
            if (wins[n] != null && wins[n].Valid())
            {
                Browser.Focus(wins[n].handle);
                PaintSoon();
                return;
            }

            wins[n] = null;
            try
            {
                Browser.Open(n);
                deadline[n] = DateTime.UtcNow.AddSeconds(25);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Could not open window");
            }

            Paint();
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
