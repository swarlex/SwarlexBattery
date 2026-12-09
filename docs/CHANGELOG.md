# Changelog

All notable changes. Downloads: [Releases](https://github.com/swarlex/SwarlexBattery/releases).

## Unreleased
### Added
- **Charging animation: Pulse** (Settings > Tray icons): the ring stays at its level and glows brighter and dimmer,
  besides *Fill* (the ring filling up again and again) and *Off*.
- **More devices**, with the protocols HaloBattery (MIT) worked out and checked on the hardware: Endgame Gear XM2we,
  Ninjutso Sora V3, NZXT Lift Elite Wireless, Glorious Model O / O- / D / D- Wireless (mice); Razer Kraken V4, Razer
  BlackShark V3 X HyperSpeed, HyperX Cloud II Wireless (Kingston), ASUS TUF Gaming H3 Wireless, Akko Verge S9 Ultra
  (headsets); GANSS GS3075T, Lofree Flow Lite84 (keyboards); ASUS ROG Raikiri II (controller). Not yet tried here on
  the devices themselves: a report from anyone who has one helps.
- **What's new after an update:** the first start of a new version opens Settings > About with its What's new, once
  (never over a full-screen game); it can be turned off in Settings > General.

### Changed
- Releases are built by GitHub Actions: a pushed tag is built and tested on GitHub's Windows runner and published with
  exactly those files.
- Folding the list of pages in Settings no longer cuts the names off halfway.

## 2.0.19
### Added
- **Settings, redone:** its own title bar with the logo, a list of pages that folds to its icons, the settings grouped
  under headings, a highlight that slides to the chosen page, and pages that come in smoothly. Scrolling on past the end
  of a page fills a small ring and goes on to the next page (or back to the previous one).
- **What's new** (Settings > About) opens in the window itself, with this version's changes; also there: *Open data
  folder*, the website, *Report a problem* and *Diagnostics*.
- **Tray preview** (Settings > Tray icons): the tray icons as they are now, at 80 × 80 pixels, following every change.
- *Exit SwarlexBattery* at the bottom of Settings > General, and the status file's path under its switch.

## 2.0.18
### Added
- The tray icon's tooltip shows the estimated time left too ("Mouse: 72% (6 h)"), with *Estimated time left* on;
  in the shared icon only while every device still fits in it.
- **Thin ring** (Settings > Tray icons): a finer ring around the icon.
- **Icon colour** (Settings > Tray icons): automatic, or always white or black, for a see-through taskbar (TranslucentTB).
- With *Separate icon per device*, a click on a device's icon opens the panel with that device's history.
- **Settings window** (right-click > *Settings*, or double-click a tray icon) in place of the Preferences list and the
  Language menu: pages for General, Devices, Tray icons, Notifications, Advanced and About, each setting on its own card
  and applied at once. On *Devices*, pick a device to rename it, hide or show it, choose its pictogram or set its own
  low battery level; a double click on a device's own icon opens it there.

## 2.0.17
### Added
- The other mice on Darmoshark's 8K receiver on their cable too: **Darmoshark M3 8K, M3 Small, N3 PRO, N7** and
  **MotoSpeed X5** (0BDA:FFD5 / FFEF / FFF0 / FFDA / FFD9), with the M3 V2's protocol. Over the receiver they were
  already read.
- **Your own order of devices:** drag a device up or down in the panel (or right-click it: *Move up* / *Move down*). The order is kept,
  and the tray icon shows the first two, so this also picks the pair in the tray.
- **Nine more languages**, in the app and the setup: French, Portuguese, Polish, Russian, Ukrainian, Japanese,
  Kazakh, Simplified and Traditional Chinese (14 in all). With *Automatic*, Windows set to Chinese for Taiwan, Hong
  Kong or Macau gets Traditional Chinese.

### Fixed
- The setup kept the language chosen in the app: before, an upgrade switched the app to the wizard's language,
  which came from Windows' display language.

## 2.0.16
### Added
- **Darmoshark M3 V2** on its 8K receiver (Realtek, 0BDA:FFE0) and on its cable (0BDA:FFEA): level and charging,
  read the way Darmoshark's own web driver reads them. Not yet tested on the mouse itself (#42).

## 2.0.15
### Fixed
- A change in the menu could wipe every other setting: when config.json could not be read (left empty by a power
  cut while saving, damaged, or held by another program for a moment), the change was saved over it alone. Now:
  - settings and the battery history are written to the disk whole before they replace the old files;
  - a change is never saved over a config.json that cannot be read: it is in use at once and saved with the next
    change once the file can be read again;
  - a config.json held by another program at start is tried again for a second, and once it can be read its
    settings are in use;
  - a damaged config.json is kept beside it as config.json.bad-<date and time> at start, and the settings start
    afresh.

## 2.0.14
### Added
- **HyperX Cloud II Core Wireless** (03F0:0995 / 069F): the Cloud III Wireless protocol, level and charging.
- **AJAZZ mice on the 2.4G 8K receiver** (AJ159 APEX, 3151:5007, the AM Infinity 8K receiver): shown as "AJAZZ 8K
  Mouse", and shown charging while on the cable. On its cable without the receiver (3151:4026, when Windows names
  it AJAZZ) the mouse gives no level: it is shown charging with its last level.

