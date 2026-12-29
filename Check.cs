// SPDX-License-Identifier: GPL-3.0-only
#if PREVIEW
using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Linq;

namespace MuseDesk
{
    partial class Desk
    {
        void Snapshot(string name)
        {
            shell.UpdateLayout();
            double k = 1.0;
            var bmp = new RenderTargetBitmap((int)Math.Round(shell.ActualWidth * k), (int)Math.Round(shell.ActualHeight * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
            bmp.Render(shell);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var outFile = File.Create(name + ".png"))
                enc.Save(outFile);
        }

        void Click(Button b)
        {
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, b));
        }

        void Check(bool truth, string entry)
        {
            if (!truth)
                throw new Exception(entry);
            File.AppendAllText("qa.log", entry + " PASS\n");
        }

        void HidePreviewToast()
        {
            hiding.Stop();
            notice.Visibility = Visibility.Collapsed;
        }

        // Draw the fixtures at test time. No user images or downloaded assets are needed.
        static void DrawSample(string path, int index)
        {
            string[] top =
            {
                "433D9C",
                "087675",
                "FC6865",
                "7341C3",
                "162B6D",
                "B63883",
                "D45132",
                "3077C7",
                "485571"
            };
            string[] sunset =
            {
                "F3A9E2",
                "B9F3AD",
                "FFDB79",
                "FFB7B3",
                "77ACFF",
                "FFC286",
                "FFC5A5",
                "83F5DF",
                "C5CFDE"
            };
            string[] ridge =
            {
                "312566",
                "084C49",
                "863455",
                "542574",
                "17224C",
                "782652",
                "8F3948",
                "194684",
                "2C3447"
            };
            var visual = new DrawingVisual();
            using (var ctx = visual.RenderOpen())
            {
                ctx.DrawRectangle(Grad(top[index], sunset[index], 90), null, new Rect(0, 0, 192, 192));
                var sun = new Point(index % 2 == 0 ? 119 : 76, 66 + index % 3 * 6);
                ctx.DrawEllipse(B("29FFFFFF"), null, sun, 43, 43);
                ctx.DrawEllipse(B("FFF7CE"), null, sun, 30, 30);
                if (index % 3 == 1)
                    ctx.PushTransform(new MatrixTransform(-1, 0, 0, 1, 192, 0));
                ctx.DrawGeometry(B("75" + ridge[index]), null, Geometry.Parse("M0,125 L53,72 111,124 155,87 192,103 V192 H0 Z"));
                ctx.DrawGeometry(B(ridge[index]), null, Geometry.Parse("M0,103 Q63,151 111,119 T192,101 V192 H0 Z"));
                if (index % 3 == 1)
                    ctx.Pop();
                ctx.DrawGeometry(B("75" + sunset[index]), null, Geometry.Parse("M0,140 Q48,124 96,148 T192,133 V192 H0 Z"));
            }

            var bitmap = new RenderTargetBitmap(192, 192, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(path))
                encoder.Save(file);
        }

        static int SampleColor(BitmapSource image)
        {
            if (image == null)
                throw new Exception("Expected a matching image");
            var pixels = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
            var sample = new int[1];
            pixels.CopyPixels(new Int32Rect(pixels.PixelWidth / 2, pixels.PixelHeight / 5, 1, 1), sample, 4, 0);
            return sample[0];
        }

        async Task TestPacks(string folder, string zip)
        {
            string[] names =
            {
                "Blue Hour",
                "Juniper",
                "Sol",
                "Iris",
                "Orion",
                "",
                "Coral",
                "Quill",
                ""
            };
            for (int i = 1; i <= 9; i++)
            {
                profiles[i] = new Profile
                {
                    Name = names[i - 1]
                };
                RefreshName(i);
            }

            string[] stems =
            {
                "blue_hour",
                "Juniper",
                "3",
                "Iris",
                "05",
                "Studio",
                "Coral",
                "08",
                "01"
            };
            Directory.CreateDirectory(folder);
            var invalid = Path.Combine(folder, "invalid.png");
            File.WriteAllText(invalid, "Not an image");
            Check(!await UsePack(folder), "reject folder without valid images");
            using (var archive = new ZipArchive(File.Create(zip), ZipArchiveMode.Create))
            {
                for (int i = 0; i < stems.Length; i++)
                {
                    var path = Path.Combine(folder, stems[i] + ".png");
                    DrawSample(path, i);
                    var entry = archive.CreateEntry("Landscapes/Daybreak/" + Path.GetFileName(path));
                    using (var input = File.OpenRead(path))
                    using (var output = entry.Open())
                        input.CopyTo(output);
                }

                var outside = archive.CreateEntry("../09.png");
                using (var input = File.OpenRead(Path.Combine(folder, "Juniper.png")))
                using (var output = outside.Open())
                    input.CopyTo(output);
            }

            Check(await UsePack(folder) && pack.Count == stems.Length, "load folder and skip invalid file");
            int byName = SampleColor(Photo(profiles[1], 1));
            int byNumber = SampleColor(Photo(new Profile(), 1));
            Check(byName != byNumber && byName == SampleColor(Photo(new Profile { Name = "BLUE-hour" }, 9)), "normalized name takes priority over number");
            Check(Photo(profiles[3], 3) != null && Photo(profiles[5], 5) != null, "single and two digit slot fallback");
            Check(Photo(profiles[9], 9) == null && Photo(profiles[6], 6) == null, "unmatched profiles use built-in art");
            ForgetPack();
            Check(pack.Count == 0 && Photo(profiles[1], 1) == null, "disconnect a pack");
            Check(await UsePack(zip) && pack.Count == stems.Length && SampleColor(Photo(profiles[1], 1)) == byName, "match images inside a nested ZIP folder");
            Check(avatarCache[1] != null && avatarCache[9] == null, "refresh existing cards after import");
            Check(!File.Exists(Path.Combine(Path.GetDirectoryName(zip), "09.png")), "no ZIP entries extracted");
            pack.Clear();
            packPath = "";
            await RestorePack();
            Check(packPath == zip && pack.Count == 9 && SampleColor(avatarCache[1]) == byName, "restore saved pack on startup");
            Check(!await UsePack(invalid) && packPath == zip && pack.Count == 9, "keep current pack on failed replacement");
            Check(await UsePack(zip), "reload active pack");
            Save();
            Read();
            HidePreviewToast();
        }

