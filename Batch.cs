// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using V = System.Windows.VerticalAlignment;

namespace MuseDesk
{
    partial class Desk
    {
        const string mailGlyph = "M4,4H20Q22,4 22,6V18Q22,20 20,20H4Q2,20 2,18V6Q2,4 4,4Z M3,6L12,13 21,6";
        const string downGlyph = "M4,13V17 Q4,20 7,20H17Q20,20 20,17V13 M12,3V15 M7,10L12,15 17,10";
        const string eyeGlyph = "M1.5,12 Q12,-3 22.5,12 Q12,27 1.5,12 Z M15.5,12 A3.5,3.5 0 1 0 8.5,12 A3.5,3.5 0 1 0 15.5,12";
        bool[] picks = new bool[0];
        bool masked = true, editMail;
        Button parkButton, maskButton, pickAll;
        void EyeIcon()
        {
            maskButton.Content = IconOf(masked ? "M2,2L22,22 M9,5 Q16,3 22.5,12 L19,16 M5,8 L1.5,12 Q9,22 17,18 M8,9 Q6,16 14,15" : eyeGlyph, masked ? violet : ink, 20);
            Hint(maskButton, masked ? "Show all emails" : "Hide all emails");
        }

        void ToggleMask()
        {
            FinishEdit(true);
            masked = !masked;
            EyeIcon();
            foreach (int n in pageSlots)
                DisplayMail(n);
            Pop(maskButton);
        }

        void DisplayMail(int n)
        {
            var t = tiles[n];
            string value = profiles[n].Email ?? "";
            bool empty = value.Length == 0;
            t.address.Text = empty ? "Add email" : masked ? "••••••••••" : value;
            t.address.Foreground = B(empty ? "837D98" : muted);
            Hint(t.email, empty ? "Add a local email label" : masked ? "Email hidden. Click the eye icon to reveal it." : "Click to edit email");
        }