### Changed
- A device that charges on its cable without giving a level, with no reading in the last week, is listed with that
  reason ("charging; it gives no level while it charges") instead of being left out.

## 2.0.13
### Fixed
- Renaming a device (or resetting its name) shows the new name at once, instead of the old one until the next read.
- With the automatic theme, the open panel or menu turns light or dark with the taskbar, instead of keeping the old
  colours until it is opened again (while a name is being edited, at the next opening).
- The files behind "time left" and "last reading N min ago" are written to the disk whole before they replace the old
  ones: a power cut while saving no longer leaves a damaged file that loses every device's estimate.

## 2.0.12
### Fixed
- Restarting Explorer could raise an error on a tray icon whose image had been freed: after some days of running
  (once 300 different icons had been drawn), after a display scale change, or - for the icon of a device that had
  gone away - after a taskbar theme change or the end of a charge. Only images no tray icon holds are freed now.

## 2.0.11
### Fixed
- Opening a device's battery history while another device's is open no longer makes the panel drop to the bare list
  and grow again: the old history folds away while the new one unfolds, in the same frames.
- The charging animation of the tray icon no longer jumps back to the real level for a moment each time the
  batteries are read (every 5 seconds while the panel is open): a read draws the frame the animation is on.

## 2.0.10
### Changed
- A device's options (right-click it in the panel) open in a small window beside the panel, level with the device,
  instead of below it, so the panel keeps its size. The icon and low battery pages open in the same window, with a
  Back row; right-clicking the device again closes it.

### Fixed
- Opening the battery history or a device's options no longer flashes an empty strip at the top of the panel: the
  part unfolds and the panel grows with it frame by frame (its bottom staying on the taskbar), and folds back the
  same way when it closes. No scroll bar flashes at its side while it does.

## 2.0.9
### Fixed
- The open and close animations of the battery history, a device's options and the hidden devices are in step: the
  window took its new height at once while the part faded, so the rows around it jumped. Now those rows glide to
  their new place in the same time and with the same easing as the fade, opening and closing alike, and a refresh
  that comes in the middle waits for the animation to finish.

## 2.0.8
### Changed
- The battery history, a device's options (right-click) and the menu's hidden devices now slide open and closed with
  a short fade instead of appearing at once (off with "Opening animation" in Preferences).

### Fixed
- Opening another device's history no longer shows the time and level the pointer last read in the previous one.
- The "left-click for history" hint came back only after the panel closed when a device went away while its options
  were open.

## 2.0.7
### Added
- **Battery history:** left-click a device in the panel to see its level over the last 24 hours or 7 days, the line
  broken where it was off or asleep and dashed while it charged. The pointer shows the time and the level under it
  ("14:30 - 72 %"), and with a time-left estimate the graph runs on past now as a dashed line down to where the
  battery would run out. The rows light up under the pointer and show a chevron, so they read as something to open.

