// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using System.Reflection;
using Path = System.Windows.Shapes.Path;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;

namespace MuseDesk
{
    partial class Desk
    {
        const string ink = "211F38", muted = "706D86", violet = "6541D8", soft = "F0ECFF", white = "FFFFFF", clear = "00000000";
        const string arrow = "M5,19L19,5 M6,5H19V18", tag = "M3,4 Q3,3 4,3 H11 L21,13 Q22,14 21,15 L15,21 Q14,22 13,21 L3,11 Z M7.5,7.5L7.6,7.6", pen = "M4,16 L16.8,3.2 Q18,2 19,3 L21,5 Q22,6 20.8,7.2 L8,20 3,21 Z M14,6 L18,10", tilesIcon = "M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z", close = "M6,6L18,18 M18,6L6,18", ok = "M4,12L9,17L20,6", camera = "M3,7 H7 L9,4 H15 L17,7 H21 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 V9 Q2,7 3,7 Z M16,13 A4,4 0 1 1 8,13 A4,4 0 1 1 16,13", layer = "M3,7L12,2 21,7 12,12Z M3,12L12,17 21,12 M3,17L12,22 21,17", question = "M22,12A10,10 0 1 1 2,12 A10,10 0 1 1 22,12 M9,9A3,3 0 1 1 13,12Q12,12.5 12,14 M12,17L12,17.1";
        static Color C(string s)
        {
            return (Color)ColorConverter.ConvertFromString("#" + s);
        }

        static SolidColorBrush B(string s)
        {
            var b = new SolidColorBrush(C(s));
            b.Freeze();
            return b;
        }

        static LinearGradientBrush Grad(string a, string b, double angle = 65)
        {
            return new LinearGradientBrush(C(a), C(b), angle);
        }

        static DropShadowEffect Shadow(int radius = 16, int y = 4, double opacity = .09)
        {
            return new DropShadowEffect
            {
                Color = C("3B2780"),
                Opacity = opacity,
                BlurRadius = radius,
                Direction = 270,
                ShadowDepth = y
            };
        }

        static Thickness M(double a, double b = 0, double c = 0, double d = 0)
        {
            return new Thickness(a, b, c, d);
        }

        static StackPanel Row()
        {
            return new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = V.Center
            };
        }

        static T Add<T>(Panel host, T item)
            where T : UIElement
        {
            host.Children.Add(item);
            return item;
        }

