// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;

namespace MuseDesk
{
    partial class Desk
    {
        int page, pageCount = 1, matchCount;
        int[] pageSlots = new int[0];
        Button addAccount, previousPage, nextPage, resetSearch, selectPage, clearSelection;
        TextBox search;
        TextBlock pageNumber, selectionText, searchHint;

        void BuildPager(DockPanel host)
        {
            var footer = Add(host, new DockPanel { Height = 40, Margin = M(1, 16, 1, 0) });
            DockPanel.SetDock(footer, Dock.Bottom);
            addAccount = Add(footer, Btn("Add account", ShowAddAccount, "M12,4V20 M4,12H20", white, violet, 38));
            addAccount.BorderBrush = B("DCD4F9");
            addAccount.ToolTip = "Create another account slot";
            var find = Add(footer, new Border
            {
                Height = 38, Width = 210, Margin = M(12, 0, 12), Padding = M(13, 0, 5),
                CornerRadius = new CornerRadius(19), Background = B("CFFFFFFF"),
                BorderThickness = new Thickness(1), BorderBrush = B("DDFFFFFF")
            });
            var field = new DockPanel();
            find.Child = field;
            Add(field, IconOf("M16,16L21,21 M18,10.5A7.5,7.5 0 1 1 3,10.5A7.5,7.5 0 1 1 18,10.5", muted, 17)).Margin = M(0, 0, 8);
            resetSearch = Add(field, Btn("", () => search.Clear(), close, clear, muted, 26));
            Hint(resetSearch, "Clear search");
            resetSearch.Visibility = Visibility.Collapsed;
            DockPanel.SetDock(resetSearch, Dock.Right);
            var input = Add(field, new Grid());
            searchHint = Add(input, Txt("Name, label or #1", 13, muted));
            search = Add(input, new TextBox
            {
                MaxLength = 80, FontSize = 14, Foreground = B(ink), Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), VerticalContentAlignment = V.Center,
                CaretBrush = B(violet)
            });
            Hint(search, "Search by name, label or number (Ctrl+F). Type #1 or #01 to find only account 01.");
            search.GotKeyboardFocus += (s, e) => find.BorderBrush = B("AC93F8");
            search.LostKeyboardFocus += (s, e) => find.BorderBrush = B("DDFFFFFF");
            search.TextChanged += (s, e) =>
            {
                searchHint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                resetSearch.Visibility = search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                GoToPage(0);
            };

            var pages = Add(footer, Row());
            DockPanel.SetDock(pages, Dock.Right);
            selectPage = Add(pages, Btn("Select page", SelectPage, null, "CCFFFFFF", violet, 36));
            selectPage.Padding = M(12, 0, 12);
            selectPage.Margin = M(0, 0, 8);
            selectPage.ToolTip = "Replace your selection with just the cards on this page";
            previousPage = Add(pages, Btn("", () => GoToPage(page - 1), "M15,5L8,12L15,19", white, ink, 36));
            Hint(previousPage, "Previous page (Page Up)");
            pageNumber = Add(pages, Txt("", 14, ink, true));
            pageNumber.Margin = M(10, 0, 10);
            pageNumber.MinWidth = 52;
            pageNumber.TextAlignment = TextAlignment.Center;
            nextPage = Add(pages, Btn("", () => GoToPage(page + 1), "M9,5L16,12L9,19", white, ink, 36));
            Hint(nextPage, "Next page (Page Down)");
            var summary = Add(footer, new DockPanel { Margin = M(0, 0, 12) });
            clearSelection = Add(summary, Btn("", ClearPicks, close, soft, violet, 28));
            DockPanel.SetDock(clearSelection, Dock.Right);
            Hint(clearSelection, "Clear selection (Esc)");
            selectionText = Add(summary, Txt("", 13, muted, true));
            selectionText.TextAlignment = TextAlignment.Center;
            selectionText.Margin = M(0, 0, 4);
        }