- **Full in about…:** while a device charges, the panel says when it will be full ("full in about 40 min"), and the
  graph runs on up to full. Lithium cells slow down near full, so the level is taken in three parts (up to 80 %,
  80-95 %, 95-100 %): each with the speed this device charged at in it before, and the speed of this charge in each
  part it has passed. A device that sits on one level for a while is taken to need at least as long again for the
  next step. A device in 5 % steps on 95 % says "almost full": an ATK / VXE mouse on its cable never reports more
  (it showed 95 % "charging" for 20 minutes, then 100 % when unplugged).
- **Time left for AirPods and Xbox pads** (devices that report in coarse steps), from the drain they usually have.

### Changed
- The time left is steadier and there right after a charge: it is kept within half and twice the drain the
  device had over the last 7 days (a headset left on the desk no longer goes from "19 h" to "36 h" while its level
  stays the same), and until this charge has enough readings, the usual drain gives the estimate.
- Turkish: hours and minutes are written out ("19 saat", "3 dakika") instead of "sa" and "dk".
- Preferences, the languages and the low battery level list start at the edge like the counters at the top (no
  empty icon column); German, Spanish and Italian texts that wrapped onto two lines are shorter.
- AirPods: the low battery notice says which earbud is low ("Left earbud: 10% left"), or both when they are level.
- AirPods have their own icon in the tray and the panel (two earbuds); AirPods Max keep the headset icon.

### Fixed
- AirPods: a reading is dropped 30 s after the earbuds go quiet (it was 60 s).
- A connected Magic Keyboard, Mouse or Trackpad no longer starts the AirPods listener for nothing.

## 2.0.6
### Added
- **Separate icon per device** in Preferences (it was a config.json setting only): one tray icon for each device
  instead of the shared ring.
- AirPods: the line under them says which earbud is in an ear and which is in the case; an earbud charging in
  the case no longer counts as the one in use, so the panel shows the level of the one you are wearing.

### Fixed
- AirPods: the left and right earbuds were swapped.
- AirPods: someone else's pair passing by is no longer taken (a pair must be heard at least three times), and of
  two pairs side by side the one shown stays instead of taking turns.
- A setting changed while the batteries were being read could rarely make that read fail; config.json is
  written whole or not at all (a crash while saving no longer leaves half a file).
- Switching *Separate icon per device* off moved the icon behind the ^ arrow: icons are now reused, so Windows
  keeps their place next to the clock, and an icon is added again when it is pinned so the pin takes effect at once.
- Switching the theme from dark to automatic left copies of text below Preferences for a moment: every theme
  has a note now, so the window keeps its height.
- Preferences notes that wrapped onto two lines (Turkish, German, Spanish, Italian) are shorter.

### Changed
- The AirPods listener gets only Apple's AirPods packets from Windows, not every Bluetooth advertisement around.

## 2.0.5
### Added
- **AirPods** (and other Apple earbuds) show their level: Windows has none for them, so it is read from the
  Bluetooth LE advertisement they send for iPhones, only listened to (nothing is sent) and only while AirPods
  paired with this PC are connected. The panel shows the lower earbud, and under it each earbud and the case
  (10 % steps, marked approximate). Other people's AirPods nearby are left out: the model must match the
  paired one and the strongest nearby signal wins.

### Changed
- Preferences and the other side windows open on the right of the menu when there is room, like a submenu.

### Fixed
- Bluetooth headsets whose level Windows shows were missing from the panel when Windows keeps the level on a
  node that says "not connected" (e.g. Logitech G435: the Hands-Free AG node); any connected node of the
  device now counts, and the panel shows the headset's own name.
- Bluetooth addresses were read from the end of the service GUID that many devices share, so different
  devices could be taken for one.
- Bluetooth devices were read only once a minute, so a headset switched off or on took up to a minute to show;
  they are read on every poll now (well under a millisecond), and a change is looked for every 3 s.
- A re-read asked for while a read was running (a device plugged in, a headset switched on) was dropped and
  waited for the next interval; it now follows right after.

