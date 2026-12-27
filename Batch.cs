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
        readonly bool[] picks = new bool[10];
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
            for (int n = 1; n <= 9; n++)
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
            return Enumerable.Range(1, 9).Where(i => picks[i]).ToArray();
        }

        int[] Opened()
        {
            return Enumerable.Range(1, 9).Where(i => wins[i] != null && wins[i].Valid()).ToArray();
        }

        void DrawCheck(int n)
        {
            var t = tiles[n];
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
            if (busy)
                return;
            picks[n] = !picks[n];
            DrawCheck(n);
            Pop(tiles[n].pick);
            BatchControls();
        }

        void ClearPicks()
        {
            if (busy)
                return;
            for (int n = 1; n <= 9; n++)
                if (picks[n])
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

            for (int n = 1; n <= 9; n++)
                if (tiles[n].holder.Visibility == Visibility.Visible)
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
            RenameButton(pickAll, use ? "Clear" : "Select all");
            pickAll.IsEnabled = !busy && (!liveOnly || active.Length > 0 || use);
            RenameButton(launchAll, use ? "Open & tile (" + count + ")" : "Open & tile");
            launchAll.IsEnabled = can && use;
            layout.IsEnabled = can && (!use ? active.Length > 0 : active.Intersect(selection).Any());
            layout.ToolTip = use ? "Tile selected windows that are already open" : "Tile all open Muse windows in account order";
            parkButton.IsEnabled = can && (use || active.Length > 0);
            Hint(parkButton, use ? "Open and minimize selected Muse windows (" + count + ")" : "Minimize all open Muse windows to the taskbar");
        }

        async void PaintSoon()
        {
            await Task.Delay(120);
            if (!finished)
                Paint();
        }

        void LaunchBatch()
        {
            RunBatch(Picked(), true, false);
        }

        void ArrangeOpen()
        {
            RunBatch(picks.Any(p => p) ? Picked() : Opened(), false, false);
        }

        void BackgroundBatch()
        {
            bool selected = picks.Any(p => p);
            RunBatch(selected ? Picked() : Opened(), selected, true);
        }

        async void RunBatch(int[] slots, bool start, bool background)
        {
            if (busy || fault || slots.Length == 0)
                return;
            var group = slots.Distinct().OrderBy(i => i).ToArray();
            busy = true;
            message = "";
            Paint();
            try
            {
                await Scan();
                if (fault || finished)
                    return;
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
                        catch (Exception)
                        {
                            deadline[n] = DateTime.MinValue;
                            continue;
                        }

                        Paint();
                        await Task.Delay(94);
                    }

                    while (!finished && !fault && group.Any(i => deadline[i] != DateTime.MinValue))
                    {
                        await Task.Delay(126);
                        await Scan();
                    }
                }

                if (finished || fault)
                    return;
                var list = group.Select(n => wins[n]).Where(t => t != null && t.Valid()).ToList();
                var failed = group.Where(n => !list.Any(t => t.slot == n)).ToArray();
                bool incomplete = start && failed.Length > 0;
                if (incomplete)
                    message = "Couldn’t open " + (failed.Length == 1 ? "account " : "accounts ") + String.Join(", ", failed.Select(i => i.ToString("00")));
                if (list.Count == 0)
                    return;
                if (background)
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
