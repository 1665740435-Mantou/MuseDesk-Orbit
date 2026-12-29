// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shell;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Collections.Generic;
using Microsoft.Win32;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;
using Path = System.IO.Path;

namespace MuseDesk
{
    partial class Desk
    {
        TextBox editBox;
        StackPanel editBar;
        int editing, toneIndex;
        bool editNote;
        bool Change(int n, Action<Profile> apply)
        {
            var p = profiles[n];
            var copy = new Profile
            {
                Name = p.Name,
                Note = p.Note,
                Image = p.Image,
                Tone = p.Tone,
                Plain = p.Plain,
                Email = p.Email
            };
            apply(copy);
            profiles[n] = copy;
            try
            {
                Save();
                RefreshName(n);
                return true;
            }
            catch (Exception e)
            {
                profiles[n] = p;
                RefreshName(n);
                MessageBox.Show(this, "Could not save changes.\n" + e.Message, Title);
                return false;
            }
        }

        void BeginEdit(int n, bool mark)
        {
            FinishEdit(true);
            var t = tiles[n];
            var p = profiles[n];
            editing = n;
            editNote = mark;
            toneIndex = Math.Max(0, Math.Min(tones.Length - 1, p.Tone));
            t.rename.Visibility = t.mark.Visibility = Visibility.Hidden;
            t.pick.Visibility = Visibility.Collapsed;
            editBar = Add(t.fields, new StackPanel());
            Grid.SetRowSpan(editBar, 2);
            var holder = Add(editBar, new Border { Background = B(white), CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1.4), BorderBrush = B("A98FFB"), Height = 31 });
            var field = new DockPanel();
            holder.Child = field;
            var accept = Add(field, Btn("", () => FinishEdit(true), ok, soft, violet, 25));
            DockPanel.SetDock(accept, Dock.Right);
            accept.Margin = M(0, 0, 2);
            Hint(accept, "Save");
            accept.Focusable = false;
            editBox = Add(field, new TextBox { Text = mark ? p.Note : p.Name, FontSize = 14, Margin = M(4, 0, 2), VerticalContentAlignment = V.Center, BorderThickness = new Thickness(0), CaretBrush = B(violet), Foreground = B(ink), Background = B(clear), MaxLength = mark ? 80 : 24 });
            Hint(editBox, (mark ? "Edit label" : "Edit name") + " · Enter to save, Esc to cancel");
            if (mark)
            {
                var palette = Add(editBar, Row());
                palette.Margin = M(0, 3);
                var buttons = new Button[tones.Length];
                string[] names =
                {
                    "Iris",
                    "Teal",
                    "Orange",
                    "Rose",
                    "Sky",
                    "Slate"
                };
                Action update = () =>
                {
                    for (int i = 0; i < buttons.Length; i++)
                        buttons[i].BorderBrush = B(i == toneIndex ? tones[i] : clear);
                };
                for (int i = 0; i < tones.Length; i++)
                {
                    int j = i;
                    var dot = buttons[i] = Add(palette, Btn("", () =>
                    {
                        toneIndex = j;
                        update();
                        editBox.Focus();
                    }, null, clear, ink, 21));
                    dot.Content = new Ellipse
                    {
                        Width = 13,
                        Height = 13,
                        Fill = B(tones[i])
                    };
                    dot.Focusable = false;
                    Hint(dot, names[i]);
                    dot.Margin = M(0, 0, 2);
                }

                update();
            }
            else
                Add(editBar, Txt("Enter to save", 11, muted)).Margin = M(2, 4);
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
            Pop(editBar, .94);
        }

        void FinishEdit(bool save)
        {
            if (editBox == null)
                return;
            int n = editing;
            var t = tiles[n];
            string value = editBox.Text.Trim();
            if (editMail)
            {
                editMail = false;
                editBox.Clear();
                editBox = null;
                t.mailRow.Children.Remove(editBar);
                editBar = null;
                t.email.Visibility = Visibility.Visible;
                if (save && profiles[n].Email != value)
                    Change(n, p => p.Email = value);
                return;
            }

            editBox = null;
            t.fields.Children.Remove(editBar);
            editBar = null;
            t.rename.Visibility = t.mark.Visibility = t.pick.Visibility = Visibility.Visible;
            if (!save)
                return;
            if (editNote)
            {
                if (profiles[n].Note != value || profiles[n].Tone != toneIndex)
                    Change(n, p =>
                    {
                        p.Note = value;
                        p.Tone = toneIndex;
                    });
            }
            else if (profiles[n].Name != value)
                Change(n, p => p.Name = value);
        }