## 2.0.3
### Added
- **Remind at 80 %** (Preferences, off by default): a charging device that reaches 80 % says so once, as
  lithium batteries last longer when they are not kept full.

### Changed
- The charging animation rests while the screen is locked or a full-screen game is in front.
- The log grows less: the long device lines are written once per state, not each time a mouse naps and
  wakes, and a log past 1 MB is trimmed while the app runs, not only at start.

## 2.0.2
### Added
- **Notify when charged** (Preferences, on by default): when a device that was charging reaches 100 %, a
  notification says so, once - not when a device already full is plugged in, and not for devices that report
  only rough steps. It waits until a full-screen game ends, like the low battery alert.

## 2.0.1
### Changed
- The setup carries its details too (description, product, company, copyright, version under Properties >
  Details), like the app: antivirus programs that judge a file by machine learning distrust an exe without them.
- Each release is scanned on VirusTotal by GitHub Actions, and the release notes link to the scans (once the
  repository has its VirusTotal key).

## 2.0.0
A new right-click menu with a **Preferences** window, a menu for each device, animations, an optional coloured
icon and a more accurate time left.

### Added
- **Preferences** (right-click > *Preferences*): a window beside the menu with every setting, applied at once,
  each with a short note: the poll interval and the low battery level (- / +), *Estimated time left*, *Quiet
  while gaming*, *Sound with low battery alerts*, *Windows Bluetooth devices*, *Keep the icon next to the
  clock*, *Percentage in the icon*, *Coloured icon*, the charging and opening animations, the theme
  (*Automatic*, *Light*, *Dark*), the status file, *Start with Windows* and the update settings.
- **Language** in its own window beside the menu, above *Preferences*.
- **A menu for each device** (right-click it in the panel): **rename** it (Enter keeps the name, Esc cancels,
  *Reset name* goes back), choose its **icon**, give it its **own low battery level** (e.g. 15 % for the mouse,
  30 % for the headset), or **hide** it. A hidden device is left out of the panel, the tray, the notifications
  and the status file; right-click > *Hidden devices* shows it again. The icon and the level are picked in a
  window beside the panel.
- **Charging animation** (on by default): the ring of a charging device fills from its level to full, again
  and again. The frames are cached and the timer runs only while something charges.
- **Opening animation** (on by default): the panel, the menu and the windows beside them fade and slide in, and
  a theme change fades into the new colours.
- **Coloured icon** (off by default: the icon stays white / black): green while the level is fine, orange near
  the low battery level, red at it; the bars in the panel follow it.
- **Keep the icon next to the clock** (on by default, as before). Turned off, the icon goes behind the ^ arrow
  once and then stays wherever you put it.
- **Corsair Dark Core RGB Pro SE** on its dongle: a coarse level (0 / 15 / 30 / 50 / 100 %). Not tested on
  hardware yet.

### Changed
- **The time left follows how a device is used now**: it is worked out from the moments a new, lower level
  first appeared (devices that report in 5 % steps are no longer misjudged), recent use counts more, the first
  10 minutes after a charge or a start are left out, and a device that stays on its level is taken to drain
  slower now, at most three times slower. On recorded histories: a BlackShark V2 HyperSpeed at 72 % went from
  25 to about 42 hours, a VXE MAD 8K at 55 % from 5 to about 7 hours.
- **JBL Quantum 910**: the receiver is read all the time in the background, so a level the headset sends
  between two polls is no longer missed and a poll never waits for it.
- The right-click menu is shorter: Refresh, Language, Preferences, the update row, Diagnostics and Exit.
- New screenshots on GitHub and on the website, in light and dark.

### Checked
- The battery maths of every brand compared with HaloBattery 1.14: Logitech (HID++ 1004 / 1000 / 1001 / 1F20
  and the voltage curve), Razer, SteelSeries, HyperX, Corsair, PlayStation and Nintendo match. PlayStation pads
  report in tenths; SwarlexBattery shows the middle of each tenth, as Linux's own driver does.

## 1.9.1
Light theme, German, Spanish and Italian, new devices from HaloBattery 1.14.0, a portable mode and automatic
tests on every build.

