// SPDX-License-Identifier: GPL-3.0-or-later
// The Settings window: pages on the left (General, Devices, Tray icons, Notifications, Advanced, About) and each
// setting on a card on the right, applied at once (no Save button). Laid out like Windows 11's own Settings; the
// Devices page, opened by a double click on a device's tray icon, follows HaloBattery's (MIT).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace SwarlexBattery
{
    class Settings
    {
        readonly Host host;
        Window win; IntPtr hwnd;
        StackPanel nav; ScrollViewer body;
        string page = "general";
        string device;                    // the device the Devices page shows
        bool editing;                     // a name is being typed: a new reading does not redraw the page under it
        Popup openList;                   // an open drop-down: neither (its anchor would be gone)
        bool? light;
        Brush bg, card, line, fg, muted, hover, selected, accent, knob, warn, error;
        readonly FontFamily iconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        const string Repo = "https://github.com/swarlex/SwarlexBattery";

        static readonly string[][] Pages = {
            new[] { "general", "E713", "pgGeneral" }, new[] { "devices", "E772", "pgDevices" }, new[] { "tray", "E790", "pgTray" },
            new[] { "notify", "EA8F", "pgNotify" }, new[] { "advanced", "E90F", "pgAdvanced" }, new[] { "about", "E946", "pgAbout" } };

        public Settings(Host host) { this.host = host; }

        public bool IsOpen { get { return win != null && win.IsVisible; } }

        // page: one of Pages (null keeps the last one); device: the device for the Devices page
        public void Show(string page, string device)
        {
            if (page != null) this.page = page;
            if (device != null) this.device = device;
            if (win == null) Create();
            Theme(); Render();
            if (!win.IsVisible) win.Show();
            if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal;
            win.Activate(); Win.ForceForeground(hwnd);
        }

        // a new reading, or a change made elsewhere (the panel, the language)
        public void Refresh() { if (IsOpen && !editing && !(openList != null && openList.IsOpen)) { Theme(); Render(); } }

        public void Close() { if (win != null) win.Close(); }

        void Create()
        {
            win = new Window { Width = 880, Height = 620, MinWidth = 660, MinHeight = 440, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                               FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), UseLayoutRounding = true };
            win.SourceInitialized += (s, e) => { hwnd = new WindowInteropHelper(win).Handle; Win.FlyoutFrame(hwnd, light != true); };
            // closed, it is gone: the next one is built afresh (nothing kept in memory while it is not shown)
            win.Closed += (s, e) => { win = null; hwnd = IntPtr.Zero; light = null; editing = false; };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            nav = new StackPanel { Margin = new Thickness(10, 14, 6, 10) };
            body = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            Grid.SetColumn(body, 1);
            grid.Children.Add(nav); grid.Children.Add(body);
            win.Content = grid;
        }

        // the dark background, or theme.panel from config.json like the panel's (opaque: an alpha is dropped)
        static string Panel() { var p = Config.Str("theme.panel", "#202020").TrimStart('#'); return p.Length == 8 ? p.Substring(2) : p; }

        // a colour from config.json; one that cannot be read keeps the default
        static Brush Own(string c, string def) { try { return B(c); } catch (Exception) { return B(def); } }

        static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }

        // light or dark like the panel (theme.mode, else the taskbar)
        void Theme()
        {
            var mode = Config.Str("theme.mode", "auto").ToLowerInvariant();
            bool l = mode == "light" || (mode != "dark" && TrayRenderer.LightTaskbar);
            if (light == l) return;
            light = l;
            if (l) { bg = B("#f3f3f3"); card = B("#fbfbfb"); line = B("#e5e5e5"); fg = B("#1b1b1b"); muted = B("#5d5d5d"); hover = B("#0a000000"); selected = B("#0f000000"); accent = B("#1e9646"); knob = B("#ffffff"); warn = B("#b25e00"); error = B("#c42b1c"); }
            else { bg = Own("#" + Panel(), "#202020"); card = B("#2b2b2b"); line = B("#1d1d1d"); fg = Own(Config.Str("theme.foreground", "#f2f2f2"), "#f2f2f2"); muted = Own(Config.Str("theme.muted", "#a0a0a0"), "#a0a0a0"); hover = B("#0fffffff"); selected = B("#14ffffff"); accent = B("#3fd16a"); knob = B("#1b1b1b"); warn = B("#f5a524"); error = B("#f04a4a"); }
            win.Background = bg; win.Foreground = fg;
            if (hwnd != IntPtr.Zero) Win.FlyoutFrame(hwnd, !l);
            // a thin scroll bar in the theme's colours (as in the panel) instead of WPF's light grey one
            const string bar = "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ScrollBar\">" +
                "<Setter Property=\"Width\" Value=\"6\"/><Setter Property=\"MinWidth\" Value=\"6\"/><Setter Property=\"Margin\" Value=\"0,4,4,4\"/>" +
                "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"ScrollBar\">" +
                "<Track x:Name=\"PART_Track\" IsDirectionReversed=\"True\" Orientation=\"Vertical\"><Track.Thumb><Thumb><Thumb.Template>" +
                "<ControlTemplate TargetType=\"Thumb\"><Border CornerRadius=\"3\" Background=\"{0}\"/></ControlTemplate>" +
                "</Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>";
            body.Resources[typeof(ScrollBar)] = XamlReader.Parse(bar.Replace("{0}", l ? "#40000000" : "#50FFFFFF"));
        }

        void Render()
        {
            win.Title = "SwarlexBattery - " + Strings.T("settingsTitle");
            nav.Children.Clear();
            var logo = Row(null, "SwarlexBattery", null); logo.Margin = new Thickness(6, 0, 0, 14);
            nav.Children.Add(logo);
            foreach (var p in Pages) nav.Children.Add(NavItem(p[0], p[1], Strings.T(p[2])));
            var content = new StackPanel { Margin = new Thickness(28, 18, 28, 28), MaxWidth = 900 };
            var title = Text(Strings.T(Pages.First(p => p[0] == page)[2]), fg, 26, true); title.Margin = new Thickness(0, 0, 0, 16);
            content.Children.Add(title);
            switch (page)
            {
                case "devices": DevicesPage(content); break;
                case "tray": TrayPage(content); break;
                case "notify": NotifyPage(content); break;
                case "advanced": AdvancedPage(content); break;
                case "about": AboutPage(content); break;
                default: GeneralPage(content); break;
            }
            double offset = body.VerticalOffset;
            body.Content = content;
            body.ScrollToVerticalOffset(offset);   // a redraw keeps the place on the page
        }

        // ---------------------------------------------------------------- pages
        void GeneralPage(StackPanel p)
        {
            p.Children.Add(Card("E774", Strings.T("langLabel"), null, Choice(Strings.Languages.Select(l => new[] { l[0], l[1] }), Strings.Lang,
                code => { host.SetLanguage(code); Render(); })));
            var mode = Config.Str("theme.mode", "auto").ToLowerInvariant();
            p.Children.Add(Card("E771", Strings.T("themeLabel"), null, Choice(new[] { new[] { "auto", Strings.T("themeAuto") }, new[] { "light", Strings.T("themeLight") }, new[] { "dark", Strings.T("themeDark") } },
                mode == "light" || mode == "dark" ? mode : "auto", m => { host.SetTheme(m); Theme(); Render(); })));
            p.Children.Add(Card("E7E8", Strings.T("startWithWindows"), null, Switch(host.Autostart, () => { host.ToggleAutostart(); Render(); })));
            int poll = BatteryReader.PollSeconds;   // the one in use (config.json may hold one outside the list)
            p.Children.Add(Card("E895", Strings.T("interval"), Strings.T("intervalNote"),
                Choice(Host.Intervals.Union(new[] { poll }).OrderBy(s => s).Select(s => new[] { s.ToString(), s < 60 ? Strings.T("seconds", s) : Strings.T("minutes", s / 60.0) }),
                       poll.ToString(), v => { host.SetNumber("plugins.gadgets.interval", int.Parse(v)); Render(); })));
            if (Config.Str("update.repo", "") != "")
            {
                Section(p, Strings.T("updatesLabel"));
                p.Children.Add(ToggleCard("E896", "autoUpdate", "update.check", true, "autoUpdateNote", false));
                p.Children.Add(ToggleCard("E9F5", "beta", "update.beta", false, "betaNote", false));
                string state = host.UpdateBusy == "check" ? Strings.T("checking") : host.Update != null ? Strings.T("update", host.Update.Version)
                             : host.LastResult == "uptodate" ? Strings.T("upToDateRow", Program.AppVersion) : host.LastResult == "error" ? Strings.T("checkFailedRow") : null;
                UIElement act = host.Update != null ? Button(Strings.T("installNow"), () => host.InstallUpdate())
                                                    : Button(Strings.T("checkNow"), () => { host.CheckUpdates(true); Render(); });
                p.Children.Add(Card("E72C", Strings.T("versionLabel", Program.AppVersion), state, act));
            }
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
                // the name: saved with Enter or when the box is left; empty = the device's own name again
                var box = new TextBox { Text = it.Label, Width = 240, Padding = new Thickness(6, 4, 6, 4), Background = bg, Foreground = fg, BorderBrush = line, CaretBrush = fg, MaxLength = 60 };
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
            p.Children.Add(ToggleCard("E8A9", "separateIcons", "plugins.gadgets.combine", true, "separateIconsNote", true));
            p.Children.Add(ToggleCard("E8EF", "iconPercent", "iconPercent", false, "iconPercentNote", false));
            p.Children.Add(ToggleCard("E790", "colorIcon", "monochrome", true, "colorIconNote", true));
            p.Children.Add(ToggleCard("EA3A", "thinRing", "thinRing", false, "thinRingNote", false));
            var ic = Config.Str("iconColor", "auto");
            p.Children.Add(Card("E706", Strings.T("iconColorLabel"), Strings.T(ic == "white" || ic == "black" ? "iconColorFixedSub" : "iconColorAutoSub"),
                Choice(new[] { new[] { "auto", Strings.T("themeAuto") }, new[] { "white", Strings.T("iconWhite") }, new[] { "black", Strings.T("iconBlack") } },
                       ic == "white" || ic == "black" ? ic : "auto", v => { host.SetIconColor(v); Render(); })));
            p.Children.Add(ToggleCard("E945", "chargeAnim", "chargeAnimation", true, "chargeAnimNote", false));
            p.Children.Add(ToggleCard("E718", "pinIcon", "alwaysShowInTray", true, "pinIconNote", false));
        }

        void NotifyPage(StackPanel p)
        {
            p.Children.Add(Card("EA8F", Strings.T("lowAlert"), Strings.T("lowAlertNote"),
                Choice(Host.LowLevels.Union(new[] { (int)Config.Num("plugins.gadgets.lowThreshold", 15) }).OrderBy(v => v).Select(v => new[] { v.ToString(), Strings.T("percent", v) }),
                       ((int)Config.Num("plugins.gadgets.lowThreshold", 15)).ToString(),
                       v => { host.SetNumber("plugins.gadgets.lowThreshold", int.Parse(v)); Render(); })));
            p.Children.Add(ToggleCard("E7FC", "quietGaming", "quietWhileGaming", true, "quietGamingNote", false));
            p.Children.Add(ToggleCard("E767", "lowSound", "lowSound", false, "lowSoundNote", false));
            p.Children.Add(ToggleCard("E83E", "fullNotify", "fullNotify", true, "fullNotifyNote", false));
            p.Children.Add(ToggleCard("EBB5", "limitNotify", "limitNotify", false, "limitNotifyNote", false));
        }

        void AdvancedPage(StackPanel p)
        {
            p.Children.Add(ToggleCard("E702", "bluetoothOpt", "plugins.gadgets.bluetooth", true, "bluetoothNote", false));
            p.Children.Add(ToggleCard("E916", "timeLeftOpt", "plugins.gadgets.timeLeft", true, "timeLeftNote", false));
            p.Children.Add(ToggleCard("E8A5", "statusFileOpt", "statusFile", false, "statusFileNote", false));
            p.Children.Add(ToggleCard("E7B5", "openAnim", "openAnimation", true, "openAnimNote", false));
            p.Children.Add(Card("E9D9", Strings.T("diagLabel"), Strings.T("diagNote"), Button(Strings.T("diagBtn"), () => host.Diagnostics())));
        }

        void AboutPage(StackPanel p)
        {
            p.Children.Add(Card(null, "SwarlexBattery " + Program.AppVersion, Strings.T("aboutText"), null));
            p.Children.Add(Card("E943", Strings.T("linkSource"), null, Button(Strings.T("openBtn"), () => Open(Repo))));
            p.Children.Add(Card("E81C", Strings.T("linkChanges"), null, Button(Strings.T("openBtn"), () => Open(Repo + "/blob/main/docs/CHANGELOG.md"))));
            p.Children.Add(Card("E72E", Strings.T("linkPrivacy"), null, Button(Strings.T("openBtn"), () => Open(Repo + "/blob/main/docs/PRIVACY.md"))));
            p.Children.Add(Card("E8F1", Strings.T("linkLicense"), "GPL-3.0", Button(Strings.T("openBtn"), () => Open(Repo + "/blob/main/LICENSE"))));
        }

        static void Open(string url) { try { Process.Start(url); } catch (Exception e) { Log.Write("open " + url + ": " + e.Message); } }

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

        TextBlock Note(string s) { var t = Text(s, muted, 13); t.Margin = new Thickness(2, 0, 0, 8); return t; }

        void Section(StackPanel p, string s) { var t = Text(s, fg, 14, true); t.Margin = new Thickness(2, 14, 0, 6); p.Children.Add(t); }

        StackPanel Row(string glyph, string text, Brush b)
        {
            var r = new StackPanel { Orientation = Orientation.Horizontal };
            if (glyph != null) { var gl = Glyph(glyph, b ?? fg, 16); gl.Margin = new Thickness(0, 0, 12, 0); r.Children.Add(gl); }
            var t = Text(text, b ?? fg, 14, glyph == null); t.VerticalAlignment = VerticalAlignment.Center; r.Children.Add(t);
            return r;
        }

        Border NavItem(string id, string glyph, string text)
        {
            bool on = id == page;
            var g = new Grid();
            g.Children.Add(new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), Background = on ? accent : Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-8, 0, 0, 0) });
            g.Children.Add(Row(glyph, text, null));
            var b = new Border { Child = g, Padding = new Thickness(14, 9, 10, 9), CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 1, 0, 1), Cursor = Cursors.Hand,
                                 Background = on ? selected : Brushes.Transparent };
            if (!on) { b.MouseEnter += (s, e) => b.Background = hover; b.MouseLeave += (s, e) => b.Background = Brushes.Transparent; }
            b.MouseLeftButtonUp += (s, e) => { Keyboard.ClearFocus(); if (page != id) { page = id; body.ScrollToTop(); Render(); body.ScrollToTop(); } };
            return b;
        }

        // a setting: its icon, its name (and a line below it) on the left, its control on the right
        Border Card(string glyph, string title, string sub, UIElement control)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            if (glyph != null) { var gl = Glyph(glyph, fg, 16); gl.Margin = new Thickness(0, 0, 16, 0); g.Children.Add(gl); }
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Text(title, fg, 14));
            if (!string.IsNullOrEmpty(sub)) texts.Children.Add(Text(sub, muted, 12));
            Grid.SetColumn(texts, 1); g.Children.Add(texts);
            if (control != null)
            {
                var fe = control as FrameworkElement; if (fe != null) { fe.VerticalAlignment = VerticalAlignment.Center; fe.Margin = new Thickness(16, 0, 0, 0); }
                Grid.SetColumn(control, 2); g.Children.Add(control);
            }
            return new Border { Child = g, Background = card, BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                                Padding = new Thickness(16, 13, 16, 13), Margin = new Thickness(0, 0, 0, 4), MinHeight = 64 };
        }

        // a switch for a true/false setting (inverted: the setting is the opposite of the text, e.g. monochrome)
        Border ToggleCard(string glyph, string textKey, string path, bool def, string noteKey, bool inverted)
        {
            return Card(glyph, Strings.T(textKey), Strings.T(noteKey), Switch(Config.Bool(path, def) != inverted, () => { host.Toggle(path, def); Render(); }));
        }

        // On / Off and a switch like Windows' own
        UIElement Switch(bool on, Action flip)
        {
            var label = Text(Strings.T(on ? "onLabel" : "offLabel"), fg, 14); label.VerticalAlignment = VerticalAlignment.Center; label.Margin = new Thickness(0, 0, 12, 0);
            var dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = on ? knob : muted,
                                   HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(4, 0, 4, 0) };
            var pill = new Border { Width = 40, Height = 20, CornerRadius = new CornerRadius(10), Background = on ? accent : Brushes.Transparent,
                                    BorderBrush = on ? accent : muted, BorderThickness = new Thickness(1), Child = dot };
            var r = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Cursor = Cursors.Hand };
            r.Children.Add(label); r.Children.Add(pill);
            r.MouseLeftButtonUp += (s, e) => { Keyboard.ClearFocus(); flip(); };   // a name being typed is saved first
            return r;
        }

        Border Button(string text, Action click)
        {
            var b = new Border { Child = Text(text, fg, 13), Padding = new Thickness(14, 5, 14, 6), CornerRadius = new CornerRadius(4), Background = bg,
                                 BorderBrush = line, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
            b.MouseEnter += (s, e) => b.Background = hover; b.MouseLeave += (s, e) => b.Background = bg;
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
            var box = new Border { Child = g, Padding = new Thickness(11, 6, 10, 7), CornerRadius = new CornerRadius(4), Background = bg, BorderBrush = line,
                                   BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
            box.MouseEnter += (s, e) => box.Background = hover; box.MouseLeave += (s, e) => box.Background = bg;
            box.MouseLeftButtonUp += (s, e) =>
            {
                Keyboard.ClearFocus();
                var list = new StackPanel();
                var pop = openList = new Popup { PlacementTarget = box, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, VerticalOffset = 2 };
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
                pop.Child = new Border { Background = card, BorderBrush = line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(4),
                                         MinWidth = box.ActualWidth,
                                         Child = new ScrollViewer { Content = list, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
                pop.IsOpen = true;
            };
            return box;
        }
    }
}