        bool HandlePageKeys(KeyEventArgs e)
        {
            if (editBox != null || veil.IsVisible) return false;
            if (e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control && !search.IsKeyboardFocusWithin)
                SelectMatches();
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
            }
            else if (e.Key == Key.Escape && search.IsKeyboardFocused && search.Text.Length != 0)
                search.Clear();
            else if (e.Key == Key.PageUp || e.Key == Key.PageDown)
                GoToPage(page + (e.Key == Key.PageUp ? -1 : 1));
            else return false;
            e.Handled = true;
            return true;
        }

        void ShowAll()
        {
            if (busy) return;
            search.Clear();
            if (liveOnly) Filter(false);
            else GoToPage(0);
        }

        void GoToPage(int index)
        {
            FinishEdit(true);
            page = Math.Max(0, index);
            Reflow();
            BatchControls();
        }

        void UpdatePager(int[] selectedIds)
        {
            addAccount.IsEnabled = !busy;
            previousPage.IsEnabled = page > 0;
            nextPage.IsEnabled = page + 1 < pageCount;
            pageNumber.Text = (page + 1) + " / " + pageCount;
            int count = selectedIds.Length;
            clearSelection.Visibility = count == 0 ? Visibility.Collapsed : Visibility.Visible;
            clearSelection.IsEnabled = !busy;
            selectPage.IsEnabled = !busy && pageSlots.Length > 0;
            string ids = String.Join(", ", selectedIds.Take(9).Select(n => n.ToString("00")));
            selectionText.Text = count > 0
                ? count + " selected" + (count > MaxVisible ? "  ·  Max 9 to open" : "  ·  " + ids)
                : search.Text.Trim().Length != 0
                    ? matchCount + (matchCount == 1 ? " result" : " results")
                    : "Open up to 9 at once";
            selectionText.ToolTip = count > MaxVisible
                ? ids + " …  " + "Select page to open up to nine accounts."
                : selectionText.Text;
        }

        // The grid and both bulk-selection checks use the same ordered slot IDs.
        IEnumerable<int> MatchingSlots(string query)
        {
            // Only a hash followed entirely by digits is reserved. Keep #labels searchable.
            if (Regex.IsMatch(query, @"^[#\uFF03][0-9\uFF10-\uFF19]+$"))
            {
                int slot;
                string digits = query.Substring(1).Normalize(NormalizationForm.FormKC);
                if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out slot) &&
                    slot >= 1 && slot <= Total && (!liveOnly || wins[slot] != null))
                    yield return slot;
                yield break;
            }

            for (int n = 1; n <= Total; n++)
            {
                if (liveOnly && wins[n] == null) continue;
                var p = profiles[n];
                if (query.Length == 0 || n.ToString("00").IndexOf(query, StringComparison.Ordinal) >= 0 ||
                    (p.Name ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (p.Note ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    yield return n;
            }
        }

        // Keep only the current page's WPF controls and decoded thumbnails in memory.
        // Selection, Chrome handles and saved profiles are keyed by the permanent slot ID.
        void Reflow()
        {
            if (editBox != null || veil.IsVisible) return;
            string query = search.Text.Trim();
            bool all = !liveOnly && query.Length == 0;
            var matches = all ? null : MatchingSlots(query).ToArray();
            matchCount = all ? Total : matches.Length;
            pageCount = Math.Max(1, (matchCount + MaxVisible - 1) / MaxVisible);
            page = Math.Min(page, pageCount - 1);
            int offset = page * MaxVisible;
            int[] slots = all ? Enumerable.Range(offset + 1, Math.Min(MaxVisible, Total - offset)).ToArray()
                              : matches.Skip(offset).Take(MaxVisible).ToArray();
            blankTitle.Text = query.Length == 0 ? "No Muse windows open" : "No matching accounts";
            blank.Visibility = slots.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (pageSlots.SequenceEqual(slots)) return;
            foreach (int n in pageSlots)
            {
                tiles[n] = null;
                avatarCache[n] = null;
            }
            grid.Children.Clear();
            pageSlots = slots;
            for (int pos = 0; pos < slots.Length; pos++)
            {
                int n = slots[pos];
                MakeTile(n);
                Grid.SetRow(tiles[n].holder, pos / 3);
                Grid.SetColumn(tiles[n].holder, pos % 3);
                PaintTile(n, wins[n] != null, deadline[n] != DateTime.MinValue);
            }
            Fit();
        }

        void ShowAddAccount()
        {
            if (busy) return;
            ShowPanel("Add account", 436);
            int number = Total + 1;
            var preview = Add(body, Row());
            preview.Margin = M(0, 17, 0, 23);
            var icon = Add(preview, new Grid { Width = 54, Height = 54 });
            var details = Add(preview, new StackPanel { Margin = M(14), Width = 312, VerticalAlignment = V.Center });
            var heading = Add(details, Txt("", 17, ink, true));
            Add(details, Txt("Sign in when you first open this account.", 13, muted)).Margin = M(0, 3);
            Add(body, Txt("Display name (optional)", 13, muted, true));
            var border = Add(body, new Border
            {
                Margin = M(0, 6, 0, 23), Padding = M(10, 2, 10, 2), Height = 42, CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1.3), BorderBrush = B("AD98FA"), Background = B(white)
            });
            var name = new TextBox
            {
                VerticalContentAlignment = V.Center, FontSize = 15, MaxLength = 24,
                Foreground = B(ink), CaretBrush = B(violet), BorderThickness = new Thickness(0)
            };
            border.Child = name;
            Hint(name, "Display name");
            Action render = () =>
            {
                string label = name.Text.Trim();
                heading.Text = label.Length == 0 ? "Account " + number.ToString("00") : label;
                var photo = MatchPack(new Profile { Name = label }, number);
                icon.Children.Clear();
                Add(icon, photo == null ? Sphere(number, 54) : Round(photo, 54));
            };
            name.TextChanged += (s, e) => render();
            render();
            var actions = Add(body, Row());
            actions.HorizontalAlignment = H.Right;
            Add(actions, Btn("Cancel", Dismiss, null, clear, muted, 38)).Margin = M(0, 0, 8);
            var confirm = Add(actions, Btn("Add account", () => AddProfile(name.Text.Trim()), null, violet, white, 38));
            confirm.IsDefault = true;
            name.Focus();
        }

        void AddProfile(string name)
        {
            if (busy) return;
            var expanded = new Profile[profiles.Length + 1];
            profiles.CopyTo(expanded, 0);
            int n = profiles.Length;
            expanded[n] = new Profile { Name = name };
            try
            {
                Save(expanded);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save changes.\n" + ex.Message, Title);
                return;
            }
            profiles = expanded;
            ResizeSlots();
            if (veil.IsVisible) Dismiss();
            if (liveOnly) Filter(false);
            search.Clear();
            page = (n - 1) / MaxVisible;
            Paint();
            Pop(tiles[n].avatar, .93);
        }
    }
}