        static readonly string[] sky =
        {
            "9D87FC",
            "61B5F7",
            "FEAF93",
            "66D9C3",
            "FF90B6",
            "8AA9FF",
            "F3BF69",
            "90C990",
            "CB8EFA"
        };
        static readonly string[] deep =
        {
            "4A2AC3",
            "22439E",
            "CE4077",
            "137976",
            "B7398A",
            "453DC1",
            "D86138",
            "26777C",
            "7E3DCF"
        };
        static BitmapSource Decode(byte[] bytes, int limit)
        {
            using (var input = new MemoryStream(bytes))
            {
                var info = BitmapDecoder.Create(input, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                int w = info.PixelWidth, h = info.PixelHeight;
                if (w < 1 || h < 1 || w * (long)h > (limit == PackSize ? 20000000 : 110000000) || Math.Max(w, h) > 24000)
                    throw new InvalidDataException("Image dimensions are too large.");
                int orientation = 1;
                try
                {
                    var m = info.Metadata as BitmapMetadata;
                    if (m != null && m.ContainsQuery("/app1/ifd/{ushort=274}"))
                        orientation = Convert.ToInt32(m.GetQuery("/app1/ifd/{ushort=274}"));
                }
                catch
                {
                }

                var bm = new BitmapImage();
                bm.BeginInit();
                bm.StreamSource = new MemoryStream(bytes);
                bm.CacheOption = BitmapCacheOption.OnLoad;
                if (Math.Max(w, h) > limit)
                {
                    if (w >= h)
                        bm.DecodePixelWidth = limit;
                    else
                        bm.DecodePixelHeight = limit;
                }

                if (orientation == 6)
                    bm.Rotation = Rotation.Rotate90;
                if (orientation == 8)
                    bm.Rotation = Rotation.Rotate270;
                if (orientation == 3)
                    bm.Rotation = Rotation.Rotate180;
                bm.EndInit();
                bm.Freeze();
                bm.StreamSource.Dispose();
                return bm;
            }
        }

        static BitmapSource LoadImage(string path, int limit)
        {
            if (new FileInfo(path).Length > 24L * 1024 * 1024)
                throw new InvalidDataException("Choose an image under 24 MB.");
            return Decode(File.ReadAllBytes(path), limit);
        }

        BitmapSource Photo(Profile p, int n)
        {
            if (!String.IsNullOrEmpty(p.Image))
                try
                {
                    return Decode(Convert.FromBase64String(p.Image), 1024);
                }
                catch
                {
                }

            return p.Plain ? null : MatchPack(p, n);
        }

        static FrameworkElement Sphere(int n, double size)
        {
            var c = new Canvas
            {
                Width = 100,
                Height = 100,
                Clip = new EllipseGeometry(new Point(50, 50), 50, 50)
            };
            int k = (n - 1) % sky.Length;
            c.Background = Grad(sky[k], deep[k], 90);
            var lines = new Canvas
            {
                Width = 100,
                Height = 100,
                RenderTransformOrigin = new Point(.5, .5),
                RenderTransform = new RotateTransform(n * 39 - 88)
            };
            Add(c, lines);
            Add(lines, new Ellipse { Width = 102, Height = 90, Margin = M(-9, -22), Fill = Grad("CBFFFFFF", "00FFFFFF", 80) });
            Add(lines, new System.Windows.Shapes.Path { Data = Geometry.Parse("M-10,80 C10,10 63,79 110,7 V110 H-10Z"), Fill = Grad("BBFFFFFF", "08FFFFFF", 55) });
            Add(lines, new System.Windows.Shapes.Path { Data = Geometry.Parse("M-5,87 C22,71 83,100 107,26 V118 H-5Z"), Fill = Grad("A0" + deep[k], "22FFFFFF", 90) });
            Add(c, new System.Windows.Shapes.Path { Data = Geometry.Parse("M49,24 C52,42 56,46 74,49 C56,52 52,56 49,74 C46,56 42,52 24,49 C42,46 46,42 49,24Z M71,19 Q71,28 80,28 Q71,28 71,37 Q71,28 62,28 Q71,28 71,19Z"), Fill = B("EEFFFFFF") });
            return new Viewbox
            {
                Width = size,
                Height = size,
                Child = c
            };
        }

        static Ellipse Round(BitmapSource src, double size)
        {
            var pic = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new ImageBrush(src)
                {
                    Stretch = Stretch.UniformToFill,
                    AlignmentX = AlignmentX.Center,
                    AlignmentY = AlignmentY.Center
                },
                Stroke = B("16000000"),
                StrokeThickness = 1
            };
            RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
            return pic;
        }