### Added
- **Light theme**: the flyout and the menu are light when the taskbar is light, and follow it when it
  changes. `"theme": { "mode": "dark" }` or `"light"` in config.json keeps one look.
- **German, Spanish and Italian**, in the app and in the installer. *Language* in the menu opens a list of all
  languages; with `"language": "auto"` the app follows the Windows display language. `/lang:de|es|it` for a
  silent install.
- **New devices**, all with read-only requests:
  - SteelSeries Arctis Nova Elite (base station 1038:2244): level and charging, without SteelSeries GG. A
    switched-off headset, which the station reports as 0 %, shows no level.
  - HyperX Cloud III S Wireless (03F0:02CC and 03F0:06BE): level and charging, without NGENUITY.
  - Logitech G PRO X 2 LIGHTSPEED (046D:0AF7) on its receiver, which speaks Logitech's Centurion protocol
    instead of HID++: level and charging, without G HUB.
  - G-Wolves models with a receiver of their own (HSK Pro / Plus / Lite and their ACE versions, HTS, HTX, HTR,
    HT-S2, Fenrir, VUK, HTM Plus), on the receiver or the cable.
  - Razer DeathStalker V2 Pro / Pro TKL, BlackWidow V3 Mini, V4 Mini and V4 Tenkeyless HyperSpeed and
    BlackWidow V3 Pro keyboards: asked on their own USB interface and transaction id first (from OpenRazer),
    and a sleeping keyboard on its receiver stays in the panel as asleep.

  The Arctis Nova Elite, Cloud III S and G PRO X 2 protocols are confirmed on real hardware in HaloBattery;
  the G-Wolves models and the keyboards are not confirmed yet. None of them is tested with SwarlexBattery yet:
  a diagnostics report from an owner is welcome.
- **Logitech G435 on its LIGHTSPEED receiver** is listed with a note instead of being missing: the receiver
  gives no battery level (only in its firmware-update mode, which cuts the sound); the level shows when the
  headset is connected by Bluetooth. No number is shown for it, and it never enters the tray icon,
  notifications or the status file.
- **Sound with low battery alerts** (right-click menu, off by default), for full-screen games where the
  notification is not seen: Windows' own *Battery Low* sound (*Battery Critical* at 5 % or less), and again
  every 5 minutes while the device stays low, awake and off the charger.
- **Portable mode**: an empty `portable.txt` next to `SwarlexBattery.exe` keeps the settings, log and battery
  history in a `data` folder beside it. A folder that cannot be written falls back to `%APPDATA%`.
- **Automatic tests** on every build and on GitHub: battery replies captured on real devices, what the panel
  and the tray icon show, version comparison, and every text in every language. A failing test stops the
  build, so a broken release cannot be published.

### Fixed
- *Diagnostics…* opened an empty Notepad tab: the new Windows 11 Notepad shows files under `%APPDATA%` as
  empty. Reports are now written to `%TEMP%\SwarlexBattery`, where Notepad shows them.
- Opening the language list made the menu grow below the taskbar, and closing it left the menu floating in
  the middle of the screen. It now stays on the taskbar.

### Changed
- The app wakes up half as often while idle (once a second), a little kinder to laptop batteries.
- New screenshots on GitHub, in light and dark.

## 1.9.0
A beta channel for those who want fixes first, and a round of Windows 10 / 11 compatibility fixes.
From now on small fixes are published as pre-releases and collected into fewer, larger stable releases.

### Added
- **Get beta versions** (right-click menu, off by default): also offers pre-releases. Everyone else only
  gets stable releases.

### Fixed
- *Diagnostics…* could open an empty or outdated report in Notepad (Windows 11 Notepad keeps a closed
  file's old tab). Every report is now a new dated file (`diagnostics-YYYYMMDD-HHMMSS.txt`, the last
  three are kept), written as UTF-8 with a BOM so the Windows 10 Notepad shows Turkish letters correctly.
