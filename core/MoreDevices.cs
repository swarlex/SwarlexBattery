// SPDX-License-Identifier: GPL-3.0-or-later
// Devices whose battery protocol was worked out by HaloBattery (github.com/HeyOkay/HaloBattery, MIT): each reader
// below names the file it follows and where that came from. Read-only queries only, as everywhere else: a level is
// shown only when the device answered with one.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace SwarlexBattery
{
    public static partial class Hid
    {
        // one more reader for a vendor that has one already: its failure is its own
        static void Apart(Action<List<HidInfo>, List<Reading>> read, List<HidInfo> devs, List<Reading> outp)
        {
            try { read(devs, outp); } catch (Exception e) { Trace.Add(read.Method.Name + ": " + e.Message); }
        }

        static byte[] Frame(int len, params byte[] head) { var f = new byte[len]; Array.Copy(head, f, Math.Min(head.Length, len)); return f; }

        // reads input reports until accept() takes one or the time is up
        static byte[] Listen(SafeFileHandle h, int inLen, int ms, Func<byte[], bool> accept)
        {
            var end = DateTime.UtcNow.AddMilliseconds(ms);
            while (DateTime.UtcNow < end)
            {
                var x = Read(h, inLen, Math.Max(1, (int)(end - DateTime.UtcNow).TotalMilliseconds));
                if (x != null && accept(x)) return x;
            }
            return null;
        }

        // ================================================================ Endgame Gear XM2we (receiver 3367:1961)
        // HaloBattery providers/endgame_we.py, after okms/xm2we-linux (PROTOCOL.md): feature report 0x08 to the
        // FF02:0002 collection asks; the answer comes as input report 0x09 on the receiver's FF01:0000 collection.
        // 17 bytes that add up to 0x55. Op 0x04 battery: payload [0] level, [1] 1 charging / 0 not; op 0x03 link:
        // payload [0] 1 = the mouse is on. The receiver keeps answering with the last level while the mouse is off.
        public static byte[] EndgameFrame(byte op)
        {
            var f = new byte[17]; f[0] = 0x08; f[1] = op;
            int s = 0; for (int i = 0; i < 16; i++) s += f[i];
            f[16] = (byte)((0x55 - s) & 0xFF);
            return f;
        }

        public static byte[] EndgamePayload(byte[] x, byte op)
        {
            if (x == null || x.Length < 17 || x[0] != 0x09 || x[1] != op || x[2] != 0 || x[3] != 0 || x[4] != 0) return null;
            int s = 0; for (int i = 0; i < 17; i++) s += x[i];
            int size = x[5];
            if ((s & 0xFF) != 0x55 || size < 1 || size > 10) return null;
            var p = new byte[size]; Array.Copy(x, 6, p, 0, size); return p;
        }

        static void ReadEndgame(List<HidInfo> devs, List<Reading> outp)
        {
            var ask = devs.FirstOrDefault(d => d.Pid == 0x1961 && d.UsagePage == 0xFF02 && d.Usage == 0x0002);
            if (ask == null) return;
            var listen = devs.FirstOrDefault(d => d.Pid == 0x1961 && d.UsagePage == 0xFF01 && d.Usage == 0x0000 && d.Instance == ask.Instance);
            if (listen == null) { Trace.Add("endgame: no FF01 collection beside the FF02 one: nothing sent"); return; }
            var r = new Reading { Id = "endgame-xm2we", Name = "Endgame Gear XM2we", Kind = "mouse", Source = "endgame", Receiver = true };
            using (var hq = Open(ask.Path))
            using (var hl = Open(listen.Path))
            {
                if (hq.IsInvalid || hl.IsInvalid) { Trace.Add("endgame open failed " + System.Runtime.InteropServices.Marshal.GetLastWin32Error()); outp.Add(r); return; }
                int inLen = Math.Max(17, listen.InLen);
                Func<byte, byte[]> query = op =>
                {
                    Drain(hl, inLen);
                    var req = new byte[Math.Max(17, ask.FeatLen)]; Array.Copy(EndgameFrame(op), req, 17);
                    if (!HidD_SetFeature(hq, req, req.Length)) { Trace.Add("endgame: feature refused " + System.Runtime.InteropServices.Marshal.GetLastWin32Error()); return null; }
                    byte[] p = null;
                    Listen(hl, inLen, 400, x => (p = EndgamePayload(x, op)) != null);
                    return p;
                };
                var bat = query(0x04);                 // the battery first: the link drops for a moment when a charger is plugged in
                var link = bat == null ? null : query(0x03);
                if (bat != null && bat[0] <= 100)
                {
                    bool charging = bat.Length > 1 && bat[1] == 1;
                    if (charging || (link != null && link[0] == 1)) { r.Level = bat[0]; r.Charging = charging; }
                    else Trace.Add("endgame: the mouse is off or asleep (the receiver's last level " + bat[0] + " is not shown)");
                }
            }
            outp.Add(r);
        }

        // ================================================================ Akko Verge S9 Ultra (dongle 36EB:1087, cable 36EB:0087)
        // HaloBattery providers/akko_s9.py, fitted to captures of Akko's app (HaloBattery #505): output report 0x02,
        // 64 bytes "02 <cmd> 01 00 ..." with a 16-bit check over [0..61] in [62..63] (big-endian). 0x10 link ([4] 1 =
        // headset on), 0x12 battery ([4] 1..100). The dongle has no charging flag; the cable being plugged in means
        // charging (the cable itself is never asked).
        public static ushort AkkoCheck(byte[] f, int n)
        {
            ushort crc = 0xFFFF;
            for (int i = 0; i < n; i++)
            {
                crc ^= f[i];
                for (int b = 0; b < 8; b++) crc = (ushort)((crc & 1) != 0 ? (crc >> 1) ^ 0x8005 : crc >> 1);
            }
            return crc;
        }

        public static byte[] AkkoFrame(byte cmd)
        {
            var f = Frame(64, 0x02, cmd, 0x01);
            var c = AkkoCheck(f, 62); f[62] = (byte)(c >> 8); f[63] = (byte)c;
            return f;
        }

        public static bool AkkoReply(byte[] x, byte cmd)
        {
            if (x == null || x.Length < 64 || x[0] != 0x02 || x[1] != cmd || x[2] != 0x01) return false;
            var c = AkkoCheck(x, 62);
            return x[62] == (byte)(c >> 8) && x[63] == (byte)c;
        }

        static void ReadAkko(List<HidInfo> devs, List<Reading> outp)
        {
            bool cable = devs.Any(d => d.Pid == 0x0087);
            var cols = devs.Where(d => d.Pid == 0x1087 && d.Interface == 3 && d.Usage == 0x0001 && d.OutLen >= 64 && d.InLen >= 64)
                           .OrderBy(d => d.UsagePage == 0x008C ? 0 : d.UsagePage == 0x000C ? 1 : 2).ToList();
            if (cols.Count == 0 && !cable) return;
            var r = new Reading { Id = "akko-s9", Name = "Akko Verge S9 Ultra", Kind = "headphones", Source = "akko", Receiver = cols.Count > 0, Charging = cable };
            foreach (var c in cols)
            {
                using (var h = Open(c.Path))
                {
                    if (h.IsInvalid) continue;
                    Func<byte, byte[]> ask = cmd =>
                    {
                        for (int a = 0; a < 2; a++)
                        {
                            var x = Ask(h, AkkoFrame(cmd), c.OutLen, c.InLen, 400, q => AkkoReply(q, cmd));
                            if (x != null) return x;
                            Thread.Sleep(50);
                        }
                        return null;
                    };
                    var link = ask(0x10);
                    if (link == null) continue;               // not this collection: the next one
                    if (link[4] != 1) { Trace.Add("akko: headset off or out of range"); break; }
                    var bat = ask(0x12);
                    if (bat != null && bat[4] >= 1 && bat[4] <= 100) r.Level = bat[4];
                    else if (bat != null) Trace.Add("akko: no level in " + Hex(bat, 8));
                    break;
                }
            }
            outp.Add(r);   // (no answer on the cable: no level; the panel shows the last one itself, marked as such)
        }

        // ================================================================ ASUS TUF Gaming H3 Wireless (dongle 0B05:1963)
        // HaloBattery providers/asus.py (frames captured from Armoury Crate; framing like G-Helper's): feature report
        // 0xFF, 64 bytes "FF 07 00 FD 04 0C F1 02 01". The answer [1] = 0x12 carries the battery voltage at [11..12]
        // (little-endian mV, 3000..4500) and the power state at [9] (05 charging, 03 on battery). The level comes from
        // the voltage (Solaar's curve), in steps of 25 %, so it is shown as approximate. Armoury Crate's own follow-up
        // write is never sent.
        public static int[] AsusH3Parse(byte[] x)
        {
            if (x == null || x.Length < 13) return null;
            int o = x[0] == 0xFF ? 0 : -1;                        // with or without the report id
            if (x.Length < 13 + o || x[1 + o] != 0x12) return null;
            int mv = x[11 + o] | (x[12 + o] << 8);
            if (mv < 3000 || mv > 4500) return null;
            int pct = LogiVoltPct(mv); pct = (pct + 24) / 25 * 25;
            int st = x[9 + o];
            return new[] { pct, st == 0x05 ? 1 : st == 0x03 ? 0 : -1, mv };   // -1: unknown (Armoury Crate's own traffic)
        }

        static bool asusH3Charging;

        static void ReadAsusH3(List<HidInfo> devs, List<Reading> outp)
        {
            var c = devs.FirstOrDefault(d => d.Pid == 0x1963 && d.FeatLen >= 64);
            if (c == null) return;
            var r = new Reading { Id = "asus-tuf-h3", Name = "ASUS TUF Gaming H3 Wireless", Kind = "headphones", Source = "asus", Receiver = true, Approx = true };
            using (var h = Open(c.Path))
            {
                if (!h.IsInvalid)
                    for (int a = 0; a < 3; a++)
                    {
                        if (!SetFeature(h, Frame(c.FeatLen, 0xFF, 0x07, 0x00, 0xFD, 0x04, 0x0C, 0xF1, 0x02, 0x01))) continue;
                        Thread.Sleep(35);
                        var x = GetFeature(h, 0xFF, c.FeatLen);
                        if (x == null) continue;
                        var v = AsusH3Parse(x);
                        if (v == null) { Trace.Add("asus h3 in: " + Hex(x, 16)); break; }   // off, asleep or an error frame
                        if (v[1] >= 0) asusH3Charging = v[1] == 1;
                        r.Level = v[0]; r.Charging = asusH3Charging;
                        break;
                    }
            }
            outp.Add(r);
        }

        // ================================================================ ASUS ROG Raikiri II (0B05:1C92)
        // HaloBattery providers/raikiri.py (the query found by a controller owner, checked against Armoury Crate;
        // HaloBattery #269): output report "B0 12 04" (64 bytes) to the FF03:0001 collection of interface 4. The
        // answer starts the same: [5] level 0..100, [10] not 0 = charging.
        static void ReadRaikiri(List<HidInfo> devs, List<Reading> outp)
        {
            var c = devs.FirstOrDefault(d => d.Pid == 0x1C92 && d.UsagePage == 0xFF03 && d.Usage == 0x0001 && d.Interface == 4 && d.OutLen >= 3);
            if (c == null) return;
            var r = new Reading { Id = "asus-raikiri-2", Name = "ASUS ROG Raikiri II", Kind = "gamepad", Source = "asus", Receiver = true };
            using (var h = Open(c.Path))
            {
                if (!h.IsInvalid)
                {
                    var x = Ask(h, Frame(c.OutLen, 0xB0, 0x12, 0x04), c.OutLen, Math.Max(64, c.InLen), 1500, q => q.Length > 10 && q[0] == 0xB0 && q[1] == 0x12 && q[2] == 0x04);
                    if (x != null && x[5] <= 100) { r.Level = x[5]; r.Charging = x[10] != 0; }
                }
            }
            outp.Add(r);
        }

        // ================================================================ GANSS GS3075T (Sonix receiver 0C45:FEFE)
        // HaloBattery providers/gs3075t.py (from a reporter's capture, HaloBattery #379): output report 0x00, 32 bytes
        // "AA 10 18" to the FF60:0061 collection, once per read. The answer "55 10 ...": [25] level 1..100, [26] 02
        // charging / 01 on the cable and full / 00 on battery. Other boards on the same receiver id are not asked: the
        // product name must say GS3075T.
        public static int[] GanssParse(byte[] x)
        {
            if (x == null || x.Length < 27) return null;
            int o = x[0] == 0x55 ? 0 : x.Length > 27 && x[1] == 0x55 ? 1 : -1;   // with or without the report id
            if (o < 0 || x[1 + o] != 0x10 || x.Length <= 26 + o) return null;
            int lvl = x[25 + o], st = x[26 + o];
            if (lvl < 1 || lvl > 100) return null;
            return new[] { lvl, st == 0x01 || st == 0x02 ? 1 : 0 };
        }

        static void ReadGanss(List<HidInfo> devs, List<Reading> outp)
        {
            var c = devs.FirstOrDefault(d => d.Pid == 0xFEFE && d.UsagePage == 0xFF60 && d.Usage == 0x0061 && d.OutLen >= 4 && (d.Product ?? "").ToUpperInvariant().Contains("GS3075T"));
            if (c == null) return;
            var r = new Reading { Id = "ganss-gs3075t", Name = "GANSS GS3075T", Kind = "keyboard", Source = "ganss", Receiver = true };
            using (var h = Open(c.Path))
            {
                if (!h.IsInvalid)
                {
                    // one request per read: the first after the keyboard wakes up may go unanswered (the next read gets it)
                    var x = Ask(h, Frame(c.OutLen, 0x00, 0xAA, 0x10, 0x18), c.OutLen, Math.Max(33, c.InLen), 750, q => GanssParse(q) != null);
                    var v = GanssParse(x);
                    if (v != null) { r.Level = v[0]; r.Charging = v[1] == 1; }
                }
            }
            outp.Add(r);
        }

        // ================================================================ Ninjutso Sora V3 (receiver 093A:EB02, cable 093A:E010)
        // HaloBattery providers/ninjutso_sora_v3.py, after OpenMouse-Project/mouse-protocol (src/ninjutso), which
        // follows NinjaForce's web driver: feature report 0x06, 16 bytes "06 <cmd> 00 00 01" to the FF01:0001
        // collection (the FF00 one is never touched), read back as feature report 0x06: the value at [8]. 0x12 battery
        // 0..100, 0x11 charging (not 0). The cable is asked first.
        public static int NinjutsoValue(byte[] x, byte cmd)
        {
            if (x == null || x.Length < 9) return -1;
            if (x[0] == 0x06 && x[1] == cmd) return x[8];
            if (x[0] == cmd) return x[7];                          // without the report id
            return -1;
        }

        static void ReadNinjutso(List<HidInfo> devs, List<Reading> outp)
        {
            var cols = devs.Where(d => (d.Pid == 0xE010 || d.Pid == 0xEB02) && d.UsagePage == 0xFF01 && d.Usage == 0x0001 && d.FeatLen >= 16)
                           .OrderBy(d => d.Pid == 0xE010 ? 0 : 1).ToList();
            if (cols.Count == 0) return;
            var r = new Reading { Id = "ninjutso-sora-v3", Name = "Ninjutso Sora V3", Kind = "mouse", Source = "ninjutso", Receiver = cols[0].Pid == 0xEB02 };
            foreach (var c in cols)
            {
                using (var h = Open(c.Path))
                {
                    if (h.IsInvalid) continue;
                    Func<byte, int> ask = cmd =>
                    {
                        for (int a = 0; a < 4; a++)
                        {
                            if (!SetFeature(h, Frame(c.FeatLen, 0x06, cmd, 0x00, 0x00, 0x01))) continue;
                            Thread.Sleep(a == 0 ? 30 : 60);
                            int v = NinjutsoValue(GetFeature(h, 0x06, c.FeatLen), cmd);
                            if (v >= 0) return v;
                        }
                        return -1;
                    };
                    int lvl = ask(0x12);
                    if (lvl < 0 || lvl > 100) continue;
                    r.Level = lvl; r.Charging = ask(0x11) > 0; r.Receiver = c.Pid == 0xEB02;
                    break;
                }
            }
            outp.Add(r);
        }

        // ================================================================ NZXT Lift Elite Wireless (receiver 1E71:2101, cable 1E71:2129)
        // HaloBattery providers/nzxt.py (from captures of NZXT CAM, HaloBattery #148): output report 0x4E, 64 bytes
        // "4E 02 81 00 B0" to the FFCA:0001 collection. Acknowledgements "4E E5" are skipped; the answer "4E 02 97"
        // has the level at [17..18] (little-endian, 0..100) and bit 0 of [22] set on the cable. The receiver does not
        // answer while NZXT CAM is open.
        public static int[] NzxtParse(byte[] x)
        {
            if (x == null || x.Length < 27 || x[0] != 0x4E || x[1] != 0x02 || x[2] != 0x97) return null;
            int lvl = x[17] | (x[18] << 8);
            if (lvl > 100) return null;
            return new[] { lvl, (x[22] & 1) != 0 ? 1 : 0 };
        }

        static void ReadNzxt(List<HidInfo> devs, List<Reading> outp)
        {
            var cols = devs.Where(d => (d.Pid == 0x2101 || d.Pid == 0x2129) && d.UsagePage == 0xFFCA && d.Usage == 0x0001 && d.OutLen >= 5).OrderByDescending(d => d.Pid).Take(2).ToList();
            if (cols.Count == 0) return;
            var r = new Reading { Id = "nzxt-lift-elite", Name = "NZXT Lift Elite Wireless", Kind = "mouse", Source = "nzxt", Receiver = cols[0].Pid == 0x2101 };
            foreach (var c in cols)
                using (var h = Open(c.Path))
                {
                    if (h.IsInvalid) continue;
                    // the cable first (on the cable, the mouse answers there); the receiver is silent while NZXT CAM is open
                    var v = NzxtParse(Ask(h, Frame(c.OutLen, 0x4E, 0x02, 0x81, 0x00, 0xB0), c.OutLen, Math.Max(64, c.InLen), 800, q => NzxtParse(q) != null));
                    if (v == null) continue;
                    r.Level = v[0]; r.Charging = v[1] == 1; r.Receiver = c.Pid == 0x2101;
                    break;
                }
            outp.Add(r);
        }

        // ================================================================ HyperX Cloud II Wireless, Kingston (0951:1718)
        // HaloBattery providers/hyperx.py, after HeadsetControl (hyperx_cloud_2_wireless_kingston) and
        // LennardKittner/HyperHeadset: output report 0x06, 62 bytes "06 00 02 00 9A 00 00 68 4A 8E 0A 00 00 00 BB
        // <cmd> 00" to the FF13 collection, input report 0x06 read first (as HeadsetControl does). The answer "0B ..
        // BB <cmd>": 0x02 the level at [7], 0x03 the power at [4] (1 charging, 2 full, 0 on battery).

        static void ReadKingston(List<HidInfo> devs, List<Reading> outp)
        {
            var c = devs.FirstOrDefault(d => d.Pid == 0x1718 && d.UsagePage == 0xFF13 && d.Usage == 0x0001) ?? devs.FirstOrDefault(d => d.Pid == 0x1718 && d.UsagePage == 0xFF13);
            if (c == null || c.OutLen < 17) return;
            var r = new Reading { Id = "hyperx-cloud2-kingston", Name = "HyperX Cloud II Wireless", Kind = "headphones", Source = "hyperx", Receiver = true };
            using (var h = Open(c.Path))
            {
                if (!h.IsInvalid)
                {
                    Func<byte, byte[]> ask = cmd =>
                    {
                        var prep = new byte[Math.Max(62, c.InLen)]; prep[0] = 0x06;
                        HidD_GetInputReport(h, prep, prep.Length);   // (its answer does not matter)
                        var f = Frame(c.OutLen, 0x06, 0x00, 0x02, 0x00, 0x9A, 0x00, 0x00, 0x68, 0x4A, 0x8E, 0x0A, 0x00, 0x00, 0x00, 0xBB, cmd, 0x00);
                        return Ask(h, f, c.OutLen, Math.Max(64, c.InLen), 1100, q => q.Length >= 8 && q[0] == 0x0B && q[2] == 0xBB && q[3] == cmd);
                    };
                    var lvl = ask(0x02);
                    if (lvl != null && lvl[7] <= 100)
                    {
                        r.Level = lvl[7];
                        var pw = ask(0x03);
                        r.Charging = pw != null && (pw[4] == 1 || pw[4] == 2);
                    }
                }
            }
            outp.Add(r);
        }

        // ================================================================ Razer Kraken V4 (receiver 1532:056C, cable 1532:056B)
        // HaloBattery providers/kraken_v4.py, after OpenRGB merge request 3042, openrazer #2298 and
        // Sebax95/Razer-Kraken-V4-Pro-Battery-Detector-Linux: output report 0x02, 64 bytes, [2] 0x60 | a sequence
        // number, [6] 04, [9] 80 on the receiver / 00 on the cable, [10] the command (21 level, 2A charging), [62] the
        // XOR of [0..61]. The answer (after its report id) echoes the sequence and the command; the value is at [12].
        static int krakenSeq;

        public static byte[] KrakenFrame(byte cmd, bool receiver, int seq, int len = 64)
        {
            var f = new byte[Math.Max(64, len)]; f[0] = 0x02; f[2] = (byte)(0x60 | (seq & 0x1F)); f[6] = 0x04; f[9] = (byte)(receiver ? 0x80 : 0x00); f[10] = cmd;
            byte x = 0; for (int i = 0; i < 62; i++) x ^= f[i]; f[62] = x;
            return f;
        }

        // x as read (report id 0x02 at [0]); -1 = not the answer
        public static int KrakenValue(byte[] x, byte cmd, bool receiver, int seq)
        {
            if (x == null || x.Length < 63 || x[0] != 0x02) return -1;
            if ((x[2] & 0x1F) != (seq & 0x1F) || x[8] != 0x80 || !(x[9] == (receiver ? 0x80 : 0x00) || (!receiver && x[9] == 0x80))) return -1;
            if (x[10] != cmd || x[11] != 0x01 || x[12] < 1 || x[12] > 48) return -1;
            byte s = 0; for (int i = 1; i <= 61; i++) s ^= x[i];
            if (x[62] != s && x[62] != (byte)(s ^ 0x02)) return -1;
            return x[13];
        }

        static void ReadKrakenV4(List<HidInfo> devs, List<Reading> outp)
        {
            var cols = devs.Where(d => (d.Pid == 0x056B || d.Pid == 0x056C) && d.UsagePage == 0xFF14 && d.Usage == 0x0001 && d.OutLen == 64).OrderBy(d => d.Pid).ToList();
            if (cols.Count == 0) return;
            var r = new Reading { Id = "razer-kraken-v4", Name = "Razer Kraken V4", Kind = "headphones", Source = "razer", Receiver = cols[0].Pid == 0x056C };
            foreach (var c in cols)   // the cable first: the receiver goes quiet while it is plugged in
                using (var h = Open(c.Path))
                {
                    if (h.IsInvalid) continue;
                    bool rx = c.Pid == 0x056C;
                    Func<byte, int> ask = cmd =>
                    {
                        int seq = krakenSeq = (krakenSeq + 1) & 0x1F;
                        var x = Ask(h, KrakenFrame(cmd, rx, seq, c.OutLen), c.OutLen, Math.Max(64, c.InLen), 1200, q => KrakenValue(q, cmd, rx, seq) >= 0);
                        return KrakenValue(x, cmd, rx, seq);
                    };
                    int lvl = ask(0x21);
                    if (lvl < 0 || lvl > 100) continue;
                    Thread.Sleep(20);
                    r.Level = lvl; r.Charging = ask(0x2A) == 1; r.Receiver = rx;
                    break;
                }
            outp.Add(r);
        }

        // ================================================================ Razer BlackShark V3 X HyperSpeed (receiver 1532:057D, cable 1532:057C)
        // HaloBattery providers/blackshark_v3x.py, after everyoneexe/blackshark-linux (MIT), openrazer #2899 and
        // openrazer-win: feature report 0x07, 64 bytes "07 00 03 00 00 00 02 07 <cmd>", [62] the XOR of [3..60], to the
        // FF82:0001 collection of interface 0 (never FF90). Read back as feature report 0x07: [1] 02 done / 01 busy, the
        // value at [10]. 80 level, 84 charging.
        public static byte[] BlackSharkV3xFrame(byte cmd, int len)
        {
            var f = new byte[Math.Max(63, len)]; f[0] = 0x07; f[2] = 0x03; f[6] = 0x02; f[7] = 0x07; f[8] = cmd;
            byte x = 0; for (int i = 3; i <= 60; i++) x ^= f[i]; f[62] = x;
            return f;
        }

        // 1 = an answer (v the value), 0 = busy (ask again), -1 = not an answer
        public static int BlackSharkV3xAnswer(byte[] x, byte cmd, out int v)
        {
            v = -1;
            if (x == null || x.Length < 63 || x[0] != 0x07 || x[2] != 0x03 || x[7] != 0x07 || x[8] != cmd) return -1;
            byte s = 0; for (int i = 3; i <= 60; i++) s ^= x[i];
            if (x[62] != s) return -1;
            if (x[1] == 0x01) return 0;
            if (x[1] != 0x02 || x[6] < (cmd == 0x80 ? 2 : 1) || x[6] > 52) return -1;
            v = x[10]; return 1;
        }

        static void ReadBlackSharkV3x(List<HidInfo> devs, List<Reading> outp)
        {
            var cols = devs.Where(d => (d.Pid == 0x057C || d.Pid == 0x057D) && d.Interface == 0 && d.UsagePage == 0xFF82 && d.Usage == 0x0001 && d.FeatLen >= 63).OrderBy(d => d.Pid).ToList();
            if (cols.Count == 0) return;
            var r = new Reading { Id = "razer-blackshark-v3x", Name = "Razer BlackShark V3 X HyperSpeed", Kind = "headphones", Source = "razer", Receiver = cols[0].Pid == 0x057D };
            foreach (var c in cols)   // the cable first
                using (var h = Open(c.Path))
                {
                    if (h.IsInvalid) continue;
                    Func<byte, int> ask = cmd =>
                    {
                        if (!SetFeature(h, BlackSharkV3xFrame(cmd, c.FeatLen))) return -1;
                        for (int a = 0; a < 4; a++)
                        {
                            Thread.Sleep(50);
                            int v; int res = BlackSharkV3xAnswer(GetFeature(h, 0x07, c.FeatLen), cmd, out v);
                            if (res == 1) return v;   // otherwise busy, or the receiver's short status frame: ask again
                        }
                        return -1;
                    };
                    int lvl = ask(0x80);
                    if (lvl < 0 || lvl > 100) continue;
                    r.Level = lvl; r.Charging = ask(0x84) == 1; r.Receiver = c.Pid == 0x057D;
                    break;
                }
            outp.Add(r);
        }

        // ================================================================ Glorious Model O / O- / D / D- Wireless (SinoWealth 258A)
        // HaloBattery providers/glorious.py, after Rodrigo-200/GloriousBatteryMonitor-Go (and the projects it credits)
        // and korkje/mxw: feature report 0x00 "00 00 00 02 02 00 83" (65 bytes) to a vendor collection, read back
        // after 100 ms: [6] 83, [1] A1 awake (A2 waking, A4 asleep), [7] charging, [8] level. The mouse on its cable
        // shows as its wired id: charging, with the last level. SignalRGB can take the same report over.
        static readonly Dictionary<int, string[]> GloriousIds = new Dictionary<int, string[]> {
            { 0x2022, new[] { "2011", "Glorious Model O Wireless" } }, { 0x2024, new[] { "2013", "Glorious Model O- Wireless" } },
            { 0x2023, new[] { "2012", "Glorious Model D Wireless" } }, { 0x2025, new[] { "2014", "Glorious Model D- Wireless" } } };

        public static int[] GloriousParse(byte[] x)
        {
            if (x == null || x.Length < 9 || x[0] != 0x00 || x[6] != 0x83 || x[1] != 0xA1 || x[8] > 100) return null;
            return new[] { x[8], x[7] != 0 ? 1 : 0 };
        }

        static void ReadGlorious(List<HidInfo> devs, List<Reading> outp)
        {
            foreach (var kv in GloriousIds)
            {
                int wired = Convert.ToInt32(kv.Value[0], 16);
                bool cable = devs.Any(d => d.Pid == wired);
                var cols = devs.Where(d => d.Pid == kv.Key && d.UsagePage >= 0xFF00 && d.FeatLen >= 9).OrderBy(d => d.FeatLen == 65 ? 0 : 1).ToList();
                if (cols.Count == 0) continue;
                var r = new Reading { Id = "glorious-" + kv.Key.ToString("x4"), Name = kv.Value[1], Kind = "mouse", Source = "glorious", Receiver = true, Charging = cable };
                foreach (var c in cols)
                {
                    int[] v = null;
                    using (var h = Open(c.Path))
                    {
                        if (h.IsInvalid) continue;
                        for (int a = 0; a < 2 && v == null; a++)
                        {
                            if (!SetFeature(h, Frame(c.FeatLen, 0x00, 0x00, 0x00, 0x02, 0x02, 0x00, 0x83))) break;
                            Thread.Sleep(100);
                            v = GloriousParse(GetFeature(h, 0x00, c.FeatLen));
                        }
                    }
                    if (v == null) continue;
                    r.Level = v[0]; r.Charging = cable || v[1] == 1;
                    break;
                }
                outp.Add(r);   // (asleep, or on the cable without an answer: no level; the panel shows the last one itself)
            }
        }

        // ================================================================ Lofree Flow Lite84 (Compx dongle 05AC:024F)
        // HaloBattery providers/lofree.py, after Lofree's web driver (Control HUB): output report 0x08, 17 bytes
        // "08 <cmd> 00 00 00 80", adding up to 0x55 with [16]. 03: [6] 1 = the keyboard is on; 04: [6] level, [7] 1
        // charging. The id is shared with other receivers: the product name and the collection must match too. (Its
        // dongle can also show up as Compx's own 3554:FA0A, which other Compx receivers use with the same name and the
        // same frames: that one is left to the ATK reader, which cannot tell the keyboard from a mouse.)
        public static byte[] LofreeFlowFrame(byte cmd)
        {
            var f = new byte[17]; f[0] = 0x08; f[1] = cmd; f[5] = 0x80;
            int s = 0; for (int i = 0; i < 16; i++) s += f[i];
            f[16] = (byte)((0x55 - s) & 0xFF);
            return f;
        }

        public static bool LofreeFlowReply(byte[] x, byte cmd)
        {
            if (x == null || x.Length < 17 || x[0] != 0x08 || x[1] != cmd || x[2] != 0x00) return false;
            int s = 0; for (int i = 0; i < 16; i++) s += x[i];
            return x[16] == (byte)((0x55 - s) & 0xFF);
        }

        static void ReadLofreeFlow(List<HidInfo> devs, List<Reading> outp)
        {
            var c = devs.FirstOrDefault(d => d.Vid == 0x05AC && d.Pid == 0x024F && d.UsagePage == 0xFF02 && d.Usage == 0x0002
                                             && d.OutLen == 17 && string.Equals((d.Product ?? "").Trim(), "2.4G Wireless Receiver", StringComparison.OrdinalIgnoreCase));
            if (c == null) return;
            var r = new Reading { Id = "lofree-flow-lite84", Name = "Lofree Flow Lite84", Kind = "keyboard", Source = "lofree", Receiver = true };
            using (var h = Open(c.Path))
            {
                if (!h.IsInvalid)
                {
                    var on = Ask(h, LofreeFlowFrame(0x03), 17, Math.Max(17, c.InLen), 1000, q => LofreeFlowReply(q, 0x03));
                    if (on != null && on[6] == 1)
                    {
                        var x = Ask(h, LofreeFlowFrame(0x04), 17, Math.Max(17, c.InLen), 1000, q => LofreeFlowReply(q, 0x04));
                        if (x != null && x[6] <= 100) { r.Level = x[6]; r.Charging = x[7] == 1; }
                    }
                    else if (on != null) Trace.Add("lofree flow: keyboard off or asleep");
                }
            }
            outp.Add(r);
        }
    }
}