        void BeginMail(int n)
        {
            FinishEdit(true);
            if (masked && !string.IsNullOrEmpty(profiles[n].Email))
            {
                Notify("Click the eye icon to show emails before editing.");
                return;
            }

            var t = tiles[n];
            editing = n;
            editMail = true;
            t.email.Visibility = Visibility.Hidden;
            editBar = Add(t.mailRow, new StackPanel { VerticalAlignment = V.Center });
            var outline = Add(editBar, new Border { CornerRadius = new CornerRadius(8), BorderBrush = B("A68DF0"), BorderThickness = new Thickness(1), Background = B(white), Height = 28 });
            var input = new DockPanel();
            outline.Child = input;
            var save = Add(input, Btn("", () => FinishEdit(true), ok, soft, violet, 23));
            DockPanel.SetDock(save, Dock.Right);
            save.Focusable = false;
            Hint(save, "Save email");
            editBox = Add(input, new TextBox { Text = profiles[n].Email ?? "", MaxLength = 254, Margin = M(4, 0, 3), FontSize = 13, Foreground = B(ink), BorderThickness = new Thickness(0), CaretBrush = B(violet), VerticalContentAlignment = V.Center });
            Hint(editBox, "Stored on this device only · Enter to save, Esc to cancel");
            editBox.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Return || e.Key == Key.Escape || e.Key == Key.Tab)
                {
                    e.Handled = true;
                    FinishEdit(e.Key != Key.Escape);
                }
            };
            editBox.Focus();
            editBox.SelectAll();
        }

        int[] Picked()
        {
            return Enumerable.Range(1, Total).Where(i => picks[i]).ToArray();
        }

        int[] Opened()
        {
            return Enumerable.Range(1, Total).Where(i => wins[i] != null && wins[i].Valid()).ToArray();
        }

        void DrawCheck(int n)
        {
            var t = tiles[n];
            if (t == null)
                return;
            bool chosen = picks[n];
            var ring = new Border
            {
                Width = 21,
                Height = 21,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1.4),
                Background = B(chosen ? violet : white),
                BorderBrush = B(chosen ? violet : "C7C2D9")
            };
            if (chosen)
                ring.Child = IconOf(ok, white, 15, 2.6);
            t.pick.Content = ring;
            Hint(t.pick, (chosen ? "Deselect account " : "Select account ") + n.ToString("00"));
            t.card.Background = chosen ? Grad("FEFCFF", "F0ECFF", 60) : Grad("FAFFFFFF", "C3FFFFFF", 62);
            t.card.BorderBrush = B(chosen ? "926FF7" : white);
        }

        void Toggle(int n)
        {
            if (busy || n < 1 || n > Total)
                return;
            if (!picks[n] && Picked().Length >= MaxVisible)
            {
                Notify("Select up to nine accounts across all pages.");
                return;
            }
            picks[n] = !picks[n];
            DrawCheck(n);
            if (tiles[n] != null)
                Pop(tiles[n].pick);
            BatchControls();
        }

        void ClearPicks()
        {
            if (busy)
                return;
            foreach (int n in Picked())
            {
                picks[n] = false;
                DrawCheck(n);
            }

            BatchControls();
        }

        void ToggleAll()
        {
            if (busy)
                return;
            if (picks.Any(p => p))
            {
                ClearPicks();
                return;
            }

            foreach (int n in pageSlots.Take(MaxVisible))
            {
                picks[n] = true;
                DrawCheck(n);
            }

            BatchControls();
        }

        static void RenameButton(Button b, string label)
        {
            var row = (StackPanel)b.Content;
            var text = (TextBlock)row.Children[row.Children.Count - 1];
            if (text.Text != label)
            {
                text.Text = label;
                AutomationProperties.SetName(b, label);
            }
        }

        void BatchControls()
        {
            int[] active = Opened(), selection = Picked();
            int count = selection.Length;
            bool use = count > 0, can = !busy && !fault;
            RenameButton(pickAll, use ? "Clear" : "Select page");
            pickAll.IsEnabled = !busy && (pageSlots.Length > 0 || use);
            RenameButton(launchAll, use ? "Open & tile (" + count + ")" : "Open & tile");
            launchAll.IsEnabled = can && use;
            layout.IsEnabled = can && (!use ? active.Length > 0 : active.Intersect(selection).Any());
            layout.ToolTip = use ? "Tile selected windows that are already open" :
                active.Length > MaxVisible ? "Tile visible Muse windows only" : "Tile all open Muse windows in account order";
            parkButton.IsEnabled = can && (use || active.Length > 0);
            Hint(parkButton, use ? "Open and minimize selected Muse windows (" + count + ")" : "Minimize all open Muse windows to the taskbar");
            UpdatePager();
        }

        async void Launch(int n)
        {
            await OperateWindows(new[] { n }, true, false, true);
        }

        void LaunchBatch()
        {
            RunBatch(Picked(), true, false);
        }

        void ArrangeOpen()
        {
            int[] group = Picked();
            if (group.Length == 0)
            {
                group = Opened();
                if (group.Length > MaxVisible)
                {
                    group = group.Where(i => !Browser.IsIconic(wins[i].handle)).ToArray();
                    if (group.Length == 0 || group.Length > MaxVisible)
                    {
                        Notify("Select up to nine open accounts to tile.");
                        return;
                    }
                }
            }
            RunBatch(group, false, false);
        }

        void BackgroundBatch()
        {
            bool selected = picks.Any(p => p);
            RunBatch(selected ? Picked() : Opened(), selected, true);
        }

        async void RunBatch(int[] slots, bool start, bool background)
        {
            await OperateWindows(slots, start, background, false);
        }

        // Reserve space before starting or restoring Chrome. Minimize only the
        // excess windows outside the requested group, and wait for confirmation.
        async Task<bool> MakeRoom(int[] group)
        {
            int pending = Enumerable.Range(1, Total).Count(n => !group.Contains(n) &&
                deadline[n] != DateTime.MinValue && wins[n] == null);
            int capacity = MaxVisible - group.Length - pending;
            if (capacity < 0)
                return false;
            for (int attempt = 0; attempt <= 5 && !finished; attempt++)
            {
                var other = Opened().Where(n => !group.Contains(n) && !Browser.IsIconic(wins[n].handle)).ToArray();
                if (other.Length <= capacity)
                    return true;
                if (attempt == 5)
                    break;
                foreach (int n in other.Skip(capacity).Reverse())
                    Browser.Park(wins[n]);
                await Task.Delay(110);
            }
            return false;
        }

        async Task OperateWindows(int[] slots, bool start, bool background, bool single)
        {
            if (busy || fault || finished || slots.Length == 0)
                return;
            var group = slots.Where(i => i > 0 && i <= Total).Distinct().OrderBy(i => i).ToArray();
            if (group.Length == 0)
                return;
            // Park all is the only operation allowed to affect more than nine.
            if ((start || !background) && group.Length > MaxVisible)
            {
                Notify("Select up to nine accounts across all pages.");
                return;
            }
            busy = true;
            message = "";
            Paint();
            try
            {
                await Scan();
                if (fault || finished)
                    return;
                if (!start)
                    group = group.Where(n => wins[n] != null && wins[n].Valid()).ToArray();
                if (group.Length == 0)
                    return;
                if (!background && !await MakeRoom(group))
                {
                    message = "Couldn’t make room. Minimize a Muse window and try again.";
                    return;
                }
                if (start)
                {
                    foreach (int n in group)
                    {
                        if (finished)
                            return;
                        if ((wins[n] != null && wins[n].Valid()) || deadline[n] != DateTime.MinValue)
                            continue;
                        wins[n] = null;
                        try
                        {
                            Browser.Open(n, background);
                            deadline[n] = DateTime.UtcNow.AddSeconds(18);
                        }
                        catch (Exception ex)
                        {
                            deadline[n] = DateTime.MinValue;
                            if (single)
                            {
                                MessageBox.Show(this, ex.Message, "Could not open window");
                                return;
                            }
                            continue;
                        }

                        Paint();
                        await Task.Delay(94);
                    }

                    while (!finished && !fault && group.Any(i => deadline[i] != DateTime.MinValue))
                    {
                        await Task.Delay(126);
                        if (finished)
                            return;
                        await Scan();
                        if (background && !finished && !fault)
                            foreach (int n in group)
                                Browser.Park(wins[n]);
                    }
                }

                if (finished || fault)
                    return;
                var list = group.Select(n => wins[n]).Where(t => t != null && t.Valid()).ToList();
                var failed = start ? group.Where(n => !list.Any(t => t.slot == n)).ToArray() : new int[0];
                bool incomplete = start && failed.Length > 0;
                if (incomplete)
                    message = "Couldn’t open " + (failed.Length == 1 ? "account " : "accounts ") + String.Join(", ", failed.Select(i => i.ToString("00")));
                if (list.Count == 0)
                    return;
                if (single)
                {
                    var t = list[0];
                    for (int attempt = 0; attempt < 5 && !finished && t.Valid(); attempt++)
                    {
                        Browser.Focus(t.handle);
                        await Task.Delay(120);
                        if (t.Valid() && !Browser.IsIconic(t.handle))
                            return;
                    }
                    message = "Couldn’t restore this window. Try opening it again.";
                }
                else if (background)
                {
                    for (int attempt = 0; attempt < 4 && !finished; attempt++)
                    {
                        foreach (var t in list)
                            Browser.Park(t);
                        await Task.Delay(140);
                        if (attempt > 0 && list.All(t => t.Valid() && Browser.IsIconic(t.handle)))
                            break;
                    }

                    int parked = list.Count(t => t.Valid() && Browser.IsIconic(t.handle));
                    if (!incomplete)
                        message = parked == list.Count ? parked + (parked == 1 ? " window parked." : " windows parked.") + " Click Restore to bring a window back." : "Parked " + parked + " of " + list.Count + " windows. Try again.";
                }
                else
                {
                    var manager = new WindowInteropHelper(this).Handle;
                    bool placed = false;
                    for (int attempt = 0; attempt < 4 && !finished; attempt++)
                    {
                        if (Browser.Restore(list))
                            await Task.Delay(160);
                        else if (start && attempt == 0)
                            await Task.Delay(95);
                        if (finished)
                            return;
                        Browser.Arrange(list, manager);
                        await Task.Delay(105);
                        if (!finished && Browser.InPlace(list, manager))
                        {
                            placed = true;
                            break;
                        }
                    }

                    if (finished)
                        return;
                    if (placed && !incomplete)
                    {
                        WindowState = WindowState.Minimized;
                        Browser.Focus(list[0].handle);
                    }
                    else if (!incomplete)
                        message = "Some windows didn’t fit. Select fewer accounts or try again.";
                }
            }
            catch (Exception e)
            {
                message = "Couldn’t finish arranging the windows.";
                MessageBox.Show(this, e.Message, Title);
            }
            finally
            {
                busy = false;
                if (!finished)
                    Paint();
            }
        }
    }
}
