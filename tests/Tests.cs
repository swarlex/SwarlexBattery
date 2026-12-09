// SPDX-License-Identifier: GPL-3.0-or-later
// Tests that need no device: protocol parsers fed with frames captured on real hardware, what the panel and the
// tray show, and the texts of every language. build.ps1 compiles them with the app's sources and runs them;
// a failing test fails the build (and so a release). They never read or write the user's settings.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using SwarlexBattery;

namespace SwarlexBatteryTests
{
    static class Program
    {
        static int passed, failed;

        static void Check(bool ok, string what)
        {
            if (ok) passed++;
            else { failed++; Console.WriteLine("FAIL: " + what); }
        }

        static void Equal<T>(T expected, T actual, string what)
        {
            Check(EqualityComparer<T>.Default.Equals(expected, actual), what + " (expected " + expected + ", got " + actual + ")");
        }

        static byte[] Hex(string s) { return s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => Convert.ToByte(x, 16)).ToArray(); }

        // private helpers of the app, called as they are
        static object Private(Type t, string name, params object[] args)
        {
            var m = t.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            if (m == null) throw new Exception("no method " + t.Name + "." + name);
            return m.Invoke(null, args);
        }

        static int Main()
        {
            // the defaults only: the user's own config.json is never read
            Program_.Init();
            foreach (var test in new Action[] { Texts, SetupTexts, Atk, RazerMtk, SteelSeries, NovaElite, CloudIIIS, Centurion, GWolves, Jbl, CorsairNxp, Logitech, Names, Versions, LowBattery, Order, Charged, BluetoothIds, AirPodsAds, HistoryLog, Forecast, NoLevelNote, UserChoices, TrayIcon, Estimate, TimeLeft, WhatsNew, Pulse, HaloDevices })
            {
                try { test(); }
                catch (Exception e) { failed++; Console.WriteLine("FAIL: " + test.Method.Name + " threw " + (e.InnerException ?? e).Message); }
            }
            Console.WriteLine("tests: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ devices from HaloBattery's protocols (MoreDevices.cs)
        static void HaloDevices()
        {
            // Endgame Gear XM2we: 17 bytes adding up to 0x55, the answer as input report 0x09
            var eg = Hid.EndgameFrame(0x04);
            Equal(0x55, eg.Sum(b => (int)b) & 0xFF, "endgame: the request adds up to 0x55");
            var egr = new byte[17]; egr[0] = 0x09; egr[1] = 0x04; egr[5] = 2; egr[6] = 90; egr[7] = 1;
            egr[16] = (byte)((0x55 - egr.Take(16).Sum(b => (int)b)) & 0xFF);
            var egp = Hid.EndgamePayload(egr, 0x04);
            Check(egp != null && egp[0] == 90 && egp[1] == 1, "endgame: level 90, charging");
            egr[6] = 91; Check(Hid.EndgamePayload(egr, 0x04) == null, "endgame: a damaged answer is not read");

            // Akko Verge S9 Ultra: the trailers of the frames captured from Akko's app
            var ak = Hid.AkkoFrame(0x10); Equal("4B43", ak[62].ToString("X2") + ak[63].ToString("X2"), "akko: link request check");
            ak = Hid.AkkoFrame(0x12); Equal("7112", ak[62].ToString("X2") + ak[63].ToString("X2"), "akko: battery request check");
            var akr = new byte[64]; akr[0] = 0x02; akr[1] = 0x10; akr[2] = 0x01; akr[4] = 0x01; var akc = Hid.AkkoCheck(akr, 62); akr[62] = (byte)(akc >> 8); akr[63] = (byte)akc;
            Equal("71E1", akr[62].ToString("X2") + akr[63].ToString("X2"), "akko: link answer check (captured)");
            Check(Hid.AkkoReply(akr, 0x10), "akko: the captured answer is taken");

            // ASUS TUF H3: 3904 mV on battery reads 75 % in steps of 25 (Armoury Crate showed 75 %)
            var h3 = Hex("FF 12 05 FE 0C 04 1F 0B 01 03 05 40 0F 00 00 03 68 10");
            var h3v = Hid.AsusH3Parse(h3);
            Check(h3v != null && h3v[0] == 75 && h3v[1] == 0 && h3v[2] == 3904, "asus h3: 3904 mV, 75 %, on battery");
            h3[9] = 0x05; Check(Hid.AsusH3Parse(h3)[1] == 1, "asus h3: 05 = charging");
            Check(Hid.AsusH3Parse(Hex("FF FF AA 00 00 00 00 00 00 00 00 00 00")) == null, "asus h3: an error frame is not read");

            // GANSS GS3075T: [25] level, [26] 02 charging, with or without the report id
            var gs = new byte[32]; gs[0] = 0x55; gs[1] = 0x10; gs[25] = 64; gs[26] = 0x02;
            var gsv = Hid.GanssParse(gs); Check(gsv != null && gsv[0] == 64 && gsv[1] == 1, "ganss: 64 %, charging");
            var gs2 = new byte[33]; Array.Copy(gs, 0, gs2, 1, 32); gs2[27] = 0x00;
            gsv = Hid.GanssParse(gs2); Check(gsv != null && gsv[0] == 64 && gsv[1] == 0, "ganss: with the report id, on battery");

            // Ninjutso Sora V3: the value at [8]
            Equal(77, Hid.NinjutsoValue(Hex("06 12 00 00 01 00 01 00 4D 00 00 00 00 00 00 00"), 0x12), "ninjutso: battery 77");
            Equal(-1, Hid.NinjutsoValue(Hex("06 11 00 00 01 00 01 00 01"), 0x12), "ninjutso: another command's answer is not taken");

            // NZXT Lift Elite: level little-endian at [17..18], bit 0 of [22] on the cable
            var nz = new byte[64]; nz[0] = 0x4E; nz[1] = 0x02; nz[2] = 0x97; nz[17] = 58; nz[22] = 0x01;
            var nzv = Hid.NzxtParse(nz); Check(nzv != null && nzv[0] == 58 && nzv[1] == 1, "nzxt: 58 %, on the cable");
            nz[1] = 0xE5; Check(Hid.NzxtParse(nz) == null, "nzxt: an acknowledgement is skipped");

            // Razer Kraken V4: XOR over [0..61]; an answer echoing the sequence and the command
            var kf = Hid.KrakenFrame(0x21, true, 5);
            byte kx = 0; for (int i = 0; i < 62; i++) kx ^= kf[i];
            Check(kf[62] == kx && kf[2] == 0x65 && kf[9] == 0x80, "kraken v4: request frame");
            var kr = new byte[64]; kr[0] = 0x02; kr[2] = 0x65; kr[8] = 0x80; kr[9] = 0x80; kr[10] = 0x21; kr[11] = 0x01; kr[12] = 0x01; kr[13] = 81;
            byte ks = 0; for (int i = 1; i <= 61; i++) ks ^= kr[i]; kr[62] = ks;
            Equal(81, Hid.KrakenValue(kr, 0x21, true, 5), "kraken v4: level 81");
            Equal(-1, Hid.KrakenValue(kr, 0x21, true, 6), "kraken v4: another request's answer is not taken");

            // Razer BlackShark V3 X: the check bytes HaloBattery documents (85 battery, 81 charging)
            Equal(0x85, (int)Hid.BlackSharkV3xFrame(0x80, 64)[62], "blackshark v3 x: battery request check");
            Equal(0x81, (int)Hid.BlackSharkV3xFrame(0x84, 64)[62], "blackshark v3 x: charging request check");
            var bs = Hid.BlackSharkV3xFrame(0x80, 64); bs[1] = 0x02; bs[10] = 66;
            byte bx = 0; for (int i = 3; i <= 60; i++) bx ^= bs[i]; bs[62] = bx;
            int bv; Check(Hid.BlackSharkV3xAnswer(bs, 0x80, out bv) == 1 && bv == 66, "blackshark v3 x: level 66");
            bs[1] = 0x01; Check(Hid.BlackSharkV3xAnswer(bs, 0x80, out bv) == 0, "blackshark v3 x: busy = ask again");

            // Glorious: only an awake mouse (A1) gives a level
            var gl = new byte[65]; gl[1] = 0xA1; gl[6] = 0x83; gl[7] = 1; gl[8] = 45;
            var glv = Hid.GloriousParse(gl); Check(glv != null && glv[0] == 45 && glv[1] == 1, "glorious: 45 %, charging");
            gl[1] = 0xA4; Check(Hid.GloriousParse(gl) == null, "glorious: asleep (A4) shows no level");

            // Lofree Flow Lite84: the check bytes of the web driver's frames (CA, C9)
            Equal(0xCA, (int)Hid.LofreeFlowFrame(0x03)[16], "lofree flow: online request check");
            Equal(0xC9, (int)Hid.LofreeFlowFrame(0x04)[16], "lofree flow: battery request check");
        }

        // ------------------------------------------------------------ the pulsing charging animation
        static void Pulse()
        {
            var spec = new TraySpec { Id = "t", Icon = "E962", Ring = 0.5, Charging = true, RingCharging = new[] { true }, State = "ok" };
            var dim = spec.Copy(); dim.Fade = 0.4;
            var a = TrayRenderer.Get(spec); var b = TrayRenderer.Get(dim);
            Check(!ReferenceEquals(a, b), "pulse: a dimmer frame is a picture of its own (not the cached bright one)");
            using (var own = TrayRenderer.Get(spec, 80)) Check(own != null && own.Width == 80 && !ReferenceEquals(own, TrayRenderer.Get(spec)), "preview: drawn at its own size, apart from the tray's cache");
        }

        // ------------------------------------------------------------ Settings > About > What's new
        static void WhatsNew()
        {
            string log = string.Join(((char)10).ToString(), new[] { "# Changelog", "", "## Unreleased", "### Added", "- New **thing** with *style* and `code`", "  that goes on", "", "## 2.0.18", "### Added", "- **Thin ring** (Settings > Tray icons): a [finer](http://x) ring.", "### Fixed", "- A fix.", "", "## 2.0.17", "- Old.", "" });
            var n = SwarlexBattery.Settings.Notes(log, "2.0.18");
            Equal(4, n.Count, "what's new: this version's headings and points");
            Equal("Thin ring (Settings > Tray icons): a finer ring.", n[1][1], "what's new: markdown and links read as plain text");
            Equal("head", n[2][0], "what's new: a second heading");
            var u = SwarlexBattery.Settings.Notes(log, "9.9.9");
            Equal("New thing with style and code that goes on", u[1][1], "what's new: an unreleased build shows the newest part, lines joined");
            Check(SwarlexBattery.Settings.Notes(SwarlexBattery.Resources.Text("changelog.md"), "0").Count > 0, "what's new: the changelog is built in");
        }

        // ------------------------------------------------------------ texts
        static readonly Regex Placeholder = new Regex(@"\{\d+\}");
        static string Holes(string s) { return string.Join(",", Placeholder.Matches(s).Cast<Match>().Select(m => m.Value).OrderBy(x => x)); }

        static void Texts()
        {
            var js = new JavaScriptSerializer();
            Func<string, Dictionary<string, object>> load = code =>
            {
                var t = Resources.Text("lang." + code + ".json");
                Check(t != null, "lang/" + code + ".json is embedded");
                return t == null ? new Dictionary<string, object>() : js.Deserialize<Dictionary<string, object>>(t);
            };
            var en = load("en");
            Check(en.Count > 40, "en.json has the app's texts");
            foreach (var l in Strings.Languages)
            {
                var code = l[0]; var d = load(code);
                foreach (var k in en.Keys)
                {
                    Check(d.ContainsKey(k), code + ".json has \"" + k + "\"");
                    if (!d.ContainsKey(k)) continue;
                    var s = d[k] as string;
                    Check(!string.IsNullOrWhiteSpace(s), code + ".json \"" + k + "\" is not empty");
                    if (s != null) Equal(Holes((string)en[k]), Holes(s), code + ".json \"" + k + "\" placeholders");
                }
                foreach (var k in d.Keys) Check(en.ContainsKey(k), code + ".json \"" + k + "\" is also in en.json");
            }
            // the menu's language list and the embedded files are the same set
            var files = Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith("lang.")).Select(n => n.Substring(5, n.Length - 10)).OrderBy(x => x);
            Equal(string.Join(",", Strings.Languages.Select(l => l[0]).OrderBy(x => x)), string.Join(",", files), "every lang/*.json is in the language list");
            Check(Strings.Has("tr") && !Strings.Has("xx"), "Strings.Has");
            Check(Strings.Find("zh-tw") == "zh-TW" && Strings.Find("JA") == "ja" && Strings.Find("auto") == null, "Strings.Find: any case, the list's spelling");
            Func<string, string> sys = n => Strings.SystemCode(CultureInfo.GetCultureInfo(n));
            Check(sys("zh-TW") == "zh-TW" && sys("zh-HK") == "zh-TW" && sys("zh-Hant") == "zh-TW" && sys("zh-CN") == "zh" && sys("zh-Hans") == "zh"
                  && sys("kk-KZ") == "kk" && sys("pt-BR") == "pt" && sys("uk-UA") == "uk", "Windows display language: Traditional Chinese for Taiwan, Hong Kong and Hant");
        }

        static void SetupTexts()
        {
            var t = (Dictionary<string, string[]>)typeof(SwarlexBatterySetup.S).GetField("T", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Equal(SwarlexBatterySetup.S.Codes.Length, SwarlexBatterySetup.S.Names.Length, "setup: a name for each language");
            Equal(string.Join(",", Strings.Languages.Select(l => l[0])), string.Join(",", SwarlexBatterySetup.S.Codes), "setup and app have the same languages");
            foreach (var kv in t)
            {
                Equal(SwarlexBatterySetup.S.Codes.Length, kv.Value.Length, "setup text \"" + kv.Key + "\" in every language");
                foreach (var s in kv.Value)
                {
                    Check(!string.IsNullOrWhiteSpace(s), "setup text \"" + kv.Key + "\" is not empty");
                    Equal(Holes(kv.Value[0]), Holes(s ?? ""), "setup text \"" + kv.Key + "\" placeholders");
                }
            }
        }

        // ------------------------------------------------------------ protocols
        static void Atk()
        {
            int[] v; string why;
            // Darmoshark M3 V2 (Realtek): frames laid out as the vendor's web driver reads them, the report id first
            var rtv = new byte[64]; rtv[0] = 0xB5; rtv[1] = 0x02; rtv[2] = 0x03; rtv[3] = 0x00;
            Equal(3, Hid.DmsRtVersion(rtv), "darmoshark realtek: version 3 read from [2] << 8 | [1]");
            rtv[3] = 0x01; Equal(0x0103, Hid.DmsRtVersion(rtv), "darmoshark realtek: the version's high byte is [2]");
            rtv[1] = 0x05; Equal(0, Hid.DmsRtVersion(rtv), "darmoshark realtek: another command's answer is no version");
            // the base info request per version, as the driver's four protocol classes send it
            Func<int, string> req = n => { var q = Hid.DmsRtBaseRequest(n); return q == null ? "none" : q[0].ToString("X2") + " " + q[1].ToString("X2"); };
            Check(req(1) == "B5 05" && req(2) == "B3 05" && req(3) == "B3 06" && req(4) == "B3 06" && req(0) == "none" && req(5) == "none",
                  "darmoshark realtek: v1 0xB5 [5], v2 0xB3 [5], v3 and v4 0xB3 [6], nothing for other versions");
            var rtb = new byte[64]; rtb[0] = 0xB5; rtb[1] = 0x05; rtb[20] = 0x80 | 72;
            var rtp = Hid.DmsRtBattery(rtb);
            Check(rtp != null && rtp[0] == 72 && rtp[1] == 1, "darmoshark realtek: [19] bit 7 = charging, bits 0-6 = 72 %");
            rtb[1] = 0x06; rtb[20] = 35; rtp = Hid.DmsRtBattery(rtb);
            Check(rtp != null && rtp[0] == 35 && rtp[1] == 0, "darmoshark realtek: the 0x06 answer, on battery 35 %");
            rtb[20] = 0; Check(Hid.DmsRtBattery(rtb) == null, "darmoshark realtek: level 0 is no reading");
            rtb[20] = 101; Check(Hid.DmsRtBattery(rtb) == null, "darmoshark realtek: a level over 100 is no reading");
            rtb[1] = 0x02; rtb[20] = 50; Check(Hid.DmsRtBattery(rtb) == null, "darmoshark realtek: not a base info answer");

            // VXE MAD 8K receiver (373B:1040), from a diagnostics report: 95 %, on battery, 4097 / 4092 mV
            Equal(1, Hid.AtkParse(Hex("08 04 00 00 00 02 5F 00 10 01 00 00 00 00 00 00 D7"), out v, out why), "atk: real reply accepted");
            Check(v != null && v[0] == 95 && v[1] == 0 && v[2] == 4097, "atk: 95 %, on battery, 4097 mV");
            Equal(1, Hid.AtkParse(Hex("08 04 00 00 00 02 5F 00 0F FC 00 00 00 00 00 00 DD"), out v, out why), "atk: second real reply");
            Check(v != null && v[0] == 95 && v[2] == 4092, "atk: 4092 mV");
            Equal(0, Hid.AtkParse(Hex("08 04 00 00 00 02 5F 00 10 01 00 00 00 00 00 00 D8"), out v, out why), "atk: damaged frame skipped");
            Equal(0, Hid.AtkParse(Hex("0A 04 00 00 00 02 5F 00 10 01 00 00 00 00 00 00 D5"), out v, out why), "atk: pushed event skipped");
            Equal(0, Hid.AtkParse(Hex("08 04 00 00"), out v, out why), "atk: short frame skipped");
            // the mouse switched off: level 0 and no voltage - nothing is shown, never "0 %"
            var off = Hex("08 04 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00"); off[16] = (byte)((0x55 - off.Take(16).Sum(b => b)) & 0xFF);
            Equal(-1, Hid.AtkParse(off, out v, out why), "atk: mouse off gives no level");
            var odd = Hex("08 04 00 00 00 02 32 00 01 00 00 00 00 00 00 00 00"); odd[16] = (byte)((0x55 - odd.Take(16).Sum(b => b)) & 0xFF);
            Equal(-1, Hid.AtkParse(odd, out v, out why), "atk: implausible voltage gives no level");
            var f = Hid.AtkFrame(17);
            Check(f.Length == 17 && f[0] == 0x08 && f[1] == 0x04 && f[16] == (byte)((0x55 - 0x0C) & 0xFF), "atk: query frame and its checksum");
        }

        static void RazerMtk()
        {
            // BlackShark V2 HyperSpeed reply to 0x21 (battery): value in byte 13, XOR of bytes 1..61 in byte 62
            var r = new byte[63];
            var head = Hex("02 02 6D 00 00 00 05 00 80 80 21 01 01 4E 00 00");
            Array.Copy(head, r, head.Length);
            byte x = 0; for (int i = 1; i <= 61; i++) x ^= r[i]; r[62] = x;
            Equal(0x4E, Hid.MtkParse(r, 0x21), "mtk: battery 78 %");
            Equal(-1, Hid.MtkParse(r, 0x2A), "mtk: reply to another command skipped");
            r[13] = 0x4F;
            Equal(-2, Hid.MtkParse(r, 0x21), "mtk: damaged reply rejected");
            Equal(-1, Hid.MtkParse(new byte[16], 0x21), "mtk: short report skipped");
        }

        static void SteelSeries()
        {
            var o = new Reading();
            Check((bool)Private(typeof(Hid), "SsNova7", Hex("B0 03 64 01"), o) && o.Level == 100 && o.Charging, "Arctis Nova 7: 100 %, charging");
            o = new Reading();
            Check(!(bool)Private(typeof(Hid), "SsNova7", Hex("B0 03 50 00"), o), "Arctis Nova 7: status 0 = headset off, no level");
            o = new Reading();
            Check((bool)Private(typeof(Hid), "Ss7Plus", Hex("B0 02 03 00"), o) && o.Level == 75 && o.Approx && !o.Charging, "Arctis 7+: step 3 = ~75 %");
            o = new Reading();
            Check((bool)Private(typeof(Hid), "SsNova5", Hex("B0 03 00 55 01"), o) && o.Level == 85 && o.Charging, "Arctis Nova 5: 85 %, charging");
        }

        static void NovaElite()
        {
            // the direct reply a real station sent while SteelSeries GG showed 31 % (HaloBattery #138); power 08 = on
            var st = new[] { -1, 0, -1 };
            var reply = new byte[64]; Array.Copy(Hex("01 B0 00 00 01 00 1F 64"), reply, 8); reply[14] = 0x08; reply[15] = 0x08;
            Check(Hid.EliteParse(reply, st), "Nova Elite: direct reply recognised");
            Equal(31, Hid.EliteLevel(st), "Nova Elite: 31 %");
            Equal(0, st[1], "Nova Elite: on battery");
            st = new[] { -1, 0, -1 };
            Hid.EliteParse(Hex("07 B7 50 64 02 00"), st); Hid.EliteParse(Hex("07 B5 00 00 08 00"), st);
            Check(Hid.EliteLevel(st) == 80 && st[1] == 1, "Nova Elite: 07 b7 frame, 80 %, charging");
            st = new[] { -1, 0, -1 };
            Hid.EliteParse(Hex("07 B7 50 64 08 00"), st); Hid.EliteParse(Hex("07 B5 00 00 01 00"), st);
            Equal(-1, Hid.EliteLevel(st), "Nova Elite: headset offline gives no level");
            st = new[] { -1, 0, -1 };
            var zero = (byte[])reply.Clone(); zero[6] = 0;
            Hid.EliteParse(zero, st);
            Equal(-1, Hid.EliteLevel(st), "Nova Elite: a switched-off headset's 0 % is not shown");
            Check(!Hid.EliteParse(Hex("07 C0 00 00 00"), new[] { -1, 0, -1 }), "Nova Elite: settings frames ignored");
        }

        static void CloudIIIS()
        {
            Equal("0C-02-03-01-00-06", BitConverter.ToString(Hid.Cloud3SRequest(0x06)), "Cloud III S: battery request");
            var v = Hid.Cloud3SParse(Hex("0C 02 03 01 00 06 59 00"));
            Check(v != null && v[0] == 0x06 && v[1] == 89, "Cloud III S: 89 % (the level NGENUITY showed)");
            v = Hid.Cloud3SParse(Hex("0C 02 03 01 00 48 01 00"));
            Check(v != null && v[0] == 0x48 && v[1] == 1, "Cloud III S: charging");
            Check(Hid.Cloud3SParse(Hex("0C 02 03 01 00 06 FF 00")) == null, "Cloud III S: ff = no value");
            v = Hid.Cloud3SParse(Hex("0D 00 00 00 01 2A 00"));
            Check(v != null && v[0] == 0x06 && v[1] == 42, "Cloud III S: pushed battery notification");
        }

        static void Centurion()
        {
            var f = Hid.CentFrame(new byte[] { 0x00, 0x01, 0x00, 0x01 });
            Check(f.Length == 64 && f[0] == 0x51 && f[1] == 5 && f[2] == 0 && f[3] == 0x00 && f[4] == 0x01 && f[6] == 0x01, "Centurion: frame 51 <len> <flags> <payload>");
            var p = Hid.CentPayload(f);
            Check(p != null && p.Length == 4 && p[1] == 0x01, "Centurion: payload back from a frame");
            Check(Hid.CentPayload(Hex("50 05 00 01 02")) == null, "Centurion: other report ids ignored");
            var b = Hid.CentBattery(new byte[] { 0x47, 0x00, 0x02 });
            Check(b != null && b[0] == 71 && b[1] == 1, "Centurion: 71 %, charging over USB");
            b = Hid.CentBattery(new byte[] { 0x47, 0x00, 0x00 });
            Check(b != null && b[1] == 0, "Centurion: discharging");
            Check(Hid.CentBattery(new byte[] { 0xC8 }) == null, "Centurion: above 100 refused");
            var legacy = Hex("51 0B 00 00 00 00 00 00 04 00 3C 00 02");
            var l = Hid.CentLegacy(legacy);
            Check(l != null && l[0] == 60 && l[1] == 1, "Centurion legacy reply: 60 %, charging");
        }

        static void CorsairNxp()
        {
            var r = new byte[65]; r[5] = 3;   // report id 0, then the reply: byte 4 = index 3
            Equal(50, Hid.CorsairNxpParse(r), "Dark Core: index 3 = 50 %");
            var s = new byte[64]; s[4] = 4;
            Equal(100, Hid.CorsairNxpParse(s), "Dark Core: without the report id, index 4 = 100 %");
            s[4] = 9;
            Equal(-1, Hid.CorsairNxpParse(s), "Dark Core: an index out of the table is no level");
        }

        static void Jbl()
        {
            Equal(64, Hid.JblParse(Hex("08 40 00")), "JBL Quantum 910: 64 %");
            Equal(-1, Hid.JblParse(Hex("08 C8 00")), "JBL: above 100 refused");
            Equal(-1, Hid.JblParse(Hex("09 40 00")), "JBL: other reports ignored");
            Equal(-1, Hid.JblParse(null), "JBL: nothing read");
        }

        static void GWolves()
        {
            var v = Hid.W83Parse(Hex("00 A1 00 02 02 00 83 01 4B 00"));
            Check(v != null && v[0] == 75 && v[1] == 1, "w83: 75 %, charging");
            Check(Hid.W83Parse(Hex("00 A0 00 02 02 00 83 01 4B 00")) == null, "w83: mouse not active");
            v = Hid.W83OldParse(Hex("00 A1 02 8F 00 00 3C"));
            Check(v != null && v[0] == 60 && v[1] == 0, "w83 old: 60 % with the report id byte");
            v = Hid.W83OldParse(Hex("A1 02 8F 00 01 50"));
            Check(v != null && v[0] == 80 && v[1] == 1, "w83 old: 80 % without it");
            Check(Hid.W83OldParse(Hex("00 A1 02 8F 00 00 C8")) == null, "w83 old: above 100 refused");
            var models = (System.Collections.IDictionary)typeof(Hid).GetField("GWolvesModels", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Equal(48, models.Count, "G-Wolves: every model pid of the web driver's list");
            Func<int, string> desc = pid => { var m = models[pid]; var t = m.GetType(); return t.GetField("Name").GetValue(m) + "|" + ((int)t.GetField("Receiver").GetValue(m)).ToString("X4") + "|" + t.GetField("Old").GetValue(m) + "|" + t.GetField("Wired").GetValue(m); };
            Equal("G-Wolves HSK Pro ACE|5803|True|False", desc(0x5803), "G-Wolves: HSK Pro ACE receiver");
            Equal("G-Wolves HSK Pro ACE|5803|True|True", desc(0x5804), "G-Wolves: HSK Pro ACE cable");
            Equal("G-Wolves HTM Plus|3817|False|True", desc(0x3808), "G-Wolves: HTM Plus cable, new exchange");
            Equal("G-Wolves HSK Pro|5817|True|False", desc(0x5807), "G-Wolves: HSK Pro second receiver");
        }

        static void Logitech()
        {
            int prev = -1;
            for (int mv = 3000; mv <= 4400; mv += 10)
            {
                int p = (int)Private(typeof(Hid), "LogiVoltPct", mv);
                Check(p >= 0 && p <= 100, "Logitech voltage " + mv + " mV -> 0..100");
                Check(p >= prev, "Logitech voltage curve never falls (" + mv + " mV)");
                prev = p;
            }
        }

        static void Names()
        {
            Equal("Razer BlackShark V2 HyperSpeed", (string)Private(typeof(Hid), "Clean", "Razer BlackShark V2 HS 2.4"), "name: HS 2.4");
            Equal("MAD 8K", (string)Private(typeof(Hid), "Clean", "MAD 8K DONGLE"), "name: dongle");
            Equal("G Pro", (string)Private(typeof(Hid), "Clean", "  G Pro   Wireless Receiver "), "name: receiver and spaces");
        }

        // ------------------------------------------------------------ updates
        static void Versions()
        {
            Check(Updater.Norm("v1.10.2") > Updater.Norm("1.9.0"), "1.10.2 is newer than 1.9.0");
            Equal(new Version(1, 2, 0), Updater.Norm("1.2"), "1.2 = 1.2.0");
            Equal(new Version(1, 10, 3), Updater.Norm("V1.10.3.0"), "four parts");
            Check(Updater.Norm("latest") == null && Updater.Norm(null) == null, "not a version");
        }

        // ------------------------------------------------------------ what is shown
        static Gadget G(string id, string kind, int pct, bool charging = false, bool approx = false)
        {
            return new Gadget { Id = id, Name = id, Kind = kind, Pct = pct, Charging = charging, Approx = approx, Online = true };
        }

        static void LowBattery()
        {
            int low = (int)Config.Num("plugins.gadgets.lowThreshold", 15);
            Equal(1, BatteryReader.Build(new List<Gadget> { G("m", "mouse", low) }).Notify.Count, "a notice at the threshold");
            Equal(0, BatteryReader.Build(new List<Gadget> { G("m", "mouse", low + 1) }).Notify.Count, "no notice above it");
            Equal(0, BatteryReader.Build(new List<Gadget> { G("m", "mouse", 5, true) }).Notify.Count, "no notice while charging");
            Equal(0, BatteryReader.Build(new List<Gadget> { new Gadget { Id = "m", Name = "m", Kind = "mouse", Pct = 5, Online = false, Asleep = true } }).Notify.Count, "no notice for a sleeping device");
        }

        static void Order()
        {
            // the order set in the panel (Move up / down) comes first, and the tray icon shows its first two
            var list = new List<Gadget> { G("m", "mouse", 40), G("h", "headphones", 70), G("k", "keyboard", 90) };
            Func<Snapshot, string> ids = s => string.Join(",", s.Items.Select(x => x.Id));
            Equal("m,h,k", ids(BatteryReader.Build(list)), "order: mouse, headset, keyboard by default");
            var keep = Config.Data;
            try
            {
                // as Host.ReorderDevice saves it (a list; "gone" is a device not shown now), set in memory only
                var copy = new Dictionary<string, object>(Config.Data);
                var plugins = new Dictionary<string, object>((Dictionary<string, object>)copy["plugins"]);
                var gadgets = new Dictionary<string, object>((Dictionary<string, object>)plugins["gadgets"]);
                gadgets["order"] = new List<string> { "gone", "k", "m" }; plugins["gadgets"] = gadgets; copy["plugins"] = plugins; Config.Data = copy;
                Check(BatteryReader.UserOrder()["k"] == 1, "order: read back as places, a device not shown now keeping its own");
                var s = BatteryReader.Build(list);
                Equal("k,m,h", ids(s), "order: the set order first, the rest after in the default order");
                var tray = s.Icons.FirstOrDefault();
                Check(tray != null && tray.Rings != null && tray.Rings.Length == 2 && Math.Abs(tray.Rings[0] - 0.9) < 0.001 && Math.Abs(tray.Rings[1] - 0.4) < 0.001,
                      "order: the tray icon shows the first two (keyboard 90 %, mouse 40 %)");
            }
            finally { Config.Data = keep; }
        }

        static void Charged()
        {
            Func<List<Gadget>, int> full = l => BatteryReader.Build(l).Notify.Count(n => n.Key.StartsWith("full-"));
            Equal(0, full(new List<Gadget> { G("c1", "headphones", 80, true) }), "charging at 80 %: no 'charged' notice yet");
            var notice = BatteryReader.Build(new List<Gadget> { G("c1", "headphones", 100, true) }).Notify.FirstOrDefault(x => x.Key == "full-c1");
            Check(notice != null && notice.Info && notice.Pct < 0, "reaching 100 % while charging: one 'charged' notice, as information, no low battery sound");
            Equal(0, full(new List<Gadget> { G("c1", "headphones", 100, true) }), "still full on the cable: not again");
            Equal(0, full(new List<Gadget> { G("c2", "mouse", 100, true) }), "plugged in already full: no notice");
            Equal(0, full(new List<Gadget> { G("c3", "gamepad", 75, true, true) }), "coarse levels: not tracked");
            Equal(0, full(new List<Gadget> { G("c3", "gamepad", 100, true, true) }), "coarse levels: no 'charged' notice");
            Equal(0, full(new List<Gadget> { G("c4", "mouse", 60, true) }) + full(new List<Gadget> { G("c4", "mouse", 61) }) + full(new List<Gadget> { G("c4", "mouse", 100) }),
                  "unplugged before it was full: no notice later");

            // "Remind at 80 %": off by default, once per charge when it is on
            Func<List<Gadget>, int> limit = l => BatteryReader.Build(l).Notify.Count(n => n.Key.StartsWith("limit-"));
            Equal(0, limit(new List<Gadget> { G("r1", "mouse", 50, true) }) + limit(new List<Gadget> { G("r1", "mouse", 85, true) }), "80 % reminder: off by default");
            object keep;
            bool had = Config.Data.TryGetValue("limitNotify", out keep);
            try
            {
                Config.Data["limitNotify"] = true;
                Equal(0, limit(new List<Gadget> { G("r2", "mouse", 79, true) }), "80 % reminder: not below 80 %");
                var r = BatteryReader.Build(new List<Gadget> { G("r2", "mouse", 81, true) }).Notify.FirstOrDefault(x => x.Key == "limit-r2");
                Check(r != null && r.Info && r.Pct < 0 && r.Title.Contains("81"), "80 % reminder: once at 80 %, as information, with the level");
                Equal(0, limit(new List<Gadget> { G("r2", "mouse", 90, true) }), "80 % reminder: not again in the same charge");
                Equal(0, limit(new List<Gadget> { G("r3", "mouse", 90, true) }), "80 % reminder: plugged in above 80 %: no notice");
                Equal(0, limit(new List<Gadget> { G("r4", "gamepad", 50, true, true) }) + limit(new List<Gadget> { G("r4", "gamepad", 100, true, true) }), "80 % reminder: coarse levels: no notice");
                Equal(0, limit(new List<Gadget> { G("r5", "mouse", 70, true) }) + limit(new List<Gadget> { G("r5", "mouse", 70) }) + limit(new List<Gadget> { G("r5", "mouse", 85, true) }),
                      "80 % reminder: unplugged and plugged in again above 80 %: no notice");
            }
            finally { if (had) Config.Data["limitNotify"] = keep; else Config.Data.Remove("limitNotify"); }
        }

        static void BluetoothIds()
        {
            // instance ids captured from a Logitech G435 on Bluetooth: the level sits on the Hands-Free AG node
            Equal("A1B2C3D4E5F6", BluetoothBattery.MacOf(@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&000107E3_PID&2002\7&1B605E42&0&A1B2C3D4E5F6_C00000000"), "service node: the address, not the GUID's end");
            Equal("A1B2C3D4E5F6", BluetoothBattery.MacOf(@"BTHENUM\DEV_A1B2C3D4E5F6\7&1B605E42&0&BLUETOOTHDEVICE_A1B2C3D4E5F6"), "device node: the same address");
            Equal("C1A2B3C4D5E6", BluetoothBattery.MacOf(@"BTHLEDEVICE\{00001800-0000-1000-8000-00805F9B34FB}_DEV_VID&02046D_PID&B023_REV&0011_c1a2b3c4d5e6\8&2A1B3C4D&0&0010"), "BLE service node: the address");
            Equal("C1A2B3C4D5E6", BluetoothBattery.MacOf(@"BTHLE\DEV_c1a2b3c4d5e6\8&1A2B3C4D&0&C1A2B3C4D5E6"), "BLE device node: the address");
            Check(BluetoothBattery.MacOf(@"BTHHFENUM\BTHHFPAUDIO\8&F03E73A&0&97") == null, "no address: null");
            // captured from AirPods (2nd generation): the model is in the service node's id
            Equal(0x200F, BluetoothBattery.ApplePid(@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&0001004C_PID&200F\7&1B605E42&0&0A1B2C3D4E5F_C00000000"), "Apple earbuds: the model from the id");
            Equal(-1, BluetoothBattery.ApplePid(@"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0001004C_PID&0267\7&1B605E42&0&AABBCCDDEEFF_C00000000"), "a Magic Keyboard is not earbuds");
            Equal(-1, BluetoothBattery.ApplePid(@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&000107E3_PID&2002\7&1B605E42&0&A1B2C3D4E5F6_C00000000"), "another vendor's 0x2002 (G435) is not Apple");
        }

        static void AirPodsAds()
        {
            // captured from AirPods (2nd generation, 0x200F) on a desk, the case closed: sent by the right earbud
            // (status 0x01), right 90 %, left 100 % (layout as in AirPodsDesktop's AppleCP.h)
            var mine = AirPods.Parse(Hex("07 19 01 0F 20 01 A9 8F 03 00 04 9E 6A 56 B5 7A 1E 32 76 42 1F D3 C9 B1 59 07 1F"));
            Check(mine != null && mine.Model == 0x200F, "AirPods: the model from the advertisement");
            Equal(100, mine.Left, "AirPods: sent by the right earbud: the high nibble is the left one");
            Equal(90, mine.Right, "AirPods: the low nibble is the sender");
            Equal(-1, mine.Case, "AirPods: the closed case reports no level");
            Check(!mine.ChargingLeft && !mine.ChargingRight && !mine.ChargingCase && !mine.LeftInEar && !mine.RightInEar, "AirPods: nothing charging, not worn");
            // someone else's AirPods heard at the same time, far away: sent by the left earbud, worn (status 0x22), 80 %
            var other = AirPods.Parse(Hex("07 19 01 0F 20 22 F8 8F 01 00 06 2B 62 79 C5 B2 1B AE 95 34 12 09 EF F3 37 8C 10"));
            Check(other != null && other.Left == 80 && other.Right == -1 && other.LeftInEar, "AirPods: status 0x22: the left earbud, in an ear");
            var worn = AirPods.Parse(Hex("07 19 01 0F 20 2B 99 8F 00"));
            Check(worn.LeftInEar && worn.RightInEar && worn.LidOpen, "AirPods: both in ears (0x02 and 0x08)");
            var charging = AirPods.Parse(Hex("07 19 01 0F 20 21 A9 56 08"));
            Check(charging.ChargingLeft && !charging.ChargingRight && charging.ChargingCase && charging.Case == 60 && !charging.LidOpen && !charging.LeftInEar,
                  "AirPods: the sender charging (0x10), the case charging (0x40) at 60 %, the lid closed");
            Check(AirPods.Parse(Hex("10 05 01 18 2C")) == null && AirPods.Parse(Hex("07 19 01 0F 20 01 FF FF")) == null, "AirPods: other Apple messages and empty levels are ignored");

            Func<AirPods.Reading, double, int, ulong, AirPods.Heard> h = (r, rssi, n, a) => new AirPods.Heard { R = r, Rssi = rssi, Count = n, Address = a };
            Check(AirPods.Pick(new[] { h(other, -90, 9, 1), h(mine, -60, 9, 2) }, 0x200F, 0).R == mine, "AirPods: the strongest signal wins");
            Check(AirPods.Pick(new[] { h(other, -90, 9, 1) }, 0x200F, 0) == null, "AirPods: a far-away pair is not taken");
            Check(AirPods.Pick(new[] { h(mine, -50, 2, 2) }, 0x200F, 0) == null, "AirPods: a pair heard twice (passing by) is not taken");
            Check(AirPods.Pick(new[] { h(mine, -60, 9, 2) }, 0x2014, 0) == null, "AirPods: another model is not taken");
            Check(AirPods.Pick(new[] { h(other, -55, 9, 1), h(mine, -60, 9, 2) }, 0x200F, 2).R == mine, "AirPods: the pair shown last stays while it is close to the strongest");
            Check(AirPods.Pick(new[] { h(other, -45, 9, 1), h(mine, -70, 9, 2) }, 0x200F, 2).R == other, "AirPods: ... and gives way when it is much weaker");
            var quiet = h(mine, -50, 9, 2); quiet.At = DateTime.UtcNow.AddSeconds(-30);
            var now_ = h(other, -60, 9, 3); now_.At = DateTime.UtcNow;
            Check(AirPods.Pick(new[] { quiet, now_ }, 0x200F, 2).R == other, "AirPods: an address that went quiet (an earbud taken out) gives way to the one sending now");

            // captured: the right earbud charging in the open case (50 %), the left one worn; both send. The right one's
            // packet does not tell that the left one is worn, the left one's does
            var fromRight = AirPods.Parse(Hex("07 19 01 0F 20 53 9A 95 02 00 04"));
            var fromLeft = AirPods.Parse(Hex("07 19 01 0F 20 33 A9 A5 01 00 04"));
            Check(!fromRight.FromLeft && fromRight.Left == 90 && fromRight.Right == 100 && fromRight.ChargingRight && fromRight.Case == 50 && fromRight.LidOpen,
                  "AirPods: the right earbud in the case: right 100 % charging, left 90 %, the case 50 %, the lid open");
            Check(fromLeft.FromLeft && fromLeft.Left == 90 && fromLeft.Right == 100 && fromLeft.LeftInEar && fromLeft.ChargingRight, "AirPods: the left earbud: worn");
            var hr = h(fromRight, -60, 9, 5); var hl = h(fromLeft, -55, 9, 6);
            Check(AirPods.Partner(new[] { hr, hl }, hr) == hl && AirPods.Partner(new[] { hr, hl, h(other, -50, 9, 7) }, hl) == hr, "AirPods: the other earbud of the same pair is found by its levels");
            foreach (var m in new[] { AirPods.Merge(fromRight, hl), AirPods.Merge(fromLeft, hr) })
                Check(m.Left == 90 && m.LeftInEar && !m.ChargingLeft && m.Right == 100 && m.ChargingRight && !m.RightInEar && m.Case == 50,
                      "AirPods: both packets together: left worn, right charging in the case, whichever was picked");
            var dev = new BluetoothBattery.Device { Mac = "AABBCCDDEEFF", Name = "My AirPods", Pid = 0x200F };
            var g = BatteryReader.AirPodsGadget(dev, mine);
            Check(g.Pct == 90 && g.Approx && !g.Charging && g.Kind == "earbuds" && g.Id == "bt-AABBCCDDEEFF", "AirPods: the panel shows the lower earbud, approximate");
            Check(g.Detail.Contains("90") && g.Detail.Contains("100"), "AirPods: each earbud under it");
            var one = BatteryReader.AirPodsGadget(dev, AirPods.Parse(Hex("07 19 01 0F 20 21 A5 1F 00")));
            Check(one.Pct == 100 && !one.Charging && one.Detail.Contains(Strings.T("podInCase")), "AirPods: one earbud charging in the case: the panel shows the one in use");
            var both = BatteryReader.AirPodsGadget(dev, AirPods.Parse(Hex("07 19 01 0F 20 25 A5 36 00")));
            Check(both.Pct == 50 && both.Charging && both.Detail.Contains("60"), "AirPods: both charging in the open case: the lower one, charging, and the case");
            Check(BatteryReader.AirPodsGadget(dev, AirPods.Parse(Hex("07 19 01 0F 20 01 FF 85"))) == null, "AirPods: no earbud reported: not shown");
            Check(BatteryReader.AirPodsGadget(dev, worn).Detail.Contains(Strings.T("podInEar")), "AirPods: an earbud in an ear says so");

            // the low battery notice names the earbud; the AirPods icon (AirPods Max keep the headset's)
            Check(g.LowPart == Strings.T("podRightName") && g.Glyph == TrayRenderer.Pods, "AirPods: the lower earbud in use is named, with the AirPods icon");
            Check(one.LowPart == Strings.T("podRightName"), "AirPods: one earbud charging: the notice is about the one in use");
            Check(BatteryReader.AirPodsGadget(dev, worn).LowPart == Strings.T("podBoth") && both.LowPart == null, "AirPods: level earbuds: both; both in the case: no notice part");
            var lowPods = BatteryReader.AirPodsGadget(dev, AirPods.Parse(Hex("07 19 01 0F 20 2B 21 8F 00")));
            var notice = BatteryReader.Build(new List<Gadget> { lowPods }).Notify.FirstOrDefault();
            Check(notice != null && notice.Body.Contains(Strings.T("podLeftName")) && notice.Body.Contains("10"), "AirPods: the low battery notice says which earbud (left 10 %)");
            var max = BatteryReader.AirPodsGadget(new BluetoothBattery.Device { Mac = "AABBCCDDEE00", Name = "Max", Pid = 0x200A }, mine);
            Check(max.Kind == "headphones" && max.Glyph == null && max.LowPart == null, "AirPods Max: the headset icon, no earbud names");
            foreach (var ring in new double?[] { 0.5, null })
                Check(TrayRenderer.Get(new TraySpec { Id = "pods", Icon = TrayRenderer.Pods, Ring = ring, Tooltip = "AirPods" }) != null, "AirPods: the tray icon draws" + (ring == null ? " without a ring" : " in the ring"));

            // an icon the tray shows stays usable however many others are drawn after it: Windows may ask for it again
            // at any time (Explorer restarting adds every icon anew), and a disposed one then throws
            var shown = TrayRenderer.Get(new TraySpec { Id = "a", Icon = "E962", Ring = 0.42 });
            for (int i = 0; i < 320; i++) TrayRenderer.Get(new TraySpec { Id = "b", Icon = (0xE700 + i).ToString("X4"), Ring = 0.5 });
            bool usable;
            try { using (shown.ToBitmap()) { } usable = true; } catch (ObjectDisposedException) { usable = false; }
            Check(usable, "tray: an icon in use is not disposed when the icon cache fills up");
            TrayRenderer.Clear(new[] { shown });
            Check(TrayRenderer.Count == 1, "tray: trimming the icon cache frees all but the icons in use");

            // the name shown for a device (the panel reads it from the settings as they are now)
            var given = new Dictionary<string, string> { { "atk-mouse", "My mouse" }, { "Old Headset", "Desk headset" } };
            Check(BatteryReader.NameFor(given, "atk-mouse", "MAD R") == "My mouse", "names: a name given by id");
            Check(BatteryReader.NameFor(given, "bt-x", "Old Headset") == "Desk headset", "names: a name set by hand for the device's own name");
            Check(BatteryReader.NameFor(given, "bt-y", "Keyboard") == "Keyboard" && BatteryReader.NameFor(given, null, null) == null, "names: no name given: its own");

            // settings and history files are written whole: a new file, then one replaced, nothing left beside it
            var dir = Path.Combine(Path.GetTempPath(), "swarlexbattery-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var f = Path.Combine(dir, "config.json");
                Files.WriteWhole(f, "{\"a\":1}");
                Check(File.ReadAllText(f) == "{\"a\":1}", "files: a new file is written");
                Files.WriteWhole(f, "{\"b\":\"ü\"}");
                Check(File.ReadAllText(f, System.Text.Encoding.UTF8) == "{\"b\":\"ü\"}" && File.ReadAllBytes(f)[0] == (byte)'{', "files: an existing file is replaced, UTF-8 without a byte order mark");
                Check(!File.Exists(f + ".tmp") && Directory.GetFiles(dir).Length == 1, "files: no temporary file is left beside it");

                // a settings file that cannot be read is never saved over: the one change would replace every other setting
                var keepDir = SwarlexBattery.Program.DataDir; var keepData = Config.Data;
                try
                {
                    SwarlexBattery.Program.DataDir = Path.Combine(dir, "settings"); Directory.CreateDirectory(SwarlexBattery.Program.DataDir);
                    const string broken = "{\"language\":\"tr\",\"brok";
                    File.WriteAllText(Config.UserFile, broken);
                    bool threw = false;
                    try { Config.SetPath("lowSound", true); } catch { threw = true; }
                    Check(threw && File.ReadAllText(Config.UserFile) == broken && Config.Bool("lowSound", false),
                          "settings: a change is not saved over a config.json that cannot be read, and still applies until the app closes");
                    File.WriteAllText(Config.UserFile, "{\"language\":\"tr\"}");
                    Config.SetPath("plugins.gadgets.interval", 60);
                    var json = new JavaScriptSerializer();
                    var saved = json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Config.UserFile));
                    Check(saved.ContainsKey("language") && saved.ContainsKey("plugins") && saved.ContainsKey("lowSound"),
                          "settings: a change keeps the other settings, and brings the one that could not be saved before");
                    // held by another program: nothing written, the change kept and saved with the next one
                    using (new FileStream(Config.UserFile, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        threw = false;
                        try { Config.SetMapEntry("plugins.gadgets.hidden", "bt-x", "Old"); } catch { threw = true; }
                        Check(threw && Config.Map("plugins.gadgets.hidden").ContainsKey("bt-x"), "settings: a locked config.json is not written; the change is in use");
                    }
                    Config.SetPath("fullNotify", false);
                    saved = json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Config.UserFile));
                    Check(saved.ContainsKey("fullNotify") && File.ReadAllText(Config.UserFile).Contains("bt-x") && saved.ContainsKey("language"),
                          "settings: the change made while it was locked is saved with the next one");
                    // locked at start: the defaults until it can be read, then the saved settings
                    using (new FileStream(Config.UserFile, FileMode.Open, FileAccess.Read, FileShare.None)) Config.Load();
                    Check(Config.Str("language", "auto") == "auto" && File.ReadAllText(Config.UserFile).Contains("\"tr\""), "settings: locked at start: the defaults, the file untouched");
                    Config.SetPath("lowSound", false);
                    Check(Config.Str("language", "auto") == "tr" && Config.Map("plugins.gadgets.hidden").ContainsKey("bt-x"), "settings: once it can be read, the saved settings are in use");
                    File.WriteAllText(Config.UserFile, "");
                    Config.SetPath("lowSound", false);
                    Check(File.ReadAllText(Config.UserFile).Contains("lowSound"), "settings: an empty config.json (nothing to lose) is written again");
                    File.WriteAllText(Config.UserFile, broken);
                    Config.Load();
                    var bads = Directory.GetFiles(SwarlexBattery.Program.DataDir, "config.json.bad-*");
                    Check(bads.Length == 1 && File.ReadAllText(bads[0]) == broken && File.ReadAllText(Config.UserFile) == "{}" && Config.Str("language", "auto") == "auto",
                          "settings: a damaged config.json is kept beside it with the time at start, an empty one replaces it, and the defaults apply");
                }
                finally { SwarlexBattery.Program.DataDir = keepDir; Config.Data = keepData; }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        static void HistoryLog()
        {
            // the graph's history: a point when something changes, else every 15 minutes; 7 days kept
            History.Clear();
            long t0 = 1760000000;
            History.Add("m", t0, 80, false);
            History.Add("m", t0 + 60, 80, false);                       // the same a minute later: no point
            History.Add("m", t0 + 120, 79, false);                      // the level changed
            History.Add("m", t0 + 180, 79, true);                       // charging started
            History.Add("m", t0 + 180 + History.Beat, 79, true);        // 15 minutes the same: one point to show it was there
            var all = History.Since("m", 0);
            Equal(4, all.Count, "history: points on changes and every 15 minutes");
            Check(all[2][2] == 1 && all[1][1] == 79, "history: level and charging kept");
            Equal(2, History.Since("m", t0 + 150).Count, "history: points since a time");
            History.Add("m", t0 + 8 * 86400, 60, false);                // 8 days later: older ones are dropped
            Equal(1, History.Since("m", 0).Count, "history: 7 days kept");
            Check(History.Since("none", 0).Count == 0 && History.Since(null, 0).Count == 0, "history: an unknown device has none");
            History.Clear();
        }

        static void Forecast()
        {
            long t0 = 1760000000;
            // the usual drain: a mouse losing 1 point every 10 minutes for 3 hours, with a 2-hour gap (switched off)
            // and a jump up off the charger in between, which are not use
            History.Clear();
            int lvl = 90; long t = t0;
            for (int i = 0; i < 18; i++) { History.Add("m", t, lvl, false); t += 600; lvl--; }
            t += 7200; History.Add("m", t, 95, false);
            for (int i = 0; i < 6; i++) { t += 600; History.Add("m", t, 95 - i - 1, false); }
            double r = History.DrainRate("m", false);
            Check(r > 0 && Math.Abs(r * 600 - 1) < 0.05, "forecast: the usual drain, 1 point per 10 minutes (gaps and jumps left out)");
            Check(Math.Abs(70 / r / 3600 - 11.67) < 0.5, "forecast: 70 % at that drain lasts about 11.7 h");
            Check(History.DrainRate("none", false) < 0, "forecast: no history, no drain");
            // coarse steps (AirPods, 10 %): two steps down are needed
            History.Clear();
            History.Add("p", t0, 90, false); History.Add("p", t0 + 900, 90, false); History.Add("p", t0 + 1800, 80, false); History.Add("p", t0 + 3700, 80, false);
            Check(History.DrainRate("p", true) < 0, "forecast: one 10 % step is not enough for a coarse device");
            History.Add("p", t0 + 4600, 70, false);
            Check(History.DrainRate("p", true) > 0, "forecast: two steps are");

            // charging: before, 1 point a minute up to 80, then 0.6 and 0.3 a minute; now at 50 % and 1 a minute
            History.Clear();
            t = t0; lvl = 20;
            while (lvl < 80) { History.Add("c", t, lvl, true); t += 60; lvl++; }
            while (lvl < 95) { History.Add("c", t, lvl, true); t += 100; lvl++; }
            while (lvl < 100) { History.Add("c", t, lvl, true); t += 200; lvl++; }
            History.Add("c", t, 100, true); t += 86400;
            History.Add("c", t, 40, false);
            for (int i = 0; i <= 10; i++) History.Add("c", t + 600 + i * 60, 40 + i, true);
            long now = t + 600 + 600;
            double h = History.HoursToFull("c", 50, now);
            // 30 points at 1/min + 15 at 0.6/min + 5 at 0.3/min = 30 + 25 + 16.7 = 71.7 min
            Check(h > 0 && Math.Abs(h * 60 - 71.7) < 3, "forecast: full in about 72 minutes, slower above 80 and 95 % (got " + Math.Round(h * 60, 1) + ")");
            Check(Math.Abs(History.HoursToFull("c", 90, now) * 60 - 25) < 3, "forecast: from 90 %, only the slow parts: 5 at 0.6 + 5 at 0.3 a minute = 25 min (got " + Math.Round(History.HoursToFull("c", 90, now) * 60, 1) + ")");
            Equal(0.0, History.HoursToFull("c", 100, now), "forecast: full is full");
            // a device never seen charging: this charge's own speed and the usual slowdown
            History.Clear();
            for (int i = 0; i <= 10; i++) History.Add("n", t0 + i * 60, 30 + i, true);
            double hn = History.HoursToFull("n", 40, t0 + 600);
            Check(hn > 0 && Math.Abs(hn * 60 - (40 + 15 / 0.6 + 5 / 0.3)) < 3, "forecast: no earlier charge: this one's speed, slower near full");
            Check(History.HoursToFull("n", 40, t0 + 600 + 5000) > 0, "forecast: back after a gap: the speed it charged at before still gives an estimate");
            Check(History.HoursToFull("x", 40, t0) < 0, "forecast: never seen: no estimate");
            // seen on a mouse: 65 -> 90 % in 7 minutes (5 % steps), now at 90: the slow parts are not taken at that speed
            History.Clear();
            for (int i = 0; i <= 5; i++) History.Add("f", t0 + i * 84, 65 + i * 5, true);
            double hf = History.HoursToFull("f", 90, t0 + 430);
            Check(hf > 0 && Math.Abs(hf * 60 - 7) < 1.2, "forecast: after a fast start the parts above 80 % are slower (got " + Math.Round(hf * 60, 1) + " min)");
            // ... then it sat on 95 % for 16 minutes (seen on that mouse): the estimate grows with the wait, not "5 min"
            // ... then 95 %: in 5 % steps that is the last one it reports on the cable (the same mouse showed 95 %
            // "charging" for 20 minutes, then 100 % when unplugged): "almost full", no time
            History.Add("f", t0 + 500, 95, true);
            Equal(History.AlmostFull, History.HoursToFull("f", 95, t0 + 500 + 16 * 60), "forecast: 95 % in 5 % steps: almost full");
            // still on the cable 2 hours later (15-minute points on 95 %): still "almost full", not a growing time
            for (int i = 1; i <= 8; i++) History.Add("f", t0 + 500 + i * History.Beat, 95, true);
            Equal(History.AlmostFull, History.HoursToFull("f", 95, t0 + 500 + 8 * History.Beat + 60), "forecast: almost full after hours on the cable too");

            // AirPods: the lower earbud taken out of the case (70 -> 50 % at once) is not drain; the 10 % steps are
            History.Clear();
            long ta = t0;
            foreach (var lv in new[] { 90, 80, 70 }) { History.Add("a", ta, lv, false); ta += 1800; }
            History.Add("a", ta - 1770, 50, false);   // 30 s later: the other earbud out
            foreach (var lv in new[] { 50, 40 }) { History.Add("a", ta, lv, false); ta += 1800; }
            double ra = History.DrainRate("a", true);
            // 30 points over 7170 s of use (the 1770 s on 50 % count as use); with the swap it would be 50 points
            Check(ra > 0 && Math.Abs(ra * 1800 - 7.5) < 0.3, "forecast: AirPods: the earbud swap left out (got " + Math.Round(ra * 1800, 1) + " per 30 min)");

            // the clock set back: a point from the past is not added out of order
            History.Clear();
            History.Add("k", t0, 80, false); History.Add("k", t0 - 3600, 70, false); History.Add("k", t0 + 600, 79, false);
            var kp = History.Since("k", 0);
            Check(kp.Count == 2 && kp[0][0] < kp[1][0], "history: a clock set back does not break the time order");
            // a clock behind at start (flat CMOS battery, before time sync): the saved days stay, the readings wait
            History.Clear();
            History.Add("y", t0, 80, false); History.Add("y", t0 + 600, 79, false);
            History.Add("y", t0 - 20 * 365 * 86400, 79, false);
            Check(History.Since("y", 0).Count == 2, "history: a clock behind for a moment does not delete the saved days");
            // 5 minutes behind the last point, even with no wait at all: deletes nothing (the 600 s rule)
            double wait0 = History.BehindWaitMs; History.BehindWaitMs = 0;
            try { History.Add("y", t0 + 300, 79, false); }
            finally { History.BehindWaitMs = wait0; }
            Check(History.Since("y", 0).Count == 2, "history: a clock a few minutes behind does not delete points");
            // a clock that was a year ahead and has been corrected: after the clock stayed behind for a while (the wait is
            // 30 minutes of real time; 0 here), those points go and the history goes on
            History.Clear();
            double keepWait = History.BehindWaitMs; History.BehindWaitMs = 0;
            try
            {
                History.Add("y", t0 + 365 * 86400, 80, false); History.Add("y", t0, 70, false); History.Add("y", t0 + 600, 69, false);
                var yp = History.Since("y", 0);
                Check(yp.Count == 2 && yp[0][1] == 70 && yp[1][1] == 69, "history: points from a clock a year ahead go once the clock has stayed back");
            }
            finally { History.BehindWaitMs = keepWait; History.Clear(); }
            // a device in 1 % steps that sat on 97 % for 16 minutes: the next step takes about as long again
            History.Clear();
            for (int i = 0; i <= 10; i++) History.Add("w", t0 + i * 60, 87 + i, true);
            History.Add("w", t0 + 660, 97, true);
            double hw = History.HoursToFull("w", 97, t0 + 660 + 16 * 60);
            Check(hw * 60 >= 40 && hw * 60 <= 60, "forecast: waiting on 97 %: about 16 minutes a step (got " + Math.Round(hw * 60, 1) + " min)");
            History.Clear();

            // the session estimate is kept near the usual one
            Equal(10.0, BatteryReader.Blend(10, 12), "forecast: close to usual: as it is");
            Equal(24.0, BatteryReader.Blend(36, 12), "forecast: a headset left idle: at most twice the usual");
            Equal(6.0, BatteryReader.Blend(2, 12), "forecast: at least half the usual");
            Equal(12.0, BatteryReader.Blend(-1, 12), "forecast: right after a charge: the usual");
            Equal(5.0, BatteryReader.Blend(5, -1), "forecast: no history yet: the session's own");
            Check(BatteryReader.FullIn(0.66).Contains("40") && BatteryReader.FullIn(2.4).Contains("2.5") || BatteryReader.FullIn(2.4).Contains("2,5"), "forecast: full in 40 min / 2.5 h");
        }

        static void NoLevelNote()
        {
            var note = new Gadget { Id = "nolevel-046D0ACB", Name = "Logitech G435", Kind = "headphones", Pct = -1, Hint = "no level" };
            var s = BatteryReader.Build(new List<Gadget> { G("m", "mouse", 80), note });
            var item = s.Items.FirstOrDefault(i => i.Label == "Logitech G435");
            Check(item != null && item.Value == "" && item.Pct < 0 && item.Sub == "no level", "a device without a level shows the reason, no number");
            Check(s.Notify.Count == 0, "a device without a level never notifies");
            Check(s.Icons.All(i => !(i.Tooltip ?? "").Contains("G435") && (i.Rings ?? new double[0]).All(r => r >= 0)), "a device without a level stays out of the tray icon");
            var only = BatteryReader.Build(new List<Gadget> { note });
            Check(only.Icons.Count == 1 && only.Icons[0].Dim, "only a note: the dim placeholder icon keeps the menu reachable");
        }

        static void UserChoices()
        {
            var gadgets = (Dictionary<string, object>)((Dictionary<string, object>)Config.Data["plugins"])["gadgets"];
            var keep = new Dictionary<string, object>(gadgets);
            try
            {
                gadgets["hidden"] = new Dictionary<string, object> { { "h", "Hidden headset" } };
                gadgets["names"] = new Dictionary<string, object> { { "m", "Game mouse" }, { "Old Keyboard", "Desk keyboard" } };
                gadgets["icons"] = new Dictionary<string, object> { { "m", "gamepad" }, { "k", "not-a-kind" } };
                var list = new List<Gadget> { G("m", "mouse", 60), G("h", "headphones", 10), G("k", "keyboard", 50) };
                list[2].Name = "Old Keyboard";
                var s = BatteryReader.Build(list);
                Check(s.Items.All(i => i.Id != "h") && s.Notify.Count == 0, "a hidden device: not in the panel, no low battery notice");
                Check(s.Icons.All(i => !(i.Tooltip ?? "").Contains("10%")), "a hidden device stays out of the tray");
                var m = s.Items.First(i => i.Id == "m");
                Check(m.Label == "Game mouse" && m.OwnName == "m" && m.IconChoice == "gamepad", "renamed, own name kept, icon chosen");
                Check(m.Icon != BatteryReader.IconFor("mouse"), "the chosen icon replaces the mouse pictogram");
                var k = s.Items.First(i => i.Id == "k");
                Check(k.Label == "Desk keyboard", "names set by hand in config.json by the device's own name still work");
                Check(k.Icon == BatteryReader.IconFor("keyboard"), "an unknown icon choice is ignored");
                // a device's own low battery level: the mouse at 60 % is low with its own 70 %, the keyboard at 50 % not
                gadgets["lowLevels"] = new Dictionary<string, object> { { "m", "70" } };
                var s2 = BatteryReader.Build(new List<Gadget> { G("m", "mouse", 60), G("k", "keyboard", 50) });
                Check(s2.Notify.Count == 1 && s2.Notify[0].Key == "low-m", "a device's own low battery level");
                Check(s2.Items.First(i => i.Id == "m").State == "error" && s2.Items.First(i => i.Id == "k").State == "", "the panel colours by each device's own level");
                Equal("m", list[0].Name, "the reading itself keeps its own name (Reset name goes back to it)");
            }
            finally { gadgets.Clear(); foreach (var kv in keep) gadgets[kv.Key] = kv.Value; }
        }

        static void TrayIcon()
        {
            var s = BatteryReader.Build(new List<Gadget> { G("m", "mouse", 60), G("h", "headphones", 30) });
            Equal(1, s.Icons.Count, "one combined icon");
            Equal(30, s.Icons[0].Percent, "the icon's number is the lower level");
            Check(s.Icons[0].Rings.Length == 2 && Math.Abs(s.Icons[0].Rings[0] - 0.6) < 1e-9, "mouse on the left half");
            var a = BatteryReader.Build(new List<Gadget> { G("m", "mouse", 60), G("x", "gamepad", 25, false, true) });
            Equal(60, a.Icons[0].Percent, "a coarse level is not shown as a number");
            Check(BatteryReader.Build(new List<Gadget> { G("k", "keyboard", 50), G("m", "mouse", 90) }).Icons[0].Tooltip.StartsWith(Strings.T("kindMouse")), "the mouse comes first");
        }

        static List<double[]> Pts(string s)
        {
            return s.Split(' ').Select(x => x.Split(',')).Select(a => new[] { double.Parse(a[0], CultureInfo.InvariantCulture), double.Parse(a[1], CultureInfo.InvariantCulture) }).ToList();
        }

        // histories recorded by the app on real devices (seconds of use, level)
        const string MadHistory = "0,100 330,100 655,100 898,95 1204,95 1529,95 1858,95 2178,95 2649,95 2969,95 3277,95 3592,95 3912,95 4234,95 4538,95 4954,95 5262,95 5566,95 5884,95 6177,90 6482,90 6790,90 7002,85 7379,85 7704,85 8008,85 8318,85 8618,85 8649,80 8971,80 9429,80 9554,75 9872,75 10184,75 10670,75 10857,70 11359,70 11662,70 11897,65 12300,65 12630,65 12940,60 13241,60 13551,60 14016,60 14357,60 14667,60 14878,55 15200,55 15510,55 15820,55 16130,55 16441,55 16744,55 17066,55 17375,55";
        const string HeadsetHistory = "0,89 74,88 106,87 137,85 168,82 199,79 504,79 703,78 1004,78 1316,78 1620,78 1837,77 2168,77 2469,77 3041,77 3325,76 3805,76 4291,76 4571,75 4980,75 5283,75 5611,75 5921,75 6251,75 6561,75 6862,75 7172,75 7482,75 7792,75 7885,74 8195,74 8499,74 8801,74 9122,74 9432,74 9742,74 10052,74 10363,74 10673,74 10982,73 11285,73 11607,73 11705,72";

        static void Estimate()
        {
            // BlackShark V2 HyperSpeed: about 2 % an hour after the first minutes -> some 30-40 hours, not the 25 the
            // old fit gave (it counted the 89 -> 79 % settling of the first 3 minutes)
            double h = BatteryReader.HoursLeft(Pts(HeadsetHistory), 11705, 72);
            Console.WriteLine("  estimate: headset 72 % -> " + h.ToString("0.0", CultureInfo.InvariantCulture) + " h");
            Check(h > 28 && h < 45, "headset estimate follows its steady drain");
            // VXE MAD 8K in 5 % steps: 95 -> 55 % in 2.4 h of use, then 40 minutes on 55 %
            double m = BatteryReader.HoursLeft(Pts(MadHistory), 17375, 55);
            Console.WriteLine("  estimate: mouse 55 % -> " + m.ToString("0.0", CultureInfo.InvariantCulture) + " h");
            Check(m > 3 && m < 9, "mouse estimate from its 5 % steps");
            // right after a new step the fitted rate alone counts
            double m2 = BatteryReader.HoursLeft(Pts(MadHistory.Substring(0, MadHistory.IndexOf(" 15200,55"))), 14878, 55);
            Check(m2 > 2.5 && m2 < m, "a longer stay on a step means a slower drain now");
            // the headset left on 72 % for 5 more hours of use: slower, but not without limit
            double idle = BatteryReader.HoursLeft(Pts(HeadsetHistory), 11705 + 5 * 3600, 72);
            Console.WriteLine("  estimate: headset 72 % after 5 idle hours -> " + idle.ToString("0.0", CultureInfo.InvariantCulture) + " h");
            Check(idle > h && idle < 3 * h, "a long stay on one level makes the estimate longer, at most about 3 times");
            Equal(-1.0, BatteryReader.HoursLeft(Pts("0,80 600,80 1200,80 2400,80 4000,80"), 4000, 80), "no drop: no estimate");
            Equal(-1.0, BatteryReader.HoursLeft(Pts("0,80 700,79 900,78"), 900, 78), "too short: no estimate");
            Equal(-1.0, BatteryReader.HoursLeft(Pts("0,100 900,100 3000,100"), 3000, 100), "full: no estimate");
        }

        static void TimeLeft()
        {
            Check(BatteryReader.TimeLeft(0.5).Contains("30"), "30 minutes");
            Check(BatteryReader.TimeLeft(0.01).Contains("5"), "at least 5 minutes");
            Check(BatteryReader.TimeLeft(12.4).Contains("12"), "whole hours from 10 h");
        }
    }

    static class Program_
    {
        public static void Init()
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            var dir = Path.Combine(Path.GetTempPath(), "swarlexbattery-tests");
            Directory.CreateDirectory(dir);
            SwarlexBattery.Program.DataDir = dir; SwarlexBattery.Program.CacheDir = dir;
            Log.Init(Path.Combine(dir, "test.log"));
            Config.Data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Resources.Text("config.default.json"));
            Strings.Load("en");
        }
    }
}