        async Task TestPaging()
        {
            Check(Total == 9 && pageCount == 1, "load original nine accounts");
            var original = Browser.Folder(1);
            Click(addAccount);
            Dismiss();
            Check(Total == 9, "cancel adding without changing profiles");
            Click(tiles[1].pick);
            Click(addAccount);
            var input = (TextBox)body.Children.OfType<Border>().Single().Child;
            input.Text = "Blue Hour";
            await Task.Delay(260);
            Snapshot("AddAccount");
            var actions = (StackPanel)body.Children[body.Children.Count - 1];
            Click(actions.Children.OfType<Button>().Single(b => b.IsDefault));
            Check(Total == 10 && page == 1 && pageSlots.SequenceEqual(new[] { 10 }) && avatarCache[10] != null, "create tenth account with matched avatar");
            Click(tiles[10].email);
            editBox.Text = "test10@example.com";
            FinishEdit(true);
            Read();
            Check(Total == 10 && profiles[10].Email == "test10@example.com" && profiles[1].Note == "Design" &&
                profiles[1].Email == "muse1@example.com" && Browser.Folder(1) == original, "upgrade preserves account details and numbering");
            Click(tiles[10].pick);
            Click(previousPage);
            Check(Picked().SequenceEqual(new[] { 1, 10 }) && tiles[10] == null, "cross-page selection");
            for (int i = 2; i <= 8; i++) Click(tiles[i].pick);
            Check(Picked().Length == 9 && launchAll.IsEnabled, "allow nine selected accounts to launch");
            Click(tiles[9].pick);
            Check(Picked().Length == 10 && picks[9] && !launchAll.IsEnabled && closeBatch.IsEnabled,
                "allow a fresh review of ten selections without launching them");
            Click(closeBatch);
            await WaitForReview(false);
            Check(notice.IsVisible && toast.Text.Contains("None of the selected accounts") && Picked().Length == 10 &&
                Opened().Length == 0, "explain unopened selection and preserve it");
            HidePreviewToast();
            Click(pickAll);
            Check(Picked().Length == 0, "clear hidden selections");
            Click(nextPage);
            Check(!tiles[10].address.Text.Contains("@"), "new page starts masked");
            Click(maskButton);
            Click(previousPage);
            Check(tiles[1].address.Text == profiles[1].Email, "eye applies across pages");
            Click(maskButton);
            foreach (string name in new[] { "Lake", "Aspen", "Forest", "Cove", "Cliff", "Breeze", "Pine", "River" })
                AddProfile(name);
            Check(Total == 18 && pageSlots[0] == 10 && grid.Children.Count == 9, "second full page");
            TestExactSearch();
            search.Text = "ASPEN";
            Check(pageSlots.SequenceEqual(new[] { 12 }), "case-insensitive name search");
            Click(tiles[12].pick);
            search.Text = "calendar";
            Check(pageSlots.SequenceEqual(new[] { 2 }) && picks[12], "search label without losing selection");
            Click(pickAll);
            Check(Picked().SequenceEqual(new[] { 2 }), "select matching label only, replacing hidden selection");
            Click(clearSelection);
            Check(Picked().Length == 0, "explicit clear selection");
            search.Text = "ASPEN";
            Click(tiles[12].pick);
            search.Text = "18";
            Check(pageSlots.SequenceEqual(new[] { 18 }), "search by number");
            search.Text = "example.com";
            Check(pageSlots.Length == 0 && blank.IsVisible, "email excluded from search");
            Click(resetSearch);
            Check(page == 0 && pageSlots.Length == 9 && tiles[1] != null, "reset filter");
            HidePreviewToast();
        }

