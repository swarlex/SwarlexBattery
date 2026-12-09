<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/readme/hero-light.svg">
    <img src="docs/readme/hero-dark.svg" width="560" alt="SwarlexBattery: battery levels of wireless devices for Windows">
  </picture>
</p>

<div align="center">

<h3>See your wireless devices' battery levels in the Windows tray.</h3>

A ring for your mouse, headset, keyboard and controller, read straight from the device. No vendor software in the background.

<a href="https://github.com/swarlex/SwarlexBattery/releases/latest/download/SwarlexBattery-Setup.exe"><picture><source media="(prefers-color-scheme: light)" srcset="docs/readme/download-light.svg"><img src="docs/readme/download-dark.svg" height="48" alt="Download SwarlexBattery-Setup.exe"></picture></a>&ensp;<a href="https://github.com/swarlex/SwarlexBattery/releases/latest/download/SwarlexBattery.exe"><picture><source media="(prefers-color-scheme: light)" srcset="docs/readme/portable-light.svg"><img src="docs/readme/portable-dark.svg" height="48" alt="Download the portable SwarlexBattery.exe"></picture></a><br>
<sub>Windows 10 / 11 · installs per user, no administrator rights · updates itself</sub>

<a href="https://github.com/swarlex/SwarlexBattery/releases/latest"><img src="docs/readme/badge-release.svg" alt="Latest release"></a>
<a href="LICENSE"><img src="docs/readme/badge-license.svg" alt="License: GPL-3.0"></a>
<a href="https://swarlex.github.io/SwarlexBattery/"><img src="docs/readme/badge-website.svg" alt="Website"></a>

</div>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/readme/taskbar-light.svg">
    <img src="docs/readme/taskbar-dark.svg" width="700" alt="The tray with one icon per device: a mouse at 100 %, a charging keyboard, a headset at 38 % with its tooltip, and a controller at 12 %">
  </picture>
</p>

<p align="center">
  <a href="#install">Install</a> · <a href="#supported-devices">Supported devices</a> ·
  <a href="docs/CHANGELOG.md">Changelog</a> · <a href="#license">License</a>
</p>

## Features

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/readme/states-light.svg">
    <img src="docs/readme/states-dark.svg" width="640" alt="A mouse at 100 %, a charging keyboard at 65 %, a headset at 25 % and a controller at 10 %">
  </picture>
</p>

- **Read the ring.** It fills with the level. With *Coloured icon* on, it turns orange 10 points above your alert level and red
  at it; green with a lightning bolt while charging; dimmed while the device sleeps. One icon for two devices (the left half
  is the first, the right half the second), or one icon per device.
- **Read the device directly**, over its 2.4 GHz receiver, its cable or Bluetooth. You can close Synapse, G HUB, iCUE and
  web drivers.
- **Left click for details:** every device with its level, the time left, and its battery history over 24 hours or 7 days.
  Drag a device up or down to change the order.

- **Honest numbers:** a level is shown only when the device itself answered; levels are never made up. The
  time left is an estimate from how fast each device drains now, and says "about".
- **Light:** one small C# program, about 10 MB of memory, no services, no vendor software.
- **Low battery notifications**, quiet while a fullscreen game is running; a note when a device is
  charged, and optionally at 80 % to spare the battery.
- **Updates itself** from this page when you click *Update* (SHA-256 checked).
- **Light and dark** like your taskbar; **14 languages** (English, Turkish, German, Spanish, Italian, French, Portuguese, Polish, Russian, Ukrainian, Japanese, Kazakh, Simplified and Traditional Chinese); free and open source (GPL-3.0).

## Settings

