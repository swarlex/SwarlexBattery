// SPDX-License-Identifier: GPL-3.0-or-later
// The Settings window: its own title bar (the logo in the middle), pages on the left (General, Devices, Tray icons,
// Notifications, Advanced, About) and each setting on a card on the right, grouped under headings and applied at once
// (no Save button). Scrolling past the end of a page goes on to the next one. Laid out like Windows 11's own Settings;
// the pages, the What's new box and the tray preview follow HaloBattery's (MIT).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

namespace SwarlexBattery
{
    class Settings
    {
        readonly Host host;
        Window win; IntPtr hwnd;
        Grid root, navGrid, overlay; Border navBox, contentBox, indicator; StackPanel nav; ScrollViewer body; Canvas navCanvas;
        TextBlock maxGlyph;
        string page = "general";
        string shownPage;                 // the page drawn last: a new one slides in, a redraw of the same one does not
        double indicatorTop = -1;         // where the highlight of the chosen page is (it slides to the next one)
        bool navSmall;                    // the list of pages folded to its icons (the button at the top left)
        string device;                    // the device the Devices page shows
        bool editing;                     // a name is being typed: a new reading does not redraw the page under it
        Popup openList;                   // an open drop-down: neither (its anchor would be gone)
        bool switching;                   // a switch's knob is sliding: neither, and no second click
        bool? light;
        Brush bg, content, card, line, control, fg, muted, hover, selected, accent, knob, warn, error, onAccent;
        readonly FontFamily iconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        const string Repo = "https://github.com/swarlex/SwarlexBattery";
        const double NavWide = 250, NavSmall = 60, ItemH = 40, ItemGap = 4;

        static readonly string[][] Pages = {
            new[] { "general", "E713", "pgGeneral" }, new[] { "devices", "E772", "pgDevices" }, new[] { "tray", "E790", "pgTray" },
            new[] { "notify", "EA8F", "pgNotify" }, new[] { "advanced", "E90F", "pgAdvanced" }, new[] { "about", "E946", "pgAbout" } };

        public Settings(Host host) { this.host = host; }

        public bool IsOpen { get { return win != null && win.IsVisible; } }

        bool Animate { get { return Config.Bool("openAnimation", true); } }

        // page: one of Pages (null keeps the last one); device: the device for the Devices page
        public void Show(string page, string device) { Show(page, device, true); }

        // focus: false opens it without taking the keyboard from what the user is typing in (What's new at a start)
        void Show(string page, string device, bool focus)
        {
            if (page != null) this.page = page;
            if (device != null) this.device = device;
            if (win == null) Create();
            Theme(); Render();
            win.ShowActivated = focus;
            if (!win.IsVisible) win.Show();
            if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal;
            if (focus) { win.Activate(); Win.ForceForeground(hwnd); }
        }

        // a new reading, or a change made elsewhere (the panel, the language)
        public void Refresh() { if (IsOpen && !editing && !switching && !(openList != null && openList.IsOpen) && overlay.Children.Count == 0) { Theme(); Render(); } }

        public void Close() { if (win != null) win.Close(); }

        // after an update: About, with this version's What's new over it
        public void ShowWhatsNew() { Show("about", null, false); if (overlay.Children.Count == 0) WhatsNew(); }