        BitmapSource[] avatarCache;
        void DrawPortrait(int n)
        {
            var t = tiles[n];
            var src = avatarCache[n] = Photo(profiles[n], n);
            var g = new Grid
            {
                Width = 72,
                Height = 72
            };
            t.avatar.Content = new Viewbox
            {
                Child = g,
                Stretch = Stretch.Uniform
            };
            Add(g, new Ellipse { Width = 72, Height = 72, Fill = B(white), Effect = Shadow(8, 2, .13) });
            Add(g, src == null ? Sphere(n, 68) : Round(src, 68));
            var badge = Add(g, new Border { Background = B(white), CornerRadius = new CornerRadius(14), Width = 24, Height = 24, HorizontalAlignment = H.Right, VerticalAlignment = V.Bottom, Child = IconOf(camera, "62567E", 14, 2), Effect = Shadow(6, 2, .18) });
            g.MouseEnter += (s, e) =>
            {
                badge.Background = B(violet);
                badge.Child = IconOf(camera, white, 14, 2);
                Pop(badge, .78);
            };
            g.MouseLeave += (s, e) =>
            {
                badge.Background = B(white);
                badge.Child = IconOf(camera, "62567E", 14, 2);
            };
        }

        static bool IsPhoto(DragEventArgs e)
        {
            return e.Data.GetDataPresent(DataFormats.FileDrop) && ((string[])e.Data.GetData(DataFormats.FileDrop)).Length == 1;
        }