        void TestExactSearch()
        {
            var label = profiles[12].Note;
            profiles[12].Note = "#1 #work";
            search.Text = "#1";
            Check(page == 0 && pageCount == 1 && matchCount == 1 && pageSlots.SequenceEqual(new[] { 1 }),
                "exact #1 ignores longer numbers and matching labels");
            Click(pickAll);
            Check(Picked().SequenceEqual(new[] { 1 }) && WholeViewSelected(Picked()), "select all respects exact result");
            search.Text = "  #01  ";
            Check(pageSlots.SequenceEqual(new[] { 1 }) && WholeViewSelected(Picked()), "exact padded number with outer whitespace");
            search.Text = "#10";
            Check(pageSlots.SequenceEqual(new[] { 10 }) && !WholeViewSelected(Picked()) && picks[1], "exact search preserves earlier picks");
            Click(pickAll);
            Check(Picked().SequenceEqual(new[] { 10 }), "select exact result replaces hidden picks");
            Click(pickAll);
            Check(Picked().Length == 0, "toggle off exact selection");
            search.Text = "\uFF03\uFF10\uFF11";
            Check(pageSlots.SequenceEqual(new[] { 1 }), "full-width Chinese input");
            search.Text = "#work";
            Check(pageSlots.SequenceEqual(new[] { 12 }), "nonnumeric hashtags remain searchable");
            profiles[12].Note = label;
            search.Text = "#0";
            Check(blank.IsVisible && !pickAll.IsEnabled && !selectPage.IsEnabled, "reserved zero never selects a slot");
            search.Text = "#9999999999999999999";
            Check(blank.IsVisible && matchCount == 0, "oversized number cannot wrap or throw");
            search.Text = "#19";
            Check(blank.IsVisible && matchCount == 0, "unknown exact number has no matches");
            search.Text = "1";
            Check(matchCount == 10 && pageCount == 2 && pageSlots.Contains(1) && pageSlots.Contains(10),
                "plain 1 still matches 01 and 10 through 18");
            search.Text = "#10";
            Click(tabs[1]);
            Check(blank.IsVisible && !pickAll.IsEnabled, "exact number respects empty open tab");
            Click(tabs[0]);
            Check(pageSlots.SequenceEqual(new[] { 10 }) && search.Text == "#10", "restoring all accounts retains exact query");
            Click(resetSearch);
            Check(pageSlots.SequenceEqual(Enumerable.Range(1, 9)) && matchCount == Total && searchHint.IsVisible, "clear restores first page");
        }

