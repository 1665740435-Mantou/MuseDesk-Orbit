// SPDX-License-Identifier: GPL-3.0-only
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;
using Forms = System.Windows.Forms;

namespace MuseDesk
{
    partial class Desk
    {
        void PackThumbnails()
        {
            if (pack.Count == 0)
            {
                var connect = Add(body, Btn("Connect an avatar pack", ShowPack, layer, soft, violet, 34));
                connect.Margin = M(0, 16, 0, 20);
                connect.HorizontalAlignment = H.Center;
                return;
            }

            int columns = pack.Count <= 9 ? pack.Count : pack.Count <= 18 ? (pack.Count + 1) / 2 : 9;
            var wrap = new WrapPanel
            {
                Width = columns * 48,
                HorizontalAlignment = H.Center
            };
            var scroll = Add(body, new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 114, Margin = M(0, 15, 0, 18) });
            foreach (var item in pack.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                var preset = Add(wrap, Btn("", () => LoadPortrait(item.Photo), null, clear, ink, 44));
                preset.Margin = M(2, 2, 2, 2);
                preset.Content = Round(item.Photo, 40);
                Hint(preset, item.Name);
            }

            if (pack.Count > 18)
                scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
        }

        void PickFolder()
        {
            using (var picker = new Forms.FolderBrowserDialog
            {
                Description = "Choose a folder containing your avatar images",
                ShowNewFolderButton = false
            })
            {
                if (picker.ShowDialog() == Forms.DialogResult.OK)
                    ConnectPack(picker.SelectedPath);
            }
        }

        void PickZip()
        {
            var picker = new OpenFileDialog
            {
                Filter = "ZIP archives|*.zip",
                Title = "Choose an avatar pack",
                CheckFileExists = true
            };
            if (picker.ShowDialog(this) == true)
                ConnectPack(picker.FileName);
        }

        async void ConnectPack(string path)
        {
            if (loadingPack)
                return;
            var panel = body;
            panel.IsEnabled = false;
            bool ok = await UsePack(path);
            if (finished)
                return;
            if (body == panel)
                ShowPack();
            else
                Notify(ok ? "Avatar pack connected" : "Avatar pack unavailable");
        }

        void ShowPack()
        {
            if (loadingPack)
            {
                Notify("Reading your avatar pack…");
                return;
            }

            ShowPanel("Avatar pack", 544);
            var text = Add(body, Txt("Match images to accounts by file name. Your files stay on this device.", 14, muted));
            text.TextWrapping = TextWrapping.Wrap;
            text.Margin = M(0, 6, 0, 16);
            var drop = Add(body, new Border { CornerRadius = new CornerRadius(17), Background = B("F3F0FF"), BorderBrush = B("D8CCFF"), BorderThickness = new Thickness(1), Padding = M(12, 16, 12, 16), AllowDrop = true });
            var stack = new StackPanel
            {
                HorizontalAlignment = H.Center
            };
            drop.Child = stack;
            var tip = Add(stack, Txt("Drop a folder or ZIP here", 16, ink, true));
            tip.HorizontalAlignment = H.Center;
            var controls = Add(stack, Row());
            controls.Margin = M(0, 12, 0, 0);
            Add(controls, Btn("Choose folder", PickFolder, "M3,7V5Q3,4 4,4H10L12,7H20Q21,7 21,8V18Q21,20 19,20H5Q3,20 3,18Z M3,10H21", violet, white, 38));
            Add(controls, Btn("Open ZIP", PickZip, layer, white, violet, 38)).Margin = M(9);
            drop.PreviewDragOver += (s, e) =>
            {
                e.Effects = IsPhoto(e) ? DragDropEffects.Copy : DragDropEffects.None;
                drop.BorderBrush = B(violet);
                e.Handled = true;
            };
            drop.DragLeave += (s, e) => drop.BorderBrush = B("D8CCFF");
            drop.Drop += (s, e) =>
            {
                drop.BorderBrush = B("D8CCFF");
                if (IsPhoto(e))
                    ConnectPack(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
                e.Handled = true;
            };
            if (packPath != "")
            {
                var line = Add(body, new DockPanel { Margin = M(0, 14, 0, 0) });
                var options = Add(line, Row());
                DockPanel.SetDock(options, Dock.Right);
                Add(options, Btn("Reload", () => ConnectPack(packPath), null, soft, violet, 34));
                var disconnect = Add(options, Btn("Disconnect", () =>
                {
                    ForgetPack();
                    ShowPack();
                }, null, clear, muted, 34));
                Hint(disconnect, "Forget this location and keep your original files");
                var current = Add(line, new StackPanel { VerticalAlignment = V.Center });
                Add(current, Txt(Path.GetFileName(packPath.TrimEnd('\\', '/')), 15, ink, true));
                int auto = Enumerable.Range(1, Total).Count(n => !profiles[n].Plain && String.IsNullOrEmpty(profiles[n].Image) && MatchPack(profiles[n], n) != null);
                Add(current, Txt(pack.Count + (pack.Count == 1 ? " image" : " images") + "   ·   " + auto + " of " + Total + " accounts matched", 13, muted));
                var samples = Add(body, Row());
                samples.Margin = M(0, 10, 0, 0);
                foreach (var item in pack.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Take(9))
                {
                    var sample = Add(samples, Round(item.Photo, 39));
                    sample.Margin = M(0, 0, 10);
                    sample.ToolTip = item.Name;
                }

                if (pack.Count > 9)
                    Add(samples, Txt("+" + (pack.Count - 9), 13, muted, true));
            }

            if (packMessage != "")
            {
                var warning = Add(body, Txt(packMessage, 13, "9D4B22"));
                warning.TextWrapping = TextWrapping.Wrap;
                warning.Margin = M(0, 9);
            }

            Add(body, Txt("How matching works", 15, ink, true)).Margin = M(0, 19, 0, 6);
            var rules = new[]
            {
                new[] { "Name first", "Blue_Hour.png matches Blue Hour." },
                new[] { "Then number", "03.jpg or 3.jpg matches account 03." },
                new[] { "Manual edits", "Choose Auto to replace a saved crop." }
            };
            foreach (var rule in rules)
            {
                var ruleRow = Add(body, Row());
                ruleRow.Margin = M(0, 3);
                Add(ruleRow, Txt(rule[0], 14, violet, true)).Width = 121;
                Add(ruleRow, Txt(rule[1], 14, "555068"));
            }

            var formats = Add(body, Txt("PNG, JPG or BMP   ·   Up to 100 images   ·   12 MB each   ·   128 MB total", 12, muted));
            formats.Margin = M(0, 16);
            formats.TextWrapping = TextWrapping.Wrap;
        }
    }
}