        Grid modal;
        StackPanel body;
        void ShowPanel(string title, int width, bool dismissOnBackdrop = true)
        {
            FinishEdit(true);
            veil.Children.Clear();
            veil.Visibility = Visibility.Visible;
            scene.IsEnabled = false;
            WindowChrome.SetIsHitTestVisibleInChrome(veil, true);
            modal = Add(veil, new Grid());
            var back = Add(modal, new Border { Background = B(clear) });
            // A second click on the toolbar position must not dismiss a new close review.
            if (dismissOnBackdrop)
                back.MouseLeftButtonDown += (s, e) => Dismiss();
            var content = Add(modal, new Grid { Width = width, VerticalAlignment = V.Center, HorizontalAlignment = H.Center });
            Add(content, new Border { Background = B(white), CornerRadius = new CornerRadius(25), Effect = Shadow(36, 13, .27) });
            var panel = Add(content, new Border { Background = B("FCFCFF"), CornerRadius = new CornerRadius(25), Padding = M(26, 20, 26, 24) });
            body = new StackPanel();
            panel.Child = body;
            var head = Add(body, new Grid());
            Add(head, Txt(title, 20, ink, true)).Margin = M(0, 0, 38, 0);
            var x = Add(head, Btn("", Dismiss, close, "EFEEF8", muted, 32));
            x.HorizontalAlignment = H.Right;
            Hint(x, "Close");
            x.Focus();
            if (SystemParameters.ClientAreaAnimation)
            {
                veil.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(155)));
                var slide = new TranslateTransform(0, 22);
                content.RenderTransform = slide;
                Move(slide, TranslateTransform.YProperty, 0, 300, true);
            }
        }

        void Dismiss()
        {
            confirmClose = null;
            veil.Visibility = Visibility.Collapsed;
            veil.Children.Clear();
            modal = null;
            body = null;
            scene.IsEnabled = true;
            source = null;
            canvas = null;
            zoom = null;
            portrait = null;
            saveImage = null;
        }

        void Help()
        {
            ShowPanel("Using MuseDesk", 536);
            string[] list =
            {
                "Open accounts",
                "Ctrl+F to search. Type #1 for account 01 only. Select all covers all matching pages. Select page picks this page. Open up to nine at once. Esc clears selection.",
                "Park or close",
                "Park keeps windows in memory. With more than nine selected, it only minimizes open windows. Close selected lets you review the list before closing, including parked windows.",
                "Names and labels",
                "Click a name or label to edit. Enter saves and Esc cancels. Labels can have their own colors.",
                "Avatar packs",
                "Choose a folder or ZIP in Avatar pack. Files match names first, then numbers. Click a portrait to crop an image or switch back to Auto.",
                "Email privacy",
                "Emails are stored as plain text on this device. The eye hides email rows in MuseDesk only. Check other fields and Chrome before sharing screenshots.",
                "Closing MuseDesk",
                "Chrome windows stay open and return to their normal title bars."
            };
            for (int i = 0; i < list.Length; i += 2)
            {
                Add(body, Txt(list[i], 15, violet, true)).Margin = M(0, 11, 0, 3);
                var line = Add(body, Txt(list[i + 1], 14, "555068"));
                line.TextWrapping = TextWrapping.Wrap;
                line.LineHeight = 20;
            }
        }

        static readonly ControlTemplate scaleSkin = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='Slider' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
        <Grid Height='22' Background='Transparent'>
          <Border Height='5' Background='#E4E1F3' CornerRadius='3' Margin='7,0'/>
          <Track Name='PART_Track'>
           <Track.DecreaseRepeatButton>
             <RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template>
               <ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'><Border Background='#8565F6' CornerRadius='3' Height='5' Margin='7,0,-8,0'/></Border></ControlTemplate>
             </RepeatButton.Template></RepeatButton>
           </Track.DecreaseRepeatButton>
           <Track.Thumb>
            <Thumb Width='17' Height='17' Cursor='Hand'><Thumb.Template>
              <ControlTemplate TargetType='Thumb'><Ellipse Fill='White' Stroke='#7655E8' StrokeThickness='3'/></ControlTemplate>
            </Thumb.Template></Thumb>
           </Track.Thumb>
           <Track.IncreaseRepeatButton>
            <RepeatButton Command='Slider.IncreaseLarge'><RepeatButton.Template>
              <ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate>
            </RepeatButton.Template></RepeatButton>
           </Track.IncreaseRepeatButton>
          </Track>
        </Grid></ControlTemplate>");
        BitmapSource source;
        Canvas canvas;
        Image portrait;
        Slider zoom;
        Button saveImage;
        double offsetX, offsetY, ratio;
        Point dragAt;
        int selected;
        const double D = 192;
        void LoadPortrait(BitmapSource src)
        {
            source = src;
            canvas.Children.Clear();
            offsetX = offsetY = 0;
            zoom.IsEnabled = src != null;
            zoom.Value = 1;
            if (src == null)
            {
                Add(canvas, Sphere(selected, D));
                return;
            }

            portrait = Add(canvas, new Image { Source = src, Stretch = Stretch.Fill, IsHitTestVisible = false });
            RenderOptions.SetBitmapScalingMode(portrait, BitmapScalingMode.HighQuality);
            Position();
            Pop(canvas, .93);
        }

        void Position()
        {
            if (source == null || portrait == null)
                return;
            ratio = D / Math.Min(source.PixelWidth, source.PixelHeight) * zoom.Value;
            double w = source.PixelWidth * ratio, h = source.PixelHeight * ratio;
            double maxX = (w - D) * .5, maxY = (h - D) * .5;
            offsetX = Math.Max(-maxX, Math.Min(maxX, offsetX));
            offsetY = Math.Max(-maxY, Math.Min(maxY, offsetY));
            portrait.Width = w;
            portrait.Height = h;
            Canvas.SetLeft(portrait, offsetX - maxX);
            Canvas.SetTop(portrait, offsetY - maxY);
        }

        string EncodeCrop()
        {
            int s = Math.Max(1, Math.Min(Math.Min(source.PixelWidth, source.PixelHeight), (int)Math.Round(D / ratio)));
            int x = Math.Max(0, Math.Min(source.PixelWidth - s, (int)Math.Round(-Canvas.GetLeft(portrait) / ratio)));
            int y = Math.Max(0, Math.Min(source.PixelHeight - s, (int)Math.Round(-Canvas.GetTop(portrait) / ratio)));
            BitmapSource cropped = new CroppedBitmap(source, new Int32Rect(x, y, s, s));
            if (s > 384)
                cropped = new TransformedBitmap(cropped, new ScaleTransform(384.0 / s, 384.0 / s));
            using (var ms = new MemoryStream())
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(cropped));
                encoder.Save(ms);
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        void FilePhoto(string fileName)
        {
            try
            {
                LoadPortrait(LoadImage(fileName, 2200));
            }
            catch (Exception)
            {
                Notify("Choose a readable PNG, JPG or BMP file up to 24 MB.");
            }
        }

        void CommitPhoto()
        {
            int n = selected;
            try
            {
                string png = source == null ? "" : EncodeCrop();
                if (Change(n, p =>
                {
                    p.Image = png;
                    p.Plain = png.Length == 0;
                }))
                {
                    Dismiss();
                    Pop(tiles[n].avatar);
                    Notify("Avatar saved");
                }
            }
            catch (Exception)
            {
                Notify("Could not save the avatar. Try another image.");
            }
        }

        void Choose(int n, string fileName = null)
        {
            selected = n;
            ShowPanel("Edit avatar", 508);
            var area = Add(body, new Grid { Margin = M(0, 8, 0, 3), Height = D + 8, Width = D + 8 });
            Add(area, new Ellipse { Fill = B(white), Effect = Shadow(14, 3, .18) });
            canvas = Add(area, new Canvas { Width = D, Height = D, Clip = new EllipseGeometry(new Point(D / 2, D / 2), D / 2, D / 2), Background = B(soft), Cursor = Cursors.SizeAll, AllowDrop = true });
            canvas.MouseLeftButtonDown += (s, e) =>
            {
                if (source == null)
                    return;
                dragAt = e.GetPosition(canvas);
                canvas.CaptureMouse();
            };
            canvas.MouseMove += (s, e) =>
            {
                if (!canvas.IsMouseCaptured)
                    return;
                var pos = e.GetPosition(canvas);
                offsetX += pos.X - dragAt.X;
                offsetY += pos.Y - dragAt.Y;
                dragAt = pos;
                Position();
            };
            canvas.MouseLeftButtonUp += (s, e) => canvas.ReleaseMouseCapture();
            canvas.MouseWheel += (s, e) =>
            {
                if (source != null)
                    zoom.Value += e.Delta / 1200.0;
            };
            canvas.DragOver += (s, e) =>
            {
                e.Effects = IsPhoto(e) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            canvas.Drop += (s, e) =>
            {
                if (IsPhoto(e))
                    FilePhoto(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
            };
            var tools = Add(body, Row());
            tools.HorizontalAlignment = H.Center;
            tools.Margin = M(0, 7, 0, 9);
            Add(tools, IconOf("M5,12H19", muted, 16));
            zoom = Add(tools, new Slider { Template = scaleSkin, Minimum = 1, Maximum = 3.5, Value = 1, Width = 182, Margin = M(10, 0, 10, 0), IsMoveToPointEnabled = true, VerticalAlignment = V.Center, Foreground = B(violet) });
            zoom.ValueChanged += (s, e) =>
            {
                if (source != null && e.OldValue > 0)
                {
                    offsetX *= e.NewValue / e.OldValue;
                    offsetY *= e.NewValue / e.OldValue;
                    Position();
                }
            };
            Add(tools, IconOf("M5,12H19 M12,5V19", muted, 16));
            var label = Add(body, Txt("Drag to reposition. Scroll or use the slider to zoom.", 13, muted));
            label.HorizontalAlignment = H.Center;
            PackThumbnails();
            var buttons = Add(body, new Grid());
            var left = Add(buttons, Row());
            left.HorizontalAlignment = H.Left;
            Add(left, Btn("Browse", () =>
            {
                var dialog = new OpenFileDialog
                {
                    Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp",
                    Title = "Choose an avatar",
                    CheckFileExists = true
                };
                if (dialog.ShowDialog(this) == true)
                    FilePhoto(dialog.FileName);
            }, camera, soft, violet, 40));
            Add(left, Btn("Default", () => LoadPortrait(null), null, clear, muted, 40)).Margin = M(5);
            Hint(Add(left, Btn("Auto", () => FollowPack(n), null, soft, violet, 40)), "Clear this override and follow your avatar pack");
            saveImage = Add(buttons, Btn("Save crop", CommitPhoto, null, violet, white, 40));
            saveImage.HorizontalAlignment = H.Right;
            saveImage.IsDefault = true;
            LoadPortrait(Photo(profiles[n], n));
            if (fileName != null)
                FilePhoto(fileName);
        }
    }
}