        async Task Preview()
        {
            poll.Stop();
            File.WriteAllText("qa.log", "");
            if (Environment.GetCommandLineArgs().Contains("batch") || Environment.GetCommandLineArgs().Contains("native-close"))
            {
                try
                {
                    if (Environment.GetCommandLineArgs().Contains("native-close"))
                        await TestNativeClose();
                    else
                        await TestBatch();
                }
                catch (Exception ex)
                {
                    File.WriteAllText("error.txt", ex.ToString());
                }
                finally
                {
                    Close();
                }

                return;
            }

            if (Environment.GetCommandLineArgs().Contains("frames"))
            {
                try
                {
                    await TestFrames();
                }
                catch (Exception ex)
                {
                    File.WriteAllText("error.txt", ex.ToString());
                }
                finally
                {
                    Close();
                }

                return;
            }

            var temp = Path.Combine(Browser.Home, "Preview-" + Guid.NewGuid().ToString("N"));
            var folder = Path.Combine(temp, "Daybreak");
            var zip = Path.Combine(temp, "Daybreak.zip");
            try
            {
                profiles = new Profile[InitialAccounts + 1];
                ResizeSlots();
                for (int n = 1; n <= InitialAccounts; n++) profiles[n] = new Profile();
                Paint();
                await TestPacks(folder, zip);
                Click(tiles[2].mark);
                editBox.Text = "Calendar";
                toneIndex = 1;
                FinishEdit(true);
                Click(tiles[1].mark);
                editBox.Text = "Design";
                FinishEdit(true);
                Click(tiles[4].mark);
                editBox.Text = "Daily brief";
                toneIndex = 4;
                FinishEdit(true);
                Click(tiles[5].mark);
                editBox.Text = "Research";
                toneIndex = 2;
                FinishEdit(true);
                Click(tiles[7].mark);
                editBox.Text = "Social";
                toneIndex = 3;
                FinishEdit(true);
                Click(tiles[8].mark);
                editBox.Text = "Writing";
                toneIndex = 5;
                FinishEdit(true);
                Click(tiles[6].rename);
                editBox.Text = "Work";
                FinishEdit(false);
                Check(profiles[6].Name == "" && profiles[1].Note == "Design", "inline cancel and save");
                Check(masked, "email private on startup");
                foreach (int n in new[]
                {
                    1,
                    2,
                    4,
                    7
                })
                {
                    Click(tiles[n].email);
                    editBox.Text = "muse" + n + "@example.com";
                    FinishEdit(true);
                }

                Read();
                Check(profiles[4].Email == "muse4@example.com" && !tiles[4].address.Text.Contains("@"), "email saved and hidden");
                Click(maskButton);
                Check(tiles[2].address.Text == "muse2@example.com", "email reveal");
                Click(tiles[4].email);
                editBox.Text = "edited4@example.com";
                Click(maskButton);
                Check(editBox == null && profiles[4].Email == "edited4@example.com" && masked, "mask during editing");
                for (int n = 1; n <= 9; n++)
                {
                    if (tiles[n].address.Text.Contains("@") || tiles[n].email.ToolTip.ToString().Contains("@") || System.Windows.Automation.AutomationProperties.GetName(tiles[n].email).Contains("@"))
                        throw new Exception("email leak");
                }

                Check(masked, "no address in labels or tooltips");
                await TestPaging();
                Click(tiles[1].pick);
                Click(tiles[4].pick);
                Click(tiles[7].pick);
                Check(Picked().SequenceEqual(new[] { 1, 4, 7, 12 }), "four selections across two pages");
                await Task.Delay(350);
                Snapshot("Selected");
                Click(pickAll);
                Check(Picked().SequenceEqual(Enumerable.Range(1, 18)) && !launchAll.IsEnabled,
                    "one click expands partial selection to every page");
                Click(nextPage);
                Check(pageSlots.All(n => picks[n]), "full selection includes next page");
                Click(selectPage);
                Check(Picked().SequenceEqual(Enumerable.Range(10, 9)) && launchAll.IsEnabled,
                    "select page replaces full selection with nine visible accounts");
                Click(previousPage);
                Click(pickAll);
                Click(pickAll);
                Check(Picked().Length == 0, "toggle full selection off");
                Click(tiles[6].rename);
                editBox.Text = "Studio";
                FinishEdit(true);
                Check(avatarCache[6] != null, "rename immediately matches a pack image");
                Read();
                Check(profiles[6].Name == "Studio" && profiles[2].Note == "Calendar" && profiles[2].Tone == 1, "independent text and tint persistence");
                PaintTile(1, true, false);
                PaintTile(2, true, false);
                countText.Text = "2";
                layout.IsEnabled = true;
                await Task.Delay(440);
                Snapshot("Home");
                ShowPack();
                await Task.Delay(420);
                Snapshot("Pack");
                Dismiss();
                Check(Total == 18, "avatar pack covers dynamic profile counts");
                Click(tiles[4].mark);
                await Task.Delay(300);
                Snapshot("Marking");
                FinishEdit(false);
                Click(tiles[1].avatar);
                await Task.Delay(420);
                Snapshot("Picker");
                int matched = SampleColor(Photo(profiles[1], 1));
                FilePhoto(Path.Combine(folder, "Juniper.png"));
                zoom.Value = 1.4;
                offsetX = 120;
                offsetY = -500;
                Position();
                Click(saveImage);
                Read();
                var img = Photo(profiles[1], 1);
                Check(img != null && img.PixelWidth == img.PixelHeight && profiles[1].Image.Length > 0 && profiles[1].Note == "Design", "pan zoom crop persisted");
                Check(profiles[1].Email == "muse1@example.com", "edit avatar preserves email");
                Check(SampleColor(img) != matched && await UsePack(folder) && SampleColor(Photo(profiles[1], 1)) == SampleColor(img), "manual crop survives changing packs");
                Click(tiles[1].avatar);
                LoadPortrait(null);
                Click(saveImage);
                Read();
                Check(profiles[1].Plain && Photo(profiles[1], 1) == null, "explicit default disables matching");
                Click(tiles[1].avatar);
                FollowPack(1);
                Read();
                Check(!profiles[1].Plain && String.IsNullOrEmpty(profiles[1].Image) && SampleColor(Photo(profiles[1], 1)) == matched, "resume automatic matching");
                HidePreviewToast();
                Click(tabs[1]);
                Check(blank.IsVisible, "empty filter");
                Click(tabs[0]);
                Width = MinWidth;
                Height = MinHeight;
                Click(tiles[2].mark);
                editBox.Text = new string ('W', 80);
                FinishEdit(true);
                Click(tiles[3].rename);
                editBox.Text = new string ('W', 24);
                FinishEdit(true);
                await Task.Delay(450);
                Snapshot("Compact");
                Check(tiles[1].avatar.ActualWidth == tiles[1].avatar.ActualHeight && pack.Count == 9, "round avatar layout and gallery");
                Help();
                await Task.Delay(330);
                Snapshot("Instructions");
                Dismiss();
                var normal = profiles;
                var many = new Profile[1002];
                normal.CopyTo(many, 0);
                for (int n = normal.Length; n < many.Length; n++) many[n] = new Profile();
                Save(many);
                Read();
                GoToPage(111);
                Check(Total == 1001 && pageSlots.SequenceEqual(new[] { 1000, 1001 }) && tiles.Count(t => t != null) == 2,
                    "1,001 saved profiles with only current cards rendered");
                Click(tiles[1001].pick);
                GoToPage(0);
                Check(picks[1001] && Picked().Length == 1 && grid.Children.Count == 9, "selection beyond three digits");
                search.Text = "#1001";
                Check(pageSlots.SequenceEqual(new[] { 1001 }) && WholeViewSelected(Picked()), "exact search finds four-digit slot");
                search.Text = "#10";
                Check(matchCount == 1 && pageSlots.SequenceEqual(new[] { 10 }), "exact 10 excludes 100 and 1001");
                Click(resetSearch);
                Click(pickAll);
                Check(Picked().Length == 1001 && !launchAll.IsEnabled && tiles.Count(t => t != null) == 9,
                    "select 1,001 accounts without creating hidden cards");
                Click(clearSelection);
                search.Text = "10";
                var numbered = Enumerable.Range(1, 1001).Where(n => n.ToString("00").Contains("10")).ToArray();
                Click(pickAll);
                Check(numbered.Length > 9 && Picked().SequenceEqual(numbered), "select every search result across pages");
                Click(resetSearch);
                Check(Picked().SequenceEqual(numbered), "clearing the search keeps the selected results");
                Click(clearSelection);
                Save(normal);
                Read();
            }
            catch (Exception ex)
            {
                File.WriteAllText("error.txt", ex.ToString());
            }
            finally
            {
                ForgetPack();
                if (Directory.Exists(folder))
                {
                    foreach (var image in Directory.GetFiles(folder, "*.png"))
                        File.Delete(image);
                    Directory.Delete(folder);
                }

                if (File.Exists(zip))
                    File.Delete(zip);
                if (Directory.Exists(temp))
                    Directory.Delete(temp);
            }

            Close();
        }