        static TextBlock Txt(string text, double size, string color = ink, bool bold = false)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = B(color),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = V.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
        }

        static Viewbox IconOf(string data, string color, double size = 17, double line = 1.85)
        {
            var canvas = new Canvas
            {
                Width = 24,
                Height = 24
            };
            Add(canvas, new Path { Data = Geometry.Parse(data), Stroke = B(color), StrokeThickness = line, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            return new Viewbox
            {
                Width = size,
                Height = size,
                Child = canvas,
                VerticalAlignment = V.Center
            };
        }

        static ControlTemplate buttonSkin = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate TargetType='Button' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
      <Grid>
        <Border Name='Panel' CornerRadius='18' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' />
        <Border Name='Tint' CornerRadius='18' />
        <ContentPresenter Margin='{TemplateBinding Padding}' VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Tint' Property='Background' Value='#106245C6'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Panel' Property='BorderBrush' Value='#9D81FE'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='Tint' Property='Background' Value='#226245C6'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.54'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate>");
        static Button Btn(string label, Action act, string glyph = null, string fill = clear, string color = ink, int height = 38)
        {
            var row = Row();
            if (glyph != null)
                Add(row, IconOf(glyph, color, 18));
            if (label.Length > 0)
                Add(row, Txt(label, 14, color, true)).Margin = M(glyph == null ? 0 : 7);
            var b = new Button
            {
                Content = row,
                VerticalAlignment = V.Center,
                HorizontalContentAlignment = H.Center,
                Padding = new Thickness(label == "" ? 0 : 17, 0, label == "" ? 0 : 17, 0),
                Template = buttonSkin,
                Height = height,
                Cursor = Cursors.Hand,
                BorderBrush = Brushes.Transparent,
                Background = B(fill)
            };
            if (label == "")
                b.Width = height;
            AutomationProperties.SetName(b, label);
            b.Click += (s, e) =>
            {
                e.Handled = true;
                act();
            };
            return b;
        }

        static void Hint(FrameworkElement b, string value)
        {
            b.ToolTip = value;
            AutomationProperties.SetName(b, value);
        }

        static void Move(Animatable t, DependencyProperty p, double to, double duration = 200, bool bounce = false)
        {
            double start = (double)t.GetValue(p);
            t.BeginAnimation(p, null);
            t.SetValue(p, to);
            if (SystemParameters.ClientAreaAnimation && Math.Abs(start - to) > .0001)
                t.BeginAnimation(p, new DoubleAnimation(start, to, TimeSpan.FromMilliseconds(duration)) { EasingFunction = bounce ? (IEasingFunction)new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .42 } : new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
        }

        static void Pop(FrameworkElement element, double factor = 0.88)
        {
            if (!SystemParameters.ClientAreaAnimation)
                return;
            var scale = new ScaleTransform(factor, factor);
            element.RenderTransformOrigin = new Point(.5, .5);
            element.RenderTransform = scale;
            Move(scale, ScaleTransform.ScaleXProperty, 1, 280, true);
            Move(scale, ScaleTransform.ScaleYProperty, 1, 280, true);
        }

        class Tile
        {
            public Grid holder, mailRow;
            public Border card;
            public Button avatar, rename, mark, open, pick, email;
            public TextBlock address;
            public TextBlock name, note, status, go;
            public Ellipse light;
            public Grid fields;
            public TranslateTransform rise;
            public Viewbox pencil;
            public int paint = -1;
        }

        Tile[] tiles = new Tile[10];
        Grid shell, scene, grid, veil, blank;
        Button layout, launchAll;
        TextBlock countText, otherCount, toast;
        Border notice, indicator;
        Button[] tabs = new Button[2];
        TranslateTransform glide = new TranslateTransform();
        bool liveOnly;
        int liveMask = -1;
        DispatcherTimer hiding = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2.6)
        };
        static BitmapFrame Logo()
        {
            using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mark"))
                return new IconBitmapDecoder(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.OrderByDescending(x => x.PixelWidth).First();
        }

        void InitUI()
        {
            Title = "MuseDesk";
            Icon = Logo();
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft YaHei");
            Width = Math.Min(1056, SystemParameters.WorkArea.Width);
            Height = Math.Min(775, SystemParameters.WorkArea.Height);
            MinWidth = Math.Min(840, SystemParameters.WorkArea.Width);
            MinHeight = Math.Min(646, SystemParameters.WorkArea.Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = B("F7F7FE");
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 57, ResizeBorderThickness = new Thickness(6), CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });
            var outer = new Grid
            {
                Background = B("E5E0F5")
            };
            Content = outer;
            shell = Add(outer, new Grid { Background = Grad("F5F4FE", "F4F5FA", 90), ClipToBounds = true });
            StateChanged += (s, e) => shell.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
            Glow(.03, .03, .55, .74, "B7DFD5FF");
            Glow(.94, .06, .48, .65, "90F1DDFB");
            Glow(.74, 1.04, .56, .51, "77D0E8FF");
            scene = Add(shell, new Grid());
            var dock = Add(scene, new DockPanel());
            var top = Add(dock, new Grid { Height = 74, Margin = M(31, 0, 13) });
            DockPanel.SetDock(top, Dock.Top);
            var brand = Add(top, Row());
            brand.HorizontalAlignment = H.Left;
            brand.Margin = M(0, 6);
            var logo = Add(brand, new Image { Source = Icon, Width = 39, Height = 39 });
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
            Add(brand, Txt("Muse", 26, ink, true)).Margin = M(11, -4);
            Add(brand, new Border { Width = 1, Height = 18, Background = B("31241F51"), Margin = M(15, 0, 14) });
            var subtitle = Add(brand, Txt("Account Manager", 16, "524F6A", true));
            top.SizeChanged += (s, e) => subtitle.Text = top.ActualWidth < 850 ? "Accounts" : "Account Manager";
            var toolbar = Add(top, Row());
            toolbar.HorizontalAlignment = H.Right;
            toolbar.Margin = M(0, 0, 0, 14);
            WindowChrome.SetIsHitTestVisibleInChrome(toolbar, true);
            const string gallery = "M5,3H19Q21,3 21,5V19Q21,21 19,21H5Q3,21 3,19V5Q3,3 5,3Z M3,17L8,12L11,15L16,10L21,15 M10,8A1.5,1.5 0 1 1 7,8A1.5,1.5 0 1 1 10,8";
            var pack = Add(toolbar, Btn("Avatar pack", ShowPack, gallery, "BCFFFFFF", violet, 32));
            pack.Padding = M(10, 0, 10);
            pack.Margin = M(0, 0, 8);
            pack.ToolTip = "Manage your local avatar pack";
            CaptionButton(toolbar);
            Hint(Add(toolbar, Btn("", Help, question, clear, muted, 35)), "Help");
            Add(toolbar, new Border { Background = B("28241F51"), Width = 1, Height = 15, Margin = M(9, 0, 9) });
            Hint(Add(toolbar, Btn("", () => WindowState = WindowState.Minimized, "M5,12H19", clear, ink, 36)), "Minimize");
            Hint(Add(toolbar, Btn("", () => WindowState = WindowState == WindowState.Normal ? WindowState.Maximized : WindowState.Normal, "M6,5H18 Q19,5 19,6 V18Q19,19 18,19H6Q5,19 5,18V6Q5,5 6,5Z", clear, ink, 36)), "Maximize or restore");
            parkButton = Add(toolbar, Btn("Park", BackgroundBatch, downGlyph, "BCFFFFFF", violet, 32));
            parkButton.Padding = M(10, 0, 10);
            parkButton.Margin = M(3, 0, 4);
            Hint(Add(toolbar, Btn("", Close, close, clear, ink, 36)), "Close MuseDesk");
            var main = Add(dock, new DockPanel { Margin = M(30, 9, 30, 29), MaxWidth = 1280, MaxHeight = 860 });
            var controls = Add(main, new Grid { Height = 46, Margin = M(1, 0, 1, 20) });
            DockPanel.SetDock(controls, Dock.Top);
            var rail = Add(controls, new Border { CornerRadius = new CornerRadius(24), BorderBrush = B("A0FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = H.Left, Padding = new Thickness(4) });
            rail.Background = B("0E473880");
            var track = new Grid();
            rail.Child = track;
            indicator = Add(track, new Border { Width = 122, CornerRadius = new CornerRadius(19), HorizontalAlignment = H.Left, Background = B(white), RenderTransform = glide, Effect = Shadow(10, 2, .12) });
            var rr = Add(track, Row());
            for (int i = 0; i < 2; i++)
            {
                int at = i;
                var tab = Add(rr, Btn("", () => Filter(at == 1), null, clear, ink, 36));
                tab.Width = 122;
                tabs[i] = tab;
                var label = Row();
                tab.Content = label;
                string title = i == 0 ? "All accounts" : "Open";
                AutomationProperties.SetName(tab, title);
                Add(label, Txt(title, 14, i == 0 ? violet : muted, true));
                var count = Txt(i == 0 ? "9" : "0", 13, i == 0 ? violet : muted, true);
                Add(label, new Border { Background = B(i == 0 ? soft : "0E403470"), Child = count, CornerRadius = new CornerRadius(9), Padding = M(6, 0, 6, 1), Margin = M(7, 0, 0, 0), VerticalAlignment = V.Center });
                if (i == 0)
                    otherCount = count;
                else
                    countText = count;
            }

            var actions = Add(controls, Row());
            actions.HorizontalAlignment = H.Right;
            maskButton = Add(actions, Btn("", ToggleMask, null, "CCFFFFFF", muted, 40));
            maskButton.Width = 42;
            maskButton.Margin = M(0, 0, 9);
            EyeIcon();
            pickAll = Add(actions, Btn("Select all", ToggleAll, null, "DDFFFFFF", ink, 42));
            pickAll.Margin = M(0, 0, 9);
            layout = Add(actions, Btn("Tile open", ArrangeOpen, tilesIcon, "DDFFFFFF", "433D60", 42));
            layout.BorderBrush = B("CCFFFFFF");
            layout.ToolTip = "Tile all open Muse windows in account order";
            launchAll = Add(actions, Btn("Open & tile", LaunchBatch, layer, violet, white, 42));
            launchAll.Margin = M(9);
            launchAll.Background = Grad("855CF6", "5831D3", 65);
            launchAll.MinWidth = 158;
            launchAll.ToolTip = "Select up to nine accounts to open and tile in account order";
            var panel = Add(main, new Grid());
            grid = Add(panel, new Grid { Margin = new Thickness(-8) });
            for (int i = 0; i < 3; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.RowDefinitions.Add(new RowDefinition());
            }

            for (int n = 1; n <= 9; n++)
                MakeTile(n);
            blank = Add(panel, new Grid { Visibility = Visibility.Collapsed });
            var box = Add(blank, new StackPanel { VerticalAlignment = V.Center, HorizontalAlignment = H.Center });
            Add(box, IconOf(layer, "AB91F3", 50, 1.4));
            Add(box, Txt("No Muse windows open", 20, ink, true)).Margin = M(0, 17, 0, 18);
            Add(box, Btn("Show all accounts", () => Filter(false), null, white, violet));
            veil = Add(shell, new Grid { Background = B("59262045"), Visibility = Visibility.Collapsed });
            notice = Add(shell, new Border { Background = B("F22D2948"), CornerRadius = new CornerRadius(18), Padding = M(18, 10, 18, 10), Margin = M(0, 0, 0, 20), HorizontalAlignment = H.Center, VerticalAlignment = V.Bottom, Effect = Shadow(), IsHitTestVisible = false, Visibility = Visibility.Collapsed });
            toast = Txt("", 14, white);
            notice.Child = toast;
            hiding.Tick += (s, e) =>
            {
                hiding.Stop();
                notice.Visibility = Visibility.Collapsed;
            };
            SizeChanged += (s, e) => Fit();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape && editBox == null)
                {
                    if (veil.IsVisible)
                        Dismiss();
                    else
                        ClearPicks();
                    e.Handled = true;
                }
            };
            PreviewMouseDown += (s, e) =>
            {
                if (editBox != null && !editBox.IsMouseOver && !editBar.IsMouseOver)
                    FinishEdit(true);
            };
            Deactivated += (s, e) => FinishEdit(true);
            Closing += (s, e) => FinishEdit(true);
            Fit();
        }

        void Glow(double x, double y, double w, double h, string color)
        {
            var gradient = new RadialGradientBrush(C(color), C("00FFFFFF"))
            {
                Center = new Point(x, y),
                GradientOrigin = new Point(x, y),
                RadiusX = w,
                RadiusY = h
            };
            Add(shell, new Border { Background = gradient, IsHitTestVisible = false });
        }

        void Fit()
        {
            bool tight = ActualWidth < 930 || ActualHeight < 734;
            for (int n = 1; n <= 9; n++)
            {
                var t = tiles[n];
                if (t == null)
                    continue;
                t.card.Padding = tight ? M(13, 8, 13, 8) : M(20, 15, 18, 13);
                t.avatar.Height = t.avatar.Width = tight ? 56 : 71;
                t.mailRow.Margin = tight ? M(0, 60, 0, 30) : M(0, 72, 0, 35);
                t.avatar.Margin = M(0, 0, tight ? 8 : 13);
                t.name.FontSize = tight ? 16 : 18;
                t.open.Height = tight ? 28 : 33;
            }
        }

        void Filter(bool live)
        {
            if (liveOnly == live || busy)
                return;
            ClearPicks();
            liveOnly = live;
            Move(glide, TranslateTransform.XProperty, live ? 122 : 0, 320, true);
            for (int i = 0; i < 2; i++)
            {
                var r = (StackPanel)tabs[i].Content;
                bool active = (i == 1) == live;
                ((TextBlock)r.Children[0]).Foreground = B(active ? violet : muted);
                ((Border)r.Children[1]).Background = B(active ? soft : "0E403470");
                (i == 1 ? countText : otherCount).Foreground = B(active ? violet : muted);
            }

            liveMask = -1;
            Reflow();
            BatchControls();
            if (SystemParameters.ClientAreaAnimation)
                grid.BeginAnimation(OpacityProperty, new DoubleAnimation(.48, 1, TimeSpan.FromMilliseconds(220)));
        }

        void Reflow()
        {
            int mask = 0;
            for (int i = 1; i <= 9; i++)
                if (!liveOnly || wins[i] != null)
                    mask |= 1 << i;
            if (mask == liveMask)
                return;
            liveMask = mask;
            int pos = 0;
            for (int n = 1; n <= 9; n++)
            {
                var t = tiles[n];
                bool show = (mask & (1 << n)) != 0;
                t.holder.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (show)
                {
                    Grid.SetRow(t.holder, pos / 3);
                    Grid.SetColumn(t.holder, pos % 3);
                    pos++;
                }
            }

            blank.Visibility = pos == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void MakeTile(int n)
        {
            var t = tiles[n] = new Tile
            {
                rise = new TranslateTransform()
            };
            t.holder = Add(grid, new Grid { Margin = new Thickness(8), RenderTransform = t.rise });
            Add(t.holder, new Border { CornerRadius = new CornerRadius(23), Margin = M(1, 1, 1, 1), Background = B("A0FFFFFF"), Effect = Shadow(17, 5, .105), IsHitTestVisible = false });
            t.card = Add(t.holder, new Border { CornerRadius = new CornerRadius(23), Background = Grad("FAFFFFFF", "C3FFFFFF", 62), BorderThickness = new Thickness(1), BorderBrush = B("FBFFFFFF") });
            var frame = new Grid();
            t.card.Child = frame;
            var upper = Add(frame, new DockPanel { VerticalAlignment = V.Top });
            t.avatar = Add(upper, Btn("", () => Choose(n)));
            Hint(t.avatar, "Change avatar or drop an image here");
            t.avatar.AllowDrop = true;
            t.avatar.PreviewDragOver += (s, e) =>
            {
                e.Effects = IsPhoto(e) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            t.avatar.Drop += (s, e) =>
            {
                if (IsPhoto(e))
                    Choose(n, ((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
                e.Handled = true;
            };
            t.pick = Add(upper, Btn("", () => Toggle(n), null, clear, violet, 31));
            DockPanel.SetDock(t.pick, Dock.Right);
            t.pick.VerticalAlignment = V.Top;
            DrawCheck(n);
            t.fields = Add(upper, new Grid { VerticalAlignment = V.Center });
            t.fields.RowDefinitions.Add(new RowDefinition { Height = new GridLength(31) });
            t.fields.RowDefinitions.Add(new RowDefinition { Height = new GridLength(29) });
            t.rename = Add(t.fields, Btn("", () => BeginEdit(n, false), null, clear, ink, 30));
            t.rename.Width = Double.NaN;
            t.rename.HorizontalContentAlignment = H.Stretch;
            var name = new DockPanel
            {
                LastChildFill = false
            };
            t.rename.Content = name;
            t.name = Add(name, Txt("", 18, ink, true));
            t.name.Margin = M(3, 0, 1, 1);
            t.pencil = Add(name, IconOf(pen, "9C95B4", 14));
            t.pencil.Margin = M(6, 0, 0, 0);
            t.mark = Add(t.fields, Btn("", () => BeginEdit(n, true), null, clear, ink, 26));
            Grid.SetRow(t.mark, 1);
            t.mark.Width = Double.NaN;
            t.mark.HorizontalAlignment = H.Left;
            var note = new DockPanel();
            t.mark.Content = note;
            t.note = Txt("", 13, muted);
            t.mailRow = Add(frame, new Grid { VerticalAlignment = V.Stretch });
            t.mailRow.IsHitTestVisible = true;
            t.mailRow.Margin = M(0, 64, 0, 34);
            var email = Add(t.mailRow, Btn("", () => BeginMail(n), null, clear, muted, 25));
            t.email = email;
            email.Width = Double.NaN;
            email.HorizontalContentAlignment = H.Stretch;
            var mailLine = new DockPanel();
            email.Content = mailLine;
            Add(mailLine, IconOf(mailGlyph, "8F87A6", 15)).Margin = M(3, 1, 7);
            t.address = Add(mailLine, Txt("", 13, muted));
            var baseRow = Add(frame, new Grid { VerticalAlignment = V.Bottom });
            var stat = Add(baseRow, Row());
            stat.HorizontalAlignment = H.Left;
            stat.Margin = M(3);
            var number = Add(stat, Txt(n.ToString("00"), 14, "89849D", true));
            number.FontFamily = new FontFamily("Segoe UI");
            Add(stat, new Border { Background = B("E1DEEB"), Height = 11, Width = 1, Margin = M(11, 0, 11) });
            t.light = Add(stat, new Ellipse { Width = 7, Height = 7, Margin = M(0, 1, 6) });
            t.status = Add(stat, Txt("", 13, muted));
            t.open = Add(baseRow, Btn("", () => Launch(n), null, soft, violet, 35));
            t.open.HorizontalAlignment = H.Right;
            t.open.Width = 90;
            var launch = Row();
            t.open.Content = launch;
            t.go = Add(launch, Txt("Open", 14, violet, true));
            var arrowIcon = Add(launch, IconOf(arrow, violet, 16, 2.15));
            arrowIcon.Margin = M(6);
            var stroke = new TranslateTransform();
            arrowIcon.RenderTransform = stroke;
            t.open.MouseEnter += (s, e) =>
            {
                Move(stroke, TranslateTransform.XProperty, 2);
                Move(stroke, TranslateTransform.YProperty, -2);
            };
            t.open.MouseLeave += (s, e) =>
            {
                Move(stroke, TranslateTransform.XProperty, 0);
                Move(stroke, TranslateTransform.YProperty, 0);
            };
            t.card.MouseEnter += (s, e) =>
            {
                Move(t.rise, TranslateTransform.YProperty, -2);
                t.card.BorderBrush = B(picks[n] ? "926FF7" : "CFC1FF");
                t.pencil.Opacity = 1;
            };
            t.card.MouseLeave += (s, e) =>
            {
                Move(t.rise, TranslateTransform.YProperty, 0);
                t.card.BorderBrush = B(picks[n] ? "926FF7" : white);
                t.pencil.Opacity = .60;
            };
            t.pencil.Opacity = .60;
            RefreshName(n);
        }

        static readonly string[] tones =
        {
            "6546CB",
            "197969",
            "BA572B",
            "BC447F",
            "2760C3",
            "69637A"
        };
        static readonly string[] fills =
        {
            "F0EBFF",
            "E3F6F1",
            "FFF0E2",
            "FFEAF3",
            "E7F1FF",
            "F0EFF5"
        };
        void RefreshName(int n)
        {
            var p = profiles[n];
            var t = tiles[n];
            int tone = Math.Max(0, Math.Min(tones.Length - 1, p.Tone));
            t.name.Text = String.IsNullOrWhiteSpace(p.Name) ? "Account " + n.ToString("00") : p.Name;
            Hint(t.rename, t.name.Text + " · Click to rename");
            bool has = !String.IsNullOrEmpty(p.Note);
            t.note.Text = has ? p.Note : "Add label";
            var mark = (DockPanel)t.mark.Content;
            mark.Children.Clear();
            var color = has ? tones[tone] : "776F8D";
            Add(mark, IconOf(tag, color, 14)).Margin = M(has ? 8 : 3, 1, 5);
            Add(mark, t.note);
            t.note.Margin = M(0, 0, has ? 9 : 3);
            t.note.Foreground = B(color);
            t.mark.Background = B(has ? fills[tone] : clear);
            Hint(t.mark, has ? p.Note + " · Click to edit label" : "Add label");
            DisplayMail(n);
            DrawPortrait(n);
            InvalidateCaption(n);
        }

        void PaintTile(int n, bool live, bool waiting)
        {
            var t = tiles[n];
            bool parked = live && wins[n] != null && Browser.IsIconic(wins[n].handle);
            int state = fault ? 3 : parked ? 4 : live ? 1 : waiting ? 2 : 0;
            t.open.IsEnabled = !busy && !waiting && !fault;
            t.pick.IsEnabled = !busy;
            if (t.paint == state)
                return;
            t.paint = state;
            t.status.Text = new[]
            {
                "Closed",
                "Open",
                "Opening",
                "Unknown",
                "Parked"
            }[state];
            t.status.Foreground = B(state == 1 ? "1C846B" : state == 2 || parked ? violet : muted);
            t.light.Fill = B(state == 1 ? "23BD91" : state == 2 || parked ? "9071EF" : state == 3 ? "EA7B63" : "C4C0D0");
            t.go.Text = parked ? "Restore" : live ? "Switch" : waiting ? "Wait" : "Open";
            t.open.Background = B(live ? "EAE4FF" : soft);
            AutomationProperties.SetName(t.open, (parked ? "Restore" : live ? "Switch to" : waiting ? "Opening" : "Open") + " account " + n.ToString("00"));
            if (live)
                Pop(t.open);
        }

        string prevMessage = "";
        void UpdateControls(int count, int waiting)
        {
            countText.Text = count.ToString();
            string info = fault ? "Couldn’t detect Chrome windows. Retrying…" : message;
            if (info != "" && info != prevMessage)
                Notify(info);
            prevMessage = info;
            Reflow();
            BatchControls();
        }

        void Notify(string text)
        {
            toast.Text = text;
            notice.Visibility = Visibility.Visible;
            Pop(notice, .95);
            hiding.Stop();
            hiding.Start();
        }
    }
}
