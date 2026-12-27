// Duke3D 雷达 Mod —— 外部只读覆盖层（Duke Nukem 3D: 20th Anniversary World Tour / duke3d.exe，32 位 EDuke32 衍生）
// 仅 OpenProcess(PROCESS_VM_READ) + ReadProcessMemory：不注入、不写内存、不改游戏文件。
// 标记：红=最近存活敌人；黄=当前秘密（按 ps.secretsects 固定顺序，借 ps.secret_rooms 推进）；青绿=未拾取钥匙卡（picnum 60，pal 0=蓝 / 21=红 / 23=黄）。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Duke3DRadar
{
    // ───────────────────────────── Native ─────────────────────────────
    internal static class Native
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, [Out] byte[] buf, int size, out int read);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateToolhelp32Snapshot(uint flags, int pid);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool Module32FirstW(IntPtr snap, ref MODULEENTRY32W me);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool Module32NextW(IntPtr snap, ref MODULEENTRY32W me);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MODULEENTRY32W
        {
            public uint dwSize;
            public uint th32ModuleID;
            public uint th32ProcessID;
            public uint GlblcntUsage;
            public uint ProccntUsage;
            public IntPtr modBaseAddr;
            public uint modBaseSize;
            public IntPtr hModule;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szModule;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    }

    // ───────────────────────────── 配置 ─────────────────────────────
    internal sealed class RadarConfig
    {
        public bool Enabled = true;
        public bool ShowEnemies = true;
        public bool ShowSecrets = true;
        public bool ShowKeys = true;
        public bool ShowDistance = true;
        public bool ShowSummary = true;
        public bool VerboseLog = false;
        public float MarkerScale = 1.00f;
        public string ToggleKey = "GRAVE";
        public float Fov = 90f;
        public int ScanIntervalMs = 200;
        public string Path = "";

        static string DefaultIni()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; Duke3D 雷达 Mod 配置文件（UTF-8）");
            sb.AppendLine("[General]");
            sb.AppendLine("Enabled=true");
            sb.AppendLine("ShowEnemies=true");
            sb.AppendLine("ShowSecrets=true");
            sb.AppendLine("ShowKeys=true");
            sb.AppendLine("ShowDistance=true");
            sb.AppendLine("ShowSummary=true");
            sb.AppendLine("MarkerScale=1.00");
            sb.AppendLine("ToggleKey=GRAVE");
            sb.AppendLine("Fov=90");
            sb.AppendLine("ScanIntervalMs=200");
            sb.AppendLine("");
            sb.AppendLine("[Diagnostics]");
            sb.AppendLine("VerboseLog=false");
            return sb.ToString();
        }

        static bool ParseBool(string v, bool def)
        {
            if (string.IsNullOrEmpty(v)) return def;
            v = v.Trim().ToLowerInvariant();
            if (v == "true" || v == "1" || v == "yes" || v == "on") return true;
            if (v == "false" || v == "0" || v == "no" || v == "off") return false;
            return def;
        }

        public static RadarConfig Load(string path)
        {
            RadarConfig c = new RadarConfig();
            c.Path = path;
            try
            {
                if (!File.Exists(path))
                {
                    c.Save();
                    return c;
                }
                Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string section = "";
                foreach (string raw in File.ReadAllLines(path))
                {
                    string t = raw.Trim();
                    if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#")) continue;
                    if (t.StartsWith("[") && t.EndsWith("]"))
                    {
                        section = t.Substring(1, t.Length - 2).Trim();
                        continue;
                    }
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = section + "." + t.Substring(0, eq).Trim();
                    d[k] = t.Substring(eq + 1).Trim();
                }
                string v;
                if (d.TryGetValue("General.Enabled", out v)) c.Enabled = ParseBool(v, c.Enabled);
                if (d.TryGetValue("General.ShowEnemies", out v)) c.ShowEnemies = ParseBool(v, c.ShowEnemies);
                if (d.TryGetValue("General.ShowSecrets", out v)) c.ShowSecrets = ParseBool(v, c.ShowSecrets);
                if (d.TryGetValue("General.ShowKeys", out v)) c.ShowKeys = ParseBool(v, c.ShowKeys);
                if (d.TryGetValue("General.ShowDistance", out v)) c.ShowDistance = ParseBool(v, c.ShowDistance);
                if (d.TryGetValue("General.ShowSummary", out v)) c.ShowSummary = ParseBool(v, c.ShowSummary);
                if (d.TryGetValue("General.MarkerScale", out v))
                {
                    float f;
                    if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && f >= 0.5f && f <= 3f) c.MarkerScale = f;
                }
                if (d.TryGetValue("General.ToggleKey", out v) && v.Length > 0) c.ToggleKey = v;
                if (d.TryGetValue("General.Fov", out v))
                {
                    float f;
                    if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && f >= 60f && f <= 130f) c.Fov = f;
                }
                if (d.TryGetValue("General.ScanIntervalMs", out v))
                {
                    int n;
                    if (int.TryParse(v, out n) && n >= 80 && n <= 2000) c.ScanIntervalMs = n;
                }
                if (d.TryGetValue("Diagnostics.VerboseLog", out v)) c.VerboseLog = ParseBool(v, c.VerboseLog);
            }
            catch { }
            return c;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; Duke3D 雷达 Mod 配置文件（UTF-8）");
                sb.AppendLine("[General]");
                sb.AppendLine("Enabled=" + (Enabled ? "true" : "false"));
                sb.AppendLine("ShowEnemies=" + (ShowEnemies ? "true" : "false"));
                sb.AppendLine("ShowSecrets=" + (ShowSecrets ? "true" : "false"));
                sb.AppendLine("ShowKeys=" + (ShowKeys ? "true" : "false"));
                sb.AppendLine("ShowDistance=" + (ShowDistance ? "true" : "false"));
                sb.AppendLine("ShowSummary=" + (ShowSummary ? "true" : "false"));
                sb.AppendLine("MarkerScale=" + MarkerScale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("ToggleKey=" + ToggleKey);
                sb.AppendLine("Fov=" + Fov.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("ScanIntervalMs=" + ScanIntervalMs);
                sb.AppendLine("");
                sb.AppendLine("[Diagnostics]");
                sb.AppendLine("VerboseLog=" + (VerboseLog ? "true" : "false"));
                File.WriteAllText(Path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        // 只改 [General] 下的 Enabled 一行，保留用户其他修改/注释
        public void SaveEnabled()
        {
            try
            {
                if (!File.Exists(Path)) { Save(); return; }
                string[] lines = File.ReadAllLines(Path);
                bool inGeneral = false, done = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[") && t.EndsWith("]")) { inGeneral = t.Equals("[General]", StringComparison.OrdinalIgnoreCase); continue; }
                    if (inGeneral && t.StartsWith("Enabled=", StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = "Enabled=" + (Enabled ? "true" : "false");
                        done = true;
                        break;
                    }
                }
                if (done) File.WriteAllLines(Path, lines, new UTF8Encoding(false));
                else
                {
                    List<string> all = new List<string>(lines);
                    all.Add("Enabled=" + (Enabled ? "true" : "false"));
                    File.WriteAllLines(Path, all.ToArray(), new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }

    internal sealed class SecretTarget
    {
        public int Sector;
        public int X, Y, Z;
    }

    internal sealed class KeyMark
    {
        public int X, Y, Z;
        public int Bit;      // 1 蓝 / 2 红 / 4 黄 / 0 未知
        public string Name;
    }

    internal sealed class RadarSnapshot
    {
        public bool valid;
        public bool dead;
        public int health;
        public int px, py, pz;
        public int ang;
        public int sect;
        public int access;
        public int secretsMax, secretsFound;
        public bool hasSecret;
        public SecretTarget secret;
        public readonly List<KeyMark> keys = new List<KeyMark>();
        public bool hasEnemy;
        public int enemyX, enemyY, enemyZ; public double enemyDistM;
        public long stampTicks;
    }

    // ───────────────────────────── 只读内存 ─────────────────────────────
    internal sealed class GameMemory : IDisposable
    {
        // EDuke32 (duke3d.exe) 静态 RVA（RVA 相对模块基址，ASLR 下随模块基址浮动）
        const long RVA_PS0 = 0x5FB5B0;     // player_struct[16]，stride 0x408
        const long RVA_SPR = 0xC84800;     // spritetype sprite[16384]，stride 44
        const long RVA_SECT = 0xD4A220;    // sectortype sector[4096]，stride 40
        const long RVA_WALL = 0xD82220;    // walltype wall[16384]，stride 32
        const long RVA_NSECT = 0xEB3B54;   // int16 numsectors
        const long RVA_NWALL = 0xD44A10;   // int16 numwalls

        // player_struct 字段偏移（ps[0]）
        const int PS_POS = 0x214;          // x,y,z int32
        const int PS_ANG = 0x2CC;          // int16 ang（0..2047，+512 = 向右转 90°）
        const int PS_SECT = 0x2D2;         // int16 cursectnum
        const int PS_SECRETSECTS = 0x28C;  // int16 secretsects[64]
        const int PS_ACCESS = 0x31E;       // byte got_access（1 蓝 / 2 红 / 4 黄）
        const int PS_SPRIDX = 0x328;       // int16 spriteIndex（玩家 sprite）
        const int PS_MAXSECRET = 0x3EC;    // int16 max_secret_rooms
        const int PS_SECRET = 0x3F0;       // int16 secret_rooms

        public const int MaxSprites = 16384;
        public const double UnitsPerMeter = 5120.0;   // 由眼高≈9748 单位≈1.9m 推得

        // 存活敌人 picnum 区间 [lo,hi]（DEFS.CON / GAME.CON 的 actor 定义整理）
        static readonly int[] EnemyRanges = new int[]
        {
            1550, 1619,   // SHARK
            1680, 1704,   // LIZTROOP 系列
            1715, 1724,   // LIZTROOPSHOOT
            1725, 1733,   // LIZTROOPJETPACK
            1741, 1741,   // LIZTROOPONTOILET
            1742, 1743,   // LIZTROOPJUSTSIT
            1744, 1767,   // LIZTROOPDUCKING
            1820, 1844,   // OCTABRAIN
            1880, 1889,   // DRONE
            1920, 1959,   // COMMANDER
            1960, 1974,   // RECON
            1975, 1999,   // TANK
            2000, 2059,   // PIGCOP / PIGCOPDIVE
            2120, 2184,   // LIZMAN 系列（含 SPITTING/FEEDING/JUMP）
            2360, 2369,   // ROTATEGUN
            4610, 4699,   // NEWBEAST
            5174, 5179,   // FLAMETHROWERPILOT
            5180, 5295,   // FIREFLY
            5310, 5359    // BOSS5
        };
        // 死亡 / 碎块 picnum 区间（即使 statnum==2 也排除）
        static readonly int[] EnemyExclude = new int[]
        {
            1734, 1740,
            1768, 1799,
            1845, 1859,
            2060, 2119,
            2185, 2199
        };

        IntPtr hProc = IntPtr.Zero;
        int pid = 0;
        long modBase = 0;

        int cachedNs = -1, cachedNw = -1, cachedSecretsMax = -1;
        readonly List<SecretTarget> secrets = new List<SecretTarget>();

        public bool Attached { get { return hProc != IntPtr.Zero && modBase != 0; } }
        public int Pid { get { return pid; } }

        long Ps0 { get { return modBase + RVA_PS0; } }
        long SprBase { get { return modBase + RVA_SPR; } }
        long SectBase { get { return modBase + RVA_SECT; } }
        long WallBase { get { return modBase + RVA_WALL; } }
        long NSectAddr { get { return modBase + RVA_NSECT; } }
        long NWallAddr { get { return modBase + RVA_NWALL; } }

        public static bool IsEnemyPic(int pic)
        {
            for (int i = 0; i < EnemyExclude.Length; i += 2)
                if (pic >= EnemyExclude[i] && pic <= EnemyExclude[i + 1]) return false;
            for (int i = 0; i < EnemyRanges.Length; i += 2)
                if (pic >= EnemyRanges[i] && pic <= EnemyRanges[i + 1]) return true;
            return false;
        }

        public void Dispose() { Detach(); }

        public void Detach()
        {
            if (hProc != IntPtr.Zero) { try { Native.CloseHandle(hProc); } catch { } }
            hProc = IntPtr.Zero;
            pid = 0;
            modBase = 0;
            ResetCache();
        }

        void ResetCache()
        {
            cachedNs = -1; cachedNw = -1; cachedSecretsMax = -1;
            secrets.Clear();
        }

        byte[] Read(long addr, int size)
        {
            if (hProc == IntPtr.Zero) return null;
            byte[] buf = new byte[size];
            int got;
            if (!Native.ReadProcessMemory(hProc, new IntPtr(addr), buf, size, out got) || got != size) return null;
            return buf;
        }

        short RShort(long addr)
        {
            byte[] b = Read(addr, 2);
            return b == null ? (short)0 : BitConverter.ToInt16(b, 0);
        }

        static int FindPid()
        {
            Process[] ps = Process.GetProcessesByName("duke3d");
            int fallback = 0;
            for (int i = 0; i < ps.Length; i++)
            {
                try
                {
                    if (fallback == 0) fallback = ps[i].Id;
                    if (ps[i].MainWindowHandle != IntPtr.Zero && !ps[i].HasExited) return ps[i].Id;
                }
                catch { }
            }
            return fallback;
        }

        static long GetModuleBase(int pid, string moduleName)
        {
            IntPtr snap = Native.CreateToolhelp32Snapshot(0x8 | 0x10, pid);
            if (snap == IntPtr.Zero || snap == new IntPtr(-1)) return 0;
            try
            {
                Native.MODULEENTRY32W me = new Native.MODULEENTRY32W();
                me.dwSize = (uint)Marshal.SizeOf(typeof(Native.MODULEENTRY32W));
                if (Native.Module32FirstW(snap, ref me))
                {
                    do
                    {
                        if (string.Equals(me.szModule, moduleName, StringComparison.OrdinalIgnoreCase)) return me.modBaseAddr.ToInt64();
                    } while (Native.Module32NextW(snap, ref me));
                }
            }
            catch { }
            finally { Native.CloseHandle(snap); }
            return 0;
        }

        bool TryAttach()
        {
            Detach();
            int p = FindPid();
            if (p == 0) return false;
            IntPtr h = Native.OpenProcess(0x0400 /*QUERY_INFORMATION*/ | 0x0010 /*VM_READ*/, false, p);
            if (h == IntPtr.Zero) return false;
            long b = GetModuleBase(p, "duke3d.exe");
            if (b == 0) { Native.CloseHandle(h); return false; }
            hProc = h;
            pid = p;
            modBase = b;
            ResetCache();
            return true;
        }

        public IntPtr GetGameWindow()
        {
            if (pid == 0) return IntPtr.Zero;
            try { return Process.GetProcessById(pid).MainWindowHandle; }
            catch { return IntPtr.Zero; }
        }

        public long ModuleBase { get { return modBase; } }

        void RebuildLevel(short ns, short nw, byte[] ps, int secretsMax)
        {
            secrets.Clear();
            cachedNs = ns; cachedNw = nw; cachedSecretsMax = secretsMax;
            byte[] secBuf = Read(SectBase, ns * 40);
            byte[] wallBuf = Read(WallBase, nw * 32);
            if (secBuf == null || wallBuf == null) return;
            int n = Math.Min(secretsMax, 64);
            for (int k = 0; k < n; k++)
            {
                int si = BitConverter.ToInt16(ps, PS_SECRETSECTS + k * 2);
                if (si < 0 || si >= ns) continue;
                int so = si * 40;
                short wp = BitConverter.ToInt16(secBuf, so + 0);
                short wn = BitConverter.ToInt16(secBuf, so + 2);
                int floorz = BitConverter.ToInt32(secBuf, so + 8);
                if (wp < 0 || wn <= 0 || wp + wn > nw) continue;
                long sx = 0, sy = 0; int cnt = 0;
                for (int j = 0; j < wn; j++)
                {
                    int wo = (wp + j) * 32;
                    sx += BitConverter.ToInt32(wallBuf, wo);
                    sy += BitConverter.ToInt32(wallBuf, wo + 4);
                    cnt++;
                }
                if (cnt == 0) continue;
                SecretTarget t = new SecretTarget();
                t.Sector = si;
                t.X = (int)(sx / cnt);
                t.Y = (int)(sy / cnt);
                t.Z = floorz;
                secrets.Add(t);
            }
        }

        public RadarSnapshot Scan()
        {
            RadarSnapshot s = new RadarSnapshot();
            if (!Attached && !TryAttach()) return s;
            byte[] ps = Read(Ps0, 1032);
            if (ps == null) { Detach(); return s; }

            int spriteIndex = BitConverter.ToInt16(ps, PS_SPRIDX);
            s.health = spriteIndex >= 0 && spriteIndex < MaxSprites ? RShort(SprBase + spriteIndex * 44 + 42) : 0;
            s.px = BitConverter.ToInt32(ps, PS_POS);
            s.py = BitConverter.ToInt32(ps, PS_POS + 4);
            s.pz = BitConverter.ToInt32(ps, PS_POS + 8);
            s.ang = BitConverter.ToInt16(ps, PS_ANG) & 2047;
            s.sect = BitConverter.ToInt16(ps, PS_SECT);
            s.access = ps[PS_ACCESS];
            s.secretsMax = BitConverter.ToInt16(ps, PS_MAXSECRET);
            s.secretsFound = BitConverter.ToInt16(ps, PS_SECRET);
            s.valid = true;
            if (s.health <= 0 || spriteIndex < 0 || spriteIndex >= MaxSprites) { s.dead = s.health <= 0; return s; }

            // ── 秘密目标（固定顺序队列：以 secret_rooms 计数推进）──
            short ns = RShort(NSectAddr), nw = RShort(NWallAddr);
            if (ns <= 0 || ns > 4096 || nw <= 0 || nw > 16384 || s.secretsMax <= 0 || s.secretsMax > 64)
            {
                if (secrets.Count > 0 || cachedNs != -1) ResetCache();
            }
            else if (ns != cachedNs || nw != cachedNw || s.secretsMax != cachedSecretsMax)
            {
                RebuildLevel(ns, nw, ps, s.secretsMax);
            }
            if (s.secretsMax > 0 && s.secretsFound < s.secretsMax && secrets.Count > 0)
            {
                int idx = s.secretsFound;
                if (idx < 0) idx = 0;
                if (idx >= secrets.Count) idx = secrets.Count - 1;
                s.secret = secrets[idx];
                s.hasSecret = true;
            }

            // ── sprite 扫描：最近存活敌人 + 未拾取钥匙卡 ──
            byte[] spr = Read(SprBase, MaxSprites * 44);
            if (spr != null)
            {
                long best = long.MaxValue;
                for (int i = 0; i < MaxSprites; i++)
                {
                    int o = i * 44;
                    if (BitConverter.ToInt16(spr, o + 26) != 2) continue;   // statnum == 2（游戏活动 actor）
                    int pic = BitConverter.ToInt16(spr, o + 14);
                    int x = BitConverter.ToInt32(spr, o);
                    int y = BitConverter.ToInt32(spr, o + 4);
                    int z = BitConverter.ToInt32(spr, o + 8);

                    if (pic == 60)   // ACCESSCARD 钥匙卡拾取物
                    {
                        byte pal = spr[o + 17];
                        int bit; string nm;
                        if (pal == 0) { bit = 1; nm = "蓝卡"; }
                        else if (pal == 21) { bit = 2; nm = "红卡"; }
                        else if (pal == 23) { bit = 4; nm = "黄卡"; }
                        else { bit = 0; nm = "钥匙卡"; }
                        if (bit != 0 && (s.access & bit) != 0) continue;      // 已持有该色钥匙 → 不再标
                        KeyMark k = new KeyMark();
                        k.X = x; k.Y = y; k.Z = z; k.Bit = bit; k.Name = nm;
                        s.keys.Add(k);
                        continue;
                    }

                    if (!IsEnemyPic(pic)) continue;
                    if (BitConverter.ToInt16(spr, o + 42) <= 0) continue;   // extra <= 0 → 已死/待清除
                    long dx = (long)x - s.px, dy = (long)y - s.py;
                    long d2 = dx * dx + dy * dy;
                    if (d2 < best)
                    {
                        best = d2;
                        s.hasEnemy = true;
                        s.enemyX = x; s.enemyY = y; s.enemyZ = z;
                    }
                }
                if (s.hasEnemy) s.enemyDistM = Math.Sqrt((double)best) / UnitsPerMeter;
            }
            return s;
        }
    }

    // ───────────────────────────── 覆盖层窗口 ─────────────────────────────
    internal sealed class RadarForm : Form
    {
        readonly RadarConfig cfg;
        readonly GameMemory gm = new GameMemory();
        readonly Timer scanTimer = new Timer();
        readonly Timer hotTimer = new Timer();
        readonly NotifyIcon tray = new NotifyIcon();
        ToolStripMenuItem miToggle;

        RadarSnapshot snap;
        int hotkeyVk = 0x77;
        bool hotWasDown = false;

        IntPtr gameHwnd = IntPtr.Zero;
        int hwndMiss = 0;
        Rectangle lastBounds = Rectangle.Empty;
        bool overlayShown = false;

        Font fontLabel, fontSummary;
        int fontPx = -1;
        readonly List<RectangleF> placedLabels = new List<RectangleF>();

        public RadarForm(RadarConfig c)
        {
            cfg = c;
            Text = "Duke3D 雷达 Mod";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(16, 16);
            BackColor = Color.Fuchsia;
            TransparencyKey = Color.Fuchsia;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            hotkeyVk = ParseVk(cfg.ToggleKey);

            miToggle = new ToolStripMenuItem("隐藏雷达");
            miToggle.Click += delegate { ToggleEnabled(true); };
            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { Close(); };
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(miToggle);
            menu.Items.Add(miExit);
            tray.Icon = SystemIcons.Application;
            tray.Text = "Duke3D 雷达 Mod";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ToggleEnabled(true); };
            UpdateTrayText();

            scanTimer.Interval = Math.Max(80, Math.Min(2000, cfg.ScanIntervalMs));
            scanTimer.Tick += delegate { OnTick(); };
            scanTimer.Start();
            hotTimer.Interval = 40;
            hotTimer.Tick += delegate { PollHotkey(); };
            hotTimer.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000020   // WS_EX_TRANSPARENT（鼠标穿透）
                            | 0x00000080   // WS_EX_TOOLWINDOW（不进 Alt+Tab）
                            | 0x08000000;  // WS_EX_NOACTIVATE（不抢焦点）
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        static int ParseVk(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0x77;
            string t = name.Trim().ToUpperInvariant();
            if (t.Length >= 2 && t[0] == 'F')
            {
                int n;
                if (int.TryParse(t.Substring(1), out n) && n >= 1 && n <= 12) return 0x70 + (n - 1);
            }
            if (t == "INSERT") return 0x2D;
            if (t == "GRAVE" || t == "`" || t == "~" || t == "TILDE" || t == "OEM_3") return 0xC0;
            if (t == "TAB") return 0x09;
            if (t == "CAPSLOCK") return 0x14;
            if (t == "NUMLOCK") return 0x90;
            if (t == "SCROLLLOCK") return 0x91;
            if (t == "DELETE") return 0x2E;
            if (t == "PGUP") return 0x21;
            if (t == "PGDN") return 0x22;
            if (t == "HOME") return 0x24;
            if (t == "END") return 0x23;
            if (t == "PAUSE") return 0x13;
            if (t.Length == 1) return (int)t[0];
            return 0x77;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            hotTimer.Stop();
            scanTimer.Stop();
            tray.Visible = false;
            tray.Dispose();
            gm.Dispose();
            if (fontLabel != null) fontLabel.Dispose();
            if (fontSummary != null) fontSummary.Dispose();
            base.OnFormClosing(e);
        }

        void UpdateTrayText()
        {
            string kn = string.Equals(cfg.ToggleKey, "GRAVE", StringComparison.OrdinalIgnoreCase) ? "` 键" : cfg.ToggleKey;
            miToggle.Text = cfg.Enabled ? "隐藏雷达（" + kn + "）" : "显示雷达（" + kn + "）";
            tray.Text = "Duke3D 雷达 Mod — " + (cfg.Enabled ? "开启" : "已关闭");
        }

        void ToggleEnabled(bool save)
        {
            cfg.Enabled = !cfg.Enabled;
            if (save) cfg.SaveEnabled();
            UpdateTrayText();
            UpdateVisibility();
            Invalidate();
        }

        void OnTick()
        {
            try
            {
                snap = gm.Scan();
                if (snap != null) snap.stampTicks = DateTime.Now.Ticks;
                UpdateVisibility();
                if (overlayShown) Invalidate();
            }
            catch { }
        }

        void PollHotkey()
        {
            short ks = Native.GetAsyncKeyState(hotkeyVk);
            bool down = (ks & 0x8000) != 0;
            if (down && !hotWasDown) ToggleEnabled(true);
            hotWasDown = down;
        }

        IntPtr ResolveGameWindow()
        {
            if (gameHwnd != IntPtr.Zero && Native.IsWindowVisible(gameHwnd) && hwndMiss < 120)
            {
                hwndMiss++;
                return gameHwnd;
            }
            hwndMiss = 0;
            gameHwnd = gm.GetGameWindow();
            return gameHwnd;
        }

        void UpdateVisibility()
        {
            bool want = cfg.Enabled && snap != null && snap.valid && !snap.dead;
            IntPtr hw = ResolveGameWindow();
            if (want && hw != IntPtr.Zero)
            {
                if (Native.IsIconic(hw) || !Native.IsWindowVisible(hw)) want = false;
                else
                {
                    IntPtr fg = Native.GetForegroundWindow();
                    IntPtr fgRoot = Native.GetAncestor(fg, 2);
                    IntPtr gameRoot = Native.GetAncestor(hw, 2);
                    if (fg != hw && fgRoot != gameRoot) want = false;
                }
                if (want)
                {
                    Native.RECT rc;
                    if (!Native.GetClientRect(hw, out rc)) want = false;
                    else if (rc.R - rc.L < 64 || rc.B - rc.T < 64) want = false;
                    else
                    {
                        Native.POINT pt;
                        pt.X = 0; pt.Y = 0;
                        Native.ClientToScreen(hw, ref pt);
                        Rectangle b = new Rectangle(pt.X, pt.Y, rc.R - rc.L, rc.B - rc.T);
                        if (b != lastBounds)
                        {
                            lastBounds = b;
                            Bounds = b;
                        }
                    }
                }
            }
            else want = false;

            if (want && !overlayShown)
            {
                overlayShown = true;
                Visible = true;
                TopMost = true;
            }
            else if (!want && overlayShown)
            {
                overlayShown = false;
                Visible = false;
            }
        }

        void EnsureFonts(float ui)
        {
            int px = (int)Math.Round(14f * ui);
            if (px < 9) px = 9;
            if (px != fontPx)
            {
                if (fontLabel != null) fontLabel.Dispose();
                if (fontSummary != null) fontSummary.Dispose();
                fontLabel = new Font("Microsoft YaHei UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
                fontSummary = new Font("Microsoft YaHei UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
                fontPx = px;
            }
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void DrawLabel(Graphics g, string text, float x, float y, Color col, float ui, bool centered)
        {
            if (string.IsNullOrEmpty(text)) return;
            SizeF sz = g.MeasureString(text, fontLabel);
            float padX = 5f * ui, padY = 2f * ui;
            float w = sz.Width + padX * 2f, h = sz.Height + padY * 2f;
            float bx = centered ? x - w * 0.5f : x;
            float by = y;
            int W = ClientSize.Width, H = ClientSize.Height;
            if (bx < 2f) bx = 2f;
            if (bx + w > W - 2f) bx = W - 2f - w;
            if (by < 2f) by = 2f;
            if (by + h > H - 2f) by = H - 2f - h;
            RectangleF r = new RectangleF(bx, by, w, h);
            for (int attempt = 0; attempt < 8 && Overlaps(r); attempt++) r.Y -= (h + 3f * ui);
            if (r.Y < 2f) r.Y = 2f;
            placedLabels.Add(r);
            using (GraphicsPath p = RoundRect(r, 4f * ui))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 20, 26)))
            using (Pen pen = new Pen(col, 1f * ui))
            {
                g.FillPath(bg, p);
                g.DrawPath(pen, p);
            }
            using (SolidBrush tb = new SolidBrush(col))
            {
                g.DrawString(text, fontLabel, tb, r.X + padX, r.Y + padY - 1f);
            }
        }

        bool Overlaps(RectangleF r)
        {
            for (int i = 0; i < placedLabels.Count; i++)
            {
                RectangleF o = placedLabels[i];
                if (r.Left < o.Right + 2f && r.Right > o.Left - 2f && r.Top < o.Bottom + 2f && r.Bottom > o.Top - 2f) return true;
            }
            return false;
        }

        void DrawTarget(Graphics g, int W, int H, float ui, float tanH, float tanV, RadarSnapshot s,
                        int tx, int ty, int tz, Color col, string label, int shape)
        {
            double a = s.ang * Math.PI / 1024.0;
            float fx = (float)Math.Cos(a), fy = (float)Math.Sin(a);
            float dx = tx - s.px, dy = ty - s.py, dz = tz - s.pz;
            float fwd = dx * fx + dy * fy;
            float rgt = -dx * fy + dy * fx;

            float ndcX, ndcY;
            if (fwd > 1f)
            {
                ndcX = (rgt / fwd) / tanH;
                ndcY = (dz / fwd) / tanV;
            }
            else
            {
                ndcX = rgt >= 0f ? 6f : -6f;
                ndcY = 0f;
            }

            bool on = fwd > 60f && ndcX > -0.93f && ndcX < 0.93f && ndcY > -0.86f && ndcY < 0.86f;

            if (on)
            {
                float sx = W * 0.5f + ndcX * (W * 0.5f);
                float sy = H * 0.5f + ndcY * (H * 0.5f);
                float r = 9f * ui;
                PointF[] pts;
                if (shape == 1)   // 秘密：菱形旋转 45°→ 用方形菱形
                {
                    pts = new PointF[] {
                        new PointF(sx, sy - r), new PointF(sx + r, sy), new PointF(sx, sy + r), new PointF(sx - r, sy) };
                }
                else if (shape == 2)   // 钥匙：菱形略小
                {
                    r = 8f * ui;
                    pts = new PointF[] {
                        new PointF(sx, sy - r), new PointF(sx + r, sy), new PointF(sx, sy + r), new PointF(sx - r, sy) };
                }
                else   // 敌人：菱形
                {
                    r = 10f * ui;
                    pts = new PointF[] {
                        new PointF(sx, sy - r), new PointF(sx + r, sy), new PointF(sx, sy + r), new PointF(sx - r, sy) };
                }
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(18, 20, 26)))
                using (SolidBrush dot = new SolidBrush(col))
                using (Pen pen = new Pen(col, 2.4f * ui))
                {
                    g.FillPolygon(fill, pts);
                    g.DrawPolygon(pen, pts);
                    float dr = r * 0.36f;
                    g.FillPolygon(dot, new PointF[] {
                        new PointF(sx, sy - dr), new PointF(sx + dr, sy), new PointF(sx, sy + dr), new PointF(sx - dr, sy) });
                }
                DrawLabel(g, label, sx, sy + r + 3f * ui, col, ui, true);
            }
            else
            {
                float ex = ndcX, ey = ndcY;
                if (fwd <= 1f)
                {
                    ex = rgt >= 0f ? 1f : -1f;
                    ey = 0f;
                }
                else
                {
                    if (ex > 4f) ex = 4f;
                    if (ex < -4f) ex = -4f;
                    if (ey > 4f) ey = 4f;
                    if (ey < -4f) ey = -4f;
                }
                float len = (float)Math.Sqrt(ex * ex + ey * ey);
                if (len < 1e-5f) { ex = 0f; ey = -1f; len = 1f; }
                ex /= len; ey /= len;

                float rx = W * 0.5f - 42f * ui;
                float ry = H * 0.5f - 42f * ui;
                if (rx < 20f) rx = 20f;
                if (ry < 20f) ry = 20f;
                float ax = W * 0.5f + ex * rx;
                float ay = H * 0.5f + ey * ry;

                float r = 11f * ui;
                float angDeg = (float)(Math.Atan2(ey, ex) * 180.0 / Math.PI);
                GraphicsState st = g.Save();
                g.TranslateTransform(ax, ay);
                g.RotateTransform(angDeg);
                PointF[] tri = new PointF[] {
                    new PointF(r, 0f),
                    new PointF(-r * 0.78f, r * 0.62f),
                    new PointF(-r * 0.78f, -r * 0.62f) };
                using (SolidBrush fill = new SolidBrush(col))
                using (Pen pen = new Pen(Color.FromArgb(18, 20, 26), 1.8f * ui))
                {
                    g.FillPolygon(fill, tri);
                    g.DrawPolygon(pen, tri);
                }
                g.Restore(st);

                // 标签：放在箭头靠屏幕中心一侧
                float lx = ax - ex * 30f * ui;
                float ly = ay - ey * 16f * ui - 10f * ui;
                DrawLabel(g, label, lx, ly, col, ui, true);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RadarSnapshot s = snap;
            if (s == null || !s.valid || s.dead) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W < 64 || H < 64) return;

            float ui = (H / 720f) * cfg.MarkerScale;
            if (ui < 0.55f) ui = 0.55f;
            EnsureFonts(ui);
            placedLabels.Clear();

            float tanH = (float)Math.Tan(cfg.Fov * Math.PI / 360.0);
            float tanV = tanH * H / W;

            Color colEnemy = Color.FromArgb(255, 72, 72);
            Color colSecret = Color.FromArgb(255, 221, 64);
            Color colKey = Color.FromArgb(0, 226, 194);

            // ── 标记 ──
            if (cfg.ShowSecrets && s.hasSecret && s.secret != null)
            {
                string lb = "秘密 " + (s.secretsFound + 1) + "/" + s.secretsMax;
                if (cfg.ShowDistance) lb += " " + FmtM(Dist(s, s.secret.X, s.secret.Y));
                DrawTarget(g, W, H, ui, tanH, tanV, s, s.secret.X, s.secret.Y, s.secret.Z, colSecret, lb, 1);
            }
            if (cfg.ShowKeys)
            {
                for (int i = 0; i < s.keys.Count; i++)
                {
                    KeyMark k = s.keys[i];
                    string lb = k.Name;
                    if (cfg.ShowDistance) lb += " " + FmtM(Dist(s, k.X, k.Y));
                    DrawTarget(g, W, H, ui, tanH, tanV, s, k.X, k.Y, k.Z - 4500, colKey, lb, 2);
                }
            }
            if (cfg.ShowEnemies && s.hasEnemy)
            {
                string lb = "敌人";
                if (cfg.ShowDistance) lb += " " + FmtM(s.enemyDistM);
                DrawTarget(g, W, H, ui, tanH, tanV, s, s.enemyX, s.enemyY, s.enemyZ - 9000, colEnemy, lb, 0);
            }

            // ── 左上摘要条 ──
            if (cfg.ShowSummary)
            {
                StringBuilder sb = new StringBuilder();
                if (cfg.ShowEnemies) sb.Append("敌人 ").Append(s.hasEnemy ? FmtM(s.enemyDistM) : "—");
                sb.Append("  ｜ 秘密 ").Append(s.secretsFound).Append("/").Append(s.secretsMax);
                sb.Append("  ｜ 钥匙 ");
                if (!cfg.ShowKeys) sb.Append("—");
                else if (s.keys.Count == 0) sb.Append("无");
                else
                {
                    for (int i = 0; i < s.keys.Count; i++)
                    {
                        if (i > 0) sb.Append(" ");
                        sb.Append(s.keys[i].Name);
                        if (cfg.ShowDistance) sb.Append(" ").Append(FmtM(Dist(s, s.keys[i].X, s.keys[i].Y)));
                    }
                }
                string line = sb.ToString();
                SizeF sz = g.MeasureString(line, fontSummary);
                float pad = 7f * ui;
                RectangleF box = new RectangleF(12f * ui, 10f * ui, sz.Width + pad * 2f, sz.Height + pad * 1.4f);
                using (GraphicsPath p = RoundRect(box, 5f * ui))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 20, 26)))
                using (Pen pen = new Pen(Color.FromArgb(72, 76, 88), 1f * ui))
                {
                    g.FillPath(bg, p);
                    g.DrawPath(pen, p);
                }
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(240, 240, 240)))
                {
                    g.DrawString(line, fontSummary, tb, box.X + pad, box.Y + pad * 0.6f);
                }
            }
        }

        static double Dist(RadarSnapshot s, int x, int y)
        {
            double dx = (double)x - s.px, dy = (double)y - s.py;
            return Math.Sqrt(dx * dx + dy * dy) / GameMemory.UnitsPerMeter;
        }

        static string FmtM(double m)
        {
            if (m < 0) m = 0;
            if (m < 9.95) return m.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "m";
            return ((int)Math.Round(m)) + "m";
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }   // Per-Monitor V2
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string ini = Path.Combine(dir, "Duke3DRadar.ini");
            RadarConfig cfg = RadarConfig.Load(ini);
            Application.Run(new RadarForm(cfg));
        }
    }
}