- The tray icon is redrawn at the right size when the display scale changes, without a restart.
- Reading pauses while the PC is locked and runs right away after sleep, so levels are fresh on wake.
- The dark window frame also works on Windows 10 versions before 20H1.
- On Windows 10 the low-battery alert uses the tray notification Windows 10 already shows in the
  notification centre; the Windows 11 notifier is used only on Windows 11.
- The update check no longer receives a cached, older answer right after a release.

## 1.8.0
Windows 10 / 11 notifications instead of tray balloons, the level as a number in the icon if you want
it, and the flyout now opens in the right place with a second monitor.

### Added
- **Percentage in the icon** (right-click > *Percentage in the icon*, off by default): the ring shows the
  level as a number instead of the pictogram, sized so that "100" fits too and coloured like the ring when
  the battery is low. With two devices on one icon it shows the lower level - the one to charge first.
  Charging still shows the bolt, and devices that only report rough steps keep their pictogram.
- **Windows notifications**: low-battery alerts are real Windows 10 / 11 notifications with the app's name
  and icon, and they stay in the notification centre. When Windows has notifications turned off for the
  app, or on an older Windows, the tray balloon is used as before.
- *Diagnostics…* now says whether Windows allows notifications for the app - the first thing to check
  when an alert never shows up.

### Fixed
- **The flyout and the menu could open in the wrong place with more than one monitor**: they were placed
  on the primary monitor's coordinates. They are now placed in physical pixels on the monitor of the
  clicked icon, next to that monitor's own taskbar (an auto-hiding one included), at that monitor's scale.

## 1.7.0
Battery levels now come with an estimate of the time left, notifications wait until your game is over,
and other apps can read every level from a status file. Plus four fixes found by comparing notes with
HaloBattery 1.13.0.

### Added
- **Estimated time left** in the flyout ("about 5 h left"). It comes from a least-squares line through
  the level against the time the device was awake and on battery since its last charge; time asleep,
  switched off or with the PC suspended does not count. No estimate until 30 minutes of use and a 3-point
  drop, none for devices that only report rough steps, and a new charge starts a new history. Kept in
  `%LOCALAPPDATA%\SwarlexBattery\state\gadgets\history.json`, so it survives a restart. Setting:
  `plugins.gadgets.timeLeft`.
- **Quiet while gaming, the better way**: while a full-screen app is in front, a low-battery notification
  is now held (one per device) and shown when the game closes - it used to be dropped. The devices are
  asked only every 5 minutes during the game, so the app talks to them less; plugging something in still
  reads it at once.
- **Status file for other apps** (off by default, `"statusFile": true`): `%APPDATA%\SwarlexBattery\status.json`,
  rewritten after every read and replaced in one step, so a reader never sees half a file. Each device has
  its name, kind, level, charging, online / asleep, approximate and hours left - for Rainmeter, Stream Deck
  or a script.

### Fixed
- **A Razer mouse on its cable and on its receiver showed as two devices**: the two use different product
  ids, which were the device's key. The key is now the model, so they are one device and the cable's
  (charging) reading wins.
- **Razer Barracuda Pro switched off delayed every other device** by about 4 seconds per read: it is now
  asked twice for half a second each, then left alone until the next read.