Double-click a device's tray icon (or right-click > *Settings*) to open it in Settings: give it a name, pick its pictogram,
hide it, or set its own low battery level. The other pages hold the language, the theme, the tray icon's look, the
notifications and the updates. Every change applies at once.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/readme/settings-light.png">
    <img src="docs/readme/settings-dark.png" width="760" alt="Settings: the Devices page with a headset's name, pictogram, tray visibility and low battery level">
  </picture>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="docs/images/panel-3-light.png">
    <img src="docs/images/panel-3-dark.png" width="320" alt="The panel: a mouse, AirPods with each earbud, and a headset with the time left">
  </picture>
</p>

## Install

Download **[SwarlexBattery-Setup.exe](https://github.com/swarlex/SwarlexBattery/releases/latest/download/SwarlexBattery-Setup.exe)**
and run it. It installs for your user only, without administrator rights. Running it again upgrades
and keeps your settings; uninstall from **Settings > Apps**.

> [!NOTE]
> The files are not code-signed: Windows SmartScreen may warn on the first launch (*More info* > *Run
> anyway*), and antivirus programs with machine-learning detection (e.g. Malwarebytes
> `MachineLearning/Anomalous`) may flag a new release as a false positive. You can check every release
> on VirusTotal or [build it yourself](#building).

<details>
<summary>Portable version, silent install</summary>

- **Portable:** `SwarlexBattery.exe` from the release runs without installing; enable *Start with
  Windows* in Settings. Put an empty `portable.txt` next to it and the settings, log and battery history
  are kept in a `data` folder beside the exe instead of `%APPDATA%` (e.g. on a USB stick).
- **Silent install:** `SwarlexBattery-Setup.exe /silent [/dir:<folder>] [/noautostart] [/lang:<code>]` (`en`, `tr`, `de`, `es`, `it`, `fr`, `pt`, `pl`, `ru`, `uk`, `ja`, `kk`, `zh`, `zh-TW`)
- **Silent uninstall:** `"%LOCALAPPDATA%\Programs\SwarlexBattery\Uninstall.exe" /uninstall /silent`
</details>

## Supported devices

| Brand | Devices |
|---|---|
| **Razer** | BlackShark V2 HyperSpeed / V2 Pro, BlackShark V3 X HyperSpeed, Kraken V4, Barracuda Pro, wireless Razer mice; DeathStalker V2 Pro, BlackWidow HyperSpeed and V3 Pro keyboards |
| **Logitech / Astro** | Mice and keyboards on Lightspeed, Unifying and Bolt receivers; G533 / 535 / 633 / 635 / 733 / 933 / 935, G PRO X (2) headsets, G PRO X 2 LIGHTSPEED (Centurion); Astro A50 Gen 5 |
| **SteelSeries** | Arctis Nova 7 / 7X / 7P / 5 / 3, Arctis 7+, Arctis Nova Pro Wireless, Arctis Nova Elite, GameBuds, Arctis 1 / 7 / 7P / 7X / 9 / Pro Wireless (2019); Aerox 3 / 5 / 9, Rival 3 Wireless |
| **HyperX** | Cloud II Wireless (also the Kingston one), Cloud II Core Wireless, Cloud III Wireless, Cloud III S Wireless, Cloud Alpha 2 |
| **Corsair** | Void v2 Wireless, Virtuoso Max, HS80 Max; Dark Core RGB Pro SE mouse |
| **ATK / VXE / Pulsar** | MAD series and mice with the same protocol (also LAMZU Atlantis V2 and IO Aurora) |
| **Endgame Gear / Ninjutso / NZXT / Glorious** | XM2we; Sora V3; Lift Elite Wireless; Model O / O- / D / D- Wireless |
| **ASUS** | ROG Gladius III, Chakram (X), Keris, Harpe Ace, Spatha X, Pugio II, Strix Impact II Wireless; TUF M4 Wireless and more; TUF Gaming H3 Wireless headset; ROG Raikiri II controller |
| **WLmouse / LAMZU / G-Wolves** | Beast X (Max / Mini Pro), Maya X; G-Wolves on the shared 8K receiver (HTS Plus, Lycan, HTXU, Fenrir, HTX Mini, WARG) and the models with a receiver of their own (HSK Pro / Plus / Lite / ACE, HTS, HTX, HTR, HT-S2, Fenrir, VUK, HTM Plus) |
| **MCHOSE / AM Infinity / AJAZZ** | M7 / L7 / A7 family, G7; AM Infinity 8K; AJAZZ mice on the 2.4G 8K receiver (AJ159 APEX) |
| **Audeze / JBL / Akko** | Maxwell (and Maxwell 2), Quantum 910 Wireless; Akko Verge S9 Ultra |
| **Keyboards** | AULA F75 (2.4 GHz), Keychron (Ultra-Link 8K, M5 mouse), Lofree Hyzen and Flow Lite84, GANSS GS3075T; Razer and Logitech wireless keyboards |
| **Darmoshark** | M3 4K on the 4K receiver; M3 V2, M3 8K, M3 Small, N3 PRO, N7 and MotoSpeed X5 on the 8K receiver; M3, M3S, N3 |
| **Controllers** | PS5 DualSense / Edge, PS4 DualShock 4, Xbox (USB, wireless adapter, Bluetooth), Switch Pro / Joy-Con, 8BitDo, and other pads in Xbox (XInput) mode |
| **Apple** | AirPods, AirPods Pro, AirPods Max and Beats on Bluetooth (each earbud, in ear or in the case, and the case) |
| **Others** | Bluetooth devices whose battery Windows shows, laptop battery |

Tested on real hardware: Razer BlackShark V2 HyperSpeed, VXE MAD 8K and Darmoshark M3 4K; the other readers follow
published protocols. **Not working for you?** Right-click the tray icon > *Diagnostics…* and attach the file to a
[device report](https://github.com/swarlex/SwarlexBattery/issues/new?template=device_request.yml). How to add a device:
[CONTRIBUTING](.github/CONTRIBUTING.md). Questions and ideas: [Discussions](https://github.com/swarlex/SwarlexBattery/discussions).

<details>
<summary>Known limits</summary>

- **Logitech G435** on its USB receiver: the receiver gives no battery level (Logitech G HUB shows none
  either). Over Bluetooth its level is shown, read from Windows.
- **AULA F75** on its cable and the **Darmoshark 4K** while charging report no level: the last reading
  is shown as charging, marked `~`.
- Coarse levels (4-step headsets, Logitech voltage readings, AirPods' 10 % steps) are marked *approximate* (`~`).
- **AirPods** show while at least one earbud is out of the case; the case's level only while it is open.
  Beats models that do not send Apple's advertisement are not shown.
- **PlayStation and 8BitDo controllers on Bluetooth** show their level only while Steam or a game uses
  them: switching them to the report with the battery ourselves would stop some games from reading the
  controller until it is turned off. On USB they always show it. Xbox pads report four steps (`~`).
- A device that stops answering keeps its last value for 45 s, is then shown dimmed as *asleep*, and
  disappears after 24 hours.
</details>

<details>
<summary>Settings</summary>

Right-click > *Settings* (or double-click the tray icon) has every setting on six pages: **General** (language, theme,
*Start with Windows*, the poll interval, updates), **Devices** (a device's name, pictogram, visibility and own low battery
level), **Tray icons** (*Separate icon per device*, *Percentage in the icon*, *Coloured icon*, *Thin ring*, *Icon colour*,
the charging animation, *Keep the icon next to the clock*), **Notifications** (the low battery level, *Quiet while gaming*,
*Sound with low battery alerts*, *Notify when charged*, *Remind at 80 %*), **Advanced** (*Windows Bluetooth devices*,
*Estimated time left*, the status file, the opening animation) and **About** (*What's new*, *Diagnostics*, the data folder,
the links). A device can also be renamed,
given another icon or a low battery level, or hidden by right-clicking it in the panel; hidden devices come back from the
menu's *Hidden devices* or from Settings. All of it is kept in `%APPDATA%\SwarlexBattery\config.json`, which also takes:

| Setting | Effect |
|---|---|
| `"language": "auto"` / `"en"` / `"tr"` / `"de"` / ... / `"zh-TW"` | interface language (the 14 codes of the setup's `/lang:`) |
| `"theme": { "mode": "dark" }` | always dark (`"light"`: always light; `"auto"`: like the taskbar) |
| `"plugins": { "gadgets": { "combine": false } }` | one tray icon per device |
| `"plugins": { "gadgets": { "lowThreshold": 20 } }` | low battery notification threshold (%) |
| `"plugins": { "gadgets": { "interval": 60 } }` | seconds between battery reads (default 30; 5 while the panel is open) |
| `"monochrome": false` | coloured icons |
| `"quietWhileGaming": false` | notify during fullscreen apps too |
| `"lowSound": true` | a sound with low battery alerts |
| `"fullNotify": false` | no notification when a device is charged |
| `"limitNotify": true` | a reminder when a charging device reaches 80 % |
| `"update": { "check": false }` | no automatic update check |
| `"statusFile": true` | write every level to `%APPDATA%\SwarlexBattery\status.json` for Rainmeter, Stream Deck or scripts |
| `"plugins": { "gadgets": { "timeLeft": false } }` | no "time left" estimate |
| `"plugins": { "gadgets": { "airpods": false } }` | no AirPods levels (no Bluetooth LE listening) |

Other programs can add devices through `%APPDATA%\SwarlexBattery\gadgets\external.json`:
`[{"id": "speaker", "name": "Speaker", "kind": "speaker", "pct": 64, "charging": false}]`
</details>

<details>
<summary id="building">Building</summary>

Windows 10 / 11 is all you need: the build uses the C# compiler that ships with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

`core/` holds the app (`Devices.cs` / `Hid.cs` are the device protocols), `lang/` the texts and `tests/` the
tests. `build.ps1` runs them on every build (protocol replies captured on real devices, what the panel shows,
every language); a failing test stops the build.
Maintainers release with `.\tools\release.ps1 -Notes "..."` (GitHub CLI).
</details>

## Code signing policy

Release files are built from this repository's tagged source by GitHub Actions ([build workflow](.github/workflows/build.yml)):
the tag is built and tested on GitHub's own Windows runner and the release is published with exactly those files, so
every binary can be traced back to its source.
The SignPath Foundation, which signs open-source projects for free, asks for a wider following than this young project
has yet; until then releases are not signed. Each release lists the SHA-256 of its files and links their VirusTotal scans.

| Role | Who |
|---|---|
| Authors (change the code) | [swarlex](https://github.com/swarlex) |
| Reviewers (approve changes from others) | [swarlex](https://github.com/swarlex) |
| Approvers (approve each signed release) | [swarlex](https://github.com/swarlex) |

**Privacy:** this program will not transfer any information to other networked systems unless
specifically requested by the user, except for the check for a new release on GitHub, which can be turned
off. Details: [privacy policy](docs/PRIVACY.md).

## License

<a href="https://www.gnu.org/licenses/gpl-3.0.html"><img src="https://www.gnu.org/graphics/gplv3-with-text-136x68.png" alt="GPLv3 - Free as in Freedom" align="right"></a>

SwarlexBattery is free software under the [GNU General Public License v3.0](LICENSE) or (at your option)
any later version. Some device code is adapted from MIT-licensed projects:
[third-party notices](docs/THIRD_PARTY_NOTICES.md). Found a security problem? See the
[security policy](.github/SECURITY.md). Want to add a device? See
[CONTRIBUTING](.github/CONTRIBUTING.md).

Made by [swarlex](https://github.com/swarlex), built together with [Claude](https://claude.ai) in
[Claude Code](https://claude.com/claude-code).

<br clear="right">
