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
        bool masked = true, editMail, reviewingClose;
        Button parkButton, maskButton, pickAll, closeBatch, confirmClose;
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
            picks[n] = !picks[n];
            DrawCheck(n);
            if (tiles[n] != null)
                Pop(tiles[n].pick);
            BatchControls();
        }

        void ReplaceSelection(IEnumerable<int> slots)
        {
            if (busy || veil.IsVisible) return;
            Array.Clear(picks, 0, picks.Length);
            foreach (int n in slots)
                picks[n] = true;
            foreach (int n in pageSlots)
                DrawCheck(n);
            BatchControls();
        }

        void ClearPicks()
        {
            ReplaceSelection(new int[0]);
        }

        void SelectPage()
        {
            if (pageSlots.Length > 0) ReplaceSelection(pageSlots);
        }

        void SelectMatches()
        {
            if (matchCount == 0) return;
            string query = search.Text.Trim();
            ReplaceSelection(Enumerable.Range(1, Total).Where(n => Matches(n, query)));
        }

        bool WholeViewSelected(int[] selected)
        {
            if (selected.Length == 0 || selected.Length != matchCount) return false;
            string query = search.Text.Trim();
            return selected.All(n => Matches(n, query));
        }

        void ToggleAll()
        {
            if (WholeViewSelected(Picked())) ClearPicks();
            else SelectMatches();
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
            bool all = WholeViewSelected(selection), large = count > MaxVisible;
            RenameButton(pickAll, all ? "Deselect all" : "Select all");
            pickAll.IsEnabled = !busy && matchCount > 0;
            pickAll.ToolTip = all ? "Clear selection (Esc)" : "Select all results across pages (Ctrl+A)";
            RenameButton(launchAll, use && !large ? "Open & tile (" + count + ")" : "Open & tile");
            launchAll.IsEnabled = can && use && !large;
            launchAll.ToolTip = large ? "Select page to open up to nine accounts." : "Select up to nine accounts to open and tile in account order";
            ToolTipService.SetShowOnDisabled(launchAll, true);
            int[] selectedOpen = active.Where(n => picks[n]).ToArray();
            // The cached scan may predate a launch, a title change or a closed popup.
            // Allow a fresh review for any selection. Only verified windows can be confirmed.
            RenameButton(closeBatch, reviewingClose ? "Checking…" : "Close selected");
            closeBatch.IsEnabled = use && !busy;
            closeBatch.ToolTip = busy ? "A window operation is in progress" :
                !use ? "Select accounts to close their open or parked windows" : "Check and review selected windows before closing";
            ToolTipService.SetShowOnDisabled(closeBatch, true);
            layout.IsEnabled = can && (!use ? active.Length > 0 : selectedOpen.Length > 0 && selectedOpen.Length <= MaxVisible);
            layout.ToolTip = use ? "Tile selected windows that are already open" :
                active.Length > MaxVisible ? "Tile visible Muse windows only" : "Tile all open Muse windows in account order";
            parkButton.IsEnabled = can && (large ? selectedOpen.Length > 0 : use || active.Length > 0);
            Hint(parkButton, large ? "Minimize only the selected windows that are already open" :
                use ? "Open and minimize selected Muse windows (" + count + ")" : "Minimize all open Muse windows to the taskbar");
            UpdatePager(selection);
        }

        // Called with busy set. A poll which started before the click cannot
        // authorize either the review list or the subsequent close request.
        async Task ScanForClose()
        {
            if (checking) await current;
            if (!finished) await Scan();
        }

        async void ReviewClose()
        {
            if (busy || finished || veil.IsVisible) return;
            var selected = Picked();
            if (selected.Length == 0) return;
            busy = reviewingClose = true;
            message = "";
            Paint();
            try
            {
                await ScanForClose();
                if (finished || veil.IsVisible) return;
                if (fault)
                {
                    Notify("Couldn’t check Chrome windows. Try again.");
                    return;
                }
                var opened = selected.Select(i => wins[i]).Where(t => t != null && t.Valid()).ToArray();
                var targets = opened.Where(Browser.CanClose).ToArray();
                if (targets.Length == 0)
                {
                    if (opened.Length == 0)
                        Notify("None of the selected accounts have open windows.");
                    else if (opened.Any(t => !t.singleWindow))
                        Notify("An account has multiple windows. Close the extra windows and try again.");
                    else
                        Notify("Couldn’t verify the selected windows. Check them in Chrome.");
                    return;
                }
                ShowClosePanel(targets);
            }
            catch (Exception)
            {
                if (!finished) Notify("Couldn’t review the selected windows. Try again.");
            }
            finally
            {
                busy = reviewingClose = false;
                if (!finished) Paint();
            }
        }

        void ShowClosePanel(Browser.Target[] targets)
        {
            string title = String.Format(targets.Length == 1 ? "Close {0} window?" : "Close {0} windows?", targets.Length);
            ShowPanel(title, 476, false);
            var explanation = Add(body, Txt("Save your work first. This closes the windows listed below, including parked ones. Your saved accounts stay in MuseDesk.", 14, "555068"));
            explanation.Margin = M(0, 12, 0, 15);
            explanation.TextWrapping = TextWrapping.Wrap;
            explanation.LineHeight = 21;
            var pane = Add(body, new Border { Background = B("F0EEFA"), CornerRadius = new CornerRadius(14), Padding = M(15, 12, 15, 12) });
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 172 };
            pane.Child = scroll;
            var ids = Txt(String.Join("    ", targets.Select(t => "#" + t.slot.ToString("00"))), 15, "4C398C", true);
            ids.TextWrapping = TextWrapping.Wrap;
            ids.LineHeight = 24;
            scroll.Content = ids;
            var included = new HashSet<int>(targets.Select(t => t.slot));
            var skipped = Picked().Where(n => wins[n] != null && !included.Contains(n)).ToArray();
            if (skipped.Length > 0)
            {
                string reason = skipped.Any(n => !wins[n].singleWindow) ? "Multiple windows or unverified identity." : "Couldn’t verify window identity.";
                string list = String.Join(", ", skipped.Take(5).Select(n => "#" + n.ToString("00")));
                if (skipped.Length > 5) list += " and " + (skipped.Length - 5) + " more";
                var note = Add(body, Txt("Skipped " + list + ". " + reason, 13, "924524"));
                note.TextWrapping = TextWrapping.Wrap;
                note.Margin = M(0, 10);
            }
            var actions = Add(body, Row());
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.Margin = M(0, 21, 0, 0);
            var cancel = Add(actions, Btn("Cancel", Dismiss, null, soft, ink));
            cancel.Margin = M(0, 0, 9);
            confirmClose = Add(actions, Btn("Close selected", () =>
            {
                if (confirmClose == null || busy || !veil.IsVisible) return;
                Dismiss();
                CloseReviewed(targets);
            }, null, "BE334E", white));
            cancel.Focus();
        }

        async void CloseReviewed(Browser.Target[] targets)
        {
            if (busy || finished) return;
            busy = true;
            message = "";
            Paint();
            try
            {
                // Do not retarget a window opened since the confirmation was shown.
                await ScanForClose();
                if (finished) return;
                if (fault)
                {
                    Notify("Couldn’t recheck the windows. No close requests were sent.");
                    return;
                }
                var sent = new List<Browser.Target>();
                foreach (var original in targets)
                {
                    var current = wins[original.slot];
                    if (current != null && current.slot == original.slot && picks[current.slot] &&
                        current.pid == original.pid && current.handle == original.handle && Browser.RequestClose(current))
                        sent.Add(current);
                }
                // Chrome can prompt for unsaved changes. Never retry or force a close.
                for (int i = 0; i < 20 && !finished && sent.Any(t => t.Valid()); i++)
                    await Task.Delay(120);
                if (finished) return;
                await Scan();
                if (finished || fault) return;
                int closed = 0;
                foreach (var t in sent)
                {
                    if (t.Valid() || wins[t.slot] != null) continue;
                    picks[t.slot] = false;
                    DrawCheck(t.slot);
                    closed++;
                }
                message = closed == targets.Length
                    ? String.Format(closed == 1 ? "Closed {0} window." : "Closed {0} windows.", closed)
                    : String.Format("Closed {0} of {1}. Check Chrome for prompts or changed windows.", closed, targets.Length);
            }
            catch (Exception)
            {
                message = "Couldn’t finish closing windows. Check Chrome.";
            }
            finally
            {
                busy = false;
                if (!finished) Paint();
            }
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
            if (group.Length > MaxVisible)
            {
                group = Opened().Where(n => picks[n]).ToArray();
                if (group.Length == 0) return;
            }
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
            int[] group = Picked();
            RunBatch(group.Length == 0 ? Opened() : group, group.Length > 0 && group.Length <= MaxVisible, true);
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
            // Only minimizing existing windows is exempt from the launch and tile limit.
            if ((start || !background) && group.Length > MaxVisible)
            {
                Notify("Select page to open up to nine accounts.");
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