        async Task AwaitBatch()
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            while (busy && w.ElapsedMilliseconds < 24000)
                await Task.Delay(65);
            if (busy)
                throw new Exception("batch timeout");
            await Task.Delay(360);
            await Scan();
        }

        static string BoxId(Browser.Target t)
        {
            Browser.Box b;
            Browser.GetWindowRect(t.handle, out b);
            return b.left + "," + b.top + ":" + b.right + "," + b.bottom;
        }

        async Task TestBatch()
        {
            Browser.Site = new Uri(Path.GetFullPath("test.html")).AbsoluteUri + "#Title";
            Check(wins.All(t => t == null), "no auto-open");
            try
            {
                Click(tiles[3].pick);
                Click(tiles[7].pick);
                Click(parkButton);
                await AwaitBatch();
                Check(Opened().SequenceEqual(new[] { 3, 7 }), "only 03 07 started");
                Check(Browser.IsIconic(wins[3].handle) && Browser.IsIconic(wins[7].handle), "both parked");
                var original = wins[3].handle;
                File.AppendAllText("qa.log", "before restore selected=" + String.Join(",", Picked()) + " enabled=" + launchAll.IsEnabled + " h=" + original + "\n");
                Click(launchAll);
                await AwaitBatch();
                File.AppendAllText("qa.log", "after restore h=" + wins[3].handle + " iconic=" + Browser.IsIconic(original) + " rect=" + BoxId(wins[3]) + " msg=" + message + "\n");
                Check(wins[3].handle == original && !Browser.IsIconic(original), "restore without duplicate");
                var before = BoxId(wins[7]);
                Click(tiles[7].pick);
                Click(tiles[1].pick);
                Click(tiles[5].pick);
                Click(launchAll);
                await AwaitBatch();
                Check(Opened().SequenceEqual(new[] { 1, 3, 5, 7 }), "selective launch");
                Check(BoxId(wins[7]) == before && !Browser.IsIconic(wins[7].handle), "untouched unselected window");
                Click(parkButton);
                await AwaitBatch();
                Check(!Browser.IsIconic(wins[7].handle) && Picked().All(i => Browser.IsIconic(wins[i].handle)), "selective background");
                ClearPicks();
                Click(Total > MaxVisible ? selectPage : pickAll);
                Click(launchAll);
                await AwaitBatch();
                Check(Opened().Length == 9 && wins.Where(t => t != null).Select(t => t.pid).Distinct().Count() == 9, "9 separate windows");
                var area = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;
                for (int count = 9; count > 0; count--)
                {
                    ClearPicks();
                    for (int n = 1; n <= count; n++)
                        Click(tiles[n].pick);
                    var rest = Opened().Skip(count).Select(i => BoxId(wins[i])).ToArray();
                    Click(layout);
                    await AwaitBatch();
                    var expected = TileLayout.Plan(area, count);
                    for (int n = 1; n <= count; n++)
                    {
                        var b = expected[n - 1];
                        if (BoxId(wins[n]) != b.Left + "," + b.Top + ":" + b.Right + "," + b.Bottom)
                            throw new Exception("incorrect placement " + count + " " + n + " " + BoxId(wins[n]));
                    }

                    Check(rest.SequenceEqual(Opened().Skip(count).Select(i => BoxId(wins[i]))), "layout " + count + " and other windows preserved");
                }

                ClearPicks();
                while (Total < 11) AddProfile("Test " + (Total + 1));
                GoToPage(1);
                Click(tiles[10].open);
                await AwaitBatch();
                Check(Opened().Length == 10 && !Browser.IsIconic(wins[10].handle) &&
                    Opened().Count(n => !Browser.IsIconic(wins[n].handle)) == 9, "tenth account parks only one existing window");
                var tenth = wins[10].handle;
                Click(tiles[10].pick);
                Click(tiles[11].pick);
                Click(previousPage);
                for (int n = 1; n <= 7; n++) Click(tiles[n].pick);
                Click(launchAll);
                await AwaitBatch();
                Check(Opened().Length == 11 && wins[10].handle == tenth && Picked().All(n => !Browser.IsIconic(wins[n].handle)) &&
                    Browser.IsIconic(wins[8].handle) && Browser.IsIconic(wins[9].handle), "cross-page batch reuses and tiles nine with two parked");
                var plan = TileLayout.Plan(area, 9);
                Check(Picked().Select(n => BoxId(wins[n])).SequenceEqual(plan.Select(b => b.Left + "," + b.Top + ":" + b.Right + "," + b.Bottom)),
                    "cross-page group follows numeric order");
                ClearPicks();
                Click(layout);
                await AwaitBatch();
                Check(Opened().Count(n => !Browser.IsIconic(wins[n].handle)) == 9, "tile open respects visible limit");
                Click(tiles[8].open);
                await AwaitBatch();
                Check(!Browser.IsIconic(wins[8].handle) && Opened().Count(n => !Browser.IsIconic(wins[n].handle)) == 9, "restore ninth visible without duplicates");
                Click(parkButton);
                await AwaitBatch();
                Check(Opened().Length == 11 && Opened().All(i => Browser.IsIconic(wins[i].handle)), "no selection parks all open windows");
                await TestCloseGroup();
            }
            finally
            {
                foreach (var t in Browser.Find(wins))
                    if (t != null && t.Valid())
                        PostMessage(t.handle, 16, IntPtr.Zero, IntPtr.Zero);
            }
        }

        async Task WaitForReview(bool expected = true)
        {
            for (int i = 0; busy && i < 250; i++) await Task.Delay(40);
            if (busy || veil.IsVisible != expected || (confirmClose != null) != expected)
                throw new Exception("Unexpected review state " + busy + " " + veil.IsVisible + " " + toast.Text);
        }

        async Task TestNativeClose()
        {
            Browser.Site = "https://muse.ai/";
            Check(Path.GetFileName(Browser.Home) == "MuseDeskPreview261" && Opened().Length == 0,
                  "native test only uses an isolated empty session");
            try
            {
                Browser.Open(2, true);
                Browser.Target t = null;
                for (int i = 0; i < 60; i++)
                {
                    await Task.Delay(100);
                    t = (await Task.Run(() => Browser.Find(wins)))[2];
                    if (Browser.CanClose(t)) break;
                }
                Check(Browser.CanClose(t), "real Muse app identity recognized while loading");
                var fake = new Browser.Target { pid = t.pid, slot = 1, handle = t.handle, appMode = true, singleWindow = true };
                Check(!Browser.CanClose(fake), "app ID must match the exact slot");
                SetWindowText(t.handle, "(3) Muse");
                Check(Browser.CanClose(t), "notification title cannot disable a verified app");
                wins[2] = null;
                fault = true;
                Click(tiles[2].pick);
                Check(closeBatch.IsEnabled, "a stale failed scan cannot block review");
                Click(closeBatch);
                Click(closeBatch);
                await WaitForReview();
                Check(!fault && confirmClose.IsEnabled && wins[2].handle == t.handle, "rescan recovers the correct window before review");
                var backdrop = (UIElement)modal.Children[0];
                backdrop.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,
                     Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
                Check(veil.IsVisible && confirmClose != null && t.Valid(), "second click on backdrop keeps review open");
                Dismiss();
                Check(picks[2] && t.Valid(), "cancel retains selection and parked app");
                var start = new System.Diagnostics.ProcessStartInfo(Browser.Chrome(),
                    "--user-data-dir=\"" + Browser.Folder(2) + "\" --no-first-run --no-default-browser-check --new-window about:blank")
                    { UseShellExecute = true, WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized };
                using (var p = System.Diagnostics.Process.Start(start)) { }
                Browser.Target other = null;
                for (int i = 0; i < 40 && other == null; i++)
                {
                    await Task.Delay(150);
                    Browser.EnumWindows(delegate (IntPtr h, IntPtr unused)
                    {
                        int pid;
                        Browser.GetWindowThreadProcessId(h, out pid);
                        if (pid == t.pid && h != t.handle && Browser.IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero)
                        {
                            var name = new System.Text.StringBuilder(100);
                            Browser.GetClassName(h, name, 100);
                            if (name.ToString() == "Chrome_WidgetWin_1")
                                other = new Browser.Target { pid = pid, slot = 2, handle = h, appMode = true, singleWindow = true };
                        }
                        return true;
                    }, IntPtr.Zero);
                }
                Check(other != null && !Browser.CanClose(other), "normal Chrome window in same process is rejected");
                Click(closeBatch);
                await WaitForReview(false);
                Check(toast.Text.Contains("multiple windows") && t.Valid() && other.Valid(), "explain ambiguity rather than closing either window");
                PostMessage(other.handle, 16, IntPtr.Zero, IntPtr.Zero);
                for (int i = 0; other.Valid() && i < 40; i++) await Task.Delay(100);
                Check(!other.Valid() && t.Valid(), "isolated extra window removed before retry");
                Click(closeBatch);
                await WaitForReview();
                SetWindowText(t.handle, "Example chat");
                fault = true;
                Click(confirmClose);
                await AwaitBatch();
                Check(Opened().Length == 0 && !t.Valid() && !picks[2] && !fault,
                    "confirmed verified app closes after title change and transient scan failure");
            }
            finally
            {
                foreach (var t in Browser.Find(wins))
                    if (t != null && t.Valid()) PostMessage(t.handle, 16, IntPtr.Zero, IntPtr.Zero);
            }
        }

        async Task TestCloseGroup()
        {
            WindowState = WindowState.Normal;
            while (Total < 12) AddProfile("Test " + (Total + 1));
            GoToPage(1);
            Click(pickAll);
            Check(Picked().Length == Total && !launchAll.IsEnabled && parkButton.IsEnabled,
                "more than nine selected cannot launch together");
            Click(parkButton);
            await AwaitBatch();
            Check(Opened().SequenceEqual(Enumerable.Range(1, 11)) && Opened().All(i => Browser.IsIconic(wins[i].handle)),
                "large park group never starts closed accounts");
            Click(clearSelection);
            Check(!closeBatch.IsEnabled, "no selection cannot close windows");
            Click(tiles[10].open);
            await AwaitBatch();
            Check(!Browser.IsIconic(wins[10].handle) && Browser.IsIconic(wins[1].handle), "restore one window for mixed close");
            var t = wins[10];
            var invalid = new Browser.Target { slot = 10, pid = t.pid, handle = t.handle, singleWindow = true };
            Check(Browser.CanClose(t) && !Browser.CanClose(invalid), "reject non-app browser windows");
            invalid.appMode = true;
            invalid.singleWindow = false;
            Check(!Browser.CanClose(invalid), "reject ambiguous windows");
            invalid.singleWindow = true;
            invalid.pid = -1;
            Check(!Browser.CanClose(invalid), "reject stale window identities");
            Click(tiles[10].pick);
            Click(tiles[12].pick);
            Click(previousPage);
            Click(tiles[1].pick);
            Click(tiles[9].pick);
            var prior = Opened().ToDictionary(n => n, n => wins[n].handle);
            Activate();
            Check(closeBatch.IsEnabled, "selected active and parked windows can close together");
            Click(closeBatch);
            await WaitForReview();
            await Task.Delay(350);
            Check(veil.IsVisible && confirmClose != null && confirmClose.IsEnabled, "review the close group first");
            Snapshot("CloseGroup");
            Dismiss();
            await Scan();
            Check(Picked().SequenceEqual(new[] { 1, 9, 10, 12 }) && prior.All(k => wins[k.Key] != null && wins[k.Key].handle == k.Value),
                "cancelling leaves the exact selection and all windows intact");
            Click(closeBatch);
            await WaitForReview();
            Click(confirmClose);
            await AwaitBatch();
            var remaining = prior.Keys.Except(new[] { 1, 9, 10 }).OrderBy(n => n).ToArray();
            Check(Opened().SequenceEqual(remaining) && remaining.All(n => wins[n].handle == prior[n] && Browser.IsIconic(prior[n])),
                "close only checked active and parked windows across pages");
            Check(Picked().SequenceEqual(new[] { 12 }) && closeBatch.IsEnabled && wins[12] == null,
                "unopened selection stays checked without launching");

            // Reopen only the three just closed to exercise a confirmed group larger than nine.
            Click(clearSelection);
            Click(tiles[1].pick);
            Click(tiles[9].pick);
            Click(nextPage);
            Click(tiles[10].pick);
            Click(parkButton);
            await AwaitBatch();
            Click(clearSelection);
            Click(tabs[1]);
            search.Text = "#10";
            Click(pickAll);
            Check(pageSlots.SequenceEqual(new[] { 10 }) && Picked().SequenceEqual(new[] { 10 }) && closeBatch.IsEnabled,
                "exact open search picks only parked window 10");
            Click(closeBatch);
            await WaitForReview();
            var list = (TextBlock)((ScrollViewer)body.Children.OfType<Border>().Single().Child).Content;
            Check(list.Text == "#10", "close dialog lists only the exact match");
            Dismiss();
            Click(clearSelection);
            Click(resetSearch);
            Click(pickAll);
            Check(Picked().SequenceEqual(Enumerable.Range(1, 11)) && closeBatch.IsEnabled && !launchAll.IsEnabled,
                "select all eleven open accounts, excluding closed slots");
            Click(closeBatch);
            await WaitForReview();
            Click(confirmClose);
            await AwaitBatch();
            Check(!fault && Opened().Length == 0 && Picked().Length == 0 && blank.IsVisible && !closeBatch.IsEnabled,
                "confirmed close of eleven windows leaves open view empty");
        }

        [DllImport("user32.dll")]
        static extern bool ShowWindowAsync(IntPtr h, int how);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr h, int flags);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr h, int attr);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SetWindowText(IntPtr h, string title);
        [DllImport("user32.dll")]
        static extern uint GetDpiForWindow(IntPtr h);
        void VerifyBar(string name, bool max)
        {
            var c = captions[1];
            Check(c != null, name + " controller");
            var h = wins[1].handle;
            var strip = c.TestHandle;
            File.AppendAllText("qa.log", String.Format("iconic {0} active {1} overlayVisible {2}\n", Browser.IsIconic(h), GetForegroundWindow() == h, Browser.IsWindowVisible(strip)));
            Check(strip != IntPtr.Zero && Browser.IsWindowVisible(strip), name + " surface");
            Browser.Box b, s;
            Browser.GetWindowRect(h, out b);
            Browser.GetWindowRect(strip, out s);
            Check(GetWindow(strip, 4) == h, name + " owner");
            File.AppendAllText("qa.log", String.Format("{0},{1} {2}x{3}  window {4}x{5}\n", s.left - b.left, s.top - b.top, s.right - s.left, s.bottom - s.top, b.right - b.left, b.bottom - b.top));
            Check(s.left >= b.left && s.left - b.left <= 18 && s.top - b.top >= 0 && s.top - b.top <= 18 && s.right < b.right - 160 && s.bottom - b.top < 65, name + " inside caption");
            Check((GetWindowLong(strip, -20) & 0x08080020) == 0x08080020, name + " no activating or intercepting input");
            var point = WindowFromPoint(new System.Drawing.Point(s.left + 72, s.top + 18));
            bool pass = GetAncestor(point, 2) == h;
            File.AppendAllText("qa.log", name + " under cursor is Chrome: " + pass + " overlay intercepted: " + (point == strip) + "\n");
            var bmp = MakeBanner(1, s.right - s.left, s.bottom - s.top, (int)GetDpiForWindow(h), max);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(name + ".png"))
                enc.Save(f);
        }

        async Task TestFrames()
        {
            Browser.Site = new Uri(Path.GetFullPath("test.html")).AbsoluteUri + "#Title";
            profiles[1] = new Profile
            {
                Name = "Studio"
            };
            RefreshName(1);
            if (!customCaptions)
                SwitchStyle();
            Check(wins[1] == null, "isolated new window");
            Browser.Open(1);
            Browser.Target t = null;
            try
            {
                for (int i = 0; i < 30 && t == null; i++)
                {
                    await Task.Delay(300);
                    await Scan();
                    t = wins[1];
                }

                Check(t != null && t.appMode, "managed app");
                var h = t.handle;
                ShowWindowAsync(h, 9);
                await Task.Delay(490);
                SetWindowPos(h, IntPtr.Zero, 200, 190, 1120, 738, 0x40);
                Browser.Focus(h);
                for (int i = 0; i < 63 && !Browser.IsWindowVisible(captions[1].TestHandle); i++)
                    await Task.Delay(300);
                await Task.Delay(180);
                VerifyBar("RegularBar", false);
                if (Environment.GetCommandLineArgs().Contains("hold"))
                    await Task.Delay(21000);
                SetWindowPos(h, IntPtr.Zero, 540, 288, 853, 509, 0x40);
                await Task.Delay(450);
                VerifyBar("SmallBar", false);
                ShowWindowAsync(h, 3);
                await Task.Delay(650);
                VerifyBar("MaxBar", true);
                ShowWindowAsync(h, 6);
                await Task.Delay(710);
                Check(!Browser.IsWindowVisible(captions[1].TestHandle), "hidden on minimize");
                ShowWindowAsync(h, 9);
                await Task.Delay(1150);
                VerifyBar("RestoredBar", true);
                SwitchStyle();
                Check(captions[1] == null, "original style");
                SwitchStyle();
                await Task.Delay(350);
                Check(Browser.IsWindowVisible(captions[1].TestHandle), "enable again");
                SetWindowText(h, "Test secondary page");
                await Task.Delay(590);
                Check(!Browser.IsWindowVisible(captions[1].TestHandle), "inactive on other pages");
            }
            finally
            {
                if (t != null && t.Valid())
                    PostMessage(t.handle, 16, IntPtr.Zero, IntPtr.Zero);
            }

            await Task.Delay(550);
            await Scan();
        }
    }
}
#endif