        // ---------------------------------------------------------------- the window
        void Create()
        {
            win = new Window { Width = 980, Height = 680, MinWidth = 720, MinHeight = 480, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                               FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), UseLayoutRounding = true };   // (a normal frame: maximized, it leaves the taskbar free)
            // our own title bar: Windows still moves, snaps and resizes the window by it
            WindowChrome.SetWindowChrome(win, new WindowChrome { CaptionHeight = 48, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0),
                                                                  CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            win.SourceInitialized += (s, e) => { hwnd = new WindowInteropHelper(win).Handle; Win.FlyoutFrame(hwnd, light != true); };
            // closed, it is gone: the next one is built afresh (nothing kept in memory while it is not shown)
            win.Closed += (s, e) => { win = null; hwnd = IntPtr.Zero; light = null; editing = false; switching = false; shownPage = null; indicatorTop = -1; navSmall = false; };
            win.KeyDown += (s, e) => { if (e.Key == Key.Escape && overlay.Children.Count > 0) CloseDialog(); };
            // maximized, Windows puts the frame outside the screen: the content keeps clear of it
            win.StateChanged += (s, e) =>
            {
                var f = SystemParameters.WindowResizeBorderThickness;   // (and Windows' padded border, 4 more)
                root.Margin = win.WindowState == WindowState.Maximized ? new Thickness(f.Left + 4, f.Top + 4, f.Right + 4, f.Bottom + 4) : new Thickness(0);
                if (maxGlyph != null) maxGlyph.Text = ((char)Convert.ToInt32(MaxCode(), 16)).ToString();
            };

            root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            root.RowDefinitions.Add(new RowDefinition());
            root.Children.Add(TitleBar());

            var main = new Grid(); Grid.SetRow(main, 1);
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            main.ColumnDefinitions.Add(new ColumnDefinition());
            // the list of pages, with the highlight of the chosen one behind it (on its own, so it can slide)
            navGrid = new Grid();
            navCanvas = new Canvas { ClipToBounds = false };
            indicator = new Border { Height = ItemH, CornerRadius = new CornerRadius(6) };
            indicator.Child = new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Left };
            navCanvas.Children.Add(indicator);
            nav = new StackPanel();
            navGrid.Children.Add(navCanvas); navGrid.Children.Add(nav);
            navBox = new Border { Width = NavWide, Padding = new Thickness(10, 4, 10, 10), Child = navGrid };
            main.Children.Add(navBox);
            // the pages, on a rounded panel of their own
            var inner = new Grid();
            body = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            body.PreviewMouseWheel += Wheel;
            inner.Children.Add(body);
            inner.Children.Add(PullRing());
            contentBox = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 8), Child = inner, ClipToBounds = true };
            Grid.SetColumn(contentBox, 1); main.Children.Add(contentBox);
            root.Children.Add(main);
            // a box over everything (What's new)
            overlay = new Grid(); Grid.SetRow(overlay, 1);
            root.Children.Add(overlay);
            win.Content = root;
        }

        Grid TitleBar()
        {
            var g = new Grid();
            var menu = CaptionButton("E700", false, () =>
            {
                navSmall = !navSmall;
                double to = navSmall ? NavSmall : NavWide;
                if (!Animate) { navBox.BeginAnimation(FrameworkElement.WidthProperty, null); indicator.BeginAnimation(FrameworkElement.WidthProperty, null); navBox.Width = to; Render(); return; }
                var d = TimeSpan.FromMilliseconds(200);
                var a = new DoubleAnimation(to, d) { EasingFunction = new CubicEase() };
                indicator.BeginAnimation(FrameworkElement.WidthProperty, new DoubleAnimation(to - 20, d) { EasingFunction = new CubicEase() });
                // folding: the names go first, then the list narrows; unfolding: the list widens, then the names come
                // (never a name cut off halfway)
                if (navSmall) Render();
                else a.Completed += (s, e) => { if (win != null && !navSmall) Render(); };
                navBox.BeginAnimation(FrameworkElement.WidthProperty, a);
            });
            menu.HorizontalAlignment = HorizontalAlignment.Left; menu.Margin = new Thickness(10, 0, 0, 0); menu.Width = 40; menu.Height = 36;
            g.Children.Add(menu);
            // the name in the middle: the logo, "Swarlex" and "Battery" in the accent colour
            var name = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var logo = Logo(20); if (logo != null) { logo.Margin = new Thickness(0, 0, 6, 0); name.Children.Add(logo); }
            name.Children.Add(new TextBlock { Text = "Swarlex", FontSize = 15, FontWeight = FontWeights.SemiBold, Tag = "fg" });
            name.Children.Add(new TextBlock { Text = "Battery", FontSize = 15, FontWeight = FontWeights.SemiBold, Tag = "accent" });
            g.Children.Add(name);
            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            right.Children.Add(CaptionButton("E921", false, () => win.WindowState = WindowState.Minimized));
            var max = CaptionButton(MaxCode(), false, () => win.WindowState = win.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
            maxGlyph = (TextBlock)max.Child;
            right.Children.Add(max);
            right.Children.Add(CaptionButton("E8BB", true, () => win.Close()));
            g.Children.Add(right);
            return g;
        }

        string MaxCode() { return win != null && win.WindowState == WindowState.Maximized ? "E923" : "E922"; }

        Border CaptionButton(string glyph, bool close, Action click)
        {
            var t = new TextBlock { Text = ((char)Convert.ToInt32(glyph, 16)).ToString(), FontFamily = iconFont, FontSize = 10, Tag = "fg",
                                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (glyph == "E700") t.FontSize = 15;
            var b = new Border { Width = 46, Height = 32, Child = t, Background = Brushes.Transparent, CornerRadius = new CornerRadius(glyph == "E700" ? 6 : 0) };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            b.MouseEnter += (s, e) => { b.Background = close ? B("#c42b1c") : hover; if (close) t.Foreground = Brushes.White; };
            bool down = false;   // a press that started here (not one released over it)
            b.MouseLeftButtonDown += (s, e) => down = true;
            b.MouseLeave += (s, e) => { b.Background = Brushes.Transparent; t.Foreground = fg; down = false; };
            b.MouseLeftButtonUp += (s, e) => { if (down) { down = false; click(); } };
            return b;
        }

        // the app's icon (embedded), for the title bar, About and What's new
        static BitmapImage logoImage;
        static Image Logo(double size)
        {
            try
            {
                if (logoImage == null)
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png"))
                    {
                        if (s == null) return null;
                        var bi = new BitmapImage(); bi.BeginInit(); bi.StreamSource = s; bi.CacheOption = BitmapCacheOption.OnLoad; bi.DecodePixelWidth = 128; bi.EndInit(); bi.Freeze();
                        logoImage = bi;
                    }
                var img = new Image { Source = logoImage, Width = size, Height = size };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                return img;
            }
            catch (Exception e) { Log.Once("logo: " + e.Message); return null; }
        }

        // the dark background, or theme.panel from config.json like the panel's (opaque: an alpha is dropped)
        static string PanelColor() { var p = Config.Str("theme.panel", "#202020").TrimStart('#'); return p.Length == 8 ? p.Substring(2) : p; }

        // a colour from config.json; one that cannot be read keeps the default
        static Brush Own(string c, string def) { try { return B(c); } catch (Exception) { return B(def); } }

        static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }

        // light or dark like the panel (theme.mode, else the taskbar)
        void Theme()
        {
            var mode = Config.Str("theme.mode", "auto").ToLowerInvariant();
            bool l = mode == "light" || (mode != "dark" && TrayRenderer.LightTaskbar);
            if (light == l) return;
            if (l) { bg = B("#eeeeee"); content = B("#f9f9f9"); card = B("#ffffff"); line = B("#e5e5e5"); control = B("#f6f6f6"); fg = B("#1b1b1b"); muted = B("#5d5d5d"); hover = B("#0d000000"); selected = B("#12000000"); accent = B("#1e9646"); knob = B("#ffffff"); warn = B("#b25e00"); error = B("#c42b1c"); onAccent = B("#ffffff"); }
            else { bg = Own("#" + PanelColor(), "#202020"); content = B("#1a1a1a"); card = B("#2b2b2b"); line = B("#323232"); control = B("#363636"); fg = Own(Config.Str("theme.foreground", "#f2f2f2"), "#f2f2f2"); muted = Own(Config.Str("theme.muted", "#a0a0a0"), "#a0a0a0"); hover = B("#0fffffff"); selected = B("#15ffffff"); accent = B("#3fd16a"); knob = B("#1b1b1b"); warn = B("#f5a524"); error = B("#f04a4a"); onAccent = B("#0b1a10"); }
            light = l;
            win.Background = bg; win.Foreground = fg; contentBox.Background = content;
            indicator.Background = selected; ((Border)indicator.Child).Background = accent;
            foreach (var t in Find<TextBlock>(root.Children[0])) t.Foreground = (string)t.Tag == "accent" ? accent : fg;
            if (hwnd != IntPtr.Zero) Win.FlyoutFrame(hwnd, !l);
            // a thin scroll bar in the theme's colours (as in the panel) instead of WPF's light grey one
            const string bar = "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ScrollBar\">" +
                "<Setter Property=\"Width\" Value=\"6\"/><Setter Property=\"MinWidth\" Value=\"6\"/><Setter Property=\"Margin\" Value=\"0,4,4,4\"/>" +
                "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"ScrollBar\">" +
                "<Track x:Name=\"PART_Track\" IsDirectionReversed=\"True\" Orientation=\"Vertical\"><Track.Thumb><Thumb><Thumb.Template>" +
                "<ControlTemplate TargetType=\"Thumb\"><Border CornerRadius=\"3\" Background=\"{0}\"/></ControlTemplate>" +
                "</Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>";
            var style = XamlReader.Parse(bar.Replace("{0}", l ? "#40000000" : "#50FFFFFF"));
            win.Resources[typeof(ScrollBar)] = style;
        }

        static IEnumerable<T> Find<T>(DependencyObject o) where T : DependencyObject
        {
            var p = o as Panel;
            if (p != null) foreach (UIElement c in p.Children) foreach (var x in Find<T>(c)) yield return x;
            var d = o as Decorator;
            if (d != null && d.Child != null) foreach (var x in Find<T>(d.Child)) yield return x;
            if (o is T) yield return (T)o;
        }

        void Render()
        {
            win.Title = "SwarlexBattery - " + Strings.T("settingsTitle");
            // the pages on the left; the highlight slides from the last one to this one
            nav.Children.Clear();
            int index = Array.FindIndex(Pages, p => p[0] == page);
            for (int i = 0; i < Pages.Length; i++) nav.Children.Add(NavItem(Pages[i][0], Pages[i][1], Strings.T(Pages[i][2])));
            double top = index * (ItemH + ItemGap);
            indicator.Width = (navSmall ? NavSmall : NavWide) - 20;
            if (indicatorTop >= 0 && indicatorTop != top && Animate)
                indicator.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(indicatorTop, top, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
            else { indicator.BeginAnimation(Canvas.TopProperty, null); Canvas.SetTop(indicator, top); }
            indicatorTop = top;

            var pageBox = new StackPanel { Margin = new Thickness(40, 26, 40, 36), MaxWidth = 820 };
            var title = new TextBlock { Text = Strings.T(Pages[index][2]), Foreground = fg, FontSize = 30, FontWeight = FontWeights.SemiBold,
                                        FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"), Margin = new Thickness(0, 0, 0, 14) };
            pageBox.Children.Add(title);
            switch (page)
            {
                case "devices": DevicesPage(pageBox); break;
                case "tray": TrayPage(pageBox); break;
                case "notify": NotifyPage(pageBox); break;
                case "advanced": AdvancedPage(pageBox); break;
                case "about": AboutPage(pageBox); break;
                default: GeneralPage(pageBox); break;
            }
            bool fresh = shownPage != page;
            double offset = body.VerticalOffset;
            var move = new TranslateTransform(); pageBox.RenderTransform = move;   // the page gives a little when pulled past its end
            body.Content = pageBox;
            if (fresh)
            {
                body.ScrollToTop();
                // a new page comes up and in
                if (Animate)
                {
                    var d = TimeSpan.FromMilliseconds(220); var ease = new CubicEase();
                    move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, d) { EasingFunction = ease });
                    pageBox.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d));
                }
            }
            else body.ScrollToVerticalOffset(offset);   // a redraw keeps the place on the page
            shownPage = page;
        }

        void GoTo(string id) { Keyboard.ClearFocus(); if (page == id) return; page = id; Render(); }

        // ---------------------------------------------------------------- scrolling on to the next page
        // Past the end (or the top) of a page, the wheel fills a small ring; once it is full the next (or the previous)
        // page opens. A pause or the other direction lets it go.
        Grid pullBox; Path pullArc; double pull; int pullDir; DispatcherTimer pullTimer;
        DateTime pullRest;              // after a switch the wheel rests a moment: a long flick opens one page, not several
        const double PullFull = 360;   // three notches of a mouse wheel

        Grid PullRing()
        {
            pullBox = new Grid { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false, Opacity = 0 };
            pullBox.Children.Add(new Ellipse { Stroke = Brushes.Gray, StrokeThickness = 2.5, Opacity = 0.35 });
            pullArc = new Path { StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            pullBox.Children.Add(pullArc);
            return pullBox;
        }

        void Wheel(object sender, MouseWheelEventArgs e)
        {
            if (overlay.Children.Count > 0) return;
            if (DateTime.Now < pullRest) { e.Handled = true; return; }
            int index = Array.FindIndex(Pages, x => x[0] == page);
            bool atEnd = body.VerticalOffset >= body.ScrollableHeight - 0.5, atTop = body.VerticalOffset <= 0.5;
            int dir = e.Delta < 0 && atEnd && index < Pages.Length - 1 ? 1 : e.Delta > 0 && atTop && index > 0 ? -1 : 0;
            if (dir == 0 || (pullDir != 0 && dir != pullDir)) { LetGo(); return; }
            e.Handled = true;
            pullDir = dir; pull += Math.Abs(e.Delta);
            double p = Math.Min(1, pull / PullFull);
            pullBox.VerticalAlignment = dir > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            pullBox.Margin = dir > 0 ? new Thickness(0, 0, 0, 18) : new Thickness(0, 18, 0, 0);
            pullArc.Stroke = accent;
            pullArc.Data = Arc(15, 15, 12, p);
            pullBox.BeginAnimation(UIElement.OpacityProperty, null); pullBox.Opacity = 1;
            // the page gives a little, as if pulled
            var move = body.Content is FrameworkElement ? ((FrameworkElement)body.Content).RenderTransform as TranslateTransform : null;
            if (move != null) { move.BeginAnimation(TranslateTransform.YProperty, null); move.Y = -dir * 14 * p; }
            if (pullTimer == null) { pullTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) }; pullTimer.Tick += (s, a) => LetGo(); }
            pullTimer.Stop(); pullTimer.Start();
            if (p >= 1)
            {
                var next = Pages[index + dir][0]; LetGo(); pullRest = DateTime.Now.AddMilliseconds(700); GoTo(next);
                if (dir < 0) { body.UpdateLayout(); body.ScrollToEnd(); }   // back up: the previous page from its end
            }
        }

        void LetGo()
        {
            if (pullTimer != null) pullTimer.Stop();
            if (pull == 0) return;
            pull = 0; pullDir = 0;
            pullBox.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)));
            var move = body.Content is FrameworkElement ? ((FrameworkElement)body.Content).RenderTransform as TranslateTransform : null;
            if (move != null) move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut } });
        }

        // a ring filled clockwise from the top to p (0..1)
        static Geometry Arc(double cx, double cy, double r, double p)
        {
            if (p >= 0.999) return new EllipseGeometry(new Point(cx, cy), r, r);
            double a = 2 * Math.PI * p;
            var end = new Point(cx + r * Math.Sin(a), cy - r * Math.Cos(a));
            var f = new PathFigure { StartPoint = new Point(cx, cy - r), IsClosed = false };
            f.Segments.Add(new ArcSegment(end, new Size(r, r), 0, p > 0.5, SweepDirection.Clockwise, true));
            var g = new PathGeometry(); g.Figures.Add(f); return g;
        }

        // ---------------------------------------------------------------- pages
        void GeneralPage(StackPanel p)
        {
            Section(p, Strings.T("secApp"));
            p.Children.Add(Card("F2B7", Strings.T("langLabel"), null, Choice(Strings.Languages.Select(l => new[] { l[0], l[1] }), Strings.Lang,
                code => { host.SetLanguage(code); Render(); })));
            var mode = Config.Str("theme.mode", "auto").ToLowerInvariant();
            p.Children.Add(Card("E771", Strings.T("themeLabel"), null, Choice(new[] { new[] { "auto", Strings.T("themeAuto") }, new[] { "light", Strings.T("themeLight") }, new[] { "dark", Strings.T("themeDark") } },
                mode == "light" || mode == "dark" ? mode : "auto", m => { host.SetTheme(m); Theme(); Render(); })));
            p.Children.Add(Card("E7E8", Strings.T("startWithWindows"), null, Switch(host.Autostart, () => { host.ToggleAutostart(); Render(); })));
            Section(p, Strings.T("secBattery"));
            int poll = BatteryReader.PollSeconds;   // the one in use (config.json may hold one outside the list)
            p.Children.Add(Card("E895", Strings.T("interval"), Strings.T("intervalNote"),
                Choice(Host.Intervals.Union(new[] { poll }).OrderBy(s => s).Select(s => new[] { s.ToString(), s < 60 ? Strings.T("seconds", s) : Strings.T("minutes", s / 60.0) }),
                       poll.ToString(), v => { host.SetNumber("plugins.gadgets.interval", int.Parse(v)); Render(); })));
            if (Config.Str("update.repo", "") != "")
            {
                Section(p, Strings.T("updatesLabel"));
                p.Children.Add(ToggleCard("E72C", "autoUpdate", "update.check", true, "autoUpdateNote", false));
                p.Children.Add(ToggleCard("E9F5", "beta", "update.beta", false, "betaNote", false));
                p.Children.Add(ToggleCard("E946", "whatsNewOpt", "update.whatsNew", true, "whatsNewOptNote", false));
                string state = host.UpdateBusy == "check" ? Strings.T("checking") : host.Update != null ? Strings.T("update", host.Update.Version)
                             : host.LastResult == "uptodate" ? Strings.T("upToDateRow", Program.AppVersion) : host.LastResult == "error" ? Strings.T("checkFailedRow") : null;
                UIElement act = host.Update != null ? Button(Strings.T("installNow"), () => host.InstallUpdate(), true)
                                                    : Button(Strings.T("checkNow"), () => { host.CheckUpdates(true); Render(); });
                p.Children.Add(Card("E896", Strings.T("versionLabel", Program.AppVersion), state, act));
            }
            var exit = Button(Strings.T("exitApp"), () => host.Exit());
            exit.HorizontalAlignment = HorizontalAlignment.Right; exit.Margin = new Thickness(0, 22, 0, 0);
            p.Children.Add(exit);
        }

        void DevicesPage(StackPanel p)
        {
            var snap = host.Current;
            var items = snap == null ? new List<PanelItem>() : snap.Items.Where(x => x.Id != null).ToList();
            var hidden = Config.Map("plugins.gadgets.hidden");
            var list = items.Select(x => new[] { x.Id, x.Label }).Concat(hidden.Where(h => !items.Any(x => x.Id == h.Key))
                            .Select(h => new[] { h.Key, h.Value + " (" + Strings.T("hiddenLabel") + ")" })).ToList();
            if (list.Count == 0) { p.Children.Add(Note(Strings.T("noDevicesYet"))); return; }
            if (device == null || !list.Any(x => x[0] == device)) device = list[0][0];
            var id = device;
            p.Children.Add(Card("E772", Strings.T("selectDevice"), null, Choice(list, id, v => { device = v; Render(); })));
            var it = items.FirstOrDefault(x => x.Id == id);
            bool isHidden = hidden.ContainsKey(id);
            if (it != null)
            {
                // the device as the panel shows it: its pictogram, its name, its level and state
                var head = Card(null, it.Label, string.Join(" - ", new[] { it.Value, it.Sub }.Where(s => !string.IsNullOrEmpty(s))), null);
                var g = (Grid)head.Child;
                var ring = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), BorderBrush = it.Pct < 0 || it.State == "off" ? muted : it.State == "error" ? error : it.State == "warn" ? warn : it.State == "ok" ? accent : fg,   // as in the panel
                                        Child = Glyph(it.Icon, fg, 18), Margin = new Thickness(0, 0, 14, 0) };
                Grid.SetColumn(ring, 0); g.Children.Add(ring);
                p.Children.Add(head);
                Section(p, Strings.T("secThisDevice"));
                // the name: saved with Enter or when the box is left; empty = the device's own name again
                var box = new TextBox { Text = it.Label, Width = 240, Padding = new Thickness(8, 5, 8, 5), Background = control, Foreground = fg, BorderBrush = line, CaretBrush = fg, MaxLength = 60 };
                // once: Enter saves, and the focus leaving afterwards finds nothing left to do
                Action save = () => { if (!editing) return; editing = false; var n = box.Text.Trim(); if (n != it.Label) host.Rename(id, n == "" || n == (it.OwnName ?? "") ? null : n); };
                box.GotKeyboardFocus += (s, e) => editing = true;
                box.LostKeyboardFocus += (s, e) => save();
                box.KeyDown += (s, e) => { if (e.Key == Key.Enter) { save(); Keyboard.ClearFocus(); } else if (e.Key == Key.Escape) { box.Text = it.Label; editing = false; Keyboard.ClearFocus(); } };
                p.Children.Add(Card("E8AC", Strings.T("deviceName"), null, box));
                if (it.OwnName != null && it.OwnName != it.Label)
                    p.Children.Add(Card("E7A7", Strings.T("resetName"), it.OwnName, Button(Strings.T("resetBtn"), () => { host.Rename(id, null); Render(); })));
            }
            p.Children.Add(Card("E7B3", Strings.T("showDevice"), Strings.T("showDeviceNote"),
                Switch(!isHidden, () => { if (isHidden) host.Unhide(id); else host.Hide(id, it != null ? (it.OwnName ?? it.Label) : id); Render(); })));
            if (it == null) return;
            var auto = Strings.T("iconAuto");
            var kinds = new List<string[]> { new[] { "", auto.Length > 0 ? char.ToUpper(auto[0]) + auto.Substring(1) : auto } };
            kinds.AddRange(BatteryReader.IconChoices.Select(k => new[] { k, Flyout.KindLabel(k) }));
            p.Children.Add(Card("E790", Strings.T("pictogram"), null, Choice(kinds, it.IconChoice ?? "", k => { host.SetIcon(id, k == "" ? null : k); Render(); })));
            string own; Config.Map("plugins.gadgets.lowLevels").TryGetValue(id, out own);
            var lows = new List<string[]> { new[] { "", Strings.T("lowDefault", Strings.T("percent", (int)Config.Num("plugins.gadgets.lowThreshold", 15))) } };
            lows.AddRange(Host.LowLevels.Select(v => new[] { v.ToString(), Strings.T("percent", v) }));
            p.Children.Add(Card("EA8F", Strings.T("lowDevice"), null, Choice(lows, own ?? "", v => { host.SetDeviceLow(id, v == "" ? (int?)null : int.Parse(v)); Render(); })));
        }

        void TrayPage(StackPanel p)
        {
            p.Children.Add(Preview());
            Section(p, Strings.T("secIconContent"));
            p.Children.Add(ToggleCard("E8A9", "separateIcons", "plugins.gadgets.combine", true, "separateIconsNote", true));
            p.Children.Add(ToggleCard("E8EF", "iconPercent", "iconPercent", false, "iconPercentNote", false));
            Section(p, Strings.T("secAppearance"));
            p.Children.Add(ToggleCard("E790", "colorIcon", "monochrome", true, "colorIconNote", true));
            p.Children.Add(ToggleCard("EA3A", "thinRing", "thinRing", false, "thinRingNote", false));
            var ic = Config.Str("iconColor", "auto");
            p.Children.Add(Card("E706", Strings.T("iconColorLabel"), Strings.T(ic == "white" || ic == "black" ? "iconColorFixedSub" : "iconColorAutoSub"),
                Choice(new[] { new[] { "auto", Strings.T("themeAuto") }, new[] { "white", Strings.T("iconWhite") }, new[] { "black", Strings.T("iconBlack") } },
                       ic == "white" || ic == "black" ? ic : "auto", v => { host.SetIconColor(v); Render(); })));
            // off, the ring filling up again and again, or the ring pulsing at its level
            string style = !Config.Bool("chargeAnimation", true) ? "off" : Config.Str("chargeStyle", "fill") == "pulse" ? "pulse" : "fill";
            p.Children.Add(Card("E945", Strings.T("chargeAnim"), Strings.T(style == "pulse" ? "chargePulseNote" : style == "fill" ? "chargeAnimNote" : "chargeOffNote"),
                Choice(new[] { new[] { "fill", Strings.T("chargeFill") }, new[] { "pulse", Strings.T("chargePulse") }, new[] { "off", Strings.T("offLabel") } },
                       style, v => { host.SetChargeStyle(v); Render(); })));
            Section(p, Strings.T("secTaskbar"));
            p.Children.Add(ToggleCard("E718", "pinIcon", "alwaysShowInTray", true, "pinIconNote", false));
        }

        // the tray icons as they are now, drawn by the tray's own code at 80 x 80 pixels; it follows every change on the page
        Border Preview()
        {
            const int size = 80;
            var icons = new StackPanel { Orientation = Orientation.Horizontal };
            var snap = host.Current;
            if (snap != null)
            {
                try
                {
                    foreach (var spec in snap.Icons.Take(4))
                        using (var ic = TrayRenderer.Get(spec, size))   // its own, not the tray's (freed once copied)
                        {
                            var src = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                            icons.Children.Add(new Image { Source = src, Width = size, Height = size, Margin = new Thickness(10, 0, 0, 0) });
                        }
                }
                catch (Exception e) { Log.Once("tray preview: " + e.Message); }
            }
            // the icons are white or black like the taskbar: shown on a patch of it
            var patch = new Border { Background = TrayRenderer.Black ? B("#eeeeee") : B("#1c1c1c"),
                                     CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 10, 16, 10), Child = icons };
            if (icons.Children.Count == 0) patch = null;
            var c = Card("E7B3", Strings.T("trayPreview", size), Strings.T("trayPreviewNote"), patch);
            return c;
        }

        void NotifyPage(StackPanel p)
        {
            Section(p, Strings.T("secLow"));
            p.Children.Add(Card("EA8F", Strings.T("lowAlert"), Strings.T("lowAlertNote"),
                Choice(Host.LowLevels.Union(new[] { (int)Config.Num("plugins.gadgets.lowThreshold", 15) }).OrderBy(v => v).Select(v => new[] { v.ToString(), Strings.T("percent", v) }),
                       ((int)Config.Num("plugins.gadgets.lowThreshold", 15)).ToString(),
                       v => { host.SetNumber("plugins.gadgets.lowThreshold", int.Parse(v)); Render(); })));
            p.Children.Add(ToggleCard("E767", "lowSound", "lowSound", false, "lowSoundNote", false));
            p.Children.Add(ToggleCard("E7FC", "quietGaming", "quietWhileGaming", true, "quietGamingNote", false));
            Section(p, Strings.T("secCharging"));
            p.Children.Add(ToggleCard("E83E", "fullNotify", "fullNotify", true, "fullNotifyNote", false));
            p.Children.Add(ToggleCard("EBB5", "limitNotify", "limitNotify", false, "limitNotifyNote", false));
        }

        void AdvancedPage(StackPanel p)
        {
            Section(p, Strings.T("secDevices"));
            p.Children.Add(ToggleCard("E702", "bluetoothOpt", "plugins.gadgets.bluetooth", true, "bluetoothNote", false));
            p.Children.Add(ToggleCard("E916", "timeLeftOpt", "plugins.gadgets.timeLeft", true, "timeLeftNote", false));
            Section(p, Strings.T("secIntegrations"));
            p.Children.Add(ToggleCard("E8A5", "statusFileOpt", "statusFile", false, "statusFileNote", false));
            if (Config.Bool("statusFile", false))
            {
                var path = new TextBlock { Text = System.IO.Path.Combine(Program.DataDir, "status.json"), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12,
                                           Foreground = muted, Margin = new Thickness(18, 2, 0, 6), TextWrapping = TextWrapping.Wrap };
                p.Children.Add(path);
            }
            Section(p, Strings.T("secInterface"));
            p.Children.Add(ToggleCard("E7B5", "openAnim", "openAnimation", true, "openAnimNote", false));
        }

        void AboutPage(StackPanel p)
        {
            var head = Card(null, "SwarlexBattery", Strings.T("versionLabel", Program.AppVersion), null);
            var logo = Logo(36); if (logo != null) { logo.Margin = new Thickness(0, 0, 14, 0); Grid.SetColumn(logo, 0); ((Grid)head.Child).Children.Add(logo); }
            p.Children.Add(head);
            p.Children.Add(Card("E946", Strings.T("linkChanges"), null, Button(Strings.T("openBtn"), () => WhatsNew())));
            p.Children.Add(Note(Strings.T("aboutText")));
            Section(p, Strings.T("helpLabel"));
            p.Children.Add(Card("E9D9", Strings.T("diagLabel"), Strings.T("diagNote"), Button(Strings.T("diagBtn"), () => host.Diagnostics())));
            p.Children.Add(Card("E8B7", Strings.T("dataFolder"), Program.DataDir, Button(Strings.T("openBtn"), () => Start("explorer.exe", "\"" + Program.DataDir + "\""))));
            p.Children.Add(Card("E774", Strings.T("linkWebsite"), null, Button(Strings.T("openBtn"), () => Start("https://swarlex.github.io/SwarlexBattery/", null))));
            p.Children.Add(Card("E943", Strings.T("linkSource"), null, Button(Strings.T("openBtn"), () => Start(Repo, null))));
            p.Children.Add(Card("EBE8", Strings.T("linkReport"), null, Button(Strings.T("openBtn"), () => Start(Repo + "/issues/new/choose", null))));
            p.Children.Add(Card("E72E", Strings.T("linkPrivacy"), null, Button(Strings.T("openBtn"), () => Start(Repo + "/blob/main/docs/PRIVACY.md", null))));
            p.Children.Add(Card("E8F1", Strings.T("linkLicense"), "GPL-3.0", Button(Strings.T("openBtn"), () => Start(Repo + "/blob/main/LICENSE", null))));
        }

        static void Start(string file, string args)
        {
            try { if (args == null) Process.Start(file); else Process.Start(file, args); } catch (Exception e) { Log.Write("open " + file + ": " + e.Message); }
        }

        // ---------------------------------------------------------------- What's new
        // The changelog is built into the app; this version's part is shown in a box over the window.
        public static List<string[]> Notes(string changelog, string version)
        {
            var list = new List<string[]>();   // { "head", text } or { "item", text }
            if (string.IsNullOrEmpty(changelog)) return list;
            var lines = changelog.Replace("\r\n", "\n").Split('\n');
            int start = Array.FindIndex(lines, l => l.Trim() == "## " + version);
            if (start < 0) start = Array.FindIndex(lines, l => l.StartsWith("## ", StringComparison.Ordinal));   // a build before its release: the newest part
            if (start < 0) return list;
            for (int i = start + 1; i < lines.Length && !lines[i].StartsWith("## ", StringComparison.Ordinal); i++)
            {
                var l = lines[i];
                if (l.StartsWith("### ")) list.Add(new[] { "head", Plain(l.Substring(4)) });
                else if (l.StartsWith("- ")) list.Add(new[] { "item", Plain(l.Substring(2)) });
                else if (l.StartsWith("  ") && list.Count > 0 && list[list.Count - 1][0] == "item")
                    list[list.Count - 1][1] += " " + Plain(l.Trim().TrimStart('-', ' '));   // a line that goes on, or a sub-point
            }
            return list;
        }

        // markdown to plain text: **bold**, *italic*, `code` and [text](link) keep only their text
        static string Plain(string s)
        {
            s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");
            s = s.Replace("**", "").Replace("`", "");
            s = Regex.Replace(s, @"(?<![\w*])\*([^*]+)\*(?![\w*])", "$1");
            return s.Trim();
        }

        void WhatsNew()
        {
            var notes = Notes(Resources.Text("changelog.md"), Program.AppVersion.ToString());
            var box = new StackPanel();
            var close = Glyph("E711", muted, 12);
            var closeB = new Border { Child = close, Width = 30, Height = 30, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Right };
            closeB.MouseEnter += (s, e) => closeB.Background = hover; closeB.MouseLeave += (s, e) => closeB.Background = Brushes.Transparent;
            closeB.MouseLeftButtonUp += (s, e) => CloseDialog();
            var top = new Grid(); top.Children.Add(closeB);
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -4, 0, 0) };
            var logo = Logo(48); if (logo != null) { logo.Margin = new Thickness(0, 0, 12, 0); head.Children.Add(logo); }
            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(Text(Strings.T("linkChanges"), muted, 13, true));
            var big = new TextBlock { FontSize = 26, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI") };
            big.Inlines.Add(new System.Windows.Documents.Run("Swarlex") { Foreground = fg });
            big.Inlines.Add(new System.Windows.Documents.Run("Battery") { Foreground = accent });
            big.Inlines.Add(new System.Windows.Documents.Run("  " + Program.AppVersion) { Foreground = fg, FontSize = 18 });
            names.Children.Add(big);
            head.Children.Add(names);
            top.Children.Add(head);
            box.Children.Add(top);
            box.Children.Add(new Border { Height = 1, Background = line, Margin = new Thickness(0, 16, 0, 12) });
            var list = new StackPanel();
            if (notes.Count == 0) list.Children.Add(Text(Strings.T("noNotes"), muted, 13));
            foreach (var n in notes)
            {
                if (n[0] == "head") { var h = Text(n[1], fg, 14, true); h.Margin = new Thickness(0, list.Children.Count > 0 ? 10 : 0, 0, 6); list.Children.Add(h); continue; }
                var row = new Grid { Margin = new Thickness(0, 0, 0, 7) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); row.ColumnDefinitions.Add(new ColumnDefinition());
                row.Children.Add(Text("•", accent, 13));
                var t = Text(n[1], fg, 13); Grid.SetColumn(t, 1); row.Children.Add(t);
                list.Children.Add(row);
            }
            var scroll = new ScrollViewer { Content = list, MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 8, 0) };
            box.Children.Add(scroll);
            var bottom = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            var link = Text(Strings.T("fullNotes") + "  ", accent, 13, true); link.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Segoe Fluent Icons, Segoe MDL2 Assets");
            link.Cursor = Cursors.Hand; link.VerticalAlignment = VerticalAlignment.Center;
            link.MouseLeftButtonUp += (s, e) => Start(Repo + "/releases/tag/v" + Program.AppVersion, null);
            bottom.Children.Add(link);
            var ok = Button(Strings.T("gotIt"), () => CloseDialog(), true); ok.HorizontalAlignment = HorizontalAlignment.Right;
            bottom.Children.Add(ok);
            box.Children.Add(bottom);

            var dialog = new Border { Width = 480, Background = card, BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                                      Padding = new Thickness(24, 14, 24, 20), Child = box, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                                      Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 30, ShadowDepth = 6, Opacity = 0.35 } };
            var dim = new Border { Background = B("#66000000") };
            dim.MouseLeftButtonUp += (s, e) => { if (e.OriginalSource == dim) CloseDialog(); };
            overlay.Children.Add(dim); overlay.Children.Add(dialog);
            win.Focus();   // (nothing else has the focus: Esc closes the box)
            if (Animate)
            {
                var d = TimeSpan.FromMilliseconds(200);
                dim.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d));
                var scale = new ScaleTransform(0.96, 0.96); dialog.RenderTransformOrigin = new Point(0.5, 0.5); dialog.RenderTransform = scale;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1, d) { EasingFunction = new CubicEase() });
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1, d) { EasingFunction = new CubicEase() });
                dialog.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d));
            }
        }

        void CloseDialog() { overlay.Children.Clear(); Refresh(); }   // readings that came meanwhile

        // ---------------------------------------------------------------- building blocks
        TextBlock Text(string s, Brush b, double size, bool bold = false)
        {
            return new TextBlock { Text = s, Foreground = b, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
        }

        TextBlock Glyph(string code, Brush b, double size)
        {
            return new TextBlock { Text = ((char)Convert.ToInt32(code, 16)).ToString(), FontFamily = iconFont, FontSize = size, Foreground = b,
                                   HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        TextBlock Note(string s) { var t = Text(s, muted, 13); t.Margin = new Thickness(2, 4, 0, 8); return t; }

        void Section(StackPanel p, string s) { var t = Text(s, fg, 14, true); t.Margin = new Thickness(2, p.Children.Count > 1 ? 18 : 4, 0, 8); p.Children.Add(t); }

        Border NavItem(string id, string glyph, string text)
        {
            var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var gl = Glyph(glyph, fg, 16); gl.Width = 20; r.Children.Add(gl);
            if (!navSmall) { var t = Text(text, fg, 14); t.Margin = new Thickness(14, 0, 0, 0); t.TextWrapping = TextWrapping.NoWrap; r.Children.Add(t); }
            var b = new Border { Child = r, Height = ItemH, Padding = new Thickness(10, 0, 10, 0), CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 0, ItemGap),
                                 Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = navSmall ? text : null };
            if (id != page) { b.MouseEnter += (s, e) => b.Background = hover; b.MouseLeave += (s, e) => b.Background = Brushes.Transparent; }
            b.MouseLeftButtonUp += (s, e) => GoTo(id);
            return b;
        }

        // a setting: its icon, its name (and a line below it) on the left, its control on the right
        Border Card(string glyph, string title, string sub, UIElement control)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            if (glyph != null) { var gl = Glyph(glyph, fg, 16); gl.Margin = new Thickness(2, 0, 18, 0); g.Children.Add(gl); }
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Text(title, fg, 14));
            if (!string.IsNullOrEmpty(sub)) texts.Children.Add(Text(sub, muted, 12));
            Grid.SetColumn(texts, 1); g.Children.Add(texts);
            if (control != null)
            {
                var fe = control as FrameworkElement; if (fe != null) { fe.VerticalAlignment = VerticalAlignment.Center; if (fe.Margin == new Thickness(0)) fe.Margin = new Thickness(16, 0, 0, 0); }
                Grid.SetColumn(control, 2); g.Children.Add(control);
            }
            return new Border { Child = g, Background = card, BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                                Padding = new Thickness(18, 12, 18, 12), Margin = new Thickness(0, 0, 0, 6), MinHeight = 62 };
        }

        // a switch for a true/false setting (inverted: the setting is the opposite of the text, e.g. monochrome)
        Border ToggleCard(string glyph, string textKey, string path, bool def, string noteKey, bool inverted)
        {
            return Card(glyph, Strings.T(textKey), Strings.T(noteKey), Switch(Config.Bool(path, def) != inverted, () => { host.Toggle(path, def); Render(); }));
        }

        // On / Off and a switch like Windows' own; the knob slides
        UIElement Switch(bool on, Action flip)
        {
            var label = Text(Strings.T(on ? "onLabel" : "offLabel"), fg, 14); label.VerticalAlignment = VerticalAlignment.Center; label.Margin = new Thickness(0, 0, 12, 0);
            var move = new TranslateTransform(on ? 20 : 0, 0);
            var dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = on ? knob : muted, HorizontalAlignment = HorizontalAlignment.Left,
                                   Margin = new Thickness(4, 0, 0, 0), RenderTransform = move };
            var pill = new Border { Width = 40, Height = 20, CornerRadius = new CornerRadius(10), Background = on ? accent : Brushes.Transparent,
                                    BorderBrush = on ? accent : muted, BorderThickness = new Thickness(1), Child = dot };
            var r = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Cursor = Cursors.Hand };
            r.Children.Add(label); r.Children.Add(pill);
            r.MouseLeftButtonUp += (s, e) =>
            {
                Keyboard.ClearFocus();   // a name being typed is saved first
                if (switching) return;
                if (!Animate) { flip(); return; }
                // the knob goes over first, then the setting changes (the redraw shows it in its new place)
                switching = true;
                var a = new DoubleAnimation(on ? 0 : 20, TimeSpan.FromMilliseconds(120)) { EasingFunction = new CubicEase() };
                a.Completed += (s2, e2) => { if (!switching || win == null) return; switching = false; flip(); };
                move.BeginAnimation(TranslateTransform.XProperty, a);
            };
            return r;
        }

        Border Button(string text, Action click, bool primary = false)
        {
            var normal = primary ? accent : control;
            var b = new Border { Child = Text(text, primary ? onAccent : fg, 13, primary), Padding = new Thickness(14, 6, 14, 7), CornerRadius = new CornerRadius(6), Background = normal,
                                 BorderBrush = primary ? accent : line, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
            b.MouseEnter += (s, e) => b.Opacity = 0.85; b.MouseLeave += (s, e) => b.Opacity = 1;
            b.MouseLeftButtonUp += (s, e) => { Keyboard.ClearFocus(); click(); };
            return b;
        }

        // a drop-down: the chosen option and a chevron; a click lists them all below it
        Border Choice(IEnumerable<string[]> options, string value, Action<string> pick)
        {
            var opts = options.ToList();
            var cur = opts.FirstOrDefault(o => o[0] == value);
            var g = new Grid { MinWidth = 180 };
            g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Text(cur != null ? cur[1] : value, fg, 13); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = 260;
            g.Children.Add(t);
            var chev = Glyph("E70D", muted, 10); chev.Margin = new Thickness(12, 0, 0, 0); Grid.SetColumn(chev, 1); g.Children.Add(chev);
            var box = new Border { Child = g, Padding = new Thickness(12, 6, 10, 7), CornerRadius = new CornerRadius(6), Background = control, BorderBrush = line,
                                   BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
            box.MouseEnter += (s, e) => box.Opacity = 0.85; box.MouseLeave += (s, e) => box.Opacity = 1;
            box.MouseLeftButtonUp += (s, e) =>
            {
                Keyboard.ClearFocus();
                var list = new StackPanel();
                var pop = openList = new Popup { PlacementTarget = box, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, VerticalOffset = 4,
                                                 PopupAnimation = Animate ? PopupAnimation.Fade : PopupAnimation.None };
                foreach (var o in opts)
                {
                    var v = o[0];
                    var r = new Border { Child = Text(o[1], fg, 13), Padding = new Thickness(10, 6, 14, 7), CornerRadius = new CornerRadius(4), Cursor = Cursors.Hand,
                                         Background = v == value ? selected : Brushes.Transparent };
                    var normal = r.Background;
                    r.MouseEnter += (s2, e2) => r.Background = hover; r.MouseLeave += (s2, e2) => r.Background = normal;
                    r.MouseLeftButtonUp += (s2, e2) => { pop.IsOpen = false; openList = null; if (v != value) pick(v); };
                    list.Children.Add(r);
                }
                var sv = new ScrollViewer { Content = list, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
                sv.Resources[typeof(ScrollBar)] = win.Resources[typeof(ScrollBar)];   // (a popup is not under the window)
                pop.Child = new Border { Background = card, BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(4),
                                         MinWidth = box.ActualWidth, Child = sv };
                pop.IsOpen = true;
            };
            return box;
        }
    }
}