- **HyperX Cloud III Wireless**: a dongle that refuses the battery request as a normal write ("Incorrect
  function") now gets it as a feature report, as the vendor intends.
- **Audeze Maxwell**: a dongle that is stuck - it answers every packet with an empty echo, so no battery
  ever arrives - is now recognised; *Diagnostics…* says to unplug it and plug it back in.

### Changed
- Release notes like this one: a summary, then what was added and fixed, taken straight from this
  changelog.

## 1.6.0
- Many more devices, ported from HaloBattery's providers (MIT) and the projects they name. All of them
  are read with battery / status requests only, and every answer is checked before it is shown:
  - mice: ASUS ROG / TUF (G-Helper), WLmouse Beast X, LAMZU Maya X, G-Wolves (11 models, one firmware
    family), MCHOSE M7 / L7 / A7 and G7, AM Infinity 8K;
  - headsets: Razer Barracuda Pro (2.4 GHz), Astro A50 Gen 5, Audeze Maxwell / Maxwell 2 (battery packet
    only), JBL Quantum 910 (listen only), SteelSeries Arctis 1 / 7 / 7P / 7X / 9 / Pro Wireless 2019;
  - keyboards: Keychron (Ultra-Link 8K, and the M5 mouse), Lofree Hyzen.
- Razer keyboards are shown as keyboards (they were labelled as mice).
- Not added on purpose: Corsair Dark Core (its answer cannot be checked), Arctis Pro Wireless 2017 (its
  answer does not echo the request).

## 1.5.6
- Controller tray icons redrawn as real silhouettes (HaloBattery's outlines, MIT): Xbox pads and other
  controllers get the Xbox outline with offset sticks, PS4 the DualShock 4 outline with touchpad and two
  sticks, PS5 the same outline with the DualSense's larger touchpad.

## 1.5.5
- Each controller family gets its own tray icon outline (no brand logos): PS5 DualSense - two-tone wings
  with a dark middle, PS4 DualShock 4 - touchpad bar and sticks side by side, Xbox (and pads in Xbox mode) -
  oval body with offset sticks; other controllers keep the plain pad.

## 1.5.4
- New controller tray icon: drawn as a shape (body, grips, D-pad and buttons) instead of the font glyph,
  which was too wide for the ring and turned into a blob at tray size.

## 1.5.3
- Game controllers: PS5 DualSense / DualSense Edge and PS4 DualShock 4 (USB, and Bluetooth while Steam or
  a game uses them), Nintendo Switch Pro Controller and Joy-Con (Bluetooth), 8BitDo in D-input mode.
  Protocols from HaloBattery (MIT), after the Linux hid-playstation driver and SDL. Listen only, except one
  read-only "device info" request to Switch controllers.
- An Xbox pad on Bluetooth is no longer shown twice (as a Bluetooth device and as an XInput pad).
- XInput pads that report an unknown battery type no longer show a made-up level.
- README: new screenshots of the flyout, the menu and the tray icons.

## 1.5.2
- New menu item **Diagnostics…**: writes `%APPDATA%\SwarlexBattery\diagnostics.txt` and opens it - what
  is shown, a fresh read of the supported devices, the last protocol steps, Bluetooth levels, all HID
  devices and the recent log. Bluetooth MAC addresses and device serials are masked, so the file can be
  attached to a public issue as it is.
- Contributing guide (`.github/CONTRIBUTING.md`) and simpler issue forms built around the diagnostics file.

## 1.5.1
- The update check no longer requests the release's checksum file: GitHub counted every check as a
  download, which inflated the download numbers. The file is still fetched and verified when you update.

## 1.5.0
- Steadier levels: a device that is not charging no longer jumps up by a few points when its reading
  wobbles at a step boundary (e.g. 15 -> 20 -> 15); the lower value it gave stays. A real charge, a
  big rise or the charging state is shown at once.
- Batteries are read every 30 seconds while the flyout is closed (5 while it is open) instead of every
  10: fewer radio wake-ups for the mouse and headset. Plugging a device in still reads at once.
  Setting: `plugins.gadgets.interval`.
- Fixed the dotted focus frame drawn around the flyout and the menu content.

## 1.4.9
- Darmoshark 4K receiver (M3 4K): rewritten from the vendor's own web driver. 1.4.8 sent the Telink
  models' request, which these Nordic mice do not answer; the reader now sends the 4K power read
  (command 0x41 / 0x01, read item 1, checksum 161). While charging the driver shows no level, so the
  last reading is shown as charging, marked approximate.

## 1.4.8
- Darmoshark 4K receiver ("4K NRF Dongle", 1915:0725, e.g. M3 4K): battery read with the vendor's read-
  configuration request (output report 0xB3). Experimental: a reply is used only when its DPI fields are
  plausible; otherwise it is written to the log for a fix.

## 1.4.7
- The log also lists other vendors' vendor-defined HID collections (once per plug / unplug), so a
  device report for an unsupported mouse or keyboard shows its ids.
- README: Darmoshark support covers the Telink models (M3, M3S, N3); the M3 4K uses a Nordic chip with
  an unpublished protocol.

## 1.4.6
- New: AULA F75 keyboard on its 2.4 GHz receiver (protocol from Device-Battery-Info, MIT). On the cable
  the keyboard reports no level, so the last reading is shown as charging, marked approximate.
- New: Darmoshark M3 family mice on the receiver and on the cable (protocol from
  darmoshark-m3-configurator, MIT). A sleeping mouse shows its last reading as asleep.

## 1.4.5
- Much lighter: about 10 MB of memory instead of about 100 MB (the flyout's drawing memory is given back
  when it closes), and other vendors' HID devices are no longer opened on every poll; the device list
  is scanned again only when something is plugged in or out.
- The last readings are saved to disk only when they change (was every 10 seconds).
- The tray icon keeps its place when no device is found (it used to be replaced by a new icon).
- Screen readers announce "Batteries" plus the levels (the name used to start with "loading").
- `external.json`: an entry without a level is skipped instead of shown as 0 %, and one broken entry
  no longer hides the others.
- A damaged `hid-last.json` no longer stops all readings; repeating errors are logged once.

## 1.4.4
- Unlisted Logitech headsets are only probed on collections shaped like HID++ (20-byte reports); other
  vendor interfaces, such as the audio chip of the G435 receiver, are never written to.
- README: the G435 on its USB receiver cannot be read (no known battery query).

## 1.4.3
- The log also lists devices of supported brands that gave no reading at all (with their HID
  collections), so a device report shows why a device is missing.

## 1.4.2
- "Check for updates" sees a new release right after it is published (GitHub cached the answer for
  a few minutes).

## 1.4.1
- Razer mice: the battery query now reaches the mouse's own HID collection (Windows refuses a read/write
  open there; feature reports work on a no-access handle), and every candidate collection is tried.
  This should bring in many Razer mice, e.g. the Viper V3 HyperSpeed.
- Logitech headsets that are not on the list (e.g. G435): HID++ is tried on their vendor collections.
- With "automatically hide the taskbar" the flyout no longer opens under the taskbar.
- The first click after start opens the flyout right away.
- The log lists the battery devices found and, when one does not answer, the last protocol steps.

## 1.4.0
- Rewritten in C#: the app no longer runs PowerShell or unpacks scripts, so it starts faster, uses less
  memory and looks less suspicious to antivirus heuristics.
- "Check for updates" shows "Checking...", then the result right in the menu.
- Fixed two menu rows staying highlighted at the same time.
- Removed: scripts in `collectors.d`. Other programs can still report batteries through `external.json`.

## 1.3.2
- The update check no longer uses the GitHub API, so it is not affected by its rate limit
  (60 requests per hour per IP address); the API is only a fallback.

## 1.3.1
- The flyout and the menu use the Windows 11 window frame, so the occasional double box is gone.
- Wider menu for the Turkish texts.
- The language picked in the setup wizard becomes the app's language (silent install: `/lang:en|tr`).

## 1.3.0
- Install wizard `SwarlexBattery-Setup.exe` (English / Turkish): per-user install without administrator
  rights, Start menu / desktop shortcuts, Start with Windows, upgrades in place, uninstaller in
  Settings > Apps. Silent install: `/silent [/dir:<folder>] [/noautostart]`.

## 1.2.1
- Updates come from the renamed repository `swarlex/SwarlexBattery`; the updater only accepts files
  from that repository's releases.

## 1.2.0
- English and Turkish interface (follows the Windows language; switch from the right-click menu).
- Licensed under the GNU GPL v3 or later.
- Focused on batteries: the unrelated Sync, Pocket, Mousekit and Glass plugins were removed.
- An Xbox controller no longer reports a level while its battery is disconnected.

## 1.1.2
- The tray icon is pinned next to the clock within a few seconds instead of landing in the overflow menu.

## 1.1.1
- One-command release flow.

## 1.1.0
- First release: mouse, keyboard and headset batteries in one tray icon; Razer, Logitech,
  SteelSeries, HyperX, Corsair, ATK / VXE / Pulsar, Bluetooth and Xbox controller support;
  self-update from GitHub Releases.
